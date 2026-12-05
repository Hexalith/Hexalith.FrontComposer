#!/usr/bin/env python3
"""Run one local Happy-path shard against the authenticated 5.1.0-compatible source."""
from __future__ import annotations

import argparse
from collections import defaultdict
import copy
import importlib.util
import json
import os
from pathlib import Path
import re
import shutil
import signal
import subprocess
import sys
import time

REPO = Path(__file__).resolve().parents[2]
SOURCE = "7cec6d0ce5843082fc07f339ea140ddc47e99671"
PROJECT = "src/Hexalith.FrontComposer.SourceTools"
CONFIG = "tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-happy-path.json"
SEGMENT = "happy-path"
REPORT_NAME = "source-tools-happy-path"
REFERENCE = REPO / "artifacts/mutation/replay-3297cbdc-20261128T085616Z-prerequisites"
HISTORY_REPORT = REFERENCE / SEGMENT / "reports" / f"{REPORT_NAME}.json"
HISTORY_LOG = REFERENCE / "happy-path.log"
HISTORY_DIGESTS = {
    "report": "78f3b7132a34d0bb7f462172153e2a0f6702415d90f53a8f7707a0744b9d445f",
    "log": "09837414d572fc25daa9c324c84aecb6b67891a0bd9d742b5f24b91697caa2a2",
}
TARGET_ROOTS = [f"{PROJECT}/Parsing", f"{PROJECT}/Transforms"]
BUILDS = "references/Hexalith.Builds"
CATALOG = "Props/Directory.Packages.props"
TRACE = "eng/trace-mutation-run.py"
EXECUTION_SCHEMA = "hexalith.local-happy-path-shard-execution.v1"
COMPLETION_SCHEMA = "hexalith.local-happy-path-completion.v1"
EXECUTED = {"Killed", "Survived", "Timeout"}
SIGNALS = (signal.SIGINT, signal.SIGTERM, signal.SIGHUP)
STAMP = re.compile(r"^\[(\d\d):(\d\d):(\d\d) DBG\] (.*)")
NORMAL = re.compile(r"^MtpRunner-\d+: Testing mutant\(s\) \[([0-9]+)\] with active mutation ID: \1$")
ISOLATED = re.compile(r"^MtpRunner-\d+: Wrote mutant ID ([0-9]+) to memory-mapped file ")
RESULT = re.compile(r"^Test run for ([0-9]+):")


def source_module(source: Path, name: str, relative: str):
    spec = importlib.util.spec_from_file_location(name, source / relative)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def require(condition, message):
    if not condition:
        raise ValueError(message)


def object_pairs(pairs):
    result = dict(pairs)
    require(len(pairs) == len(result), "Duplicate JSON object key")
    return result


def decode_json(data):
    def invalid_number(value):
        raise ValueError(f"Invalid JSON number {value}")

    return json.loads(data, object_pairs_hook=object_pairs, parse_constant=invalid_number)


def read_json(path: Path):
    require(path.is_file() and not path.is_symlink() and path.resolve() == path,
            f"Missing or linked JSON input: {path}")
    return decode_json(path.read_bytes())


def trusted_source(source: Path):
    def git(*args):
        return subprocess.check_output(["git", "-C", str(source), *args], timeout=30)

    require(git("rev-parse", "--show-toplevel").decode().strip() == str(source) and
            git("rev-parse", "HEAD").decode().strip() == SOURCE, f"Expected exact source root at {SOURCE}")
    git("diff", "--quiet", "--ignore-submodules=none", "HEAD")
    require(not git("ls-files", "--others", "--exclude-standard"), "Unexpected untracked exact-source inputs")
    wrapper = source / "eng/stryker_compat.py"
    require(wrapper.is_file() and wrapper.resolve() == wrapper and
            wrapper.read_bytes().replace(b"\r\n", b"\n") == git("show", SOURCE + ":eng/stryker_compat.py"),
            "Refusing to load an unauthenticated private-tool wrapper")
    compat = source_module(source, "local_sharding_compat", "eng/stryker_compat.py")
    definition, inputs = compat.load_definition(source)
    compat.verify_source(source, inputs)
    return compat, definition, inputs


def runner_catalog_preflight(compat, source):
    root = source / BUILDS
    catalog = root / CATALOG
    entry = compat.git(source, "ls-tree", SOURCE, "--", BUILDS).decode().strip()
    pin = re.fullmatch(r"160000 commit ([0-9a-f]{40})\t" + re.escape(BUILDS), entry)
    require(pin is not None, "Exact source does not declare the direct Builds gitlink")
    require(catalog.is_file() and catalog.resolve() == catalog
            and compat.git(root, "rev-parse", "--show-toplevel", "HEAD").decode().splitlines() ==
            [str(root), pin[1]], "Missing or incorrect direct Builds checkout")
    require(not compat.git(root, "status", "--porcelain", "--untracked-files=all", "--ignore-submodules=none")
            and compat.canonical(catalog.read_bytes()) ==
            compat.canonical(compat.git(root, "show", f"{pin[1]}:{CATALOG}")),
            "Direct Builds checkout or catalog is dirty")

    # Evaluate Release in the same environment as the worker. Checking paths on
    # disk alone does not detect an environment-selected or preloaded catalog.
    properties = {"DirectoryPackagesPropsPath": str(source / "Directory.Packages.props"),
                  "ImportDirectoryPackagesProps": "true", "Hexalith1BuildPackageProps": str(catalog),
                  "HexalithVersionsLoaded": "true"}
    for project in (f"{PROJECT}/Hexalith.FrontComposer.SourceTools.csproj", compat.TEST_PROJECT):
        result = subprocess.check_output(
            ["dotnet", "msbuild", project, "-nologo", "-nr:false", "-p:Configuration=Release",
             "-getProperty:" + ",".join((*properties, "MSBuildAllProjects"))], cwd=source, timeout=60)
        actual = decode_json(result)["Properties"]
        catalogs = {p for p in actual["MSBuildAllProjects"].split(";")
                    if Path(p).name.casefold() == "directory.packages.props"}
        require(all(actual.get(key) == value for key, value in properties.items())
                and catalogs - {properties["DirectoryPackagesPropsPath"]} == {str(catalog)},
                f"Release catalog override or missing authenticated import: {project}")


def eligible_paths(compat, source, manifest, config):
    require(manifest["approvedTargetRoots"] == TARGET_ROOTS, "Happy-path target roots differ")
    selectors = config["stryker-config"]["mutate"]
    require([p for p in selectors if not p.startswith("!")] == ["Parsing/**/*.cs", "Transforms/**/*.cs"],
            "Unexpected positive Happy-path selectors")
    require([p for p in selectors if p.startswith("!")] == [
        "!Emitters/**/*.cs", "!**/*.g.cs", "!**/*.generated.cs", "!**/obj/**/*.cs", "!**/bin/**/*.cs",
    ], "Unexpected Happy-path exclusions")
    paths = compat.git(source, "ls-tree", "-r", "--name-only", "-z", SOURCE, *TARGET_ROOTS).decode().split("\0")
    selected = sorted(path for path in paths if path.endswith(".cs")
                      and not path.endswith((".g.cs", ".generated.cs"))
                      and not set(Path(path).parts[:-1]) & {"bin", "obj"})
    require(bool(selected) and all(re.fullmatch(r"[A-Za-z0-9_/.-]+\.cs", p) and
                                   (source / p).is_file() and (source / p).resolve() == source / p
                                   for p in selected),
            "Empty, ambiguous or linked target path inventory")
    return selected


def historical_durations(lines):
    normal, isolated, finished = {}, {}, {}
    last, days = -1, 0
    for line in lines:
        stamp = STAMP.match(line.rstrip("\r\n"))
        if not stamp:
            continue
        hours, minutes, seconds = map(int, stamp.groups()[:3])
        wall = hours * 3600 + minutes * 60 + seconds
        if wall < last - 43200:
            days += 86400
        last = wall
        when, message = wall + days, stamp[4]
        for pattern, seen in ((NORMAL, normal), (ISOLATED, isolated), (RESULT, finished)):
            match = pattern.match(message)
            if match:
                seen.setdefault(match[1], when)
                break
    durations = {}
    for native_id, end in finished.items():
        start = normal.get(native_id, isolated.get(native_id))
        require(start is not None and end >= start, f"Unpaired historical execution for native ID {native_id}")
        durations[native_id] = end - start
    return durations


def allocate(compat, eligible, history_report=HISTORY_REPORT, history_log=HISTORY_LOG):
    require({"report": compat.file_hash(history_report), "log": compat.file_hash(history_log)} == HISTORY_DIGESTS,
            "Historical allocation inputs do not match the recorded run")
    report = read_json(history_report)
    executed = {}
    for raw, file in report["files"].items():
        path = raw.removeprefix("./")
        for mutant in file["mutants"]:
            if mutant["status"] in EXECUTED:
                ident = mutant["id"]
                require(path in eligible and ident not in executed, "Ambiguous historical executed mutant")
                executed[ident] = path

    with history_log.open(encoding="utf-8") as lines:
        durations = historical_durations(lines)
    require(len(executed) == 2490 and durations.keys() == executed.keys(),
            f"Expected 2490 same-run executed mutants; report={len(executed)}, timings={len(durations)}")
    weights = defaultdict(int, dict.fromkeys(eligible, 0))
    for ident, duration in durations.items():
        weights[executed[ident]] += duration
    shards = [[], []]
    totals = [0, 0]
    for path in sorted(eligible, key=lambda p: (-weights[p], p)):
        index = min(range(2), key=lambda i: (totals[i], len(shards[i]), i))
        shards[index].append(path)
        totals[index] += weights[path]
    shards = [sorted(paths) for paths in shards]
    require(totals == [21342, 21341] and all(shards) and not set(shards[0]).intersection(shards[1])
            and set(shards[0] + shards[1]) == set(eligible), f"Invalid historical allocation: {totals}")
    return {"historical_digests": HISTORY_DIGESTS, "sample_count": len(durations), "weights_seconds": dict(weights),
            "shards": [{"paths": paths, "estimated_worker_seconds": load} for paths, load in zip(shards, totals)]}


def shard_config(config, owned_paths):
    derived = copy.deepcopy(config)
    section = derived["stryker-config"]
    section["mutate"] = [p.removeprefix(PROJECT + "/") for p in owned_paths] + [
        p for p in section["mutate"] if p.startswith("!")
    ]
    section["thresholds"]["break"] = 0
    return derived


def config_bytes(config):
    return (json.dumps(config, indent=2) + "\n").encode()


def shard_invocation(compat, source, directory, build, allocation, shard):
    arguments, baseline = compat.invocation(source, directory, SEGMENT, build)
    owned = allocation["shards"][shard - 1]
    config = shard_config(read_json(source / CONFIG), owned["paths"])
    scratch = f"artifacts/mutation/local-happy-shard-{shard}"
    arguments[arguments.index("--config-file") + 1] = f"../../{scratch}/stryker.json"
    arguments[arguments.index("--output") + 1] = f"../../{scratch}/native"
    receipt = {
        **baseline, "schema": EXECUTION_SCHEMA, "shard": shard, "output": f"{scratch}/native",
        "derived_config": f"{scratch}/stryker.json", "derived_config_sha256": compat.digest(config_bytes(config)),
        "owned_paths": owned["paths"], "historical_allocation": allocation,
        "trace_sha256": compat.file_hash(source / TRACE),
        "working_directory": PROJECT,
        # Keep the actual runtime identity but not its disposable machine-local location.
        "arguments": [arguments[0], "$PRIVATE_BUILD/runtime/Stryker.CLI.dll", *arguments[2:]],
    }
    receipt["execution_digest"] = compat.json_digest(receipt)
    return arguments, receipt, config


def report_paths(directory):
    selected = {}
    for suffix in ("json", "html"):
        name = f"{REPORT_NAME}.{suffix}"
        matches = list(directory.glob(f"**/reports/{name}"))
        require(len(matches) == 1, f"Missing or ambiguous native {suffix} report under {directory}")
        path = matches[0]
        require(path.is_file() and not path.is_symlink() and path.resolve() == path,
                f"Missing or linked native {suffix} report")
        selected[suffix] = path
    require(selected["json"].parent == selected["html"].parent, "Native JSON/HTML come from different attempts")
    return selected


def completion(compat, directory, *, arm, exit_code, elapsed, files):
    result = {
        "schema": COMPLETION_SCHEMA, "arm": arm, "exit_code": exit_code, "elapsed_seconds": elapsed,
        "files": {name: {"path": path.relative_to(directory).as_posix(), "sha256": compat.file_hash(path)}
                  for name, path in sorted(files.items())},
    }
    result["completion_digest"] = compat.json_digest(result)
    return result


def allocation_from(compat, source, reference):
    return allocate(compat, eligible_paths(compat, source, read_json(source / compat.MANIFEST),
                                          read_json(source / CONFIG)),
                    reference / SEGMENT / "reports" / f"{REPORT_NAME}.json", reference / "happy-path.log")


def run_shard(source, output, shard, reference):
    compat, definition, inputs = trusted_source(source)
    private = compat.tool_root(inputs)
    require(source.is_relative_to(private.parent) and not output.is_relative_to(private.parent),
            "Run in a private temporary checkout and retain output outside its scratch root")
    runner_catalog_preflight(compat, source)
    build = compat.verify_build(private, definition, inputs)
    allocation = allocation_from(compat, source, reference)
    arguments, invocation, config = shard_invocation(compat, source, private, build, allocation, shard)
    scratch = source / invocation["derived_config"]
    require(scratch.parent.resolve() == scratch.parent, "Linked shard scratch path")
    scratch.parent.mkdir(parents=True, exist_ok=False)
    scratch.write_bytes(config_bytes(config))
    output.mkdir(mode=0o700, parents=True, exist_ok=False)
    retained_config = output / "stryker.json"
    retained_config.write_bytes(scratch.read_bytes())
    retained_invocation = output / "invocation.json"
    compat.save_json(retained_invocation, invocation)
    log = output / "worker.log"
    started = time.monotonic()
    received = None

    def on_signal(number, _frame):
        nonlocal received
        received = received or number

    previous = {number: signal.signal(number, on_signal) for number in SIGNALS}
    try:
        # Keep trace as the direct supervisor of the authenticated worker. The
        # outer run-with-temp group can still cancel the entire job.
        with log.open("xb") as stream:
            worker = subprocess.Popen([sys.executable, str(source / TRACE), "--", *arguments],
                                      cwd=source / PROJECT, stdout=stream, stderr=subprocess.STDOUT)
            forwarded = False
            while True:
                if received is not None and not forwarded:
                    worker.send_signal(received)
                    forwarded = True
                try:
                    code = worker.wait(timeout=1)
                    break
                except subprocess.TimeoutExpired:
                    continue
    finally:
        for number, handler in previous.items():
            signal.signal(number, handler)
    elapsed = round(time.monotonic() - started, 6)
    status = 128 + received if received is not None else code if code >= 0 else 128 - code
    native = source / invocation["output"]
    report_files = {}
    if native.is_dir() and not native.is_symlink():
        shutil.copytree(native, output / "native", symlinks=True)
        try:
            report_files = report_paths(output / "native")
        except ValueError as error:
            print(error, file=sys.stderr)
    compat.save_json(output / "completion.json", completion(
        compat, output, arm=f"shard-{shard}", exit_code=status, elapsed=elapsed,
        files={"log": log, "invocation": retained_invocation, "config": retained_config, **report_files},
    ))
    print(f"Shard {shard} exited {status} after {elapsed:.3f}s: {output}", flush=True)
    return status if status else (0 if report_files else 1)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True, help="clean exact-source checkout in TMPDIR")
    parser.add_argument("--reference", type=Path, default=REFERENCE, help="recorded allocation run directory")
    parser.add_argument("--output", type=Path, help="fresh retained evidence directory outside TMPDIR")
    parser.add_argument("--shard", type=int, choices=(1, 2))
    parser.add_argument("--partition-only", action="store_true", help="print the rederived partition and do not run")
    args = parser.parse_args()
    if args.partition_only:
        if args.shard or args.output:
            parser.error("--partition-only cannot be combined with --shard or --output")
        source = args.source.resolve()
        compat, _, _ = trusted_source(source)
        print(json.dumps(allocation_from(compat, source, args.reference.resolve()), indent=2))
        return 0
    if not args.shard or not args.output:
        parser.error("--shard and --output are required for an execution")
    output = args.output.absolute()
    require(output.resolve() == output, "Linked retained output path")
    return run_shard(args.source.resolve(), output, args.shard, args.reference.resolve())


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, ValueError, subprocess.SubprocessError) as error:
        print(f"Local Happy-path shard refused: {error}", file=sys.stderr)
        raise SystemExit(1)
