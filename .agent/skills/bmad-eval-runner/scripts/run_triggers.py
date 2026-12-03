#!/usr/bin/env python3
# /// script
# requires-python = ">=3.9"
# ///
"""Trigger evals: does a skill's description fire on each near-miss query?

A trigger query is a should/should-not user message that shares keywords with
the skill so the description has to discriminate. For each query the runner
stages a synthetic skill where the runtime looks for skills, sends the query
through the adapter, and detects whether the skill loaded. Each query runs
several times (runs-per-query) so the trigger rate is stable, not a coin flip.

Detection lives behind the adapter. "Did the skill load" is a runtime-specific
signal, so the adapter declares how skills are staged and how a load shows up in
the transcript. The adapter config (see references/platform-adapter.md) adds two
trigger-specific keys to the core ones:

  invocation : argv template; "{prompt}" (or "{query}") is replaced with the
               query text, "{cwd}" with the staging dir.
  auth_env   : auth env-var name, forwarded only when set non-empty on the
               host. No model id.
  skill_dir  : path under the staging cwd where a skill is discovered, e.g.
               ".claude/skills". The runner writes the synthetic skill there.
  load_signal: which tool_use events count as a load:
                 {"skill_tool": "Skill", "read_tool": "Read"}  (defaults)
               A load is a tool_use of skill_tool whose input names the
               synthetic skill, or a read_tool whose file_path identifies
               the exact synthetic manifest. Whole-transcript substring
               matching is NOT supported: the runtime's init event lists
               every discovered skill, so a substring match reports 100%
               trigger rate regardless of the description.

Each query runs in a built-from-scratch environment (PATH, fresh empty HOME,
CLAUDE_CONFIG_DIR inside it, auth var only when set, adapter env_passthrough
keys) so the host's installed skills, memory, and config cannot bias firing.

If no adapter is configured, the runner records "skipped: no runtime adapter
configured" without scoring any queries. A configured run needs successful,
complete transcript evidence for every attempt before its query can pass.

Usage:
  uv run run_triggers.py \\
    --skill-path SKILL_DIR \\
    --queries QUERIES.json \\
    --output-dir DIR \\
    [--adapter ADAPTER.json] \\
    [--runs-per-query N] [--threshold 0.5] [--timeout SECS] \\
    [--workers N] [--quiet]

QUERIES.json is a nonempty list of {"query": "...", "should_trigger": true|false}.
SKILL_DIR contains the SKILL.md whose name + description are under test; the
description is what the synthetic skill advertises.
"""

from __future__ import annotations

import argparse
import json
import ntpath
import os
import re
import subprocess
import sys
import uuid
from collections.abc import Iterator
from concurrent.futures import ThreadPoolExecutor, as_completed
from contextlib import contextmanager
from dataclasses import dataclass
from datetime import datetime, timezone
from decimal import Decimal, InvalidOperation
from pathlib import Path, PureWindowsPath


INVOCATION_TOKEN = re.compile(r"\{(prompt|query|cwd)\}")


# --- self-contained helpers -------------------------------------------------

def utc_now_iso() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def new_run_id(label: str) -> str:
    return f"{datetime.now().strftime('%Y%m%d-%H%M%S')}-{label}-{uuid.uuid4().hex[:8]}"


def write_json(path: Path, data: object) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")


def read_json(path: Path) -> object:
    return json.loads(path.read_text(encoding="utf-8"))


def parse_name_scalar(value: str) -> str:
    """Read the plain or quoted, single-line frontmatter name."""
    value = value.strip()
    if not value.startswith(("'", '"')):
        return re.split(r"(?:^|\s+)#", value, maxsplit=1)[0].rstrip()

    if value.startswith("'"):
        quoted = re.match(r"'((?:[^']|'')*)'", value)
    else:
        quoted = re.match(r'"((?:[^"\\]|\\.)*)"', value)
    if quoted is None or not re.fullmatch(r"(?:\s+#.*)?", value[quoted.end():]):
        raise ValueError(f"invalid quoted skill name: {value!r}")

    if value.startswith("'"):
        return quoted[1].replace("''", "'")

    def decode_escape(match: re.Match[str]) -> str:
        escape = match[1]
        if len(escape) > 1:
            return chr(int(escape[1:], 16))
        characters = {
            "0": "\0", "a": "\a", "b": "\b", "t": "\t", "n": "\n",
            "v": "\v", "f": "\f", "r": "\r", "e": "\x1b", " ": " ",
            '"': '"', "/": "/", "\\": "\\", "N": "\x85", "_": "\xa0",
            "L": "\u2028", "P": "\u2029",
        }
        if escape not in characters:
            raise ValueError(f"invalid escape in skill name: {escape!r}")
        return characters[escape]

    name = re.sub(r"\\(x[0-9A-Fa-f]{2}|u[0-9A-Fa-f]{4}|U[0-9A-Fa-f]{8}|.)",
                  decode_escape, quoted[1])
    return name.encode("utf-16", "surrogatepass").decode("utf-16")


def parse_skill_md(skill_path: Path) -> tuple[str, str]:
    """Return (name, description) from SKILL.md frontmatter."""
    text = (skill_path / "SKILL.md").read_text(encoding="utf-8")
    m = re.match(r"^---\s*\n(.*?)\n---\s*\n", text, re.DOTALL)
    if not m:
        raise ValueError(f"SKILL.md at {skill_path} is missing frontmatter")
    frontmatter = m.group(1)
    name = None
    desc_lines: list[str] = []
    in_desc = False
    for line in frontmatter.splitlines():
        if line.startswith("name:"):
            name = parse_name_scalar(line.split(":", 1)[1])
            in_desc = False
        elif line.startswith("description:"):
            value = line.split(":", 1)[1].strip()
            if value in ("|", ">"):
                in_desc = True
            else:
                desc_lines = [value]
                in_desc = False
        elif in_desc and line.startswith(("  ", "\t")):
            desc_lines.append(line.strip())
        elif in_desc:
            in_desc = False
    if not name:
        raise ValueError(f"SKILL.md at {skill_path} has no name")
    return name, " ".join(desc_lines).strip()


# --- adapter ----------------------------------------------------------------

def find_adapter(explicit: Path | None, queries_file: Path) -> Path | None:
    if explicit is not None:
        return explicit
    env_path = os.environ.get("BMAD_EVAL_ADAPTER")
    if env_path:
        return Path(env_path)
    for candidate in (
        queries_file.parent / "adapter.json",
        queries_file.parent / ".bmad-eval-adapter.json",
    ):
        if candidate.exists() or candidate.is_symlink():
            return candidate
    return None


def load_adapter(path: Path) -> dict:
    cfg = read_json(path)
    if not isinstance(cfg, dict):
        raise ValueError("adapter config must be a JSON object")
    invocation = cfg.get("invocation")
    if (not isinstance(invocation, list) or not invocation
            or not all(isinstance(arg, str) for arg in invocation)
            or not invocation[0].strip()):
        raise ValueError("adapter invocation must be a nonempty argv list of strings")
    if not any("{prompt}" in arg or "{query}" in arg for arg in invocation):
        raise ValueError("trigger adapter invocation must contain {prompt} or {query}")
    validate_load_signal(cfg.get("load_signal"))
    portable_relative_path(cfg.get("skill_dir", ".claude/skills"), "adapter skill_dir")
    transcript_file(cfg)
    return cfg


def build_argv(invocation: list, query: str, cwd: str) -> list[str]:
    values = {"prompt": query, "query": query, "cwd": cwd}
    return [INVOCATION_TOKEN.sub(lambda match: values[match[1]], arg)
            for arg in invocation]


def build_case_env(adapter: dict | None, home_dir: Path,
                   host_env: dict) -> dict[str, str]:
    """Build the subprocess environment from scratch — never from os.environ.

    Inheriting the host env would leak shell config, tokens, and runtime
    state into the clean room. The env holds exactly: PATH, a fresh HOME,
    CLAUDE_CONFIG_DIR inside it, the adapter's auth var ONLY when set
    non-empty in the host (an empty-string auth var breaks the runtime's own
    credential fallback), and any adapter env_passthrough keys present in
    the host env.
    """
    adapter = adapter or {}
    env = {
        "PATH": host_env.get("PATH", ""),
        "HOME": str(home_dir),
        "CLAUDE_CONFIG_DIR": str(home_dir / ".claude"),
    }
    auth_env = adapter.get("auth_env")
    if auth_env:
        val = host_env.get(str(auth_env))
        if val:
            env[str(auth_env)] = val
    for key in adapter.get("env_passthrough") or []:
        val = host_env.get(str(key))
        if val is not None:
            env[str(key)] = val
    return env


# --- synthetic skill staging ------------------------------------------------

def portable_relative_path(entry: str, field: str) -> Path:
    """Keep the same portable relative path convention as quality evaluations."""
    if not isinstance(entry, str) or not entry.strip() or "\0" in entry:
        raise ValueError(f"{field} must be a nonempty string without NUL")
    path = Path(entry)
    if path.anchor or PureWindowsPath(entry).anchor:
        raise ValueError(f"{field} must be a relative path: {entry!r}")
    is_reserved = getattr(ntpath, "isreserved", None)
    for part in entry.split("/"):
        if (not part or part.endswith((" ", "."))
                or any(char in '\\<>:"|?*' or ord(char) < 32 for char in part)
                or (is_reserved(part) if is_reserved else PureWindowsPath(part).is_reserved())):
            raise ValueError(f"{field} must be a portable slash-separated path: {entry!r}")
    return path


def validate_skill_name(name: str) -> None:
    if (len(portable_relative_path(name, "skill name").parts) != 1
            or name.splitlines() != [name]):
        raise ValueError(f"skill name must be a single path component: {name!r}")
    check_component_length(f"{name}-trig-00000000", "synthetic skill directory name")


def check_component_length(name: str, field: str) -> None:
    if len(name.encode("utf-8")) > 255:
        raise ValueError(f"{field} exceeds the portable 255-byte component limit")


def owns_synthetic_skill(root: Path, directory: os.stat_result,
                         manifest: os.stat_result | None) -> bool:
    """Prove the path still points to the exact entries the runner created."""
    try:
        return (root.resolve(strict=True) == root
                and os.path.samestat(root.lstat(), directory)
                and (manifest is None or os.path.samestat(
                    (root / "SKILL.md").lstat(), manifest)))
    except (OSError, RuntimeError):
        return False


@dataclass(frozen=True)
class SyntheticSkill:
    cwd: Path
    cwd_identity: os.stat_result
    root: Path
    directory_identity: os.stat_result
    manifest_identity: os.stat_result


@contextmanager
def staged_synthetic_skill(stage_dir: Path, skill_subdir: str, skill_name: str,
                           description: str) -> Iterator[SyntheticSkill]:
    """Stage a unique manifest, then clean only the synthetic payload we own."""
    relative = portable_relative_path(skill_subdir, "adapter skill_dir")
    validate_skill_name(skill_name)
    stage_root = stage_dir.absolute()
    skills_dir = stage_root / relative
    if skills_dir.resolve() != skills_dir:
        raise ValueError("adapter skill_dir or its workspace must not redirect through a symlink")
    skills_dir.mkdir(parents=True, exist_ok=True)
    cwd_identity = stage_root.lstat()
    clean_name = f"{skill_name}-trig-{uuid.uuid4().hex[:8]}"
    root = skills_dir / clean_name
    root.mkdir()
    owned_directory = root.lstat()
    owned_manifest = None
    manifest = None
    published = False
    try:
        # Hold the file open through execution so an unlinked file cannot have
        # its identity recycled while the runtime is still running.
        manifest = (root / "SKILL.md").open("x+b")
        owned_manifest = os.fstat(manifest.fileno())
        indented = "\n  ".join(description.split("\n"))
        name_scalar = (clean_name if re.fullmatch(r"[a-zA-Z0-9][a-zA-Z0-9_-]*", clean_name)
                       else json.dumps(clean_name, ensure_ascii=False))
        expected = (
            f"---\n"
            f"name: {name_scalar}\n"
            f"description: |\n"
            f"  {indented}\n"
            f"---\n\n"
            f"# {skill_name}\n\n"
            f"This skill handles: {description}\n"
        ).encode("utf-8")
        manifest.write(expected)
        manifest.flush()
        published = True
        yield SyntheticSkill(stage_root, cwd_identity, root, owned_directory, owned_manifest)
    finally:
        still_owned = owns_synthetic_skill(root, owned_directory, owned_manifest)
        if manifest is not None:
            try:
                if still_owned and published:
                    manifest.seek(0)
                    still_owned = manifest.read(len(expected) + 1) == expected
            except OSError:
                still_owned = False
            finally:
                manifest.close()
        if still_owned and owns_synthetic_skill(root, owned_directory, owned_manifest):
            try:
                if owned_manifest is not None:
                    (root / "SKILL.md").unlink()
                root.rmdir()
            except OSError:
                # Preserve other contents. In particular, never recurse here.
                pass


# --- load detection (behind the adapter) ------------------------------------

def validate_load_signal(load_signal: dict | None) -> None:
    """Reject substring-style load signals before any query runs."""
    if load_signal is not None and not isinstance(load_signal, dict):
        raise ValueError("load_signal must be a JSON object")
    if (load_signal or {}).get("type") == "string":
        raise ValueError(
            "load_signal type 'string' is not supported: the runtime's init "
            "event lists every discovered skill, so a whole-transcript "
            "substring match reports 100% trigger rate regardless of the "
            "description. Use tool-call detection "
            '({"skill_tool": ..., "read_tool": ...}).'
        )
    for key in ("skill_tool", "read_tool"):
        if load_signal and key in load_signal:
            if not isinstance(load_signal[key], str) or not load_signal[key].strip():
                raise ValueError(f"load_signal {key} must be a nonempty string")


def nonempty_string(value: object) -> str | None:
    return value if isinstance(value, str) and value.strip() else None


def skill_identifier(tool_input: dict) -> str | None:
    return nonempty_string(tool_input.get("skill", tool_input.get("name")))


def is_synthetic_read(file_path: str, skill: SyntheticSkill) -> bool:
    """Count only the owned manifest at its staged path, not aliases."""
    path = Path(file_path)
    if (".." in path.parts or (path.anchor and not path.is_absolute())
            or any(file_path.endswith((sep, sep + "."))
                   for sep in (os.sep, os.altsep) if sep)):
        return False

    candidate = skill.cwd / path
    if candidate != skill.root / "SKILL.md":
        return False
    try:
        # Keep the lexical check above even when two paths resolve to the same
        # place. A symlink or hard link is not the path staged for this query.
        return (os.path.samestat(skill.cwd.lstat(), skill.cwd_identity)
                and candidate.resolve(strict=True) == candidate
                and os.path.samestat(skill.root.lstat(), skill.directory_identity)
                and os.path.samestat(candidate.lstat(), skill.manifest_identity))
    except (OSError, RuntimeError, ValueError):
        return False


def detect_load(transcript_text: str, load_signal: dict | None, skill: SyntheticSkill) -> bool:
    """Count an exact skill-tool name or Read of the query's synthetic manifest.

    The init event of a stream-json transcript lists every discovered skill
    by name, so the name appearing somewhere in the transcript proves nothing.
    """
    validate_load_signal(load_signal)
    sig = load_signal or {}
    skill_tool = sig.get("skill_tool", "Skill")
    read_tool = sig.get("read_tool", "Read")

    for raw in transcript_text.split("\n"):
        raw = raw.strip()
        if not raw:
            continue
        try:
            evt = json.loads(raw)
        except json.JSONDecodeError:
            continue
        if not isinstance(evt, dict) or evt.get("type") != "assistant":
            continue
        msg = evt.get("message", {})
        content = msg.get("content", []) if isinstance(msg, dict) else []
        for item in content:
            if not isinstance(item, dict) or item.get("type") != "tool_use":
                continue
            name = item.get("name")
            inp = item.get("input", {})
            if not isinstance(inp, dict):
                inp = {}
            if name == skill_tool and skill_identifier(inp) == skill.root.name:
                return True
            path = nonempty_string(inp.get("file_path"))
            if name == read_tool and path is not None and is_synthetic_read(path, skill):
                return True
    return False


# --- per-query execution ----------------------------------------------------

def transcript_file(adapter: dict) -> Path | None:
    """Return the portable per-query transcript path, or None for stdout."""
    config = adapter.get("transcript", {})
    if not isinstance(config, dict):
        raise ValueError("adapter transcript must be a JSON object")
    mode = config.get("format", "stdout-jsonl")
    if mode == "stdout-jsonl":
        return None
    if mode == "file":
        return portable_relative_path(config.get("path", "transcript.jsonl"),
                                      "adapter transcript path")
    raise ValueError("adapter transcript format must be 'stdout-jsonl' or 'file'")


def reject_non_json_constant(value: str) -> None:
    raise ValueError(f"{value} is not valid JSON")


def valid_assistant_item(item: object, load_signal: dict) -> bool:
    if not isinstance(item, dict) or nonempty_string(item.get("type")) is None:
        return False
    if item["type"] != "tool_use":
        return True
    name = nonempty_string(item.get("name"))
    tool_input = item.get("input")
    if name is None or not isinstance(tool_input, dict):
        return False
    if name == load_signal.get("skill_tool", "Skill"):
        return skill_identifier(tool_input) is not None
    if name == load_signal.get("read_tool", "Read"):
        return nonempty_string(tool_input.get("file_path")) is not None
    return True


def validate_transcript(text: str, load_signal: dict | None) -> None:
    """Reject missing, lossy, or unsuccessful evidence before scoring it."""
    validate_load_signal(load_signal)
    if re.search(r"\r(?!\n)", text):
        raise ValueError("trigger JSONL lines must use LF or CRLF")
    signal = load_signal or {}
    result = None
    has_assistant_content = False
    for line_number, raw in enumerate(text.split("\n"), start=1):
        if not raw.strip():
            continue
        if result is not None:
            raise ValueError("trigger transcript has events after its terminal result")
        try:
            event = json.loads(raw, parse_constant=reject_non_json_constant)
        except ValueError as e:
            raise ValueError(f"invalid trigger JSONL at line {line_number}") from e
        if (not isinstance(event, dict) or not isinstance(event.get("type"), str)
                or not event["type"].strip()):
            raise ValueError(f"invalid trigger event at line {line_number}")
        if event["type"] == "result":
            result = event
        if event["type"] == "assistant":
            message = event.get("message")
            content = message.get("content") if isinstance(message, dict) else None
            if not isinstance(content, list) or any(
                not valid_assistant_item(item, signal) for item in content
            ):
                raise ValueError(f"invalid assistant evidence at line {line_number}")
            has_assistant_content = has_assistant_content or bool(content)
    if result is None:
        raise ValueError("trigger transcript is missing a terminal result")
    if (result.get("is_error", False) is not False
            or result.get("subtype", "success") != "success"):
        raise ValueError("trigger transcript reports an unsuccessful result")
    if not has_assistant_content:
        raise ValueError("trigger transcript is missing nonempty assistant evidence")


def query_transcript_path(stage_dir: Path, relative: Path) -> Path:
    candidate = stage_dir.absolute() / relative
    if candidate.resolve() != candidate:
        raise ValueError("trigger transcript path must not redirect through a symlink")
    return candidate


def run_query_once(query: str, skill_name: str, description: str,
                   adapter: dict, stage_dir: Path, timeout: int) -> bool:
    skill_subdir = adapter.get("skill_dir", ".claude/skills")
    with staged_synthetic_skill(stage_dir, skill_subdir, skill_name, description) as staged_skill:
        home_dir = stage_dir / ".home"
        (home_dir / ".claude").mkdir(parents=True, exist_ok=True)
        env = build_case_env(adapter, home_dir, dict(os.environ))

        argv = build_argv(adapter["invocation"], query, str(stage_dir))
        relative = transcript_file(adapter)
        workspace = stage_dir.stat()
        if relative is not None:
            path = query_transcript_path(stage_dir, relative)
            if path.exists() or path.is_symlink():
                raise ValueError("trigger transcript file must not exist before execution")

        proc = subprocess.run(
            argv,
            stdout=subprocess.PIPE,
            stderr=subprocess.DEVNULL,
            cwd=str(stage_dir),
            env=env,
            timeout=timeout,
        )
        if proc.returncode != 0:
            raise ValueError(f"adapter exited with code {proc.returncode}")

        if relative is not None:
            path = query_transcript_path(stage_dir, relative)
            if not os.path.samestat(stage_dir.stat(), workspace):
                raise ValueError("trigger transcript workspace changed during execution")
            if not path.is_file():
                raise ValueError("adapter did not write the trigger transcript file")
            if path.stat().st_nlink != 1:
                raise ValueError("trigger transcript file must not have other hard links")
            raw = path.read_bytes()
        else:
            raw = proc.stdout or b""

        text = raw.decode("utf-8")
        load_signal = adapter.get("load_signal")
        validate_transcript(text, load_signal)
        return detect_load(text, load_signal, staged_skill)


# --- main -------------------------------------------------------------------

def parse_threshold(value: str) -> float:
    """Validate the exact input before rounding it to a scoring float."""
    message = "must be a finite number from 0 to 1 inclusive"
    try:
        threshold = Decimal(value)
    except InvalidOperation as error:
        raise argparse.ArgumentTypeError(message) from error
    if not threshold.is_finite() or not 0 <= threshold <= 1:
        raise argparse.ArgumentTypeError(message)
    return float(threshold)


def load_queries(path: Path) -> list[dict]:
    queries = read_json(path)
    if not isinstance(queries, list) or not queries:
        raise ValueError("queries file must be a nonempty JSON list")
    for index, query in enumerate(queries, start=1):
        if (not isinstance(query, dict) or not isinstance(query.get("query"), str)
                or not query["query"].strip()):
            raise ValueError(f"query {index} must have nonempty 'query' text")
        if not isinstance(query.get("should_trigger", True), bool):
            raise ValueError(f"query {index} must have a boolean 'should_trigger' if provided")
    return queries


def main(argv: list[str] | None = None) -> int:
    p = argparse.ArgumentParser(
        description=__doc__,
        formatter_class=argparse.RawDescriptionHelpFormatter,
    )
    p.add_argument("--skill-path", required=True, type=Path)
    p.add_argument("--queries", required=True, type=Path)
    p.add_argument("--output-dir", required=True, type=Path)
    p.add_argument("--adapter", type=Path, default=None)
    p.add_argument("--runs-per-query", type=int, default=3)
    p.add_argument("--threshold", type=parse_threshold, default=0.5,
                   help="finite trigger rate from 0 to 1 inclusive (default: 0.5)")
    p.add_argument("--timeout", type=int, default=60)
    p.add_argument("--workers", type=int, default=4)
    p.add_argument("--quiet", action="store_true")
    args = p.parse_args(argv)

    if args.runs_per_query < 1:
        print("--runs-per-query must be at least one", file=sys.stderr)
        return 2
    skill_path = args.skill_path.resolve()
    queries_file = args.queries.resolve()
    if not queries_file.is_file():
        print(f"queries file not found: {queries_file}", file=sys.stderr)
        return 2

    try:
        skill_name, description = parse_skill_md(skill_path)
        validate_skill_name(skill_name)
    except (OSError, ValueError) as e:
        print(f"invalid trigger skill: {e}", file=sys.stderr)
        return 2
    try:
        queries = load_queries(queries_file)
    except (OSError, ValueError) as e:
        print(f"invalid trigger queries: {e}", file=sys.stderr)
        return 2

    adapter_path = find_adapter(args.adapter, queries_file)
    adapter: dict | None = None
    adapter_note = "none"
    if adapter_path is not None:
        try:
            adapter = load_adapter(adapter_path)
            adapter_note = str(adapter_path)
        except (OSError, ValueError) as e:
            print(f"adapter config invalid: {e}", file=sys.stderr)
            return 2

    run_id = new_run_id(f"{skill_name}-triggers")
    try:
        check_component_length(run_id, "trigger run directory name")
        run_dir = args.output_dir.resolve() / run_id
        if run_dir.resolve() != run_dir:
            raise ValueError("run workspace must not redirect through a symlink or parent path")
        if run_dir.is_relative_to(skill_path):
            raise ValueError("run workspace must be outside the selected skill source")
        run_dir.mkdir(parents=True)
        queries_dir = run_dir / "queries"
        queries_dir.mkdir()
    except FileExistsError as e:
        print(f"run workspace already exists: {e.filename}", file=sys.stderr)
        return 2
    except (ValueError, OSError, RuntimeError) as e:
        print(f"invalid run workspace: {e}", file=sys.stderr)
        return 2

    write_json(run_dir / "run.json", {
        "run_id": run_id,
        "skill_name": skill_name,
        "description": description,
        "adapter": adapter_note,
        "started_at": utc_now_iso(),
        "query_count": len(queries),
        "runs_per_query": args.runs_per_query,
        "threshold": args.threshold,
    })

    if adapter is None:
        if not args.quiet:
            print("[run_triggers] no runtime adapter configured; queries skipped.",
                  file=sys.stderr)
        output = {
            "run_id": run_id,
            "completed_at": utc_now_iso(),
            "skill_name": skill_name,
            "description": description,
            "status": "skipped",
            "reason": "no runtime adapter configured",
            "results": [],
            "summary": {"total": len(queries), "passed": 0, "failed": 0,
                        "skipped": len(queries)},
        }
        write_json(run_dir / "triggers-result.json", output)
        print(json.dumps(output, indent=2))
        return 0

    def run_one(idx: int, q: dict, run_idx: int) -> bool:
        if queries_dir.resolve(strict=True) != queries_dir:
            raise ValueError("query workspace must not redirect through a symlink")
        stage = queries_dir / f"q{idx:03d}-r{run_idx}"
        stage.mkdir()
        return run_query_once(q["query"], skill_name, description,
                              adapter, stage, args.timeout)

    per_query: list[list[bool]] = [[] for _ in queries]
    errors: list[dict[int, str]] = [{} for _ in queries]
    if not args.quiet:
        print(f"[run_triggers] {len(queries)} queries x {args.runs_per_query} "
              f"runs", file=sys.stderr)

    with ThreadPoolExecutor(max_workers=max(1, args.workers)) as pool:
        futures = {
            pool.submit(run_one, idx, q, run_idx): (idx, run_idx)
            for idx, q in enumerate(queries)
            for run_idx in range(args.runs_per_query)
        }
        for fut in as_completed(futures):
            idx, run_idx = futures[fut]
            try:
                per_query[idx].append(fut.result())
            except subprocess.TimeoutExpired:
                errors[idx][run_idx] = f"adapter timed out after {args.timeout} seconds"
            except FileNotFoundError:
                errors[idx][run_idx] = "required adapter executable or workspace file not found"
            except Exception as e:
                errors[idx][run_idx] = str(e) or type(e).__name__

    results = []
    for idx, q in enumerate(queries):
        runs = per_query[idx]
        complete = len(runs) == args.runs_per_query
        rate = sum(runs) / len(runs) if complete else None
        should = q.get("should_trigger", True)
        passed = rate is not None and (rate >= args.threshold if should else rate < args.threshold)
        result = {
            "query": q["query"],
            "should_trigger": should,
            "trigger_rate": round(rate, 3) if rate is not None else None,
            "triggers": sum(runs),
            "runs": len(runs),
            "pass": passed,
        }
        if not complete:
            result["expected_runs"] = args.runs_per_query
            result["errors"] = [{"run": i + 1, "reason": reason}
                                for i, reason in sorted(errors[idx].items())]
        results.append(result)

    output = {
        "run_id": run_id,
        "completed_at": utc_now_iso(),
        "skill_name": skill_name,
        "description": description,
        "adapter": adapter_note,
        "results": results,
        "summary": {
            "total": len(results),
            "passed": sum(1 for r in results if r["pass"]),
            "failed": sum(1 for r in results if not r["pass"]),
        },
    }
    incomplete = sum(1 for result in results if result["trigger_rate"] is None)
    if incomplete:
        output["status"] = "error"
        output["summary"]["incomplete"] = incomplete
        if not args.quiet:
            print(f"[run_triggers] {incomplete} queries lack complete execution evidence",
                  file=sys.stderr)
    write_json(run_dir / "triggers-result.json", output)
    print(json.dumps(output, indent=2))
    return 1 if incomplete else 0


if __name__ == "__main__":
    sys.exit(main())
