#!/usr/bin/env python3
"""Verify the independently rebuilt private tool, then the three retained local Happy-path arms."""
from __future__ import annotations

import argparse
from collections import Counter, defaultdict
from decimal import Decimal
import fnmatch
import hashlib
import json
import math
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess
import sys
import tempfile

import run

BASELINE_RECEIPT = "baseline-completion.json"
MIN_FLOOR = 80
SHARD_WALL_LIMIT = 18000
FILTERED = "Removed by mutate filter"
PLACEHOLDER = {"language": "none", "source": "File ignored by mutate filter", "mutants": []}
DETECTED = {"Killed", "Timeout"}
VALID = DETECTED | {"Survived", "NoCoverage"}
STATUSES = VALID | {"CompileError", "Ignored"}
NATIVE_SCORE = re.compile(r"^\[\d\d:\d\d:\d\d INF\] The final mutation score is (\d+(?:\.\d+)?)\s*%$")
SCORE_BREAK = "Final mutation score is below threshold break. Crashing..."
JSON_OPTIONS = "Stryker started with options: "
NATIVE_ID = re.compile(r"(?:0|[1-9][0-9]*)\Z")
TEST_ID = re.compile(r"[0-9a-f]{64}\Z")
TEST_ROOT = "tests/Hexalith.FrontComposer.SourceTools.Tests"
IGNORED_METHOD_SHAPE = {"Options": "IgnoreCase", "RightToLeft": False,
                        "MatchTimeout": "-00:00:00.0010000", "$type": "Regex"}
TRACE_MARKER = "mutation-diagnostics "
PUBLICATION_SCRIPT = r"""
param($PolicyPath, $NativeRoot, $InputPath, [switch]$Json, $StagedPath = "")
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$RepoRoot = $NativeRoot
. $PolicyPath
$result = Get-PublicationArtifactText ([System.IO.File]::ReadAllText($InputPath)) -Json:$Json
if ($StagedPath) { [System.IO.File]::WriteAllText($StagedPath, $result.Text) }
if ($result.Unsafe) { throw "Publication scan refused: $($result.Unsafe)" }
"""


def secured_path(path):
    run.require(path.is_file() and not path.is_symlink() and path.resolve() == path,
                f"Missing or linked retained input: {path}")
    return path


def same(actual, expected, what):
    run.require(actual == expected, f"{what} differs from independently derived provenance")


def original_config(root):
    return run.read_json(root / run.CONFIG)


def baseline_files(root):
    native = root / "baseline"
    return {
        "invocation": secured_path(native / "tool-provenance.json"),
        "verified_invocation": secured_path(root / "baseline-verified.json"),
        "log": secured_path(root / "baseline.log"),
        "observed_exit_runtime": secured_path(root / "baseline-exit-runtime.txt"),
        **run.report_paths(native),
    }


def baseline_result(path):
    match = re.fullmatch(r"([0-9]+) ([0-9]+)\n", path.read_text(encoding="utf-8"))
    run.require(match is not None, "Missing baseline process observation")
    return int(match[1]), int(match[2])


def verify_baseline_invocation(source, compat, private, build, files):
    _, expected = compat.invocation(source, private, run.SEGMENT, build)
    same(run.read_json(files["invocation"]), expected, "Original baseline invocation")
    same(run.read_json(files["verified_invocation"]), expected, "Post-run baseline verification")
    return expected


def capture_baseline(source, evidence, compat, private, build):
    files = baseline_files(evidence)
    expected = verify_baseline_invocation(source, compat, private, build, files)
    same(run.read_json(source / expected["output"] / "tool-provenance.json"), expected,
         "Live baseline invocation")
    for kind, original in run.report_paths(source / expected["output"]).items():
        same(compat.file_hash(original), compat.file_hash(files[kind]), f"Retained baseline {kind} bytes")
    status, elapsed = baseline_result(files["observed_exit_runtime"])
    receipt = run.completion(compat, evidence, arm="baseline", exit_code=status, elapsed=elapsed, files=files)
    path = evidence / BASELINE_RECEIPT
    run.require(not path.exists() and not path.is_symlink(), "Baseline completion already recorded")
    compat.save_json(path, receipt)
    print(f"Captured baseline native pair and observed exit {status} after {elapsed}s")


def verify_completion(compat, directory, arm, receipt_path, files):
    value = run.read_json(receipt_path)
    elapsed, status = value["elapsed_seconds"], value["exit_code"]
    run.require(type(elapsed) in (int, float) and math.isfinite(elapsed) and elapsed > 0
                and type(status) is int and 0 <= status <= 255, f"Invalid {arm} runtime or exit")
    expected = run.completion(compat, directory, arm=arm, exit_code=status, elapsed=elapsed, files=files)
    same(value, expected, f"{arm} completion or captured file bytes")
    return {"elapsed_seconds": elapsed, "exit_code": status, "completion_digest": expected["completion_digest"],
            "files": expected["files"]}


def glob_from_log(pattern):
    def separator(token):
        same(token, {"Value": "/", "$type": "PathSeparatorToken"}, "Worker selector separator")
        return "/"

    def part(token):
        kind = token["$type"]
        if kind == "WildcardDirectoryToken":
            leading = token.get("LeadingPathSeparator")
            return (separator(leading) if leading else "") + "**" + separator(token["TrailingPathSeparator"])
        if kind == "WildcardToken":
            return "*"
        if kind == "PathSeparatorToken":
            return separator(token)
        run.require(kind == "LiteralToken" and re.fullmatch(r"[A-Za-z0-9_.-]+", token["Value"]),
                    "Unexpected worker selector token")
        return token["Value"]

    same(pattern["TextSpans"], [{"Start": 0, "End": 2147483647, "Length": 2147483647,
                                "IsEmpty": False, "$type": "TextSpan"}], "Worker selector coverage")
    run.require(type(pattern["IsExclude"]) is bool, "Invalid worker selector mode")
    return ("!" if pattern["IsExclude"] else "") + "".join(part(t) for t in pattern["Glob"]["Tokens"])


def verify_ignored_methods(rows, count):
    # The debug serializer omits each Regex pattern. Its exact source is bound
    # by the derived config bytes, while this checks the emitted Regex objects.
    same(rows, [IGNORED_METHOD_SHAPE] * count, "Logged worker option IgnoredMethods")
    run.require(all(row["RightToLeft"] is False for row in rows),
                "Logged worker option IgnoredMethods has a nonboolean flag")


def verify_logged_config(options, config, output):
    section = config["stryker-config"]
    project = Path(options["WorkingDirectory"])
    run.require(project.is_absolute() and project.as_posix().endswith("/" + run.PROJECT)
                and ".." not in project.parts, "Worker project directory differs")
    checkout = project.parent.parent
    expected = {
        "ProjectPath": str(project),
        "SourceProjectName": PurePosixPath(section["project"]).name,
        "TestProjects": [str(checkout / p) for p in section["test-projects"]],
        "Configuration": section["configuration"], "TestCaseFilter": section["test-case-filter"],
        "Reporters": [r.title() for r in section["reporters"]], "ReportFileName": section["report-file-name"],
        "MutationLevel": section["mutation-level"], "AdditionalTimeout": section["additional-timeout"],
        "Concurrency": section["concurrency"], "TimeoutRatio": 2, "OptimizationMode": "CoverageBasedTest",
        "TestRunner": "MicrosoftTestPlatform", "BreakOnInitialTestFailure": True, "IsSolutionContext": False,
        "SolutionPath": None, "WithBaseline": False, "Since": False, "ReportTypeToOpen": None,
        "ExcludedMutations": [], "ExcludedLinqExpressions": [],
        "LogOptions": {"LogToFile": False, "LogLevel": "Debug", "$type": "LogOptions"},
        "Thresholds": {**{k.title(): v for k, v in section["thresholds"].items()}, "$type": "Thresholds"},
        "OutputPath": f"{project}/../../{output}", "ReportPath": f"{project}/../../{output}/reports",
    }
    for key, value in expected.items():
        same(options.get(key), value, f"Logged worker option {key}")
    verify_ignored_methods(options.get("IgnoredMethods"), len(section["ignore-methods"]))
    same([glob_from_log(p) for p in options["Mutate"]], section["mutate"], "Logged worker mutate selectors")
    return checkout


def worker_log(path, config, output, elapsed, status):
    options, scores, trace_start, trace_exit = [], [], [], []
    issued, finished = set(), set()
    terminal_reports = Counter()
    saw_break = False
    with secured_path(path).open(encoding="utf-8") as lines:
        for line in lines:
            line = line.rstrip("\r\n")
            if line.startswith(TRACE_MARKER):
                event = run.decode_json(line[len(TRACE_MARKER):])
                if event["event"] == "diagnostic-scope":
                    run.require(event.get("execution") == "direct", "Worker not traced as a direct execution")
                    trace_start.append(event["unix_time"])
                elif event["event"] == "command-exit":
                    trace_exit.append((event["unix_time"], event["exit_code"]))
                elif event["event"] == "wrapper-signal":
                    raise ValueError("Worker was cancelled")
                continue
            if line == "Your json report has been generated at:":
                terminal_reports["json"] += 1
            if line == "Your html report has been generated at:":
                terminal_reports["html"] += 1
            if score := NATIVE_SCORE.fullmatch(line):
                scores.append(Decimal(score[1]))
            saw_break |= SCORE_BREAK in line
            if stamp := run.STAMP.match(line):
                message = stamp[4]
                if message.startswith(JSON_OPTIONS):
                    options.append(run.decode_json(message[len(JSON_OPTIONS):]))
                if match := (run.NORMAL.match(message) or run.ISOLATED.match(message)):
                    issued.add(match[1])
                if match := run.RESULT.match(message):
                    finished.add(match[1])
    run.require(len(options) == len(scores) == len(trace_start) == len(trace_exit) == 1
                and terminal_reports == {"json": 1, "html": 1},
                "Worker did not emit one complete native pair, score and trace exit")
    trace_elapsed = trace_exit[0][0] - trace_start[0]
    run.require(type(trace_exit[0][1]) is int and trace_exit[0][1] == status,
                "Captured worker exit differs from the direct trace")
    # Trace timestamps omit interpreter startup and child cleanup. Both should
    # agree with the supervising clock within the trace's bounded cleanup window.
    run.require(math.isfinite(trace_elapsed) and trace_elapsed > 0 and abs(trace_elapsed - elapsed) <= 15,
                "Recorded wall time differs from the worker trace")
    run.require(issued == finished and bool(finished), "Mutation execution log is incomplete")
    return {"checkout": verify_logged_config(options[0], config, output), "executed": finished,
            "score": scores[0], "saw_break": saw_break}


def verified_pair(files):
    native = run.read_json(files["json"])
    html = secured_path(files["html"]).read_text(encoding="utf-8")
    marker = "\n            app.report = "
    prefix, found, embedded = html.partition(marker)
    run.require(found and prefix.startswith("<!DOCTYPE html>") and "<mutation-test-report-app " in prefix
                and html.rstrip().endswith("</html>"), "Missing or partial pinned native HTML report")
    # Pinned ToJsonHtmlSafe splits literal '<' within JSON strings. Reverse only
    # that renderer escape and compare parsed reports, not the reporter encodings.
    payload, tail, _ = embedded.partition(";\n\n            function updateTheme()")
    run.require(tail and run.decode_json(payload.replace('<" + "', '<')) == native,
                "Embedded native HTML report differs from the native JSON")
    return native


def report_file_path(raw, project_root):
    run.require(type(raw) is str and "\\" not in raw and "\0" not in raw,
                "Malformed native report source path")
    path = PurePosixPath(raw)
    run.require(".." not in path.parts and path.is_relative_to(project_root) and
                raw == path.as_posix() and path != project_root and path.suffix == ".cs",
                f"Native file is not a canonical SourceTools path: {raw}")
    return f"{run.PROJECT}/{path.relative_to(project_root).as_posix()}"


def span_of(location):
    run.require(type(location) is dict and set(location) == {"start", "end"}, "Invalid location")
    points = []
    for side in ("start", "end"):
        point = location[side]
        run.require(type(point) is dict and set(point) == {"line", "column"} and
                    all(type(p) is int and p > 0 for p in point.values()), "Invalid source span point")
        points.extend((point["line"], point["column"]))
    span = tuple(points)
    run.require(span[:2] < span[2:], "Mutation source span is empty or reversed")
    return span


def native_test_inventory(test_files, checkout, finite, compat):
    test_root = PurePosixPath(checkout / TEST_ROOT)
    inventory, ids = {}, set()
    for raw, file in test_files.items():
        path = PurePosixPath(raw)
        run.require(raw == path.as_posix() and path.is_relative_to(test_root) and path.suffix == ".cs"
                    and ".." not in path.parts and "\\" not in raw and "\0" not in raw,
                    f"Malformed native test-file path: {raw}")
        run.require(type(file) is dict and set(file) == {"language", "source", "tests"} and file["language"] == "cs"
                    and type(file["source"]) is str and type(file["tests"]) is list,
                    f"Malformed native test file: {raw}")
        source = finite.canonical(file["source"])
        cases = []
        for row in file["tests"]:
            run.require(type(row) is dict and set(row) == {"id", "location", "name"}
                        and type(row["id"]) is str and TEST_ID.fullmatch(row["id"]) and row["id"] not in ids
                        and type(row["name"]) is str and bool(row["name"].strip()),
                        f"Malformed native test row or duplicate test ID in {raw}")
            ids.add(row["id"])
            span = span_of(row["location"])
            finite.extract(source, span)
            cases.append((row["name"], span))
        # Native test IDs depend on the disposable checkout. Preserve every
        # discovered case in a sorted multiset, including theory duplicates.
        inventory[path.relative_to(test_root).as_posix()] = (compat.digest(source.encode()), sorted(cases))
    run.require(bool(ids), "Native report has no discovered test IDs")
    return inventory, ids


def inspect_inventory(native, checkout, owned, sources, finite, compat):
    run.require(set(native) == {"files", "projectRoot", "schemaVersion", "testFiles", "thresholds"}
                and native["schemaVersion"] == "2" and native["thresholds"] == {"high": 80, "low": 80}
                and type(native["testFiles"]) is dict and bool(native["testFiles"])
                and type(native["files"]) is dict and bool(native["files"]), "Missing or invalid native report metadata")
    project_root = PurePosixPath(checkout / run.PROJECT)
    same(native["projectRoot"], str(project_root), "Native report checkout")
    tests, test_ids = native_test_inventory(native["testFiles"], checkout, finite, compat)
    all_ids, seen_files, owned_entries, metadata = set(), set(), {}, {}
    owned_files = {}
    for raw, file in native["files"].items():
        path = report_file_path(raw, project_root)
        run.require(path in sources and path not in seen_files, f"Unknown or duplicate native file: {path}")
        seen_files.add(path)
        run.require(type(file) is dict and set(file) == set(PLACEHOLDER) and
                    type(file["mutants"]) is list and type(file["source"]) is str, f"Malformed native file: {path}")
        if file == PLACEHOLDER:
            run.require(path not in owned, f"Owned file became a mutate-filter placeholder: {path}")
            continue
        source = finite.canonical(file["source"])
        run.require(file["language"] == "cs" and source == sources[path], f"Native report source mismatch: {path}")
        if path in owned:
            owned_files[path] = file
        source_digest = compat.digest(source.encode())
        bucket = owned_entries if path in owned else metadata
        for mutant in file["mutants"]:
            run.require(type(mutant) is dict, f"Malformed mutant in {path}")
            ident = mutant.get("id")
            status = mutant.get("status")
            run.require(type(ident) is str and NATIVE_ID.fullmatch(ident) and ident not in all_ids,
                        f"Invalid or duplicate native ID {ident} in {path}")
            all_ids.add(ident)
            run.require(status in STATUSES and type(mutant.get("mutatorName")) is str and bool(mutant["mutatorName"]) and
                        type(mutant.get("replacement")) is str and type(mutant.get("static")) is bool and
                        all(type(mutant.get(k)) is list and all(type(v) is str for v in mutant[k])
                            for k in ("coveredBy", "killedBy")), f"Invalid final mutation row {ident} in {path}")
            run.require(status != "CompileError" or finite.qualified_invalid_candidate(mutant),
                        f"Unqualified CompileError metadata for {ident} in {path}")
            for name in ("coveredBy", "killedBy"):
                refs = mutant[name]
                run.require(len(refs) == len(set(refs)) and set(refs) <= test_ids,
                            f"Duplicate or dangling native test IDs in {name} for {ident} in {path}")
            filtered = status == "Ignored" and mutant.get("statusReason") == FILTERED and mutant["killedBy"] == []
            if path not in owned:
                run.require(status == "CompileError" or filtered, f"Wrong-owner execution/status {status} for {ident} in {path}")
            else:
                run.require(not filtered, f"Owned mutant was excluded by the mutate filter: {ident} in {path}")
            span = span_of(mutant["location"])
            finite.extract(source, span)
            key = (path, source_digest, span, mutant["mutatorName"], finite.canonical(mutant["replacement"]))
            run.require(key not in bucket, f"Duplicate canonical mutation in {path}, native ID {ident}")
            bucket[key] = mutant
    return {"owned": owned_entries, "metadata": metadata, "files": owned_files, "tests": tests, "test_ids": test_ids}


def describe_key(key):
    path, source_digest, span, mutator, replacement = key
    return {"path": path, "source_sha256": source_digest, "span": span, "mutator": mutator, "replacement": replacement}


def reconcile(baseline, shards, owned_paths):
    expected = baseline["owned"]
    expected_metadata = baseline["metadata"]
    combined, changes, id_changes = {}, [], []
    issues = []
    for index, inventory in enumerate(shards, 1):
        observed = inventory["metadata"]
        outside = {key for key in observed if key[0] not in owned_paths}
        # The pinned reporter's near-root exception is independent of selectors.
        # Witness those rows in each native artifact, without adding them to the
        # owned/scored inventory. The other shard's in-scope copies are optional.
        for key in sorted(expected_metadata.keys() - outside):
            issues.append({"type": "missing_out_of_target_metadata", "shard": index, **describe_key(key)})
        for key in sorted(outside & expected_metadata.keys()):
            previous, fresh = expected_metadata[key], observed[key]
            if previous["status"] != fresh["status"]:
                issues.append({"type": "changed_out_of_target_metadata_status", "shard": index, **describe_key(key),
                               "baseline_id": previous["id"], "baseline_status": previous["status"],
                               "shard_id": fresh["id"], "shard_status": fresh["status"]})
        for key in sorted(observed.keys() - (expected.keys() | expected_metadata.keys())):
            issues.append({"type": "additional_observed_metadata", "shard": index, **describe_key(key)})
        for key, mutant in inventory["owned"].items():
            if key in combined:
                issues.append({"type": "duplicate_owned_occurrence", "shard": index, **describe_key(key)})
                continue
            combined[key] = mutant
            if key not in expected:
                issues.append({"type": "additional_owned_mutant", "shard": index, **describe_key(key)})
                continue
            original = expected[key]
            row = {"shard": index, **describe_key(key), "baseline_id": original["id"], "shard_id": mutant["id"]}
            if original["id"] != mutant["id"]:
                id_changes.append(row)
            if original["status"] != mutant["status"]:
                changes.append({**row, "baseline_status": original["status"], "shard_status": mutant["status"]})
    for key in sorted(expected.keys() - combined.keys()):
        issues.append({"type": "missing_owned_mutant", **describe_key(key)})
    def order(row):
        return row["path"], row["span"], row["mutator"], row["replacement"]

    return combined, {"passed": not issues, "baseline_owned": len(expected), "combined_owned": len(combined),
                      "baseline_out_of_target_metadata": len(expected_metadata),
                      "issues": issues, "exact_status_parity": not changes and not issues,
                      "status_changes": sorted(changes, key=order),
                      "native_id_differences_not_rebound": sorted(id_changes, key=order)}


def scoring(mutants):
    counts = Counter(mutant["status"] for mutant in mutants)
    detected = sum(counts[status] for status in DETECTED)
    valid = sum(counts[status] for status in VALID)
    run.require(valid > 0, "Native valid mutation inventory is empty")
    return {"status_counts": dict(sorted(counts.items())), "detected": detected, "valid": valid,
            "percentage": 100 * detected / valid, "floor": MIN_FLOOR, "passes_floor": 100 * detected >= MIN_FLOOR * valid}


def verify_process(log, observed, owned, threshold):
    executed = {row["id"] for row in owned.values() if row["status"] in run.EXECUTED}
    same(log["executed"], executed, "Worker log and owned executed native ID sets")
    score = scoring(owned.values())
    precise = Decimal(100 * score["detected"]) / Decimal(score["valid"])
    run.require(abs(precise - log["score"]) <= Decimal("0.005"), "Pinned native score differs from counted statuses")
    below = 100 * score["detected"] < threshold * score["valid"]
    run.require(observed["exit_code"] == (2 if below else 0) and log["saw_break"] == below,
                "Process exit is not pinned native completion for this break threshold")
    return score


def metadata_counts(inventory):
    by_path = defaultdict(Counter)
    for key, row in inventory["metadata"].items():
        by_path[key[0]][row["status"]] += 1
    return {path: dict(sorted(counts.items())) for path, counts in sorted(by_path.items())}


def shard_timing(arms):
    shards = {arm: arms[arm]["elapsed_seconds"] for arm in ("shard-1", "shard-2")}
    return {"shard_limit_seconds": SHARD_WALL_LIMIT, "baseline_seconds": arms["baseline"]["elapsed_seconds"],
            "shard_seconds": shards, "passed": all(elapsed < SHARD_WALL_LIMIT for elapsed in shards.values())}


def strict_inventory(manifest, sources, eligible, combined_files, combined):
    happy = [s for s in manifest["segments"] if s["name"] == run.SEGMENT]
    run.require(len(happy) == 1 and happy[0]["threshold"] == MIN_FLOOR, "Happy-path score floor differs")
    status_alive = {key[0] for key, mutant in combined.items() if mutant["status"] != "Ignored"}
    problems = []
    for path in sorted(eligible - status_alive):
        exclusions = [x for x in manifest["explicitExclusions"] if fnmatch.fnmatchcase(path, x["path"])]
        if len(exclusions) != 1 or not exclusions[0].get("owner") or not exclusions[0].get("reason") or (
            "canonicalSourceSha256" in exclusions[0]
            and exclusions[0]["canonicalSourceSha256"] != hashlib.sha256(sources[path].encode()).hexdigest()
        ):
            problems.append(f"Target drift: {path} has no qualifying mutation or exact exclusion")
    live = Counter(m["status"] for m in combined.values() if m["status"] in VALID)
    if sum(live.values()) < int(happy[0]["minimumMutantCount"]):
        problems.append("Aggregate native count is below the manifest minimum")
    for status in ("Survived", "Timeout", "NoCoverage"):
        entries = [r for r in manifest["problemMutantTriage"] if r["segment"] == run.SEGMENT and r["status"] == status]
        for row in entries:
            if row["action"] not in manifest["triageActions"] or not row["owner"].strip() or not row["rationale"].strip():
                problems.append(f"Invalid strict triage entry for {status}")
        ceiling = sum(row["count"] for row in entries)
        if live[status] > ceiling:
            problems.append(f"Untriaged aggregate {status}: {live[status]} > {ceiling}")
    native_ids = [m["id"] for m in combined.values()]
    if len(set(native_ids)) != len(native_ids):
        problems.append("Duplicate actual native IDs in the owned aggregate; no rebinding allowed")
    if set(combined_files) - eligible:
        problems.append("Out-of-scope owned source in the aggregate")
    return {"passed": not problems, "failures": problems}


def invoke_publication(policy_script, policy, checkout, report, stage=None):
    command = ["pwsh", "-NoProfile", "-File", str(policy_script), str(policy), str(checkout), str(report)]
    if report.suffix == ".json":
        command.append("-Json")
    if stage is not None:
        command.extend(["-StagedPath", str(stage)])
    try:
        checked = subprocess.run(command, capture_output=True, text=True, timeout=180, check=False)
    except (OSError, subprocess.SubprocessError) as error:
        return {"passed": False, "error": str(error)}
    return {"passed": checked.returncode == 0, "exit_code": checked.returncode,
            "output": checked.stdout + checked.stderr}


def strict_control(source, evidence, tmp, manifest, native_files, native_checkout, policy_script, policy):
    control = tmp / "control"
    subprocess.run(["git", "clone", "--quiet", "--shared", "--no-checkout", "--", str(source), str(control)],
                   check=True, timeout=120)
    subprocess.run(["git", "-C", str(control), "checkout", "--quiet", "--detach", run.SOURCE], check=True, timeout=120)
    happy_manifest = {**manifest, "segments": [s for s in manifest["segments"] if s["name"] == run.SEGMENT]}
    scratch = control / "artifacts/local-happy-sharding"
    scratch.mkdir(parents=True)
    (scratch / "happy-only.json").write_bytes(run.config_bytes(happy_manifest))
    native_root = control / "artifacts/mutation/happy-path"
    reports = native_root / "reports"
    reports.mkdir(parents=True)
    shutil.copyfile(native_files["invocation"], native_root / "tool-provenance.json")
    preprocess = {}
    for kind in ("json", "html"):
        preprocess[kind] = invoke_publication(policy_script, policy, native_checkout, native_files[kind],
                                              reports / f"{run.REPORT_NAME}.{kind}")
    summary = scratch / "strict-summary.md"
    command = ["pwsh", "-NoProfile", "-File", str(control / "eng/validate-stryker-reports.ps1"),
               "-ManifestPath", str((scratch / "happy-only.json").relative_to(control)),
               "-OutputPath", str(summary.relative_to(control)), "-RequireCompatibilityProvenance"]
    checked = subprocess.run(command, cwd=control, capture_output=True, text=True, timeout=300, check=False)
    for name in ("strict-summary.md", "mutation-report-audit.json", "mutation-validation-errors.txt"):
        if (scratch / name).is_file():
            shutil.copyfile(scratch / name, evidence / ("baseline-" + name))
    return {"passed": checked.returncode == 0 and all(row["passed"] for row in preprocess.values()),
            "exit_code": checked.returncode, "publication": preprocess,
            "output": checked.stdout + checked.stderr}


def finite_check(finite, source, native, aggregate):
    try:
        _, _, rows, sources = finite.load_metadata(source)
    except (OSError, ValueError, KeyError, TypeError) as error:
        return {"passed": False, "metadata_error": str(error)}
    result = {}
    for arm, report in (("baseline", native), ("aggregate", aggregate)):
        try:
            result[arm] = finite.inspect_report(report, run.SEGMENT, rows, sources)
        except (OSError, ValueError, KeyError, TypeError) as error:
            result[arm] = {"acceptedByThisFiniteCheck": False, "error": str(error)}
    result["passed"] = all(result[arm]["acceptedByThisFiniteCheck"] for arm in ("baseline", "aggregate"))
    return result


def compare(source, evidence, reference, compat, private, build, summary):
    manifest = run.read_json(source / compat.MANIFEST)
    allocation = run.allocation_from(compat, source, reference)
    summary["allocation"] = allocation
    config = original_config(source)
    baseline = baseline_files(evidence)
    expected = verify_baseline_invocation(source, compat, private, build, baseline)
    observed = verify_completion(compat, evidence, "baseline", evidence / BASELINE_RECEIPT, baseline)
    same(baseline_result(baseline["observed_exit_runtime"]), (observed["exit_code"], observed["elapsed_seconds"]),
         "Baseline process observation")
    worker_packs = {"baseline": (expected, observed, baseline, config)}
    for index in (1, 2):
        arm = f"shard-{index}"
        directory = evidence / arm
        files = {"log": secured_path(directory / "worker.log"), "config": secured_path(directory / "stryker.json"),
                 "invocation": secured_path(directory / "invocation.json"), **run.report_paths(directory / "native")}
        _, expected, derived = run.shard_invocation(compat, source, private, build, allocation, index)
        same(run.read_json(files["invocation"]), expected, f"{arm} execution receipt")
        same(files["config"].read_bytes(), run.config_bytes(derived), f"{arm} exact derived config bytes")
        observed = verify_completion(compat, directory, arm, directory / "completion.json", files)
        worker_packs[arm] = (expected, observed, files, derived)
    summary["provenance"] = {"passed": False, "receipts_verified": True,
                             "effective_options_verified": dict.fromkeys(worker_packs, False),
                             "build_digest": build["build_digest"],
                             "invoked_dll_sha256": build["runtime_files"]["Stryker.CLI.dll"],
                             "source_commit": run.SOURCE}
    summary["arms"] = {arm: observed for arm, (_, observed, _, _) in worker_packs.items()}
    summary["timing"] = shard_timing(summary["arms"])

    summary["phase"] = "effective_option_provenance"
    logs = {}
    for arm, (expected, observed, files, configuration) in worker_packs.items():
        logs[arm] = worker_log(files["log"], configuration, expected["output"],
                               observed["elapsed_seconds"], observed["exit_code"])
        summary["provenance"]["effective_options_verified"][arm] = True
    summary["provenance"]["passed"] = True

    summary["phase"] = "native_pair_scope_and_execution"
    finite = run.source_module(source, "local_sharding_finite", "eng/check-mutation-triage.py")
    eligible = {p for shard in allocation["shards"] for p in shard["paths"]}
    tracked = compat.git(source, "ls-tree", "-r", "--name-only", "-z", run.SOURCE, run.PROJECT).decode().split("\0")
    sources = {p: finite.canonical(secured_path(source / p).read_bytes().decode("utf-8-sig"))
               for p in tracked if p.endswith(".cs")}
    inventories, native_reports = {}, {}
    for arm, (expected, observed, files, configuration) in worker_packs.items():
        native = native_reports[arm] = verified_pair(files)
        owned = set(expected.get("owned_paths", eligible))
        inventory = inventories[arm] = inspect_inventory(native, logs[arm]["checkout"], owned, sources, finite, compat)
        observed["score"] = verify_process(logs[arm], observed, inventory["owned"],
                                           configuration["stryker-config"]["thresholds"]["break"])
        if arm != "baseline":
            del observed["score"]["floor"], observed["score"]["passes_floor"]
        observed["metadata_outside_ownership"] = metadata_counts(inventory)
        observed["test_inventory"] = {"files": len(inventory["tests"]), "test_ids": len(inventory["test_ids"])}

    summary["phase"] = "native_test_inventory"
    for arm in ("shard-1", "shard-2"):
        same(inventories[arm]["tests"], inventories["baseline"]["tests"], f"{arm} semantic test inventory")

    summary["phase"] = "exact_once_inventory"
    baseline_inventory = inventories["baseline"]
    shards = [inventories[arm] for arm in ("shard-1", "shard-2")]
    combined, inventory_verdict = reconcile(baseline_inventory, shards, eligible)
    summary["inventory"] = inventory_verdict
    if not inventory_verdict["passed"]:
        return
    combined_files = {path: file for shard in shards for path, file in shard["files"].items()}
    score = scoring(combined.values())
    same((score["detected"], score["valid"]),
         (sum(summary["arms"][a]["score"]["detected"] for a in ("shard-1", "shard-2")),
          sum(summary["arms"][a]["score"]["valid"] for a in ("shard-1", "shard-2"))),
         "Count-weighted native shard score")
    summary["score"] = {"baseline": summary["arms"]["baseline"]["score"], "aggregate": score}
    summary["score"]["passed"] = summary["score"]["baseline"]["passes_floor"] and score["passes_floor"]

    summary["phase"] = "strict_and_finite_checks"
    aggregate = {"scope": "local owned aggregate inventory, not native execution evidence",
                 "files": dict(sorted(combined_files.items()))}
    aggregate_path = evidence / "aggregate-inventory.json"
    compat.save_json(aggregate_path, aggregate)
    summary["finite"] = finite_check(finite, source, native_reports["baseline"], aggregate)
    with tempfile.TemporaryDirectory(prefix="local-happy-strict-", dir=private.parent) as temp:
        tmp = Path(temp)
        policy = source / "eng/mutation-artifact-policy.ps1"
        helper = tmp / "check-publication.ps1"
        helper.write_text(PUBLICATION_SCRIPT, encoding="utf-8")
        publication = {}
        for arm in ("shard-1", "shard-2"):
            publication[arm] = {kind: invoke_publication(helper, policy, logs[arm]["checkout"],
                                                         worker_packs[arm][2][kind]) for kind in ("json", "html")}
        publication["aggregate"] = {"json": invoke_publication(helper, policy, source, aggregate_path)}
        summary["strict"] = {
            "aggregate": strict_inventory(manifest, sources, eligible, combined_files, combined),
            "publication": publication,
            "baseline": strict_control(source, evidence, tmp, manifest, baseline, logs["baseline"]["checkout"], helper, policy),
        }
    summary["strict"]["passed"] = summary["strict"]["baseline"]["passed"] and summary["strict"]["aggregate"]["passed"] and (
        all(check["passed"] for arm in publication.values() for check in arm.values()))
    summary["phase"] = "complete"
    summary["passed_local_prerequisite"] = all(summary[gate]["passed"] for gate in
                                               ("provenance", "inventory", "strict", "finite", "score", "timing"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True, help="exact source under this job's private TMPDIR")
    parser.add_argument("--evidence", type=Path, required=True, help="retained directory outside TMPDIR")
    parser.add_argument("--reference", type=Path, default=run.REFERENCE, help="historical allocation inputs")
    parser.add_argument("--capture-baseline", action="store_true", help="seal the original live baseline before scratch cleanup")
    args = parser.parse_args()
    evidence = args.evidence.absolute()
    source = args.source.resolve()
    run.require(evidence.resolve() == evidence and evidence.is_dir(), "Missing or linked evidence directory")
    compat, definition, inputs = run.trusted_source(source)
    private = compat.tool_root(inputs)
    run.require(source.is_relative_to(private.parent) and not evidence.is_relative_to(private.parent),
                "Source must be in private TEMP and retained evidence outside it")
    if args.capture_baseline:
        build = compat.verify_build(private, definition, inputs)
        capture_baseline(source, evidence, compat, private, build)
        return 0
    summary = {"schema": "hexalith.local-happy-path-validation.v1", "source_commit": run.SOURCE,
               "qualified_current_main": False, "passed_local_prerequisite": False, "phase": "provenance",
               "provenance": {"passed": False, "receipts_verified": False},
               "inventory": {"passed": False, "evaluated": False}}
    try:
        build = compat.verify_build(private, definition, inputs)
        compare(source, evidence, args.reference.resolve(), compat, private, build, summary)
    except (OSError, RuntimeError, ValueError, TypeError, KeyError, subprocess.SubprocessError) as error:
        summary["error"] = str(error)
        print(f"Local Happy-path validation refused ({summary['phase']}): {error}", file=sys.stderr)
    compat.save_json(evidence / "validation.json", summary)
    print(json.dumps({k: summary[k] for k in ("phase", "passed_local_prerequisite", "qualified_current_main")}))
    return 0 if summary["passed_local_prerequisite"] else 1


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, ValueError, TypeError, KeyError, subprocess.SubprocessError) as error:
        print(f"Local Happy-path validation refused: {error}", file=sys.stderr)
        raise SystemExit(1)
