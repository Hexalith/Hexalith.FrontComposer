#!/usr/bin/env python3
"""Offline AD-5/AD-7/AD-15 Release handoff v3, deferred sentinel, and publisher-artifact validators.

This module is strictly offline (no network or GitHub API calls) and uses only the
Python 3.12+ standard library. Callers must independently authenticate Actions run,
job, and artifact API coordinates before supplying bytes here.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import stat
import struct
import sys
import tempfile
import zlib
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Any, BinaryIO

_ENG_DIR = str(Path(__file__).resolve().parent)
if _ENG_DIR not in sys.path:
    sys.path.insert(0, _ENG_DIR)

import dependency_graph as dg  # noqa: E402
import dependency_handoff as dh  # noqa: E402

HANDOFF_V3_SCHEMA = "hexalith.release-verification-handoff.v3"
DEFERRED_SCHEMA = "hexalith.release-verification-handoff-deferred.v1"
PUBLICATION_STARTED_SCHEMA = "hexalith.publication-started.v1"
PUBLISHER_RESULT_SCHEMA = "hexalith.publisher-result.v1"
MANIFEST_V4_SCHEMA = "hexalith.release-evidence.v4"

HANDOFF_MEMBER_NAME = "release-verification-handoff.json"
CI_HANDOFF_MEMBER_NAME = "dependency-release-handoff.json"
DEFERRED_MEMBER_NAME = "release-verification-handoff.deferred.json"
PUBLICATION_STARTED_MEMBER_NAME = "publication-started.json"
PUBLISHER_RESULT_MEMBER_NAME = "publisher-result.json"
MANIFEST_PATH = "release-evidence.json"
PROVENANCE_ATTESTATION_PATH = "provenance-attestation.json"
FALLBACK_AUTH_PATH = "attestation-fallback-authorization.json"

RELEASE_MODE = "split-publication-v1"
DEFERRED_REASON = "ci-handoff-not-authenticated"

ROOT_REPOSITORY = dh.ROOT_REPOSITORY
CI_WORKFLOW_PATH = dh.CI_WORKFLOW_PATH
QUALITY_WORKFLOW_PATH = ".github/workflows/quality.yml"
RELEASE_WORKFLOW_PATH = dh.RELEASE_WORKFLOW_PATH
RELEASE_PUBLISH_WORKFLOW_PATH = ".github/workflows/release-publish.yml"
POST_RELEASE_WORKFLOW_PATH = ".github/workflows/release-evidence.yml"
INCIDENT_RECOVERY_WORKFLOW_PATH = ".github/workflows/release-incident-preservation.yml"

# AD-7 non-candidate governance archive ceilings.
MAX_ARCHIVE_BYTES = 16 * 1024 * 1024
MAX_ARCHIVE_MEMBERS = 16
MAX_ARCHIVE_UNCOMPRESSED_BYTES = 64 * 1024 * 1024
MAX_ARCHIVE_RATIO = 100
MAX_ARCHIVE_PATH_DEPTH = 8
MAX_ARCHIVE_PATH_BYTES = 240
CHUNK_SIZE = 64 * 1024

# AD-5 interoperable safe-integer bound (2^53 - 1).
MAX_SAFE_INTEGER = 9007199254740991
MAX_VERSION_COMPONENT = 2147483647
MAX_DEFERRED_ERROR_BYTES = 512

JOB_RESULT_STATES = frozenset({"success", "failure", "cancelled", "skipped"})
REPORTED_CONCLUSIONS = frozenset({"success", "failure", "cancelled"})
DIRECT_NEEDS_JOB_IDS = frozenset({
    "verify-source",
    "verify-release-policy",
    "build-publication-candidate",
    "release",
})
GITHUB_CONCLUSIONS = frozenset({
    "success",
    "failure",
    "cancelled",
    "action_required",
    "neutral",
    "skipped",
    "stale",
    "startup_failure",
    "timed_out",
})
PREPUBLICATION_DENIALS = frozenset({
    "builder-failed",
    "attestation-unavailable",
    "fallback-not-authorized",
    "manifest-invalid",
    "live-verification-failed",
    "classification-blocked",
})
PUBLISHER_PREPUBLICATION_DENIALS = PREPUBLICATION_DENIALS - {"builder-failed"}
ATTESTATION_STATUSES = frozenset({"attested", "approved-unsupported"})

# Pinned AD-15 Jobs API display names for release.yml + release-publish.yml.
JOB_VERIFY_SOURCE = "verify-source"
JOB_VERIFY_RELEASE_POLICY = "verify-release-policy"
JOB_BUILDER = "release / build-publication-candidate"
JOB_RELEASE_CALLER = "release"
JOB_PUBLISHER = "release / publish-publication-candidate"
JOB_EMIT_HANDOFF = "emit-verification-handoff"

KNOWN_RELEASE_API_JOBS = frozenset({
    JOB_VERIFY_SOURCE,
    JOB_VERIFY_RELEASE_POLICY,
    JOB_BUILDER,
    JOB_RELEASE_CALLER,
    JOB_PUBLISHER,
    JOB_EMIT_HANDOFF,
})

COMMIT_RE = re.compile(r"^[0-9a-f]{40}$")
SHA256_RE = re.compile(r"^[0-9a-f]{64}$")
IDENTITY_RE = re.compile(r"^github\.com/[a-z0-9._-]+/[a-z0-9._-]+$")
ASSET_RE = re.compile(r"^[A-Za-z0-9](?:[A-Za-z0-9._-]{0,126}[A-Za-z0-9])?$")
TIMESTAMP_RE = re.compile(r"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$")
VERSION_RE = re.compile(
    r"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)"
    r"(?:-([0-9a-z-]+(?:\.[0-9a-z-]+)*))?$"
)


class HandoffV3Error(dg.GraphError):
    """Raised on any fail-closed AD-5, AD-7, or AD-15 handoff v3 validation error."""


# ---------------------------------------------------------------------------
# AD-5 canonical JSON & primitive validators
# ---------------------------------------------------------------------------


def validate_ad5_domain(value: Any, context: str = "AD-5 value") -> None:
    """Enforce AD-5 JSON value domain: null, bool, safe int 0..2^53-1, str, list, dict."""
    pending: list[tuple[str, Any]] = [(context, value)]
    while pending:
        label, item = pending.pop()
        if item is None or type(item) is bool or type(item) is str:
            continue
        if type(item) is int:
            if not 0 <= item <= MAX_SAFE_INTEGER:
                raise HandoffV3Error(
                    f"{label}: integer {item} is outside AD-5 safe range 0..{MAX_SAFE_INTEGER}"
                )
            continue
        if isinstance(item, dict):
            for key, child in item.items():
                if type(key) is not str:
                    raise HandoffV3Error(f"{label}: object member names must be JSON strings")
                pending.append((f"{label}.{key}", child))
            continue
        if isinstance(item, list):
            for idx, child in enumerate(item):
                pending.append((f"{label}[{idx}]", child))
            continue
        raise HandoffV3Error(f"{label}: unsupported AD-5 value type {type(item).__name__}")


def canonical_bytes(value: Any, context: str = "AD-5 value") -> bytes:
    """Serialize an AD-5-validated value to canonical ASCII JSON with no BOM or trailing newline."""
    validate_ad5_domain(value, context)
    return dg.canonical_bytes(value)


def canonical_digest(value: Any, context: str = "AD-5 value") -> str:
    """Compute SHA-256 over the AD-5 canonical bytes of value."""
    return hashlib.sha256(canonical_bytes(value, context)).hexdigest()


def load_ad5_json(raw: bytes, context: str, *, require_canonical: bool = False) -> Any:
    """Decode UTF-8 JSON with BOM rejection, duplicate-key rejection, and AD-5 number checks."""
    if not isinstance(raw, (bytes, bytearray)):
        raise HandoffV3Error(f"{context}: expected raw JSON bytes")
    raw_bytes = bytes(raw)
    if raw_bytes.startswith(b"\xef\xbb\xbf"):
        raise HandoffV3Error(f"{context}: UTF-8 BOM is forbidden by AD-5")
    if require_canonical:
        if not raw_bytes.isascii():
            raise HandoffV3Error(f"{context}: AD-5 canonical JSON must be ASCII-only")
        if raw_bytes.endswith((b"\n", b"\r")):
            raise HandoffV3Error(f"{context}: AD-5 canonical JSON must not have a trailing newline")

    def _reject_duplicates(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
        result: dict[str, Any] = {}
        for key, item in pairs:
            if key in result:
                raise HandoffV3Error(f"{context}: duplicate JSON member {key!r}")
            result[key] = item
        return result

    def _reject_non_integer(token: str) -> Any:
        raise HandoffV3Error(f"{context}: non-integer or non-finite JSON number {token!r}")

    try:
        text = raw_bytes.decode("utf-8")
        parsed = json.loads(
            text,
            object_pairs_hook=_reject_duplicates,
            parse_float=_reject_non_integer,
            parse_constant=_reject_non_integer,
        )
    except HandoffV3Error:
        raise
    except (UnicodeError, json.JSONDecodeError, RecursionError) as exc:
        raise HandoffV3Error(f"{context}: malformed UTF-8 JSON") from exc

    validate_ad5_domain(parsed, context)
    if require_canonical and raw_bytes != canonical_bytes(parsed, context):
        raise HandoffV3Error(f"{context}: bytes are not AD-5 canonical JSON")
    return parsed


def require_closed(value: Any, members: set[str] | frozenset[str], context: str) -> dict[str, Any]:
    if not isinstance(value, dict) or set(value) != set(members):
        found = sorted(value) if isinstance(value, dict) else type(value).__name__
        raise HandoffV3Error(f"{context}: members must be exactly {sorted(members)}, found {found}")
    return value


def require_bool(value: Any, context: str) -> bool:
    if type(value) is not bool:
        raise HandoffV3Error(f"{context}: expected JSON boolean")
    return value


def require_int(value: Any, context: str, *, minimum: int = 0) -> int:
    if type(value) is not int or not minimum <= value <= MAX_SAFE_INTEGER:
        raise HandoffV3Error(
            f"{context}: expected safe JSON integer in {minimum}..{MAX_SAFE_INTEGER}"
        )
    return value


def require_commit(value: Any, context: str) -> str:
    if not isinstance(value, str) or COMMIT_RE.fullmatch(value) is None or value == "0" * 40:
        raise HandoffV3Error(f"{context}: expected nonzero lowercase 40-hex commit, got {value!r}")
    return value


_COMMIT_FIELD_NAMES = frozenset({
    "commit",
    "owner_commit",
    "candidate",
    "base",
    "merge_base",
    "head_sha",
    "builds_execution_sha",
})


def _require_nonzero_commits(value: Any, context: str) -> None:
    """Recursively verify every commit-shaped member in a parsed AD-5 structure is nonzero 40-hex."""
    pending: list[tuple[str, Any]] = [(context, value)]
    while pending:
        label, item = pending.pop()
        if isinstance(item, dict):
            for key, child in item.items():
                child_label = f"{label}.{key}"
                if key in _COMMIT_FIELD_NAMES and child is not None:
                    require_commit(child, child_label)
                elif isinstance(child, (dict, list)):
                    pending.append((child_label, child))
        elif isinstance(item, list):
            for idx, child in enumerate(item):
                if isinstance(child, (dict, list)):
                    pending.append((f"{label}[{idx}]", child))


def require_sha256(value: Any, context: str) -> str:
    if not isinstance(value, str) or SHA256_RE.fullmatch(value) is None:
        raise HandoffV3Error(f"{context}: expected lowercase 64-hex SHA-256, got {value!r}")
    return value


def require_identity(value: Any, context: str) -> str:
    if not isinstance(value, str) or IDENTITY_RE.fullmatch(value) is None:
        raise HandoffV3Error(f"{context}: expected normalized repository identity, got {value!r}")
    parts = value.split("/")
    for segment in parts[1:]:
        if segment in {".", ".."} or segment.startswith("-") or segment.endswith(".git"):
            raise HandoffV3Error(f"{context}: invalid repository identity segment {segment!r}")
    return value


def require_path(value: Any, context: str) -> str:
    if not isinstance(value, str) or not value or not value.isascii():
        raise HandoffV3Error(f"{context}: path must be nonempty ASCII")
    if len(value.encode("utf-8")) > MAX_ARCHIVE_PATH_BYTES:
        raise HandoffV3Error(f"{context}: path exceeds {MAX_ARCHIVE_PATH_BYTES} bytes")
    if "\\" in value or ":" in value or value.startswith("/"):
        raise HandoffV3Error(f"{context}: unsafe path {value!r}")
    if any(ord(ch) < 32 or ord(ch) == 127 for ch in value):
        raise HandoffV3Error(f"{context}: control characters in path {value!r}")
    segments = value.split("/")
    if len(segments) > MAX_ARCHIVE_PATH_DEPTH:
        raise HandoffV3Error(f"{context}: path depth exceeds {MAX_ARCHIVE_PATH_DEPTH} segments")
    for segment in segments:
        if segment in {"", ".", ".."} or segment.startswith("-"):
            raise HandoffV3Error(f"{context}: unsafe path segment {segment!r} in {value!r}")
    dg.normalize_path(value, context)
    return value


def require_timestamp(value: Any, context: str) -> datetime:
    if not isinstance(value, str) or TIMESTAMP_RE.fullmatch(value) is None:
        raise HandoffV3Error(
            f"{context}: timestamp must match YYYY-MM-DDTHH:MM:SSZ UTC format, got {value!r}"
        )
    try:
        parsed = datetime.strptime(value, "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=timezone.utc)
    except ValueError as exc:
        raise HandoffV3Error(f"{context}: invalid UTC timestamp {value!r}") from exc
    if parsed.strftime("%Y-%m-%dT%H:%M:%SZ") != value:
        raise HandoffV3Error(f"{context}: non-canonical UTC timestamp {value!r}")
    return parsed


def require_version(value: Any, context: str = "version") -> str:
    if not isinstance(value, str) or not value or len(value) > 128 or not value.isascii():
        raise HandoffV3Error(f"{context}: release version must be 1..128 ASCII bytes")
    match = VERSION_RE.fullmatch(value)
    if match is None or any(int(part) > MAX_VERSION_COMPONENT for part in match.groups()[:3]):
        raise HandoffV3Error(f"{context}: version is not in AD-19 canonical SemVer subset")
    prerelease = match.group(4)
    if prerelease is not None:
        for ident in prerelease.split("."):
            if ident.isdigit() and len(ident) > 1 and ident[0] == "0":
                raise HandoffV3Error(
                    f"{context}: numeric prerelease identifier cannot have leading zero: {ident!r}"
                )
    return value


def require_publish_gate_variable(value: Any, context: str = "publish_gate_variable") -> str | None:
    if value is None:
        return None
    if type(value) is not str or not value or not value.isascii():
        raise HandoffV3Error(
            f"{context}: must be a nonempty ASCII string or null (never a JSON boolean)"
        )
    return value


# ---------------------------------------------------------------------------
# Evaluator & projection validators (AD-12 / AD-13 / AD-14 / AD-15)
# ---------------------------------------------------------------------------


def _validate_source(value: Any, context: str, *, workflow: bool) -> dict[str, Any]:
    path_key = "workflow_path" if workflow else "path"
    source = require_closed(value, {"repository", path_key, "commit", "blob_sha256"}, context)
    require_identity(source["repository"], f"{context}.repository")
    require_path(source[path_key], f"{context}.{path_key}")
    require_commit(source["commit"], f"{context}.commit")
    require_sha256(source["blob_sha256"], f"{context}.blob_sha256")
    return source


def validate_evaluator(
    value: Any,
    context: str = "evaluator",
    *,
    allow_null_reusable: bool = False,
    require_null_reusable: bool = False,
) -> dict[str, Any]:
    """Validate an AD-13 4-member-caller wire evaluator with optional null reusable."""
    evaluator = require_closed(value, {"caller", "reusable", "actions", "definition_digest"}, context)
    _validate_source(evaluator["caller"], f"{context}.caller", workflow=True)
    reusable = evaluator["reusable"]
    if require_null_reusable:
        if reusable is not None:
            raise HandoffV3Error(f"{context}.reusable must be null")
    elif reusable is None:
        if not allow_null_reusable:
            raise HandoffV3Error(f"{context}.reusable must be an object")
    else:
        _validate_source(reusable, f"{context}.reusable", workflow=True)

    actions = evaluator["actions"]
    if not isinstance(actions, list):
        raise HandoffV3Error(f"{context}.actions must be an array")
    for idx, action in enumerate(actions):
        _validate_source(action, f"{context}.actions[{idx}]", workflow=False)
    sorted_actions = sorted(
        actions,
        key=lambda item: (item["repository"], item["path"], item["commit"], item["blob_sha256"]),
    )
    if actions != sorted_actions or len({canonical_bytes(item) for item in actions}) != len(actions):
        raise HandoffV3Error(f"{context}.actions must be ordinally sorted and unique")

    expected_digest = canonical_digest(
        {
            "caller": evaluator["caller"],
            "reusable": reusable,
            "actions": actions,
        },
        f"{context}.definition_digest",
    )
    require_sha256(evaluator["definition_digest"], f"{context}.definition_digest")
    if evaluator["definition_digest"] != expected_digest:
        raise HandoffV3Error(
            f"{context}.definition_digest mismatch: expected {expected_digest}"
        )
    return evaluator


def verify_evaluator_authorized(
    policy: dict[str, Any],
    stage: str,
    evaluator: dict[str, Any],
    *,
    candidate: str | None = None,
) -> dict[str, Any]:
    """Authorize a 4-member-caller wire evaluator against active policy rows (AD-12/AD-13)."""
    allow_null = stage in {"post_release", "incident_recovery"}
    validate_evaluator(
        evaluator,
        f"{stage} evaluator",
        allow_null_reusable=allow_null,
        require_null_reusable=allow_null,
    )
    if not isinstance(policy, dict) or not isinstance(policy.get("evaluator_authorizations"), dict):
        raise HandoffV3Error("policy.evaluator_authorizations is missing or malformed")
    rows = policy["evaluator_authorizations"].get(stage)
    if not isinstance(rows, list):
        raise HandoffV3Error(f"policy.evaluator_authorizations[{stage!r}] is missing or malformed")

    caller = evaluator["caller"]
    caller_proj = {
        "repository": caller["repository"],
        "workflow_path": caller["workflow_path"],
        "blob_sha256": caller["blob_sha256"],
    }
    reusable = evaluator["reusable"]
    is_same_repo_release = (
        stage == "release"
        and reusable is not None
        and reusable["repository"] == ROOT_REPOSITORY
        and reusable["workflow_path"] == RELEASE_PUBLISH_WORKFLOW_PATH
    )

    if candidate is not None:
        require_commit(candidate, "candidate")
        if caller["commit"] != candidate:
            raise HandoffV3Error(
                f"{stage} wire evaluator caller.commit must equal candidate"
            )
        if is_same_repo_release and reusable["commit"] != candidate:
            raise HandoffV3Error(
                "same-repository release wire evaluator reusable.commit must equal candidate"
            )

    matches: list[dict[str, Any]] = []
    for row in rows:
        if not isinstance(row, dict) or set(row) != {"stage", "caller", "reusable", "actions", "closure_digest"}:
            continue
        if row["stage"] != stage or row["caller"] != caller_proj or row["actions"] != evaluator["actions"]:
            continue
        expected_closure = canonical_digest(
            {
                "stage": row["stage"],
                "caller": row["caller"],
                "reusable": row["reusable"],
                "actions": row["actions"],
            },
            f"policy.{stage}.closure_digest",
        )
        if row["closure_digest"] != expected_closure:
            continue
        if is_same_repo_release:
            row_reusable = row["reusable"]
            if (
                isinstance(row_reusable, dict)
                and set(row_reusable) == {"repository", "workflow_path", "commit", "blob_sha256"}
                and row_reusable["repository"] == reusable["repository"]
                and row_reusable["workflow_path"] == reusable["workflow_path"]
                and row_reusable["blob_sha256"] == reusable["blob_sha256"]
            ):
                require_commit(row_reusable["commit"], "policy release row reusable.commit")
                matches.append(row)
        else:
            if row["reusable"] == reusable:
                matches.append(row)

    if len(matches) != 1:
        raise HandoffV3Error(
            f"{stage} evaluator must match exactly one active-policy authorization row; found {len(matches)}"
        )
    return matches[0]


def validate_policy_projection(value: Any) -> dict[str, Any]:
    projection = dh.validate_policy_projection(value)
    require_commit(projection["commit"], "dependency_policy.commit")
    return projection


def project_job_results_conclusion(job_results: dict[str, str]) -> str:
    """Deterministic AD-15 3-state projection over release.yml direct-needs job_results."""
    values = list(job_results.values())
    if any(state == "failure" for state in values):
        return "failure"
    if any(state == "cancelled" for state in values):
        return "cancelled"
    return "success"


def validate_release_run_coordinate(value: Any, context: str = "release_run") -> dict[str, Any]:
    """Validate the 4-member {repository, workflow_path, run_id, run_attempt} coordinate."""
    run = require_closed(value, {"repository", "workflow_path", "run_id", "run_attempt"}, context)
    if run["repository"] != ROOT_REPOSITORY or run["workflow_path"] != RELEASE_WORKFLOW_PATH:
        raise HandoffV3Error(f"{context}: repository/workflow_path must name FrontComposer release.yml")
    require_int(run["run_id"], f"{context}.run_id", minimum=1)
    require_int(run["run_attempt"], f"{context}.run_attempt", minimum=1)
    return run


def validate_handoff_release_run(value: Any, context: str = "release_run") -> dict[str, Any]:
    """Validate the 6-member AD-15 handoff/sentinel release_run object."""
    run = require_closed(
        value,
        {"repository", "workflow_path", "run_id", "run_attempt", "job_results", "conclusion"},
        context,
    )
    if run["repository"] != ROOT_REPOSITORY or run["workflow_path"] != RELEASE_WORKFLOW_PATH:
        raise HandoffV3Error(f"{context}: repository/workflow_path must name FrontComposer release.yml")
    require_int(run["run_id"], f"{context}.run_id", minimum=1)
    require_int(run["run_attempt"], f"{context}.run_attempt", minimum=1)
    job_results = require_closed(run["job_results"], DIRECT_NEEDS_JOB_IDS, f"{context}.job_results")
    for job_id, state in job_results.items():
        if not isinstance(state, str) or state not in JOB_RESULT_STATES:
            raise HandoffV3Error(
                f"{context}.job_results[{job_id!r}]: invalid state {state!r}"
            )
    expected_conclusion = project_job_results_conclusion(job_results)
    if not isinstance(run["conclusion"], str) or run["conclusion"] not in REPORTED_CONCLUSIONS:
        raise HandoffV3Error(f"{context}.conclusion: invalid 3-state projection {run['conclusion']!r}")
    if run["conclusion"] != expected_conclusion:
        raise HandoffV3Error(
            f"{context}.conclusion mismatch: expected {expected_conclusion!r}, got {run['conclusion']!r}"
        )
    return run


def validate_manifest_projection(value: Any, context: str = "manifest") -> dict[str, Any] | None:
    if value is None:
        return None
    manifest = require_closed(value, {"schema", "path", "sha256", "seal"}, context)
    if manifest["schema"] != MANIFEST_V4_SCHEMA:
        raise HandoffV3Error(f"{context}.schema must be {MANIFEST_V4_SCHEMA!r}")
    if manifest["path"] != MANIFEST_PATH:
        raise HandoffV3Error(f"{context}.path must be {MANIFEST_PATH!r}")
    require_sha256(manifest["sha256"], f"{context}.sha256")
    require_sha256(manifest["seal"], f"{context}.seal")
    return manifest


def validate_attestation_projection(value: Any, context: str = "attestation") -> dict[str, Any] | None:
    if value is None:
        return None
    att = require_closed(value, {"status", "bundle", "fallback"}, context)
    status = att["status"]
    if not isinstance(status, str) or status not in ATTESTATION_STATUSES:
        raise HandoffV3Error(f"{context}.status must be in {sorted(ATTESTATION_STATUSES)}")
    if status == "attested":
        if att["fallback"] is not None:
            raise HandoffV3Error(f"{context}.fallback must be null when status is 'attested'")
        bundle = require_closed(att["bundle"], {"path", "sha256"}, f"{context}.bundle")
        if bundle["path"] != PROVENANCE_ATTESTATION_PATH:
            raise HandoffV3Error(
                f"{context}.bundle.path must be {PROVENANCE_ATTESTATION_PATH!r}"
            )
        require_sha256(bundle["sha256"], f"{context}.bundle.sha256")
    else:
        if att["bundle"] is not None:
            raise HandoffV3Error(
                f"{context}.bundle must be null when status is 'approved-unsupported'"
            )
        fallback = require_closed(att["fallback"], {"path", "sha256"}, f"{context}.fallback")
        if fallback["path"] != FALLBACK_AUTH_PATH:
            raise HandoffV3Error(f"{context}.fallback.path must be {FALLBACK_AUTH_PATH!r}")
        require_sha256(fallback["sha256"], f"{context}.fallback.sha256")
    return att


def validate_assets_array(value: Any, context: str = "assets") -> list[dict[str, Any]]:
    if not isinstance(value, list):
        raise HandoffV3Error(f"{context}: must be an array")
    seen_lower: set[str] = set()
    names: list[str] = []
    for idx, item in enumerate(value):
        row = require_closed(item, {"name", "sha256", "size"}, f"{context}[{idx}]")
        name = row["name"]
        if not isinstance(name, str) or ASSET_RE.fullmatch(name) is None:
            raise HandoffV3Error(f"{context}[{idx}].name is invalid: {name!r}")
        lowered = name.lower()
        if lowered in seen_lower:
            raise HandoffV3Error(
                f"{context}[{idx}].name collides ASCII case-insensitively: {name!r}"
            )
        seen_lower.add(lowered)
        names.append(name)
        require_sha256(row["sha256"], f"{context}[{idx}].sha256")
        require_int(row["size"], f"{context}[{idx}].size", minimum=0)
    if names != sorted(names):
        raise HandoffV3Error(f"{context}: assets must be ordinally sorted by name")
    return value


# ---------------------------------------------------------------------------
# Publisher artifact validators (publication-started.v1, publisher-result.v1)
# ---------------------------------------------------------------------------


def validate_publication_started(
    value: Any,
    *,
    expected_release_run: dict[str, Any] | None = None,
    expected_candidate: str | None = None,
) -> dict[str, Any]:
    """Validate hexalith.publication-started.v1 (6 closed fields)."""
    validate_ad5_domain(value, "publication_started")
    doc = require_closed(
        value,
        {"schema", "release_run", "candidate", "version", "tag", "started_at"},
        "publication_started",
    )
    if doc["schema"] != PUBLICATION_STARTED_SCHEMA:
        raise HandoffV3Error(f"publication_started.schema must be {PUBLICATION_STARTED_SCHEMA!r}")
    run = validate_release_run_coordinate(doc["release_run"], "publication_started.release_run")
    candidate = require_commit(doc["candidate"], "publication_started.candidate")
    version = require_version(doc["version"], "publication_started.version")
    if doc["tag"] != "v" + version:
        raise HandoffV3Error("publication_started.tag must equal 'v' + version")
    require_timestamp(doc["started_at"], "publication_started.started_at")
    if expected_release_run is not None:
        exp_run = validate_release_run_coordinate(expected_release_run, "expected_release_run")
        if run != exp_run:
            raise HandoffV3Error("publication_started.release_run coordinate mismatch")
    if expected_candidate is not None:
        require_commit(expected_candidate, "expected_candidate")
        if candidate != expected_candidate:
            raise HandoffV3Error("publication_started.candidate mismatch")
    return doc


def validate_publisher_result(
    value: Any,
    *,
    expected_release_run: dict[str, Any] | None = None,
    expected_candidate: str | None = None,
    publisher_conclusion: str | None = None,
) -> dict[str, Any]:
    """Validate hexalith.publisher-result.v1 (10 closed fields) and publication_started semantics."""
    validate_ad5_domain(value, "publisher_result")
    doc = require_closed(
        value,
        {
            "schema",
            "release_run",
            "candidate",
            "prepublication_denial",
            "publication_started",
            "published",
            "github_release_id",
            "manifest",
            "attestation",
            "assets",
        },
        "publisher_result",
    )
    if doc["schema"] != PUBLISHER_RESULT_SCHEMA:
        raise HandoffV3Error(f"publisher_result.schema must be {PUBLISHER_RESULT_SCHEMA!r}")
    run = validate_release_run_coordinate(doc["release_run"], "publisher_result.release_run")
    candidate = require_commit(doc["candidate"], "publisher_result.candidate")

    denial = doc["prepublication_denial"]
    if denial is not None and (not isinstance(denial, str) or denial not in PREPUBLICATION_DENIALS):
        raise HandoffV3Error(f"publisher_result.prepublication_denial is invalid: {denial!r}")

    pub_started = require_bool(doc["publication_started"], "publisher_result.publication_started")
    published = require_bool(doc["published"], "publisher_result.published")
    gh_release_id = doc["github_release_id"]
    if gh_release_id is not None:
        require_int(gh_release_id, "publisher_result.github_release_id", minimum=1)
    manifest = validate_manifest_projection(doc["manifest"], "publisher_result.manifest")
    attestation = validate_attestation_projection(doc["attestation"], "publisher_result.attestation")
    assets = validate_assets_array(doc["assets"], "publisher_result.assets")

    if published and not pub_started:
        raise HandoffV3Error(
            "publisher_result: published=true requires publication_started=true"
        )
    if published and publisher_conclusion is not None and publisher_conclusion != "success":
        raise HandoffV3Error(
            "publisher_result: published=true requires publisher conclusion == 'success'"
        )
    if pub_started and denial is not None:
        raise HandoffV3Error(
            "publisher_result: prepublication_denial must be null when publication_started=true"
        )
    if not pub_started and gh_release_id is not None:
        raise HandoffV3Error(
            "publisher_result: github_release_id must be null when publication_started=false"
        )
    if published:
        if gh_release_id is None or manifest is None or attestation is None or not assets:
            raise HandoffV3Error(
                "publisher_result: published=true requires github_release_id, manifest, attestation, and non-empty assets"
            )
    else:
        if assets:
            raise HandoffV3Error("publisher_result: assets must be empty when published=false")

    if expected_release_run is not None:
        exp_run = validate_release_run_coordinate(expected_release_run, "expected_release_run")
        if run != exp_run:
            raise HandoffV3Error("publisher_result.release_run coordinate mismatch")
    if expected_candidate is not None:
        require_commit(expected_candidate, "expected_candidate")
        if candidate != expected_candidate:
            raise HandoffV3Error("publisher_result.candidate mismatch")
    return doc


# ---------------------------------------------------------------------------
# Deferred sentinel v1 & Handoff v3 validators
# ---------------------------------------------------------------------------


def _is_valid_commit(value: Any) -> bool:
    return isinstance(value, str) and COMMIT_RE.fullmatch(value) is not None and value != "0" * 40


def validate_deferred_sentinel(
    value: Any,
    *,
    expected_release_run: dict[str, Any] | None = None,
    expected_head_sha: str | None = None,
) -> dict[str, Any]:
    """Validate hexalith.release-verification-handoff-deferred.v1 (8 closed fields)."""
    validate_ad5_domain(value, "deferred_sentinel")
    doc = require_closed(
        value,
        {
            "schema",
            "release_run",
            "deferred",
            "reason",
            "candidate",
            "publish_gate_variable",
            "publication_started",
            "error",
        },
        "deferred_sentinel",
    )
    if doc["schema"] != DEFERRED_SCHEMA:
        raise HandoffV3Error(f"deferred_sentinel.schema must be {DEFERRED_SCHEMA!r}")
    run = validate_handoff_release_run(doc["release_run"], "deferred_sentinel.release_run")
    if require_bool(doc["deferred"], "deferred_sentinel.deferred") is not True:
        raise HandoffV3Error("deferred_sentinel.deferred must be literal true")
    if doc["reason"] != DEFERRED_REASON:
        raise HandoffV3Error(f"deferred_sentinel.reason must be {DEFERRED_REASON!r}")

    candidate = doc["candidate"]
    if candidate is not None:
        require_commit(candidate, "deferred_sentinel.candidate")

    require_publish_gate_variable(
        doc["publish_gate_variable"], "deferred_sentinel.publish_gate_variable"
    )
    if require_bool(doc["publication_started"], "deferred_sentinel.publication_started") is not False:
        raise HandoffV3Error("deferred_sentinel.publication_started must be literal false")

    err = doc["error"]
    if (
        type(err) is not str
        or not err
        or not err.strip()
        or not err.isascii()
        or len(err.encode("utf-8")) > MAX_DEFERRED_ERROR_BYTES
    ):
        raise HandoffV3Error(
            f"deferred_sentinel.error must be nonempty ASCII of at most {MAX_DEFERRED_ERROR_BYTES} bytes"
        )

    if run["job_results"]["verify-source"] == "success":
        raise HandoffV3Error(
            "deferred_sentinel cannot be emitted after verify-source succeeded"
        )
    if run["job_results"]["release"] != "skipped":
        raise HandoffV3Error(
            "deferred_sentinel requires release job_results['release'] == 'skipped'"
        )

    if expected_release_run is not None:
        exp = validate_release_run_coordinate(expected_release_run, "expected_release_run")
        if (
            run["repository"] != exp["repository"]
            or run["workflow_path"] != exp["workflow_path"]
            or run["run_id"] != exp["run_id"]
            or run["run_attempt"] != exp["run_attempt"]
        ):
            raise HandoffV3Error("deferred_sentinel.release_run coordinates mismatch")

    if expected_head_sha is not None:
        if _is_valid_commit(expected_head_sha):
            if candidate != expected_head_sha:
                raise HandoffV3Error(
                    "deferred_sentinel.candidate must match authenticated valid Release API head_sha (null rejected)"
                )
        else:
            if candidate is not None:
                raise HandoffV3Error(
                    "deferred_sentinel.candidate must be null when Release API head_sha is absent or malformed"
                )
    return doc


def validate_handoff_v3(
    value: Any,
    *,
    ci_handoff_raw: bytes | None = None,
    expected_release_run: dict[str, Any] | None = None,
    expected_ci_handoff_sha256: str | None = None,
    policy: dict[str, Any] | None = None,
    publisher_result: dict[str, Any] | None = None,
    allow_historical_builds_reusable: bool = False,
) -> dict[str, Any]:
    """Validate hexalith.release-verification-handoff.v3 (15 closed fields)."""
    validate_ad5_domain(value, "handoff_v3")
    doc = require_closed(
        value,
        {
            "schema",
            "release_run",
            "quality_run",
            "ci_handoff",
            "candidate",
            "dependency_policy",
            "publication_candidate",
            "publication_started_artifact",
            "publisher_evidence",
            "release",
            "prepublication_denial",
            "manifest",
            "attestation",
            "assets",
            "evaluator",
        },
        "handoff_v3",
    )
    if doc["schema"] != HANDOFF_V3_SCHEMA:
        raise HandoffV3Error(f"handoff_v3.schema must be {HANDOFF_V3_SCHEMA!r}")

    release_run = validate_handoff_release_run(doc["release_run"], "handoff_v3.release_run")
    run_id = release_run["run_id"]
    run_attempt = release_run["run_attempt"]
    job_results = release_run["job_results"]

    if expected_release_run is not None:
        exp = validate_release_run_coordinate(expected_release_run, "expected_release_run")
        if (
            release_run["repository"] != exp["repository"]
            or release_run["workflow_path"] != exp["workflow_path"]
            or run_id != exp["run_id"]
            or run_attempt != exp["run_attempt"]
        ):
            raise HandoffV3Error("handoff_v3.release_run coordinates mismatch")

    candidate = require_commit(doc["candidate"], "handoff_v3.candidate")

    quality_run = doc["quality_run"]
    if quality_run is not None:
        qrun = require_closed(
            quality_run,
            {
                "repository",
                "workflow_path",
                "run_id",
                "run_attempt",
                "event",
                "branch",
                "head_sha",
                "conclusion",
            },
            "handoff_v3.quality_run",
        )
        if qrun["repository"] != ROOT_REPOSITORY or qrun["workflow_path"] != QUALITY_WORKFLOW_PATH:
            raise HandoffV3Error("handoff_v3.quality_run repository/workflow_path mismatch")
        require_int(qrun["run_id"], "handoff_v3.quality_run.run_id", minimum=1)
        require_int(qrun["run_attempt"], "handoff_v3.quality_run.run_attempt", minimum=1)
        if qrun["event"] != "push" or qrun["branch"] != "main" or qrun["conclusion"] != "success":
            raise HandoffV3Error(
                "handoff_v3.quality_run must be a successful push run on main"
            )
        if require_commit(qrun["head_sha"], "handoff_v3.quality_run.head_sha") != candidate:
            raise HandoffV3Error("handoff_v3.quality_run.head_sha must equal candidate")

    ci_ref = require_closed(
        doc["ci_handoff"],
        {"repository", "workflow_path", "run_id", "run_attempt", "evidence_sha256"},
        "handoff_v3.ci_handoff",
    )
    if ci_ref["repository"] != ROOT_REPOSITORY or ci_ref["workflow_path"] != CI_WORKFLOW_PATH:
        raise HandoffV3Error("handoff_v3.ci_handoff repository/workflow_path mismatch")
    require_int(ci_ref["run_id"], "handoff_v3.ci_handoff.run_id", minimum=1)
    require_int(ci_ref["run_attempt"], "handoff_v3.ci_handoff.run_attempt", minimum=1)
    require_sha256(ci_ref["evidence_sha256"], "handoff_v3.ci_handoff.evidence_sha256")
    if expected_ci_handoff_sha256 is not None:
        require_sha256(expected_ci_handoff_sha256, "expected_ci_handoff_sha256")
        if ci_ref["evidence_sha256"] != expected_ci_handoff_sha256:
            raise HandoffV3Error("handoff_v3.ci_handoff.evidence_sha256 disagrees with independent CI digest")

    policy_proj = validate_policy_projection(doc["dependency_policy"])

    pub_cand = doc["publication_candidate"]
    builder_succeeded = job_results["build-publication-candidate"] == "success"
    if pub_cand is None:
        if builder_succeeded:
            raise HandoffV3Error(
                "handoff_v3.publication_candidate is required after builder success"
            )
    else:
        if not builder_succeeded:
            raise HandoffV3Error(
                "handoff_v3.publication_candidate must be null when builder did not succeed"
            )
        pc_obj = require_closed(
            pub_cand,
            {
                "artifact_name",
                "artifact_id",
                "run_id",
                "run_attempt",
                "archive_sha256",
                "descriptor_sha256",
            },
            "handoff_v3.publication_candidate",
        )
        require_int(pc_obj["artifact_id"], "handoff_v3.publication_candidate.artifact_id", minimum=1)
        if pc_obj["run_id"] != run_id or pc_obj["run_attempt"] != run_attempt:
            raise HandoffV3Error(
                "handoff_v3.publication_candidate run_id/run_attempt must match release_run"
            )
        expected_pc_name = f"publication-candidate-{run_id}-{run_attempt}"
        if pc_obj["artifact_name"] != expected_pc_name:
            raise HandoffV3Error(
                f"handoff_v3.publication_candidate.artifact_name must be {expected_pc_name!r}"
            )
        require_sha256(pc_obj["archive_sha256"], "handoff_v3.publication_candidate.archive_sha256")
        require_sha256(
            pc_obj["descriptor_sha256"], "handoff_v3.publication_candidate.descriptor_sha256"
        )

    pub_started_art = doc["publication_started_artifact"]
    if pub_started_art is not None:
        psa = require_closed(
            pub_started_art,
            {"artifact_name", "artifact_id", "archive_sha256"},
            "handoff_v3.publication_started_artifact",
        )
        expected_psa_name = f"publication-started-{run_id}-{run_attempt}"
        if psa["artifact_name"] != expected_psa_name:
            raise HandoffV3Error(
                f"handoff_v3.publication_started_artifact.artifact_name must be {expected_psa_name!r}"
            )
        require_int(
            psa["artifact_id"], "handoff_v3.publication_started_artifact.artifact_id", minimum=1
        )
        require_sha256(
            psa["archive_sha256"], "handoff_v3.publication_started_artifact.archive_sha256"
        )

    pub_ev = doc["publisher_evidence"]
    if pub_ev is not None:
        pe = require_closed(
            pub_ev,
            {
                "artifact_name",
                "artifact_id",
                "run_id",
                "run_attempt",
                "archive_sha256",
                "result_sha256",
            },
            "handoff_v3.publisher_evidence",
        )
        require_int(pe["artifact_id"], "handoff_v3.publisher_evidence.artifact_id", minimum=1)
        if pe["run_id"] != run_id or pe["run_attempt"] != run_attempt:
            raise HandoffV3Error(
                "handoff_v3.publisher_evidence run_id/run_attempt must match release_run"
            )
        expected_pe_name = f"release-publisher-evidence-{run_id}-{run_attempt}"
        if pe["artifact_name"] != expected_pe_name:
            raise HandoffV3Error(
                f"handoff_v3.publisher_evidence.artifact_name must be {expected_pe_name!r}"
            )
        require_sha256(pe["archive_sha256"], "handoff_v3.publisher_evidence.archive_sha256")
        require_sha256(pe["result_sha256"], "handoff_v3.publisher_evidence.result_sha256")

    rel = require_closed(
        doc["release"],
        {
            "mode",
            "version",
            "tag",
            "github_release_id",
            "publication_started",
            "published",
            "publish_gate_variable",
        },
        "handoff_v3.release",
    )
    if rel["mode"] != RELEASE_MODE:
        raise HandoffV3Error(f"handoff_v3.release.mode must be {RELEASE_MODE!r}")
    if rel["version"] is None:
        if rel["tag"] is not None:
            raise HandoffV3Error("handoff_v3.release.tag must be null when version is null")
    else:
        ver = require_version(rel["version"], "handoff_v3.release.version")
        if rel["tag"] != "v" + ver:
            raise HandoffV3Error("handoff_v3.release.tag must equal 'v' + version")
    if rel["github_release_id"] is not None:
        require_int(rel["github_release_id"], "handoff_v3.release.github_release_id", minimum=1)
    pub_started = require_bool(
        rel["publication_started"], "handoff_v3.release.publication_started"
    )
    published = require_bool(rel["published"], "handoff_v3.release.published")
    require_publish_gate_variable(
        rel["publish_gate_variable"], "handoff_v3.release.publish_gate_variable"
    )

    denial = doc["prepublication_denial"]
    if denial is not None and (not isinstance(denial, str) or denial not in PREPUBLICATION_DENIALS):
        raise HandoffV3Error(f"handoff_v3.prepublication_denial is invalid: {denial!r}")

    manifest = validate_manifest_projection(doc["manifest"], "handoff_v3.manifest")
    attestation = validate_attestation_projection(doc["attestation"], "handoff_v3.attestation")
    assets = validate_assets_array(doc["assets"], "handoff_v3.assets")

    # Cross-field publication_started / published / skipped-publisher invariants.
    publisher_skipped = job_results["release"] == "skipped"
    if publisher_skipped:
        if pub_started_art is not None or pub_ev is not None:
            raise HandoffV3Error(
                "handoff_v3: skipped publisher cannot carry publication_started_artifact or publisher_evidence"
            )
        if pub_started or published or rel["github_release_id"] is not None:
            raise HandoffV3Error(
                "handoff_v3: skipped publisher requires publication_started=false, published=false, github_release_id=null"
            )
    if (pub_started_art is not None) != pub_started:
        raise HandoffV3Error(
            "handoff_v3: publication_started_artifact presence must match release.publication_started"
        )
    if published:
        if not pub_started:
            raise HandoffV3Error(
                "handoff_v3: release.published=true requires release.publication_started=true"
            )
        if job_results["release"] != "success":
            raise HandoffV3Error(
                "handoff_v3: release.published=true requires job_results['release'] == 'success'"
            )
        if (
            rel["version"] is None
            or rel["tag"] is None
            or rel["github_release_id"] is None
            or manifest is None
            or attestation is None
            or not assets
        ):
            raise HandoffV3Error(
                "handoff_v3: published=true requires version, tag, github_release_id, manifest, attestation, and non-empty assets"
            )
    else:
        if assets:
            raise HandoffV3Error("handoff_v3: unpublished handoff must have empty assets")
        if not pub_started and rel["github_release_id"] is not None:
            raise HandoffV3Error(
                "handoff_v3: github_release_id must be null when publication_started=false"
            )
    if pub_started and denial is not None:
        raise HandoffV3Error(
            "handoff_v3: prepublication_denial must be null when publication_started=true"
        )
    if denial == "builder-failed":
        if job_results["build-publication-candidate"] != "failure" or not publisher_skipped:
            raise HandoffV3Error(
                "handoff_v3: prepublication_denial='builder-failed' requires builder failure and skipped publisher"
            )
    elif denial in PUBLISHER_PREPUBLICATION_DENIALS:
        if not builder_succeeded or job_results["release"] != "failure":
            raise HandoffV3Error(
                f"handoff_v3: prepublication_denial={denial!r} requires builder success and publisher failure"
            )

    evaluator = validate_evaluator(doc["evaluator"], "handoff_v3.evaluator")
    caller = evaluator["caller"]
    reusable = evaluator["reusable"]
    if (
        caller["repository"] != ROOT_REPOSITORY
        or caller["workflow_path"] != RELEASE_WORKFLOW_PATH
        or caller["commit"] != candidate
    ):
        raise HandoffV3Error(
            "handoff_v3.evaluator.caller must name FrontComposer release.yml at candidate"
        )
    if not allow_historical_builds_reusable:
        if (
            reusable["repository"] != ROOT_REPOSITORY
            or reusable["workflow_path"] != RELEASE_PUBLISH_WORKFLOW_PATH
            or reusable["commit"] != candidate
        ):
            raise HandoffV3Error(
                "handoff_v3.evaluator.reusable must name FrontComposer release-publish.yml at candidate"
            )

    if ci_handoff_raw is not None:
        ci_digest = hashlib.sha256(ci_handoff_raw).hexdigest()
        if ci_digest != ci_ref["evidence_sha256"]:
            raise HandoffV3Error(
                "handoff_v3: dependency-release-handoff.json raw SHA-256 differs from ci_handoff.evidence_sha256"
            )
        ci_obj = load_ad5_json(ci_handoff_raw, "dependency-release-handoff.json")
        ci_valid = dh.validate_ci_handoff(ci_obj)
        _require_nonzero_commits(ci_valid, "ci_handoff")
        validate_evaluator(ci_valid["evaluator"], "ci_handoff.evaluator")
        if ci_valid["run"]["candidate"] != candidate:
            raise HandoffV3Error("handoff_v3.candidate differs from authenticated CI handoff")
        if ci_valid["dependency_policy"] != policy_proj:
            raise HandoffV3Error("handoff_v3.dependency_policy differs from authenticated CI handoff")
        if (
            ci_valid["run"]["run_id"] != ci_ref["run_id"]
            or ci_valid["run"]["run_attempt"] != ci_ref["run_attempt"]
        ):
            raise HandoffV3Error("handoff_v3.ci_handoff run coordinates differ from CI handoff")
        if policy is not None:
            verify_evaluator_authorized(policy, "ci", ci_valid["evaluator"], candidate=candidate)

    if policy is not None:
        verify_evaluator_authorized(policy, "release", evaluator, candidate=candidate)

    if publisher_result is not None:
        pr_valid = validate_publisher_result(
            publisher_result,
            expected_release_run={
                "repository": release_run["repository"],
                "workflow_path": release_run["workflow_path"],
                "run_id": run_id,
                "run_attempt": run_attempt,
            },
            expected_candidate=candidate,
            publisher_conclusion=job_results["release"],
        )
        if (
            pr_valid["prepublication_denial"] != denial
            or pr_valid["publication_started"] != pub_started
            or pr_valid["published"] != published
            or pr_valid["github_release_id"] != rel["github_release_id"]
            or pr_valid["manifest"] != manifest
            or pr_valid["attestation"] != attestation
            or pr_valid["assets"] != assets
        ):
            raise HandoffV3Error("handoff_v3 disagrees with authenticated publisher-result.json")

    return doc


# ---------------------------------------------------------------------------
# AD-7 bounded streaming governance ZIP scanner & XOR archive validator
# ---------------------------------------------------------------------------


@dataclass(frozen=True)
class _ZipMember:
    name: str
    flags: int
    method: int
    crc: int
    compressed: int
    size: int
    offset: int
    zip64: bool


def _read_exact(source: BinaryIO, count: int) -> bytes:
    chunk = source.read(count)
    if len(chunk) != count:
        raise HandoffV3Error("truncated ZIP structure")
    return chunk


def _parse_zip64_extra(raw: bytes, fields: list[int]) -> list[int]:
    extras: dict[int, bytes] = {}
    cursor = 0
    while cursor < len(raw):
        if cursor + 4 > len(raw):
            raise HandoffV3Error("truncated ZIP extra field")
        kind, size = struct.unpack_from("<HH", raw, cursor)
        cursor += 4
        if kind in extras or cursor + size > len(raw):
            raise HandoffV3Error("duplicate or truncated ZIP extra field")
        extras[kind] = raw[cursor : cursor + size]
        cursor += size
    required = [
        idx for idx, val in enumerate(fields) if val == (0xFFFF if idx == 3 else 0xFFFFFFFF)
    ]
    payload = extras.get(1, b"")
    if len(payload) != sum(4 if idx == 3 else 8 for idx in required):
        raise HandoffV3Error("inconsistent ZIP64 extra fields")
    cursor = 0
    resolved = list(fields)
    for idx in required:
        width = 4 if idx == 3 else 8
        resolved[idx] = int.from_bytes(payload[cursor : cursor + width], "little")
        cursor += width
    return resolved


def _snapshot_archive(path: Path, target: BinaryIO) -> tuple[str, int]:
    digest = hashlib.sha256()
    size = 0
    parent_fd = os.open(path.parent, os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW)
    try:
        leaf_fd = os.open(path.name, os.O_RDONLY | os.O_NOFOLLOW | os.O_NONBLOCK, dir_fd=parent_fd)
    finally:
        os.close(parent_fd)
    try:
        st = os.fstat(leaf_fd)
        if not stat.S_ISREG(st.st_mode):
            os.close(leaf_fd)
            raise HandoffV3Error(f"governance archive is not a regular file: {path}")
        if st.st_size > MAX_ARCHIVE_BYTES:
            os.close(leaf_fd)
            raise HandoffV3Error(
                f"governance archive exceeds {MAX_ARCHIVE_BYTES} bytes (16 MiB)"
            )
        with os.fdopen(leaf_fd, "rb") as source:
            while True:
                chunk = source.read(min(CHUNK_SIZE, MAX_ARCHIVE_BYTES - size + 1))
                if not chunk:
                    break
                size += len(chunk)
                if size > MAX_ARCHIVE_BYTES:
                    raise HandoffV3Error(
                        f"governance archive exceeds {MAX_ARCHIVE_BYTES} bytes (16 MiB)"
                    )
                digest.update(chunk)
                target.write(chunk)
    except BaseException:
        raise
    target.seek(0)
    return digest.hexdigest(), size


def _scan_central_directory(source: BinaryIO, archive_size: int) -> tuple[list[_ZipMember], int]:
    source.seek(max(0, archive_size - 65557))
    tail = source.read()
    pos = tail.rfind(b"PK\x05\x06")
    if pos < 0 or pos + 22 > len(tail):
        raise HandoffV3Error("missing ZIP end-of-central-directory record")
    end_offset = archive_size - len(tail) + pos
    _, disk, cd_disk, disk_count, count, cd_size, cd_offset, comment_len = struct.unpack_from(
        "<4s4H2LH", tail, pos
    )
    if pos + 22 + comment_len != len(tail) or disk != 0 or cd_disk != 0 or disk_count != count:
        raise HandoffV3Error("inconsistent, trailing-byte, or multidisk ZIP EOCD record")

    central_end = end_offset
    if end_offset >= 20:
        source.seek(end_offset - 20)
        locator = _read_exact(source, 20)
    else:
        locator = b""
    if locator[:4] == b"PK\x06\x07":
        _, z_disk, z_offset, z_disks = struct.unpack("<4sLQL", locator)
        if z_disk != 0 or z_disks != 1 or z_offset + 56 != end_offset - 20:
            raise HandoffV3Error("inconsistent ZIP64 locator")
        source.seek(z_offset)
        z_rec = struct.unpack("<4sQ2H2L4Q", _read_exact(source, 56))
        (
            z_sig,
            z_rec_size,
            _,
            _,
            z_disk_no,
            z_cd_disk,
            z_disk_cnt,
            z_cnt,
            z_sz,
            z_start,
        ) = z_rec
        if z_sig != b"PK\x06\x06" or z_rec_size != 44 or z_disk_no or z_cd_disk or z_disk_cnt != z_cnt:
            raise HandoffV3Error("inconsistent ZIP64 EOCD record")
        for orig, actual, sentinel in (
            (count, z_cnt, 0xFFFF),
            (cd_size, z_sz, 0xFFFFFFFF),
            (cd_offset, z_start, 0xFFFFFFFF),
        ):
            if orig != sentinel and orig != actual:
                raise HandoffV3Error("ZIP64/EOCD count/size/offset disagreement")
        count, cd_size, cd_offset = z_cnt, z_sz, z_start
        central_end = z_offset
    elif count == 0xFFFF or cd_size == 0xFFFFFFFF or cd_offset == 0xFFFFFFFF:
        raise HandoffV3Error("missing ZIP64 EOCD record")

    # Reject dual EOCD records: any earlier PK\x05\x06 at/after central_end or any earlier
    # EOCD candidate whose declared comment length spans cleanly to EOF (wrapping the final EOCD).
    tail_base = archive_size - len(tail)
    search_end = pos
    while search_end > 0:
        alt = tail.rfind(b"PK\x05\x06", 0, search_end)
        if alt < 0:
            break
        alt_offset = tail_base + alt
        if alt_offset >= central_end:
            raise HandoffV3Error("dual ZIP EOCD record detected")
        if alt + 22 <= len(tail):
            alt_comment_len = struct.unpack_from("<H", tail, alt + 20)[0]
            if alt + 22 + alt_comment_len == len(tail):
                raise HandoffV3Error("dual ZIP EOCD record detected")
        search_end = alt

    if not 1 <= count <= MAX_ARCHIVE_MEMBERS:
        raise HandoffV3Error(
            f"governance archive member count {count} outside 1..{MAX_ARCHIVE_MEMBERS}"
        )
    if cd_offset < 0 or cd_offset + cd_size != central_end:
        raise HandoffV3Error("ZIP central directory overlaps records or has unreferenced gap")

    source.seek(cd_offset)
    members: list[_ZipMember] = []
    seen_names: set[str] = set()
    total_uncompressed = 0
    total_compressed = 0
    for _ in range(count):
        if source.tell() + 46 > central_end:
            raise HandoffV3Error("truncated ZIP central directory entry")
        row = struct.unpack("<4s6H3L5H2L", _read_exact(source, 46))
        (
            sig,
            _made,
            needed,
            flags,
            method,
            _mtime,
            _mdate,
            crc,
            compressed,
            expanded,
            name_len,
            extra_len,
            c_len,
            m_disk,
            _iattr,
            eattr,
            local_offset,
        ) = row
        if (
            sig != b"PK\x01\x02"
            or needed > 45
            or (flags & ~0x80E) != 0
            or method not in {0, 8}
            or (method == 0 and (flags & 6) != 0)
        ):
            raise HandoffV3Error("encrypted or unsupported ZIP member")
        if not 1 <= name_len <= MAX_ARCHIVE_PATH_BYTES or source.tell() + name_len + extra_len + c_len > central_end:
            raise HandoffV3Error("ZIP member name/metadata exceeds AD-7 bounds")
        try:
            name = require_path(_read_exact(source, name_len).decode("ascii"), "ZIP member path")
        except UnicodeError as exc:
            raise HandoffV3Error("ZIP member path must be ASCII") from exc
        raw_extra = _read_exact(source, extra_len)
        source.seek(c_len, 1)
        is_zip64 = expanded == 0xFFFFFFFF or compressed == 0xFFFFFFFF
        expanded, compressed, local_offset, m_disk = _parse_zip64_extra(
            raw_extra, [expanded, compressed, local_offset, m_disk]
        )
        mode = eattr >> 16
        if m_disk != 0 or (eattr & 0x10) != 0 or stat.S_IFMT(mode) not in {0, stat.S_IFREG}:
            raise HandoffV3Error(f"non-regular ZIP member forbidden: {name!r}")
        if name in seen_names:
            raise HandoffV3Error(f"duplicate ZIP member: {name!r}")
        seen_names.add(name)
        total_uncompressed += expanded
        total_compressed += compressed
        if (
            expanded > MAX_ARCHIVE_UNCOMPRESSED_BYTES
            or total_uncompressed > MAX_ARCHIVE_UNCOMPRESSED_BYTES
            or expanded > MAX_ARCHIVE_RATIO * max(compressed, 1)
            or local_offset >= cd_offset
            or compressed > archive_size
        ):
            raise HandoffV3Error(f"ZIP member exceeds AD-7 size/ratio/offset ceiling: {name!r}")
        members.append(_ZipMember(name, flags, method, crc, compressed, expanded, local_offset, is_zip64))

    if source.tell() != central_end:
        raise HandoffV3Error("ZIP central directory size mismatch")
    if total_uncompressed > MAX_ARCHIVE_RATIO * max(total_compressed, 1):
        raise HandoffV3Error("ZIP aggregate compression ratio exceeds 100:1")

    # Reject file/directory path collisions across members.
    for path in seen_names:
        parts = path.split("/")
        if any("/".join(parts[:i]) in seen_names for i in range(1, len(parts))):
            raise HandoffV3Error(f"ZIP member path collision: {path!r}")

    ordered = sorted(members, key=lambda item: item.offset)
    if ordered[0].offset != 0:
        raise HandoffV3Error("undeclared prepended polyglot bytes before first ZIP member")
    return ordered, cd_offset


def _stream_zip_member(
    source: BinaryIO,
    member: _ZipMember,
    boundary: int,
    *,
    capture: bool,
) -> tuple[str, int, bytes | None]:
    source.seek(member.offset)
    row = struct.unpack("<4s5H3L2H", _read_exact(source, 30))
    sig, needed, flags, method, _mt, _md, crc, compressed, expanded, name_len, extra_len = row
    if sig != b"PK\x03\x04" or needed > 45 or flags != member.flags or method != member.method:
        raise HandoffV3Error(f"local/central ZIP header mismatch: {member.name!r}")
    if name_len != len(member.name) or source.tell() + name_len + extra_len > boundary:
        raise HandoffV3Error(f"local ZIP header overlaps another record: {member.name!r}")
    if _read_exact(source, name_len) != member.name.encode("ascii"):
        raise HandoffV3Error(f"local/central ZIP filename mismatch: {member.name!r}")
    local_zip64 = expanded == 0xFFFFFFFF or compressed == 0xFFFFFFFF
    expanded, compressed = _parse_zip64_extra(_read_exact(source, extra_len), [expanded, compressed])
    if flags & 8:
        if (
            crc not in {0, member.crc}
            or expanded not in {0, member.size}
            or compressed not in {0, member.compressed}
        ):
            raise HandoffV3Error("ZIP data-descriptor local header values disagree with central directory")
    elif (crc, compressed, expanded) != (member.crc, member.compressed, member.size):
        raise HandoffV3Error(f"local/central ZIP CRC/size mismatch: {member.name!r}")
    if source.tell() + member.compressed > boundary:
        raise HandoffV3Error(f"ZIP member compressed stream overlaps next record: {member.name!r}")

    digest = hashlib.sha256()
    actual_crc = 0
    actual_size = 0
    chunks: list[bytes] = []
    inflater = zlib.decompressobj(-15) if method == 8 else None

    def _accept(data: bytes) -> None:
        nonlocal actual_crc, actual_size
        actual_size += len(data)
        if actual_size > member.size or actual_size > MAX_ARCHIVE_UNCOMPRESSED_BYTES:
            raise HandoffV3Error(f"streamed ZIP member exceeds declared/AD-7 size: {member.name!r}")
        digest.update(data)
        actual_crc = zlib.crc32(data, actual_crc)
        if capture:
            chunks.append(data)

    remaining = member.compressed
    while remaining:
        raw = _read_exact(source, min(CHUNK_SIZE, remaining))
        remaining -= len(raw)
        if inflater is None:
            _accept(raw)
        else:
            while raw:
                try:
                    _accept(inflater.decompress(raw, CHUNK_SIZE))
                except zlib.error as exc:
                    raise HandoffV3Error(f"invalid ZIP deflate stream: {member.name!r}") from exc
                raw = inflater.unconsumed_tail
                if inflater.unused_data:
                    raise HandoffV3Error(f"trailing unused data in deflate stream: {member.name!r}")

    if inflater is not None and not inflater.eof:
        raise HandoffV3Error(f"truncated ZIP deflate stream: {member.name!r}")
    if (actual_size, actual_crc) != (member.size, member.crc):
        raise HandoffV3Error(f"streamed ZIP CRC/size mismatch: {member.name!r}")

    if flags & 8:
        first = _read_exact(source, 4)
        if first == b"PK\x07\x08":
            first = _read_exact(source, 4)
        desc_crc = int.from_bytes(first, "little")
        width = 8 if member.zip64 or local_zip64 else 4
        desc_comp = int.from_bytes(_read_exact(source, width), "little")
        desc_size = int.from_bytes(_read_exact(source, width), "little")
        if (desc_crc, desc_comp, desc_size) != (member.crc, member.compressed, member.size):
            raise HandoffV3Error(f"ZIP data descriptor disagrees with streamed data: {member.name!r}")

    if source.tell() != boundary:
        raise HandoffV3Error(f"unreferenced inter-entry bytes after ZIP member: {member.name!r}")
    return digest.hexdigest(), actual_size, (b"".join(chunks) if capture else None)


def read_governance_archive(
    archive: Path,
    *,
    expected_archive_sha256: str | None = None,
    capture_members: set[str] | frozenset[str] | None = None,
) -> tuple[str, dict[str, tuple[str, int, bytes | None]]]:
    """Authenticate a bounded AD-7 governance ZIP and return (archive_sha256, member_map)."""
    if expected_archive_sha256 is not None:
        require_sha256(expected_archive_sha256, "expected_archive_sha256")
    with tempfile.TemporaryFile() as snapshot:
        archive_sha256, archive_size = _snapshot_archive(archive, snapshot)
        if expected_archive_sha256 is not None and archive_sha256 != expected_archive_sha256:
            raise HandoffV3Error(
                f"governance archive SHA-256 mismatch: expected {expected_archive_sha256}, got {archive_sha256}"
            )
        members, central_offset = _scan_central_directory(snapshot, archive_size)
        bounds = [item.offset for item in members[1:]] + [central_offset]
        result: dict[str, tuple[str, int, bytes | None]] = {}
        for member, boundary in zip(members, bounds):
            should_capture = capture_members is None or member.name in capture_members
            result[member.name] = _stream_zip_member(
                snapshot, member, boundary, capture=should_capture
            )
    return archive_sha256, result


def validate_handoff_archive(
    archive: Path,
    *,
    artifact_name: str | None = None,
    expected_archive_sha256: str | None = None,
    expected_release_run: dict[str, Any] | None = None,
    expected_head_sha: str | None = None,
    expected_ci_handoff_sha256: str | None = None,
    policy: dict[str, Any] | None = None,
    publisher_result: dict[str, Any] | None = None,
) -> dict[str, Any]:
    """Validate a release-verification-handoff-<run_id>-<run_attempt> ZIP with strict XOR."""
    if expected_release_run is not None:
        exp_run = validate_release_run_coordinate(expected_release_run, "expected_release_run")
        expected_name = f"release-verification-handoff-{exp_run['run_id']}-{exp_run['run_attempt']}"
        if artifact_name is not None and artifact_name != expected_name:
            raise HandoffV3Error(
                f"handoff artifact_name must be {expected_name!r}, got {artifact_name!r}"
            )
    elif artifact_name is not None:
        if re.fullmatch(r"release-verification-handoff-[1-9][0-9]*-[1-9][0-9]*", artifact_name) is None:
            raise HandoffV3Error(f"invalid run-bound handoff artifact name: {artifact_name!r}")

    normative = {HANDOFF_MEMBER_NAME, CI_HANDOFF_MEMBER_NAME, DEFERRED_MEMBER_NAME}
    archive_sha256, members = read_governance_archive(
        archive,
        expected_archive_sha256=expected_archive_sha256,
        capture_members=normative,
    )

    has_v3 = HANDOFF_MEMBER_NAME in members
    has_ci = CI_HANDOFF_MEMBER_NAME in members
    has_deferred = DEFERRED_MEMBER_NAME in members

    if has_deferred and (has_v3 or has_ci):
        raise HandoffV3Error(
            "handoff archive XOR violation: deferred sentinel cannot coexist with v3 or CI handoff"
        )
    if has_v3 and not has_ci:
        raise HandoffV3Error(
            "handoff archive XOR violation: v3 handoff requires byte-exact dependency-release-handoff.json"
        )
    if has_ci and not has_v3:
        raise HandoffV3Error(
            "handoff archive XOR violation: dependency-release-handoff.json requires release-verification-handoff.json"
        )
    if not has_v3 and not has_deferred:
        raise HandoffV3Error(
            "handoff archive XOR violation: archive contains neither v3 handoff nor deferred sentinel"
        )

    if has_v3:
        handoff_sha, _, handoff_raw = members[HANDOFF_MEMBER_NAME]
        ci_sha, _, ci_raw = members[CI_HANDOFF_MEMBER_NAME]
        assert handoff_raw is not None and ci_raw is not None
        parsed_handoff = load_ad5_json(handoff_raw, HANDOFF_MEMBER_NAME)
        handoff = validate_handoff_v3(
            parsed_handoff,
            ci_handoff_raw=ci_raw,
            expected_release_run=expected_release_run,
            expected_ci_handoff_sha256=expected_ci_handoff_sha256,
            policy=policy,
            publisher_result=publisher_result,
        )
        if expected_head_sha is not None:
            exp_sha = require_commit(expected_head_sha, "expected_head_sha")
            if handoff["candidate"] != exp_sha:
                raise HandoffV3Error(
                    "handoff_v3.candidate disagrees with authenticated Release API head_sha"
                )
        if artifact_name is not None:
            r = handoff["release_run"]
            if artifact_name != f"release-verification-handoff-{r['run_id']}-{r['run_attempt']}":
                raise HandoffV3Error("handoff archive name disagrees with handoff release_run")
        return {
            "kind": "v3",
            "schema": HANDOFF_V3_SCHEMA,
            "archive_sha256": archive_sha256,
            "handoff_sha256": handoff_sha,
            "ci_handoff_sha256": ci_sha,
            "canonical_digest": canonical_digest(handoff, "handoff_v3"),
            "handoff": handoff,
        }

    sentinel_sha, _, sentinel_raw = members[DEFERRED_MEMBER_NAME]
    assert sentinel_raw is not None
    parsed_sentinel = load_ad5_json(sentinel_raw, DEFERRED_MEMBER_NAME)
    sentinel = validate_deferred_sentinel(
        parsed_sentinel,
        expected_release_run=expected_release_run,
        expected_head_sha=expected_head_sha,
    )
    if artifact_name is not None:
        r = sentinel["release_run"]
        if artifact_name != f"release-verification-handoff-{r['run_id']}-{r['run_attempt']}":
            raise HandoffV3Error("handoff archive name disagrees with deferred sentinel release_run")
    return {
        "kind": "deferred",
        "schema": DEFERRED_SCHEMA,
        "archive_sha256": archive_sha256,
        "sentinel_sha256": sentinel_sha,
        "canonical_digest": canonical_digest(sentinel, "deferred_sentinel"),
        "sentinel": sentinel,
    }


def validate_publication_started_archive(
    archive: Path,
    *,
    expected_archive_sha256: str | None = None,
    expected_release_run: dict[str, Any] | None = None,
    expected_candidate: str | None = None,
) -> dict[str, Any]:
    """Validate a publication-started-<run_id>-<run_attempt> governance archive."""
    archive_sha256, members = read_governance_archive(
        archive,
        expected_archive_sha256=expected_archive_sha256,
        capture_members={PUBLICATION_STARTED_MEMBER_NAME},
    )
    if PUBLICATION_STARTED_MEMBER_NAME not in members:
        raise HandoffV3Error(
            f"publication-started archive missing {PUBLICATION_STARTED_MEMBER_NAME!r}"
        )
    member_sha, _, raw = members[PUBLICATION_STARTED_MEMBER_NAME]
    assert raw is not None
    doc = validate_publication_started(
        load_ad5_json(raw, PUBLICATION_STARTED_MEMBER_NAME),
        expected_release_run=expected_release_run,
        expected_candidate=expected_candidate,
    )
    return {
        "schema": PUBLICATION_STARTED_SCHEMA,
        "archive_sha256": archive_sha256,
        "member_sha256": member_sha,
        "canonical_digest": canonical_digest(doc, "publication_started"),
        "publication_started": doc,
    }


def validate_publisher_evidence_archive(
    archive: Path,
    *,
    expected_archive_sha256: str | None = None,
    expected_release_run: dict[str, Any] | None = None,
    expected_candidate: str | None = None,
    publisher_conclusion: str | None = None,
) -> dict[str, Any]:
    """Validate a release-publisher-evidence-<run_id>-<run_attempt> governance archive."""
    capture = {
        PUBLISHER_RESULT_MEMBER_NAME,
        MANIFEST_PATH,
        PROVENANCE_ATTESTATION_PATH,
        FALLBACK_AUTH_PATH,
    }
    archive_sha256, members = read_governance_archive(
        archive,
        expected_archive_sha256=expected_archive_sha256,
        capture_members=capture,
    )
    if PUBLISHER_RESULT_MEMBER_NAME not in members:
        raise HandoffV3Error(
            f"publisher-evidence archive missing {PUBLISHER_RESULT_MEMBER_NAME!r}"
        )
    result_sha, _, result_raw = members[PUBLISHER_RESULT_MEMBER_NAME]
    assert result_raw is not None
    doc = validate_publisher_result(
        load_ad5_json(result_raw, PUBLISHER_RESULT_MEMBER_NAME),
        expected_release_run=expected_release_run,
        expected_candidate=expected_candidate,
        publisher_conclusion=publisher_conclusion,
    )
    if doc["manifest"] is not None:
        if MANIFEST_PATH not in members:
            raise HandoffV3Error("publisher-evidence archive missing declared release-evidence.json")
        if members[MANIFEST_PATH][0] != doc["manifest"]["sha256"]:
            raise HandoffV3Error("publisher-evidence archive release-evidence.json SHA-256 mismatch")
    if doc["attestation"] is not None:
        att = doc["attestation"]
        if att["status"] == "attested":
            if PROVENANCE_ATTESTATION_PATH not in members:
                raise HandoffV3Error(
                    "publisher-evidence archive missing declared provenance-attestation.json"
                )
            if members[PROVENANCE_ATTESTATION_PATH][0] != att["bundle"]["sha256"]:
                raise HandoffV3Error(
                    "publisher-evidence archive provenance-attestation.json SHA-256 mismatch"
                )
        else:
            if FALLBACK_AUTH_PATH not in members:
                raise HandoffV3Error(
                    "publisher-evidence archive missing declared attestation-fallback-authorization.json"
                )
            if members[FALLBACK_AUTH_PATH][0] != att["fallback"]["sha256"]:
                raise HandoffV3Error(
                    "publisher-evidence archive attestation-fallback-authorization.json SHA-256 mismatch"
                )
    return {
        "schema": PUBLISHER_RESULT_SCHEMA,
        "archive_sha256": archive_sha256,
        "result_sha256": result_sha,
        "canonical_digest": canonical_digest(doc, "publisher_result"),
        "publisher_result": doc,
    }


# ---------------------------------------------------------------------------
# Run-scoped artifact anti-squatting & Jobs API skipped-publisher topology
# ---------------------------------------------------------------------------


def allowed_release_artifact_names(run_id: int, run_attempt: int) -> dict[str, str]:
    """Return closed map of allowed Release artifact names -> producing Jobs API job name."""
    require_int(run_id, "run_id", minimum=1)
    require_int(run_attempt, "run_attempt", minimum=1)
    suffix = f"{run_id}-{run_attempt}"
    return {
        f"publication-candidate-{suffix}": JOB_BUILDER,
        f"publication-started-{suffix}": JOB_PUBLISHER,
        f"release-publisher-evidence-{suffix}": JOB_PUBLISHER,
        f"release-verification-handoff-{suffix}": JOB_EMIT_HANDOFF,
    }


def validate_pre_upload_artifacts(
    artifacts: list[dict[str, Any]],
    *,
    run_id: int,
    run_attempt: int,
    stage: str,
) -> None:
    """Fail closed if target or unexpected run artifacts already exist before upload (AD-15)."""
    if stage not in {"publisher", "emit-handoff"}:
        raise HandoffV3Error(f"unknown pre-upload stage: {stage!r}")
    if not isinstance(artifacts, list):
        raise HandoffV3Error("artifacts API list must be an array")
    allowed = allowed_release_artifact_names(run_id, run_attempt)
    suffix = f"{run_id}-{run_attempt}"
    if stage == "publisher":
        permitted_existing = {f"publication-candidate-{suffix}"}
    else:
        permitted_existing = {
            f"publication-candidate-{suffix}",
            f"publication-started-{suffix}",
            f"release-publisher-evidence-{suffix}",
        }
    seen: set[str] = set()
    for idx, item in enumerate(artifacts):
        if not isinstance(item, dict) or not isinstance(item.get("name"), str):
            raise HandoffV3Error(f"artifacts[{idx}] is malformed")
        name = item["name"]
        if name in seen:
            raise HandoffV3Error(f"duplicate run artifact name detected: {name!r}")
        seen.add(name)
        if name not in allowed or name not in permitted_existing:
            raise HandoffV3Error(
                f"pre-upload squatting defense triggered for stage={stage!r}: unexpected existing artifact {name!r}"
            )


def validate_run_artifacts(
    artifacts: list[dict[str, Any]],
    *,
    run_id: int,
    run_attempt: int,
    job_started_at: dict[str, str],
    emit_handoff_conclusion: str | None = None,
    publisher_upload_steps: dict[str, str] | None = None,
) -> dict[str, dict[str, Any]]:
    """Post-release anti-squatting validation of a Release run's full artifact list (AD-15)."""
    if not isinstance(artifacts, list):
        raise HandoffV3Error("artifacts API list must be an array")
    if emit_handoff_conclusion is not None and emit_handoff_conclusion != "success":
        raise HandoffV3Error(
            f"emit-verification-handoff must conclude 'success', got {emit_handoff_conclusion!r}"
        )
    allowed = allowed_release_artifact_names(run_id, run_attempt)
    by_name: dict[str, dict[str, Any]] = {}
    for idx, item in enumerate(artifacts):
        if not isinstance(item, dict):
            raise HandoffV3Error(f"artifacts[{idx}] must be an object")
        name = item.get("name")
        if not isinstance(name, str) or not name:
            raise HandoffV3Error(f"artifacts[{idx}].name is missing or malformed")
        if name in by_name:
            raise HandoffV3Error(f"duplicate run artifact name: {name!r}")
        if name not in allowed:
            raise HandoffV3Error(f"unexpected run artifact outside closed AD-15 set: {name!r}")
        created_raw = item.get("created_at")
        created_dt = require_timestamp(created_raw, f"artifacts[{idx}].created_at")
        producing_job = allowed[name]
        started_raw = job_started_at.get(producing_job)
        if started_raw is None:
            raise HandoffV3Error(
                f"missing producing job started_at for artifact {name!r} ({producing_job!r})"
            )
        started_dt = require_timestamp(started_raw, f"job_started_at[{producing_job!r}]")
        if created_dt < started_dt:
            raise HandoffV3Error(
                f"pre-squatted artifact {name!r}: created_at {created_raw} < {producing_job}.started_at {started_raw}"
            )
        by_name[name] = item

    if publisher_upload_steps is not None:
        suffix = f"{run_id}-{run_attempt}"
        for art_prefix in ("publication-started", "release-publisher-evidence"):
            art_name = f"{art_prefix}-{suffix}"
            if art_name in by_name:
                step_state = publisher_upload_steps.get(art_prefix)
                if step_state != "success":
                    raise HandoffV3Error(
                        f"publisher artifact upload step for {art_name!r} did not conclude 'success'"
                    )
    return by_name


@dataclass(frozen=True)
class JobTopologyResult:
    verify_source_conclusion: str
    verify_release_policy_conclusion: str | None
    builder_conclusion: str | None
    publisher_conclusion: str
    publisher_verified_skipped: bool
    publisher_skip_shape: str | None
    emit_handoff_conclusion: str
    job_started_at: dict[str, str]


def validate_release_job_topology(
    jobs: list[Any],
    *,
    handoff_job_results: dict[str, str] | None = None,
    off_main_deferred: bool = False,
) -> JobTopologyResult:
    """Validate Release Jobs API topology and all three AD-15 verified skipped-publisher shapes."""
    if not isinstance(jobs, list):
        raise HandoffV3Error("Release Jobs API payload must be a list")

    by_name: dict[str, dict[str, Any]] = {}
    job_started_at: dict[str, str] = {}
    for idx, job in enumerate(jobs):
        if not isinstance(job, dict):
            raise HandoffV3Error(f"jobs[{idx}] must be an object")
        if job.get("status") != "completed":
            raise HandoffV3Error(f"jobs[{idx}] is not completed")
        name = job.get("name")
        conclusion = job.get("conclusion")
        if not isinstance(name, str) or not name:
            raise HandoffV3Error(f"jobs[{idx}].name is missing or malformed")
        if not isinstance(conclusion, str) or conclusion not in GITHUB_CONCLUSIONS:
            raise HandoffV3Error(f"jobs[{idx}].conclusion is invalid: {conclusion!r}")
        if name in by_name:
            raise HandoffV3Error(f"duplicate Jobs API entry for {name!r}")
        if not off_main_deferred and name not in KNOWN_RELEASE_API_JOBS:
            raise HandoffV3Error(f"unknown or extra job in Release topology: {name!r}")
        by_name[name] = job
        if job.get("started_at") is not None:
            require_timestamp(job["started_at"], f"jobs[{idx}].started_at")
            job_started_at[name] = job["started_at"]

    if off_main_deferred:
        # Off-main deferred dispatch: verify zero publication-capable jobs ran and
        # aggregate 3-state conclusion agrees with completed jobs.
        for name, job in by_name.items():
            if name in {JOB_PUBLISHER, JOB_RELEASE_CALLER} and job["conclusion"] != "skipped":
                raise HandoffV3Error(
                    f"off-main deferred run executed publication-capable job {name!r}"
                )
            if "publish" in name.lower() and job["conclusion"] != "skipped":
                raise HandoffV3Error(
                    f"off-main deferred run executed publication-capable job {name!r}"
                )
        emit_job = by_name.get(JOB_EMIT_HANDOFF)
        if emit_job is None or emit_job["conclusion"] != "success":
            raise HandoffV3Error("off-main deferred run requires successful emit-verification-handoff")
        if handoff_job_results is not None:
            non_emit_conclusions = [
                job["conclusion"]
                for name, job in by_name.items()
                if name != JOB_EMIT_HANDOFF
            ]
            if any(
                c in {"failure", "timed_out", "startup_failure", "action_required", "stale"}
                for c in non_emit_conclusions
            ):
                api_agg = "failure"
            elif any(c == "cancelled" for c in non_emit_conclusions):
                api_agg = "cancelled"
            else:
                api_agg = "success"
            expected_agg = project_job_results_conclusion(handoff_job_results)
            if api_agg != expected_agg:
                raise HandoffV3Error(
                    f"off-main deferred aggregate job conclusion {api_agg!r} disagrees with handoff conclusion {expected_agg!r}"
                )
        vs_conc = by_name[JOB_VERIFY_SOURCE]["conclusion"] if JOB_VERIFY_SOURCE in by_name else "failure"
        return JobTopologyResult(
            verify_source_conclusion=vs_conc,
            verify_release_policy_conclusion=(
                by_name[JOB_VERIFY_RELEASE_POLICY]["conclusion"]
                if JOB_VERIFY_RELEASE_POLICY in by_name
                else "skipped"
            ),
            builder_conclusion=(
                by_name[JOB_BUILDER]["conclusion"] if JOB_BUILDER in by_name else "skipped"
            ),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            publisher_skip_shape="omitted-skipped",
            emit_handoff_conclusion=emit_job["conclusion"],
            job_started_at=job_started_at,
        )

    if JOB_VERIFY_SOURCE not in by_name:
        raise HandoffV3Error(f"Release job topology missing {JOB_VERIFY_SOURCE!r}")
    if JOB_EMIT_HANDOFF not in by_name:
        raise HandoffV3Error(f"Release job topology missing {JOB_EMIT_HANDOFF!r}")

    has_caller = JOB_RELEASE_CALLER in by_name
    has_inner = JOB_PUBLISHER in by_name
    if has_caller and has_inner:
        raise HandoffV3Error(
            "duplicate publisher role: both 'release' and 'release / publish-publication-candidate' present"
        )

    handoff_release_state = (
        handoff_job_results.get("release") if isinstance(handoff_job_results, dict) else None
    )

    if has_inner:
        pub_conc = by_name[JOB_PUBLISHER]["conclusion"]
        if pub_conc == "skipped":
            pub_skipped = True
            skip_shape: str | None = "inner-skipped"
        else:
            pub_skipped = False
            skip_shape = None
    elif has_caller:
        caller_conc = by_name[JOB_RELEASE_CALLER]["conclusion"]
        if caller_conc != "skipped":
            raise HandoffV3Error(
                f"caller-level 'release' job without inner publisher must be 'skipped', got {caller_conc!r}"
            )
        pub_conc = "skipped"
        pub_skipped = True
        skip_shape = "caller-skipped"
    else:
        # Shape (iii): both omitted while handoff/sentinel job_results["release"] == "skipped".
        if handoff_release_state != "skipped":
            raise HandoffV3Error(
                "Release job topology missing publisher role without verified handoff release=='skipped'"
            )
        pub_conc = "skipped"
        pub_skipped = True
        skip_shape = "omitted-skipped"

    vs_conc = by_name[JOB_VERIFY_SOURCE]["conclusion"]
    vrp_conc = (
        by_name[JOB_VERIFY_RELEASE_POLICY]["conclusion"]
        if JOB_VERIFY_RELEASE_POLICY in by_name
        else None
    )
    builder_conc = by_name[JOB_BUILDER]["conclusion"] if JOB_BUILDER in by_name else None
    emit_conc = by_name[JOB_EMIT_HANDOFF]["conclusion"]

    # Require builder presence when verify-source and verify-release-policy succeeded.
    if builder_conc is None and vs_conc == "success" and vrp_conc == "success":
        raise HandoffV3Error(
            f"Release job topology missing builder role {JOB_BUILDER!r}"
        )

    if handoff_job_results is not None:
        if handoff_job_results.get("verify-source") != vs_conc:
            raise HandoffV3Error(
                "topology/handoff disagreement on verify-source conclusion"
            )
        if vrp_conc is not None and handoff_job_results.get("verify-release-policy") != vrp_conc:
            raise HandoffV3Error(
                "topology/handoff disagreement on verify-release-policy conclusion"
            )
        if vrp_conc is None and handoff_job_results.get("verify-release-policy") != "skipped":
            raise HandoffV3Error(
                "topology/handoff disagreement: verify-release-policy omitted but handoff is not 'skipped'"
            )
        if builder_conc is not None and handoff_job_results.get("build-publication-candidate") != builder_conc:
            raise HandoffV3Error(
                "topology/handoff disagreement on build-publication-candidate conclusion"
            )
        if builder_conc is None and handoff_job_results.get("build-publication-candidate") != "skipped":
            raise HandoffV3Error(
                "topology/handoff disagreement: builder omitted but handoff is not 'skipped'"
            )
        if pub_skipped and handoff_job_results.get("release") != "skipped":
            raise HandoffV3Error(
                "topology/handoff disagreement: publisher verified skipped but handoff release != 'skipped'"
            )
        if not pub_skipped and handoff_job_results.get("release") != pub_conc:
            raise HandoffV3Error(
                "topology/handoff disagreement on publisher conclusion"
            )

    return JobTopologyResult(
        verify_source_conclusion=vs_conc,
        verify_release_policy_conclusion=vrp_conc if vrp_conc is not None else "skipped",
        builder_conclusion=builder_conc if builder_conc is not None else "skipped",
        publisher_conclusion=pub_conc,
        publisher_verified_skipped=pub_skipped,
        publisher_skip_shape=skip_shape,
        emit_handoff_conclusion=emit_conc,
        job_started_at=job_started_at,
    )


# ---------------------------------------------------------------------------
# CLI
# ---------------------------------------------------------------------------


def _load_bounded_bytes(path: str, limit: int = MAX_ARCHIVE_BYTES) -> bytes:
    file_path = Path(path)
    with file_path.open("rb") as handle:
        raw = handle.read(limit + 1)
    if len(raw) > limit:
        raise HandoffV3Error(f"{path}: input exceeds bounded size limit ({limit} bytes)")
    return raw


def _expected_run_from_args(args: argparse.Namespace) -> dict[str, Any] | None:
    if args.expected_run_id is None and args.expected_run_attempt is None:
        return None
    if args.expected_run_id is None or args.expected_run_attempt is None:
        raise HandoffV3Error("both --expected-run-id and --expected-run-attempt must be supplied together")
    return {
        "repository": ROOT_REPOSITORY,
        "workflow_path": RELEASE_WORKFLOW_PATH,
        "run_id": args.expected_run_id,
        "run_attempt": args.expected_run_attempt,
    }


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)

    p_arch = sub.add_parser("validate-handoff-archive")
    p_arch.add_argument("--archive", required=True)
    p_arch.add_argument("--artifact-name")
    p_arch.add_argument("--expected-archive-sha256")
    p_arch.add_argument("--expected-run-id", type=int)
    p_arch.add_argument("--expected-run-attempt", type=int)
    p_arch.add_argument("--expected-head-sha")
    p_arch.add_argument("--expected-ci-handoff-sha256")
    p_arch.add_argument("--policy")
    p_arch.add_argument("--publisher-result")

    p_v3 = sub.add_parser("validate-handoff")
    p_v3.add_argument("--file", required=True)
    p_v3.add_argument("--ci-handoff")
    p_v3.add_argument("--expected-run-id", type=int)
    p_v3.add_argument("--expected-run-attempt", type=int)
    p_v3.add_argument("--expected-ci-handoff-sha256")
    p_v3.add_argument("--policy")
    p_v3.add_argument("--publisher-result")

    p_def = sub.add_parser("validate-deferred")
    p_def.add_argument("--file", required=True)
    p_def.add_argument("--expected-run-id", type=int)
    p_def.add_argument("--expected-run-attempt", type=int)
    p_def.add_argument("--expected-head-sha")

    p_ps = sub.add_parser("validate-publication-started")
    p_ps.add_argument("--file", required=True)
    p_ps.add_argument("--expected-run-id", type=int)
    p_ps.add_argument("--expected-run-attempt", type=int)
    p_ps.add_argument("--expected-candidate")

    p_pr = sub.add_parser("validate-publisher-result")
    p_pr.add_argument("--file", required=True)
    p_pr.add_argument("--expected-run-id", type=int)
    p_pr.add_argument("--expected-run-attempt", type=int)
    p_pr.add_argument("--expected-candidate")
    p_pr.add_argument("--publisher-conclusion")

    return parser


def main(argv: list[str] | None = None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        expected_run = _expected_run_from_args(args)
        if args.command == "validate-handoff-archive":
            policy = (
                load_ad5_json(_load_bounded_bytes(args.policy), args.policy)
                if args.policy
                else None
            )
            pub_result = (
                load_ad5_json(_load_bounded_bytes(args.publisher_result), args.publisher_result)
                if args.publisher_result
                else None
            )
            result = validate_handoff_archive(
                Path(args.archive),
                artifact_name=args.artifact_name,
                expected_archive_sha256=args.expected_archive_sha256,
                expected_release_run=expected_run,
                expected_head_sha=args.expected_head_sha,
                expected_ci_handoff_sha256=args.expected_ci_handoff_sha256,
                policy=policy,
                publisher_result=pub_result,
            )
            summary = {
                "ok": True,
                "kind": result["kind"],
                "schema": result["schema"],
                "archive_sha256": result["archive_sha256"],
                "canonical_digest": result["canonical_digest"],
            }
            if result["kind"] == "v3":
                summary["handoff_sha256"] = result["handoff_sha256"]
                summary["ci_handoff_sha256"] = result["ci_handoff_sha256"]
            else:
                summary["sentinel_sha256"] = result["sentinel_sha256"]
            print(json.dumps(summary, sort_keys=True))
            return 0

        if args.command == "validate-handoff":
            raw = _load_bounded_bytes(args.file)
            ci_raw = _load_bounded_bytes(args.ci_handoff) if args.ci_handoff else None
            policy = (
                load_ad5_json(_load_bounded_bytes(args.policy), args.policy)
                if args.policy
                else None
            )
            pub_result = (
                load_ad5_json(_load_bounded_bytes(args.publisher_result), args.publisher_result)
                if args.publisher_result
                else None
            )
            doc = validate_handoff_v3(
                load_ad5_json(raw, args.file),
                ci_handoff_raw=ci_raw,
                expected_release_run=expected_run,
                expected_ci_handoff_sha256=args.expected_ci_handoff_sha256,
                policy=policy,
                publisher_result=pub_result,
            )
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": HANDOFF_V3_SCHEMA,
                        "raw_sha256": hashlib.sha256(raw).hexdigest(),
                        "canonical_digest": canonical_digest(doc, "handoff_v3"),
                    },
                    sort_keys=True,
                )
            )
            return 0

        if args.command == "validate-deferred":
            raw = _load_bounded_bytes(args.file)
            doc = validate_deferred_sentinel(
                load_ad5_json(raw, args.file),
                expected_release_run=expected_run,
                expected_head_sha=args.expected_head_sha,
            )
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": DEFERRED_SCHEMA,
                        "raw_sha256": hashlib.sha256(raw).hexdigest(),
                        "canonical_digest": canonical_digest(doc, "deferred_sentinel"),
                    },
                    sort_keys=True,
                )
            )
            return 0

        if args.command == "validate-publication-started":
            raw = _load_bounded_bytes(args.file)
            doc = validate_publication_started(
                load_ad5_json(raw, args.file),
                expected_release_run=expected_run,
                expected_candidate=args.expected_candidate,
            )
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": PUBLICATION_STARTED_SCHEMA,
                        "raw_sha256": hashlib.sha256(raw).hexdigest(),
                        "canonical_digest": canonical_digest(doc, "publication_started"),
                    },
                    sort_keys=True,
                )
            )
            return 0

        if args.command == "validate-publisher-result":
            raw = _load_bounded_bytes(args.file)
            doc = validate_publisher_result(
                load_ad5_json(raw, args.file),
                expected_release_run=expected_run,
                expected_candidate=args.expected_candidate,
                publisher_conclusion=args.publisher_conclusion,
            )
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": PUBLISHER_RESULT_SCHEMA,
                        "raw_sha256": hashlib.sha256(raw).hexdigest(),
                        "canonical_digest": canonical_digest(doc, "publisher_result"),
                    },
                    sort_keys=True,
                )
            )
            return 0

        raise HandoffV3Error(f"unsupported command: {args.command!r}")
    except (HandoffV3Error, dg.GraphError, OSError, ValueError, TypeError, struct.error) as exc:
        print(json.dumps({"ok": False, "error": str(exc)}, sort_keys=True), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
