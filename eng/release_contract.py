#!/usr/bin/env python3
"""Fail-closed contracts for FrontComposer's operator-controlled release entry point."""

from __future__ import annotations

import argparse
import hashlib
import json
import pathlib
import re
import stat
import subprocess
import sys
import zipfile
from typing import Any

EXPECTED_PACKAGES = (
    ("Hexalith.FrontComposer.Cli", "src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj"),
    ("Hexalith.FrontComposer.Contracts", "src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj"),
    ("Hexalith.FrontComposer.Contracts.UI", "src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj"),
    ("Hexalith.FrontComposer.Mcp", "src/Hexalith.FrontComposer.Mcp/Hexalith.FrontComposer.Mcp.csproj"),
    ("Hexalith.FrontComposer.Schema", "src/Hexalith.FrontComposer.Schema/Hexalith.FrontComposer.Schema.csproj"),
    ("Hexalith.FrontComposer.Shell", "src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj"),
    ("Hexalith.FrontComposer.SourceTools", "src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj"),
    ("Hexalith.FrontComposer.Testing", "src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj"),
)
SHA_RE = re.compile(r"[0-9a-f]{40}")
NUGET_SIGNATURE_MEMBER = ".signature.p7s"
MAX_PACKAGE_ENTRIES = 65_536
MAX_PACKAGE_MEMBER_BYTES = 512 * 1024 * 1024
MAX_PACKAGE_CONTENT_BYTES = 2 * 1024 * 1024 * 1024
MAX_SIGNATURE_BYTES = 16 * 1024 * 1024
MAX_READINESS_BYTES = 1024 * 1024
# Keep the release-candidate grammar aligned with release_compatibility.py without
# adding a runtime dependency to this independently executable verification script.
_SEMVER_PRERELEASE_IDENTIFIER = r"(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)"
_REPOSITORY_SIGNATURE_VERSION_RE = re.compile(
    r"(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)"
    rf"(?:-{_SEMVER_PRERELEASE_IDENTIFIER}(?:\.{_SEMVER_PRERELEASE_IDENTIFIER})*)?"
    r"(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?"
)
_VERIFIED_PACKAGE_RE = re.compile(r"Successfully verified package '([^'\r\n]+)'\.")
_REPOSITORY_SIGNATURE_RE = re.compile(r"^\s*Signature type:\s*Repository\s*$", re.IGNORECASE | re.MULTILINE)
_NUGET_ORG_SERVICE_INDEX_RE = re.compile(
    r"^\s*Service index:\s*https://api\.nuget\.org/v3/index\.json\s*$",
    re.IGNORECASE | re.MULTILINE,
)


class ContractError(ValueError):
    """Raised when a release boundary input is missing or ambiguous."""


class ReadinessEvidenceError(ContractError):
    """A readiness artifact could not provide a well-formed authorization decision."""

    def __init__(self, kind: str) -> None:
        super().__init__(f"release readiness evidence is {kind}")


def parse_release_readiness(value: Any) -> tuple[str, bool]:
    """Read the typed decision fields without applying publication policy."""
    if not isinstance(value, dict):
        raise ReadinessEvidenceError("malformed")
    classification = value.get("classification")
    authorized = value.get("publish_authorized")
    if not isinstance(classification, str) or not classification.strip() or type(authorized) is not bool:
        raise ReadinessEvidenceError("malformed")
    return classification, authorized


def read_release_readiness(path: pathlib.Path) -> tuple[str, bool]:
    """Read the bounded, strict JSON readiness artifact without echoing input or paths."""
    def unique_members(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
        members = dict(pairs)
        if len(members) != len(pairs):
            raise ReadinessEvidenceError("malformed")
        return members

    def reject_constant(_: str) -> None:
        raise ReadinessEvidenceError("malformed")

    try:
        # Evidence should be a copied regular file, not a link or a special file.
        if not stat.S_ISREG(path.lstat().st_mode):
            raise ReadinessEvidenceError("unreadable")
        with path.open("rb") as stream:
            raw = stream.read(MAX_READINESS_BYTES + 1)
    except FileNotFoundError:
        raise ReadinessEvidenceError("missing") from None
    except OSError:
        raise ReadinessEvidenceError("unreadable") from None
    if len(raw) > MAX_READINESS_BYTES:
        raise ReadinessEvidenceError("malformed")
    try:
        value = json.loads(raw.decode("utf-8"), object_pairs_hook=unique_members, parse_constant=reject_constant)
    except (ValueError, RecursionError):
        raise ReadinessEvidenceError("malformed") from None
    return parse_release_readiness(value)


def _sha256_stream(source: Any) -> str:
    digest = hashlib.sha256()
    for chunk in iter(lambda: source.read(1024 * 1024), b""):
        digest.update(chunk)
    return digest.hexdigest()


def _sha256_file(path: pathlib.Path) -> str:
    try:
        with path.open("rb") as source:
            return _sha256_stream(source)
    except OSError as exc:
        raise ContractError(f"{path}: cannot read package bytes") from exc


def _package_content_projection(path: pathlib.Path, *, require_repository_signature: bool) -> list[dict[str, Any]]:
    """Return the normalized package payload, excluding only NuGet's root signature entry."""
    try:
        archive = zipfile.ZipFile(path)
    except (OSError, zipfile.BadZipFile) as exc:
        raise ContractError(f"{path}: malformed NuGet ZIP archive") from exc
    with archive:
        entries = archive.infolist()
        if not entries or len(entries) > MAX_PACKAGE_ENTRIES:
            raise ContractError(f"{path}: NuGet archive entry count is empty or exceeds {MAX_PACKAGE_ENTRIES}")
        seen: set[str] = set()
        signature_count = 0
        total_size = 0
        projection: list[dict[str, Any]] = []
        for entry in entries:
            name = entry.filename
            pure = pathlib.PurePosixPath(name)
            windows = pathlib.PureWindowsPath(name)
            folded = name.casefold()
            if (
                not name
                or "\\" in name
                or pure.is_absolute()
                or bool(windows.drive)
                or any(ord(character) < 32 or ord(character) == 127 for character in name)
                or ".." in pure.parts
                or pure.as_posix() != name
                or folded in seen
            ):
                raise ContractError(f"{path}: unsafe, non-normalized, or duplicate ZIP member {name!r}")
            seen.add(folded)
            if folded == NUGET_SIGNATURE_MEMBER.casefold() and name != NUGET_SIGNATURE_MEMBER:
                raise ContractError(f"{path}: NuGet signature entry must use the exact root name {NUGET_SIGNATURE_MEMBER}")
            if name == NUGET_SIGNATURE_MEMBER:
                if entry.is_dir() or entry.flag_bits & 0x1 or not 0 < entry.file_size <= MAX_SIGNATURE_BYTES:
                    raise ContractError(f"{path}: NuGet repository signature entry is malformed")
                signature_count += 1
                continue
            if entry.flag_bits & 0x1:
                raise ContractError(f"{path}: encrypted ZIP member is not permitted: {name}")
            if entry.file_size > MAX_PACKAGE_MEMBER_BYTES:
                raise ContractError(f"{path}: ZIP member exceeds the size limit: {name}")
            total_size += entry.file_size
            if total_size > MAX_PACKAGE_CONTENT_BYTES:
                raise ContractError(f"{path}: expanded package content exceeds the size limit")
            try:
                with archive.open(entry, "r") as source:
                    member_hash = _sha256_stream(source)
            except (OSError, RuntimeError, zipfile.BadZipFile) as exc:
                raise ContractError(f"{path}: cannot read ZIP member {name!r}") from exc
            projection.append({"path": name, "size": entry.file_size, "sha256": member_hash})
        if signature_count > 1:
            raise ContractError(f"{path}: NuGet archive contains duplicate repository signature entries")
        if require_repository_signature and signature_count != 1:
            raise ContractError(f"{path}: NuGet.org download lacks its root {NUGET_SIGNATURE_MEMBER} entry")
        if not require_repository_signature and signature_count != 0:
            raise ContractError(f"{path}: prepared candidate must not contain an author or repository signature")
        return sorted(projection, key=lambda row: row["path"])


def validate_unsigned_candidate(path: pathlib.Path) -> dict[str, Any]:
    """Require a readable, safe NuGet archive with no author/repository signature."""
    projection = _package_content_projection(path, require_repository_signature=False)
    material = json.dumps(projection, ensure_ascii=True, sort_keys=True, separators=(",", ":"))
    return {
        "package_sha256": _sha256_file(path),
        "content_sha256": hashlib.sha256(material.encode("utf-8")).hexdigest(),
        "member_count": len(projection),
    }


def compare_nuget_package_content(candidate: pathlib.Path, published: pathlib.Path) -> dict[str, Any]:
    """Require NuGet.org to add only its repository signature, without payload drift."""
    candidate_projection = _package_content_projection(candidate, require_repository_signature=False)
    published_projection = _package_content_projection(published, require_repository_signature=True)
    if candidate_projection != published_projection:
        raise ContractError(
            "NuGet.org package content differs from the sealed candidate beyond the repository signature"
        )
    material = json.dumps(candidate_projection, ensure_ascii=True, sort_keys=True, separators=(",", ":"))
    return {
        "candidate_sha256": _sha256_file(candidate),
        "published_sha256": _sha256_file(published),
        "content_sha256": hashlib.sha256(material.encode("utf-8")).hexdigest(),
        "member_count": len(candidate_projection),
        "repository_signature_member": NUGET_SIGNATURE_MEMBER,
    }


def validate_repository_signature_transcript(text: str, package_ids: list[str], version: str) -> dict[str, Any]:
    """Require one successful NuGet repository-signature verification per expected package."""
    folded_package_ids = [package_id.casefold() for package_id in package_ids]
    if not package_ids or len(set(folded_package_ids)) != len(package_ids):
        raise ContractError("expected repository-signature package IDs must be non-empty and case-insensitively unique")
    if _REPOSITORY_SIGNATURE_VERSION_RE.fullmatch(version) is None:
        raise ContractError("repository-signature version is malformed")
    version_suffix = f".{version}"
    expected = {package_id.lower(): package_id for package_id in package_ids}
    observed: dict[str, str] = {}
    previous_end = 0
    for match in _VERIFIED_PACKAGE_RE.finditer(text):
        coordinate = match.group(1)
        # Match the validated version exactly rather than guessing where a dotted package ID ends.
        package_id = coordinate.removesuffix(version_suffix)
        key = package_id.lower()
        if package_id == coordinate or key not in expected:
            raise ContractError(f"signature transcript contains an unexpected package coordinate: {coordinate}")
        block = text[previous_end:match.end()]
        previous_end = match.end()
        if key in observed:
            raise ContractError(f"signature transcript contains duplicate verification for {package_id}")
        if _REPOSITORY_SIGNATURE_RE.search(block) is None:
            raise ContractError(f"{package_id}: successful verification is not a repository signature")
        if _NUGET_ORG_SERVICE_INDEX_RE.search(block) is None:
            raise ContractError(f"{package_id}: repository signature does not identify the NuGet.org service index")
        observed[key] = package_id
    missing = sorted(expected[key] for key in expected.keys() - observed.keys())
    if missing:
        raise ContractError(f"repository-signature verification is missing package(s): {', '.join(missing)}")
    return {"package_count": len(observed), "packages": [expected[key] for key in expected]}


def _strict_load(path: pathlib.Path) -> Any:
    def reject_duplicate(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
        result: dict[str, Any] = {}
        for key, value in pairs:
            if key in result:
                raise ContractError(f"{path}: duplicate JSON member {key!r}")
            result[key] = value
        return result

    try:
        return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=reject_duplicate)
    except (OSError, UnicodeError, json.JSONDecodeError) as exc:
        raise ContractError(f"{path}: malformed JSON: {exc}") from exc


def validate_package_manifest(root: pathlib.Path, manifest_path: pathlib.Path, expected_count: int) -> dict[str, Any]:
    value = _strict_load(manifest_path)
    if not isinstance(value, dict) or set(value) != {"packages"}:
        raise ContractError("package manifest must be an object with exactly the 'packages' member")
    rows = value["packages"]
    if not isinstance(rows, list):
        raise ContractError("package manifest packages must be an array")
    if isinstance(expected_count, bool) or expected_count < 1 or len(rows) != expected_count:
        raise ContractError(f"package manifest must contain exactly {expected_count} rows; found {len(rows)}")
    actual: list[tuple[str, str]] = []
    for index, row in enumerate(rows):
        if not isinstance(row, dict) or set(row) != {"id", "project"}:
            raise ContractError(f"packages[{index}] must contain exactly id and project")
        package_id, project = row["id"], row["project"]
        if not isinstance(package_id, str) or not isinstance(project, str):
            raise ContractError(f"packages[{index}] id and project must be strings")
        if pathlib.PurePosixPath(project).is_absolute() or ".." in pathlib.PurePosixPath(project).parts:
            raise ContractError(f"packages[{index}] project must be a confined POSIX path")
        if not (root / project).is_file():
            raise ContractError(f"packages[{index}] project does not exist: {project}")
        actual.append((package_id, project))
    if tuple(actual) != EXPECTED_PACKAGES:
        raise ContractError("package manifest differs from the approved ordered eight-package inventory")

    inventory = _strict_load(root / "eng/release-package-inventory.json")
    packable = tuple(
        (row.get("package_id"), row.get("project"))
        for row in inventory.get("packages", [])
        if isinstance(row, dict) and row.get("packable") is True
    ) if isinstance(inventory, dict) else ()
    if packable != EXPECTED_PACKAGES:
        raise ContractError("release-package-inventory packable rows drifted from the approved package manifest")
    return value


def select_exact_ci_run(
    dispatch_sha: str,
    live_ref: Any,
    runs_response: Any,
    *,
    workflow_path: str = ".github/workflows/ci.yml",
) -> dict[str, int]:
    """Select exactly one completed successful push run before testing uniqueness."""
    if workflow_path not in {".github/workflows/ci.yml", ".github/workflows/quality.yml"}:
        raise ContractError("unsupported release prerequisite workflow")
    if not isinstance(dispatch_sha, str) or SHA_RE.fullmatch(dispatch_sha) is None or dispatch_sha == "0" * 40:
        raise ContractError("dispatch SHA must be lowercase 40-hex")
    if not isinstance(live_ref, dict) or set(live_ref) < {"ref", "object"}:
        raise ContractError("main-ref API response is malformed")
    obj = live_ref.get("object")
    if live_ref.get("ref") != "refs/heads/main" or not isinstance(obj, dict) or obj.get("type") != "commit":
        raise ContractError("main-ref API response does not identify refs/heads/main as a commit")
    live_sha = obj.get("sha")
    if not isinstance(live_sha, str) or SHA_RE.fullmatch(live_sha) is None:
        raise ContractError("main-ref API response has a malformed SHA")
    if live_sha != dispatch_sha:
        raise ContractError("main advanced after dispatch")
    if not isinstance(runs_response, dict) or set(runs_response) < {"total_count", "workflow_runs"}:
        raise ContractError("CI-runs API response is malformed")
    runs = runs_response.get("workflow_runs")
    if type(runs_response.get("total_count")) is not int or not 0 <= runs_response["total_count"] <= 9007199254740991 or not isinstance(runs, list):
        raise ContractError("CI-runs API response has invalid field types")
    if runs_response["total_count"] != len(runs):
        raise ContractError("CI-runs API response is ambiguous or paginated")
    matches: list[dict[str, Any]] = []
    for run in runs:
        if not isinstance(run, dict):
            raise ContractError("CI-runs API response contains a non-object run")
        for coordinate in ("id", "run_attempt"):
            if type(run.get(coordinate)) is not int or not 1 <= run[coordinate] <= 9007199254740991:
                raise ContractError(f"{workflow_path} {coordinate} must be a positive safe integer")
        head = run.get("head_sha")
        if not isinstance(head, str) or SHA_RE.fullmatch(head) is None or head == "0" * 40:
            raise ContractError(f"{workflow_path} run has a malformed head SHA")
        for field in ("event", "head_branch", "status", "path"):
            if not isinstance(run.get(field), str) or not run[field]:
                raise ContractError(f"{workflow_path} run has a malformed {field}")
        conclusion = run.get("conclusion")
        if conclusion is not None and (not isinstance(conclusion, str) or conclusion not in {
            "success", "failure", "cancelled", "action_required", "neutral", "skipped",
            "stale", "startup_failure", "timed_out",
        }):
            raise ContractError(f"{workflow_path} run has an unknown conclusion")
        if run["status"] == "completed" and conclusion is None:
            raise ContractError(f"{workflow_path} completed run lacks its conclusion")
        if all(run.get(field) == expected for field, expected in {
            "head_sha": dispatch_sha, "event": "push", "head_branch": "main",
            "status": "completed", "conclusion": "success", "path": workflow_path,
        }.items()):
            matches.append(run)
    if len(matches) != 1:
        raise ContractError(f"expected exactly one successful exact-source {workflow_path} run; found {len(matches)}")
    return {"run_id": matches[0]["id"], "run_attempt": matches[0]["run_attempt"]}


def select_release_prerequisites(dispatch_sha: str, live_ref: Any, ci_runs: Any, quality_runs: Any) -> dict[str, Any]:
    """Require independent CI and Quality success and preserve the selected Quality run."""
    selected_ci = select_exact_ci_run(dispatch_sha, live_ref, ci_runs)
    selected_quality = select_exact_ci_run(
        dispatch_sha, live_ref, quality_runs, workflow_path=".github/workflows/quality.yml",
    )
    return {
        **selected_ci,
        "quality_run": {
            "repository": "github.com/hexalith/hexalith.frontcomposer",
            "workflow_path": ".github/workflows/quality.yml",
            **selected_quality,
            "event": "push",
            "branch": "main",
            "head_sha": dispatch_sha,
            "conclusion": "success",
        },
    }


def validate_publication(
    expected_sha: str,
    expected_tag: str,
    release: Any,
    tag_ref: Any,
    tag_objects: Any,
    *,
    require_immutable: bool = False,
) -> None:
    if SHA_RE.fullmatch(expected_sha) is None or not re.fullmatch(r"v[0-9]+\.[0-9]+\.[0-9]+(?:[+-][0-9A-Za-z.-]+)?", expected_tag):
        raise ContractError("expected publication coordinate is malformed")
    if not isinstance(release, dict) or release.get("tag_name") != expected_tag or release.get("draft") is not False:
        raise ContractError("GitHub Release must be a non-draft object for the expected tag")
    if isinstance(release.get("id"), bool) or not isinstance(release.get("id"), int) or not isinstance(release.get("assets"), list):
        raise ContractError("GitHub Release API response has malformed id/assets")
    if require_immutable and release.get("immutable") is not True:
        raise ContractError("GitHub Release must be immutable")
    if require_immutable and len(release.get("assets") or []) < 1:
        raise ContractError("GitHub Release must include at least one durable asset")
    if not isinstance(tag_ref, dict) or tag_ref.get("ref") != f"refs/tags/{expected_tag}":
        raise ContractError("tag-ref API response does not identify the expected tag")
    target = tag_ref.get("object")
    if not isinstance(tag_objects, list):
        raise ContractError("annotated tag objects must be an array")
    consumed = 0
    seen: set[str] = set()
    while isinstance(target, dict) and target.get("type") == "tag":
        sha = target.get("sha")
        if not isinstance(sha, str) or SHA_RE.fullmatch(sha) is None or sha in seen or consumed >= 5:
            raise ContractError("annotated tag chain is malformed, cyclic, or too deep")
        seen.add(sha)
        if consumed >= len(tag_objects):
            raise ContractError("annotated tag chain is incomplete")
        item = tag_objects[consumed]
        consumed += 1
        if not isinstance(item, dict) or item.get("sha") != sha or not isinstance(item.get("object"), dict):
            raise ContractError("annotated tag API response does not match the requested object")
        target = item["object"]
    if consumed != len(tag_objects):
        raise ContractError("annotated tag API responses contain unused ambiguous objects")
    if not isinstance(target, dict) or target.get("type") != "commit" or target.get("sha") != expected_sha:
        raise ContractError("GitHub Release tag does not resolve to the exact dispatched SHA")


RELEASE_WORKFLOW_PATH = ".github/workflows/release.yml"
RELEASE_PUBLISHER_PATH = ".github/workflows/release-publish.yml"
RELEASE_EVIDENCE_WORKFLOW_PATH = ".github/workflows/release-evidence.yml"
BUILDS_GITLINK_PATH = "references/Hexalith.Builds"
_PUBLISHER_DELEGATION_LINE = f"    uses: ./{RELEASE_PUBLISHER_PATH}"
_PUBLISHER_DELEGATION_RE = re.compile(rf"(?m)^{re.escape(_PUBLISHER_DELEGATION_LINE)}$")
_BUILDS_ENV_FIELD = "BUILDS_EXECUTION_SHA"
_HEXALITH_BUILDS_ENV_FIELD = "HEXALITH_BUILDS_EXECUTION_SHA"
_BUILDS_INPUT_FIELD = "builds-execution-sha"
_BUILDS_REPOSITORY = "Hexalith/Hexalith.Builds"
_BUILDS_EXECUTION_PATH = ".hexalith/builds-execution"
_CHECKOUT_ACTION_PREFIX = "actions/checkout@"
_PUBLISHER_ACTION_REFERENCE = "Hexalith/Hexalith.Builds/Github/prepare-domain-release@"
_PUBLISHER_ACTION_FIELD = f"uses: {_PUBLISHER_ACTION_REFERENCE}"
# Line-anchored so neither pattern crosses a newline or reads a commented-out line.
_BUILDS_ENV_PIN_RE = re.compile(rf"(?m)^[ \t]+{re.escape(_BUILDS_ENV_FIELD)}:[ \t]*(.*?)[ \t\r]*$")
_HEXALITH_BUILDS_ENV_PIN_RE = re.compile(
    rf"(?m)^[ \t]+{re.escape(_HEXALITH_BUILDS_ENV_FIELD)}:[ \t]*(.*?)[ \t\r]*$"
)
_INPUT_PIN_RE = re.compile(rf"(?m)^[ \t]+{re.escape(_BUILDS_INPUT_FIELD)}:[ \t]*(.*?)[ \t\r]*$")
_ACTION_PIN_RE = re.compile(
    rf"(?m)^[ \t]*(?:-[ \t]+)?uses:[ \t]*{re.escape(_PUBLISHER_ACTION_REFERENCE)}(.*?)[ \t\r]*$"
)
_WORKFLOW_USES_RE = re.compile(r"^[ \t]*(?:-[ \t]+)?uses:.*\.github/workflows/")
# A pin value is exactly 40 lowercase hex, ended by the line end or by whitespace and a comment.
_PIN_VALUE_RE = re.compile(r"([0-9a-f]{40})(?:[ \t]+#.*)?")
# Let the scanner count equivalent quoted spellings in the relevant mappings.
# The selected active keys must still have plain block form in the original text.
_QUOTED_COORDINATE_KEY_RE = re.compile(
    rf"""(?m)^( *(?:- +)?)(['"])(env|jobs|prepare-candidate|release|verify-published-release|with|publish|steps|repository|ref|path|{re.escape(_BUILDS_ENV_FIELD)}|{re.escape(_HEXALITH_BUILDS_ENV_FIELD)}|{re.escape(_BUILDS_INPUT_FIELD)})\2(?= *:)"""
)


def _shown(values: list[str]) -> str:
    """Render observed identity values for a diagnostic, escaping control characters."""
    return ", ".join(json.dumps(value) for value in values) if values else "none"


def _pin_value(observed: str) -> str:
    """Return the commit an observed pin names, or the raw value when it is not an exact SHA."""
    match = _PIN_VALUE_RE.fullmatch(observed)
    return match.group(1) if match else observed


def _plain_yaml_key(line: str, key: str) -> bool:
    # Requiring YAML delimiter whitespace also excludes lookalike plain scalars.
    return re.match(rf"^ *{re.escape(key)} *:(?:[ \t]|$)", line) is not None


def _strip_yaml_quotes(value: str) -> str:
    if len(value) >= 2 and value[0] == value[-1] and value[0] in ("'", '"'):
        return value[1:-1]
    return value


def _yaml_scalar_continues(lines: list[str], line_number: int, column: int) -> bool:
    for line in lines[line_number:]:
        stripped = line.lstrip()
        if stripped and not stripped.startswith("#"):
            return len(line) - len(stripped) > column
    return False


def _yaml_step_start(lines: list[str], line_number: int, column: int) -> int | None:
    if lines[line_number - 1][:column].strip() == "-":
        return line_number
    for previous in range(line_number - 1, 0, -1):
        line = lines[previous - 1]
        stripped = line.lstrip()
        if not stripped or stripped.startswith("#"):
            continue
        if len(line) - len(stripped) < column:
            return previous if stripped == "-" or stripped.startswith("- ") else None
    return None


def _yaml_enclosing_step_start(lines: list[str], line_number: int, steps_line: int) -> int | None:
    steps_source = lines[steps_line - 1]
    steps_indent = len(steps_source) - len(steps_source.lstrip(" "))
    item_indent: int | None = None
    for line in lines[steps_line:]:
        stripped = line.lstrip(" ")
        if not stripped or stripped.startswith("#"):
            continue
        item_indent = len(line) - len(stripped)
        break
    if item_indent is None or item_indent <= steps_indent:
        return None
    for candidate in range(line_number, steps_line, -1):
        line = lines[candidate - 1]
        stripped = line.lstrip(" ")
        if not stripped or stripped.startswith("#"):
            continue
        indent = len(line) - len(stripped)
        if indent < item_indent:
            return None
        if indent == item_indent:
            return candidate if stripped == "-" or stripped.startswith("- ") else None
    return None


def _scan_coordinate_yaml(text: str, source: str) -> list[tuple[tuple[str, ...], str, int]]:
    from workflow_source_closure import _scan_yaml

    # Keep line offsets stable so checked coordinates can be verified against
    # the original spelling. Comments and block scalar content remain inactive.
    return _scan_yaml(_QUOTED_COORDINATE_KEY_RE.sub(r"\1\3", text).encode("utf-8"), source)


def _is_builds_checkout_marker(path: tuple[str, ...], value: str) -> bool:
    unquoted = _strip_yaml_quotes(value).casefold()
    return (
        (path[-1] == "repository" and unquoted == _BUILDS_REPOSITORY.casefold())
        or (path[-1] == "path" and unquoted == _BUILDS_EXECUTION_PATH.casefold())
    )


def _observed_builds_checkout_refs(text: str, source: str, job_name: str) -> list[str] | None:
    """Return observed Builds checkout ref values for diagnostic reporting, or None on structural failure."""
    from workflow_source_closure import WorkflowClosureError

    try:
        entries = _scan_coordinate_yaml(text, source)
    except WorkflowClosureError:
        return None
    steps_path = ("jobs", job_name, "steps")
    steps_lines = [line_number for path, value, line_number in entries if path == steps_path and not value]
    if len(steps_lines) != 1:
        return None
    steps_line = steps_lines[0]
    lines = text.splitlines()
    repo_path = (*steps_path, "with", "repository")
    path_field = (*steps_path, "with", "path")
    ref_path = (*steps_path, "with", "ref")
    markers = [(path, line_number) for path, value, line_number in entries if _is_builds_checkout_marker(path, value)]
    if any(path not in (repo_path, path_field) for path, _ in markers):
        return None
    step_starts: set[int] = set()
    for _, line_number in markers:
        step_start = _yaml_enclosing_step_start(lines, line_number, steps_line)
        if step_start is None:
            return None
        step_starts.add(step_start)
    if not step_starts:
        return []
    return [
        value
        for path, value, line_number in entries
        if path == ref_path and _yaml_enclosing_step_start(lines, line_number, steps_line) in step_starts
    ]


def _require_builds_checkout_step(
    source: str,
    entries: list[tuple[tuple[str, ...], str, int]],
    lines: list[str],
    job_path: tuple[str, ...],
    approved: str,
) -> None:
    from workflow_source_closure import WorkflowClosureError, _parse_yaml_scalar

    steps_path = (*job_path, "steps")
    steps_line = next(number for path, _, number in entries if path == steps_path)
    repo_path = (*steps_path, "with", "repository")
    path_field = (*steps_path, "with", "path")
    ref_path = (*steps_path, "with", "ref")
    with_path = (*steps_path, "with")
    uses_path = (*steps_path, "uses")
    label = f"{source}: expected one active {'.'.join(steps_path)} Builds checkout"

    markers = [(path, value, line_number) for path, value, line_number in entries if _is_builds_checkout_marker(path, value)]
    step_starts: set[int] = set()
    for path, _, line_number in markers:
        if path not in (repo_path, path_field):
            raise ContractError(
                f"{label} into {json.dumps(_BUILDS_EXECUTION_PATH)} from {json.dumps(_BUILDS_REPOSITORY)} "
                f"at ref {json.dumps(approved)}"
            )
        step_start = _yaml_enclosing_step_start(lines, line_number, steps_line)
        if step_start is None:
            raise ContractError(
                f"{label} into {json.dumps(_BUILDS_EXECUTION_PATH)} from {json.dumps(_BUILDS_REPOSITORY)} "
                f"at ref {json.dumps(approved)}"
            )
        step_starts.add(step_start)
    if len(step_starts) != 1:
        raise ContractError(
            f"{label} into {json.dumps(_BUILDS_EXECUTION_PATH)} from {json.dumps(_BUILDS_REPOSITORY)} "
            f"at ref {json.dumps(approved)}"
        )

    step_start = next(iter(step_starts))
    step_entries = [
        (path, value, line_number)
        for path, value, line_number in entries
        if path[: len(steps_path)] == steps_path
        and len(path) > len(steps_path)
        and _yaml_enclosing_step_start(lines, line_number, steps_line) == step_start
    ]

    uses_entries = [(value, line_number) for path, value, line_number in step_entries if path == uses_path]
    if len(uses_entries) != 1:
        raise ContractError(f"{label} using actions/checkout at ref {json.dumps(approved)}")
    uses_value, uses_line = uses_entries[0]
    uses_source = lines[uses_line - 1]
    uses_column = uses_source.find("uses")
    try:
        parsed_uses = _parse_yaml_scalar(uses_value, f"{source}:{uses_line}")
    except WorkflowClosureError as error:
        raise ContractError(f"cannot verify active Builds execution coordinates: {error}") from error
    if (
        uses_column < 0
        or not _plain_yaml_key(uses_source[uses_column:], "uses")
        or _yaml_scalar_continues(lines, uses_line, uses_column)
        or not parsed_uses.casefold().startswith(_CHECKOUT_ACTION_PREFIX)
    ):
        raise ContractError(f"{label} using actions/checkout at ref {json.dumps(approved)}")

    with_entries = [(value, line_number) for path, value, line_number in step_entries if path == with_path]
    if len(with_entries) != 1 or with_entries[0][0] or not _plain_yaml_key(lines[with_entries[0][1] - 1], "with"):
        raise ContractError(f"{source}: expected exactly one block-form {'.'.join(with_path)} on the Builds checkout step")

    for field, expected in (
        (repo_path, _BUILDS_REPOSITORY),
        (path_field, _BUILDS_EXECUTION_PATH),
        (ref_path, approved),
    ):
        matches = [(value, line_number) for path, value, line_number in step_entries if path == field]
        if len(matches) == 1:
            value, line_number = matches[0]
            line = lines[line_number - 1]
            if (
                value == expected
                and _plain_yaml_key(line, field[-1])
                and not _yaml_scalar_continues(lines, line_number, len(line) - len(line.lstrip()))
            ):
                continue
        raise ContractError(
            f"{source}: expected one active {'.'.join(field)} equal to {json.dumps(expected)}"
        )


def _require_active_builds_coordinates(
    workflow_text: str,
    publisher_text: str,
    evidence_text: str,
    approved: str,
) -> None:
    """Bind the literal coordinates to the owned caller, prepare, publisher, and evidence steps.

    This uses the shared scanner's static YAML subset, not a general YAML loader.
    The scanner requires active uses fields to contain one supported scalar token.
    """
    from workflow_source_closure import WorkflowClosureError, _parse_yaml_scalar

    prepare_job = ("jobs", "prepare-candidate")
    prepare_steps = (*prepare_job, "steps")
    release_job = ("jobs", "release")
    publish_job = ("jobs", "publish")
    publisher_steps = (*publish_job, "steps")
    evidence_job = ("jobs", "verify-published-release")
    evidence_steps = (*evidence_job, "steps")

    try:
        workflow = _scan_coordinate_yaml(workflow_text, RELEASE_WORKFLOW_PATH)
        publisher = _scan_coordinate_yaml(publisher_text, RELEASE_PUBLISHER_PATH)
        evidence = _scan_coordinate_yaml(evidence_text, RELEASE_EVIDENCE_WORKFLOW_PATH)
    except WorkflowClosureError as error:
        raise ContractError(f"cannot verify active Builds execution coordinates: {error}") from error

    workflow_lines = workflow_text.splitlines()
    publisher_lines = publisher_text.splitlines()
    evidence_lines = evidence_text.splitlines()
    for source, entries, lines, containers in (
        (
            RELEASE_WORKFLOW_PATH,
            workflow,
            workflow_lines,
            (("env",), ("jobs",), prepare_job, prepare_steps, release_job, (*release_job, "with")),
        ),
        (RELEASE_PUBLISHER_PATH, publisher, publisher_lines, (("jobs",), publish_job, publisher_steps)),
        (RELEASE_EVIDENCE_WORKFLOW_PATH, evidence, evidence_lines, (("jobs",), evidence_job, evidence_steps)),
    ):
        for container in containers:
            declarations = [(value, number) for path, value, number in entries if path == container]
            if len(declarations) == 1:
                value, number = declarations[0]
                if not value and _plain_yaml_key(lines[number - 1], container[-1]):
                    continue
            raise ContractError(
                f"{source}: expected exactly one block-form {'.'.join(container)} for the Builds execution coordinates"
            )

    for field, expected, unique_key in (
        (("env", _BUILDS_ENV_FIELD), approved, True),
        ((*release_job, "uses"), f"./{RELEASE_PUBLISHER_PATH}", False),
        ((*release_job, "with", _BUILDS_INPUT_FIELD), approved, True),
    ):
        coordinates = [
            (path, value, line_number)
            for path, value, line_number in workflow
            if (path[-1] == field[-1] if unique_key else path == field)
        ]
        if len(coordinates) == 1 and coordinates[0][0] == field:
            _, value, line_number = coordinates[0]
            line = workflow_lines[line_number - 1]
            if (
                value == expected
                and _plain_yaml_key(line, field[-1])
                and not _yaml_scalar_continues(workflow_lines, line_number, len(line) - len(line.lstrip()))
            ):
                continue
        raise ContractError(
            f"{RELEASE_WORKFLOW_PATH}: expected one active {'.'.join(field)} equal to {json.dumps(expected)}"
        )

    prepare_steps_line = next(number for path, _, number in workflow if path == prepare_steps)
    hexalith_env_field = (*prepare_steps, "env", _HEXALITH_BUILDS_ENV_FIELD)
    hexalith_env_occurrences = [
        (path, value, line_number)
        for path, value, line_number in workflow
        if path[-1] == _HEXALITH_BUILDS_ENV_FIELD
    ]
    hexalith_env_ok = False
    if len(hexalith_env_occurrences) == 1 and hexalith_env_occurrences[0][0] == hexalith_env_field:
        _, value, line_number = hexalith_env_occurrences[0]
        line = workflow_lines[line_number - 1]
        step_start = _yaml_enclosing_step_start(workflow_lines, line_number, prepare_steps_line)
        if (
            step_start is not None
            and value == approved
            and _plain_yaml_key(line, _HEXALITH_BUILDS_ENV_FIELD)
            and not _yaml_scalar_continues(workflow_lines, line_number, len(line) - len(line.lstrip()))
        ):
            step_envs = [
                (env_value, env_line)
                for path, env_value, env_line in workflow
                if path == (*prepare_steps, "env")
                and _yaml_enclosing_step_start(workflow_lines, env_line, prepare_steps_line) == step_start
            ]
            hexalith_env_ok = (
                len(step_envs) == 1
                and not step_envs[0][0]
                and _plain_yaml_key(workflow_lines[step_envs[0][1] - 1], "env")
            )
    if not hexalith_env_ok:
        raise ContractError(
            f"{RELEASE_WORKFLOW_PATH}: expected one active {'.'.join(hexalith_env_field)} equal to {json.dumps(approved)}"
        )

    _require_builds_checkout_step(RELEASE_WORKFLOW_PATH, workflow, workflow_lines, prepare_job, approved)
    _require_builds_checkout_step(RELEASE_EVIDENCE_WORKFLOW_PATH, evidence, evidence_lines, evidence_job, approved)

    action_field = (*publisher_steps, "uses")
    actions = [
        (path, _parse_yaml_scalar(value, f"line {line_number}"), line_number)
        for path, value, line_number in publisher
        if path[-1] == "uses"
    ]
    expected_action = _PUBLISHER_ACTION_REFERENCE + approved
    occurrences = [
        (path, value, line_number)
        for path, value, line_number in actions
        if value.casefold().startswith(_PUBLISHER_ACTION_REFERENCE.casefold())
    ]
    if len(occurrences) == 1 and occurrences[0][:2] == (action_field, expected_action):
        line_number = occurrences[0][2]
        source_line = publisher_lines[line_number - 1]
        column = source_line.index("uses")
        step_start = _yaml_step_start(publisher_lines, line_number, column)
        if (
            step_start is not None
            and _plain_yaml_key(source_line[column:], "uses")
            and not _yaml_scalar_continues(publisher_lines, line_number, column)
        ):
            step_uses = [
                other_line
                for path, _, other_line in actions
                if path == action_field and (
                    _yaml_step_start(publisher_lines, other_line, publisher_lines[other_line - 1].index("uses"))
                    == step_start
                )
            ]
            if step_uses == [line_number]:
                return
    raise ContractError(
        f"{RELEASE_PUBLISHER_PATH}: expected one active {'.'.join(publisher_steps)} action "
        f"equal to {json.dumps(expected_action)}"
    )


def validate_builds_identity(
    workflow_text: str,
    publisher_text: str,
    evidence_text: str,
    selected_gitlink: str,
    approved: str,
) -> None:
    """Require all Release and Release Evidence execution-pin members to equal the exact approved Builds commit.

    Each rejection names the source file and field together with the expected and actual values,
    so a drifting pin, a label presented as an identity, or a missing delegation is attributable.
    """
    if SHA_RE.fullmatch(approved) is None:
        raise ContractError(
            "--approved (Builds execution SHA): expected an exact lowercase 40-hex commit; "
            f"actual {_shown([approved])}"
        )
    if SHA_RE.fullmatch(selected_gitlink) is None:
        raise ContractError(
            f"cannot resolve the candidate Builds gitlink: {BUILDS_GITLINK_PATH} gitlink: "
            f"expected an exact lowercase 40-hex commit; actual {_shown([selected_gitlink])}"
        )
    if _PUBLISHER_DELEGATION_RE.findall(workflow_text) != [_PUBLISHER_DELEGATION_LINE]:
        # Raw lines keep indentation, quoting, comments and a stray CR visible in the diagnostic.
        delegations = [line for line in workflow_text.split("\n") if _WORKFLOW_USES_RE.match(line)]
        raise ContractError(
            f"release workflow must delegate to its repository-owned NuGet publisher: {RELEASE_WORKFLOW_PATH} "
            f"job uses: expected exactly one {_shown([_PUBLISHER_DELEGATION_LINE])} line; "
            f"actual {_shown(delegations)}"
        )
    # Every observed occurrence decides: a member passes only when it holds exactly one value and that
    # value names the approved commit, so a second expression, a live `@main` beside a commented pin,
    # or `@<sha>-suffix` all fail and are shown verbatim.
    members: list[tuple[str, str, list[str]]] = [
        (RELEASE_WORKFLOW_PATH, _BUILDS_ENV_FIELD, _BUILDS_ENV_PIN_RE.findall(workflow_text)),
        (RELEASE_WORKFLOW_PATH, _HEXALITH_BUILDS_ENV_FIELD, _HEXALITH_BUILDS_ENV_PIN_RE.findall(workflow_text)),
        (RELEASE_WORKFLOW_PATH, _BUILDS_INPUT_FIELD, _INPUT_PIN_RE.findall(workflow_text)),
        (RELEASE_PUBLISHER_PATH, _PUBLISHER_ACTION_FIELD, _ACTION_PIN_RE.findall(publisher_text)),
    ]
    for source, text, job_name in (
        (RELEASE_WORKFLOW_PATH, workflow_text, "prepare-candidate"),
        (RELEASE_EVIDENCE_WORKFLOW_PATH, evidence_text, "verify-published-release"),
    ):
        observed_refs = _observed_builds_checkout_refs(text, source, job_name)
        if observed_refs is not None:
            members.append((source, f"jobs.{job_name}.steps Builds checkout ref", observed_refs))
    mismatches = [
        f"{path} {field}: expected exactly one {_shown([approved])}; actual {_shown(observed)}"
        for path, field, observed in members
        if [_pin_value(value) for value in observed] != [approved]
    ]
    if mismatches:
        raise ContractError(
            f"release Builds execution pins must use the identical approved Builds commit: "
            + "; ".join(mismatches)
        )
    _require_active_builds_coordinates(workflow_text, publisher_text, evidence_text, approved)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    manifest = sub.add_parser("manifest")
    manifest.add_argument("--root", default=".")
    manifest.add_argument("--manifest", required=True)
    manifest.add_argument("--expected-count", required=True, type=int)
    source = sub.add_parser("select-ci")
    source.add_argument("--dispatch-sha", required=True)
    source.add_argument("--main-ref", required=True)
    source.add_argument("--runs", required=True)
    source.add_argument("--quality-runs", required=True)
    source.add_argument("--output", required=True)
    publication = sub.add_parser("publication")
    publication.add_argument("--expected-sha", required=True)
    publication.add_argument("--expected-tag", required=True)
    publication.add_argument("--release", required=True)
    publication.add_argument("--tag-ref", required=True)
    publication.add_argument("--tag-objects", required=True)
    publication.add_argument("--require-immutable", action="store_true")
    builds = sub.add_parser("builds")
    builds.add_argument("--root", default=".")
    builds.add_argument("--commit", required=True)
    builds.add_argument("--approved", required=True)
    content = sub.add_parser("package-content")
    content.add_argument("--candidate", required=True)
    content.add_argument("--published", required=True)
    candidate = sub.add_parser("package-candidate")
    candidate.add_argument("--package", required=True)
    repository = sub.add_parser("repository-signatures")
    repository.add_argument("--transcript", required=True)
    repository.add_argument("--package-id", action="append", required=True)
    repository.add_argument("--version", required=True)
    repository.add_argument("--output")
    args = parser.parse_args(argv)
    try:
        if args.command == "manifest":
            validate_package_manifest(pathlib.Path(args.root).resolve(), pathlib.Path(args.manifest), args.expected_count)
            print(json.dumps({"ok": True, "package_count": args.expected_count}, sort_keys=True))
        elif args.command == "select-ci":
            selected = select_release_prerequisites(
                args.dispatch_sha,
                _strict_load(pathlib.Path(args.main_ref)),
                _strict_load(pathlib.Path(args.runs)),
                _strict_load(pathlib.Path(args.quality_runs)),
            )
            pathlib.Path(args.output).write_text(json.dumps(selected, sort_keys=True) + "\n", encoding="utf-8")
            print(json.dumps({"ok": True, **selected}, sort_keys=True))
        elif args.command == "publication":
            validate_publication(
                args.expected_sha,
                args.expected_tag,
                _strict_load(pathlib.Path(args.release)),
                _strict_load(pathlib.Path(args.tag_ref)),
                _strict_load(pathlib.Path(args.tag_objects)),
                require_immutable=args.require_immutable,
            )
            print(json.dumps({"ok": True, "tag": args.expected_tag, "source_sha": args.expected_sha}, sort_keys=True))
        elif args.command == "builds":
            if SHA_RE.fullmatch(args.commit) is None:
                raise ContractError(
                    "--commit (FrontComposer candidate commit): expected an exact lowercase 40-hex commit; "
                    f"actual {_shown([args.commit])}"
                )
            root = pathlib.Path(args.root).resolve()
            result = subprocess.run(
                ["git", "-C", str(root), "ls-tree", args.commit, BUILDS_GITLINK_PATH],
                capture_output=True,
                text=True,
                check=False,
            )
            if result.returncode != 0:
                raise ContractError(
                    f"cannot resolve the candidate Builds gitlink: git ls-tree failed for commit "
                    f"{_shown([args.commit])}: {_shown([result.stderr.strip()])}"
                )
            fields = result.stdout.strip().split()
            if len(fields) < 3 or fields[0] != "160000":
                raise ContractError(
                    f"cannot resolve the candidate Builds gitlink: {BUILDS_GITLINK_PATH} at commit "
                    f"{_shown([args.commit])} is not a 160000 gitlink entry; "
                    f"actual {_shown([result.stdout.strip()] if result.stdout.strip() else [])}"
                )
            workflow_bytes = subprocess.run(
                ["git", "-C", str(root), "show", f"{args.commit}:{RELEASE_WORKFLOW_PATH}"],
                capture_output=True,
                check=False,
            )
            if workflow_bytes.returncode != 0:
                raise ContractError(
                    f"cannot resolve the exact candidate release workflow: {RELEASE_WORKFLOW_PATH} "
                    f"at commit {_shown([args.commit])}; "
                    f"actual {_shown([workflow_bytes.stderr.decode('utf-8', errors='replace').strip()])}"
                )
            publisher_bytes = subprocess.run(
                ["git", "-C", str(root), "show", f"{args.commit}:{RELEASE_PUBLISHER_PATH}"],
                capture_output=True,
                check=False,
            )
            if publisher_bytes.returncode != 0:
                raise ContractError(
                    f"cannot resolve the exact candidate release publisher: {RELEASE_PUBLISHER_PATH} "
                    f"at commit {_shown([args.commit])}; "
                    f"actual {_shown([publisher_bytes.stderr.decode('utf-8', errors='replace').strip()])}"
                )
            evidence_bytes = subprocess.run(
                ["git", "-C", str(root), "show", f"{args.commit}:{RELEASE_EVIDENCE_WORKFLOW_PATH}"],
                capture_output=True,
                check=False,
            )
            if evidence_bytes.returncode != 0:
                raise ContractError(
                    f"cannot resolve the exact candidate release evidence workflow: {RELEASE_EVIDENCE_WORKFLOW_PATH} "
                    f"at commit {_shown([args.commit])}; "
                    f"actual {_shown([evidence_bytes.stderr.decode('utf-8', errors='replace').strip()])}"
                )
            validate_builds_identity(
                workflow_bytes.stdout.decode("utf-8-sig"),
                publisher_bytes.stdout.decode("utf-8-sig"),
                evidence_bytes.stdout.decode("utf-8-sig"),
                fields[2],
                args.approved,
            )
            print(json.dumps({
                "ok": True,
                "builds_catalog_sha": fields[2],
                "builds_execution_sha": args.approved,
            }, sort_keys=True))
        elif args.command == "package-content":
            comparison = compare_nuget_package_content(
                pathlib.Path(args.candidate),
                pathlib.Path(args.published),
            )
            print(json.dumps({"ok": True, **comparison}, sort_keys=True))
        elif args.command == "package-candidate":
            candidate = validate_unsigned_candidate(pathlib.Path(args.package))
            print(json.dumps({"ok": True, **candidate}, sort_keys=True))
        else:
            transcript_path = pathlib.Path(args.transcript)
            try:
                transcript = transcript_path.read_text(encoding="utf-8")
            except (OSError, UnicodeError) as exc:
                raise ContractError(f"{transcript_path}: cannot read repository-signature transcript") from exc
            verified = validate_repository_signature_transcript(transcript, args.package_id, args.version)
            payload = {"ok": True, "version": args.version, **verified}
            if args.output:
                pathlib.Path(args.output).write_text(
                    json.dumps(payload, indent=2, sort_keys=True) + "\n",
                    encoding="utf-8",
                )
            print(json.dumps(payload, sort_keys=True))
    except ContractError as exc:
        print(f"release contract rejected: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
