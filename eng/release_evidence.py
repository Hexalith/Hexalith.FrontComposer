#!/usr/bin/env python3
"""Release evidence governance for package inventory, sealed manifests, and budgets."""

from __future__ import annotations

import argparse
import ast
import copy
import datetime as dt
import errno
import hashlib
import html
import importlib
import json
import math
import os
import pathlib
import re
import secrets
import shutil
import stat
import subprocess
import sys
import time
import unicodedata
import xml.etree.ElementTree as ET
import zipfile
from collections.abc import Callable, Mapping, Sequence
from typing import Any, NamedTuple


# CR-12-4-P215 (round-8, from CR-12-4-D16): explicit semantic version for the release
# evidence helper. Bumped intentionally when the helper logic changes in a way that
# invalidates sealed manifests; bumping this constant alongside the helper file edit
# is the operator-facing affirmation that the change was deliberate. The content
# sha256 is computed at prepare-manifest time and embedded in the sealed manifest;
# `manifest_diagnostics` compares both at verify time so a helper-bytes change without
# a `__version__` bump produces a `release-definition drift` signal.
# 4.0.0: unsigned-author candidates with post-publication NuGet.org repository verification.
# 4.1.0: unsupported-attestation fallback binds the live definition digest at classify time
# so operators are not forced to re-paste RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256
# after every release-definition edit; protected production approval remains the gate.
# 4.1.1: authenticated CI handoffs are projected into the current v3 exact-source
# provenance shape before sealing instead of reusing the historical v2 evaluator shape.
# 4.2.1: verify the caller-owned publisher from FrontComposer's exact Git source.
# 4.3.0: fallback approvals retain their immutable owner-recorded digest; drift denies publication.
# 4.3.1: validate release evidence field types and inspect only unconditional project properties.
# 4.3.2: preserve incident evidence and distinguish budget and local retry outcomes.
# 4.3.3: bound the unsupported-attestation fallback expiry relative to its approval.
# 4.4.0: expose the required fallback-record fields in the readiness approval matrix.
# 4.4.1: record the actual archive filenames for non-publishing versions with build metadata.
# 4.4.2: distinguish the next owner action for blocked PR and local contexts.
# 4.4.3: record accepted fallback approval clock skew in readiness evidence.
# 4.4.4: reject invalid artifact paths before filesystem inspection.
# 4.4.5: anchor redaction-scan evidence paths to the documented root and depth.
# 4.4.6: report per-package filesystem failures during sealed artifact verification.
# 4.4.7: require the selected attestation bundle to be covered by the redaction scan.
# 4.4.8: stabilize date-only fallback diagnostics across Python versions.
# 4.4.9: enforce single provenance mode and committed CI caller verification in prepare-manifest.
# 4.4.10: cross-check manifest test_count against test_payload and checks test_count.
# 4.5.0: support publish-resume for partial_publish_state=recovered with explicit re-affirmed owner approval (DW-1477).
# 4.5.1: sanitize context_class values before formatting blocking messages and diagnostics (DW-1545).
# 4.5.2: include engineering projects in the unexpected packability scan (DW-1500).
# 4.5.3: confine downloaded checksum paths before publication reconciliation (DW-1741).
# 4.5.4: distinguish malformed readiness evidence before publication reconciliation (DW-1785).
# 4.5.5: size SBOM evidence caps from measured CycloneDX output and scan top-level sbom.json (DW-1561).
# 4.5.6: expand RELEASE_DEFINITION_FILES to cover transitive release-pipeline inputs and add allowlist drift auditing (DW-1461).
# 4.5.7: retry transient permission and Windows sharing-violation errors in write_json os.replace (DW-1488).
# 4.5.8: handle cross-volume os.replace failures via destination-volume staging and bounded single-hop restaging (DW-1533).
# 4.5.9: normalize malformed manifest seal values in partial-publish-incident records (DW-1739).
# 4.5.10: guard fallback expires_at boundary against sub-second runner-UTC clock drift (DW-1494).
__version__ = "4.5.10"

# CR-12-4-P257 (round-11, blind): assert at module load that `__version__` is a
# non-empty semver string. Without this guard, an operator typo (`__version__ = ""`)
# would silently neutralize the helper-binding guard — both producer and consumer
# `fallback_invalidation_fingerprints` would hash the empty string, the digest
# would match, and a malformed manifest's `helper_version` would pass drift
# validation. Failing closed at import time forces the helper version to remain
# operator-visible.
assert __version__ and re.fullmatch(r"^\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?$", __version__), (
    f"__version__ must be a non-empty semver string (got {__version__!r})"
)

_CANDIDATE_BLOCKER_TEMPLATE = "candidate evidence from {context_class} cannot authorize publishing"
_TRUSTED_CONTEXT_CLASS = "trusted-main-or-release"
_UNKNOWN_CONTEXT_CLASS = "unknown"
_KNOWN_CONTEXT_CLASSES = frozenset({
    _TRUSTED_CONTEXT_CLASS,
    "local-candidate",
    "pr-same-repo",
    "fork-pr",
    "rerun-review",
})
_DRY_RUN_CARVE_OUT_STATES = {
    "ready": "dry-run-carve-out:ready",
    "fallback-approved": "dry-run-carve-out:fallback-approved",
}

PACKAGE_COLLAPSE_MARKER = "<!-- frontcomposer:package-count-collapse -->"
MAX_FIELD = 600
MAX_CONTEXT_CLASS_LEN = 64
_ANSI_ESCAPE_RE = re.compile(
    r"\x1b(?:\[[0-?]*[ -/]*[@-~]|\][^\x07\x1b]*(?:\x07|\x1b\\)|[@-Z\\-_])"
)
_CONTROL_LINE_BREAK_RE = re.compile(r"[\r\n\t\x0b\x0c\u0085\u2028\u2029]")
_CONTROL_CHAR_RE = re.compile(r"[\x00-\x1f\x7f-\x9f]")
_CONTEXT_CLASS_UNSAFE_RE = re.compile(r"[^A-Za-z0-9._-]+")
_FALLBACK_APPROVAL_WINDOW = dt.timedelta(days=365)
_FALLBACK_APPROVAL_FUTURE_TOLERANCE = dt.timedelta(minutes=5)
_FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN = dt.timedelta(seconds=1)
_FALLBACK_APPROVAL_SKEW_NOTE = (
    "fallback approved_at is ahead of the release clock and was accepted within the five-minute tolerance"
)
SHA256_RE = re.compile(r"^[a-fA-F0-9]{64}$")
LOWER_SHA256_RE = re.compile(r"^[a-f0-9]{64}$")
COMMIT_RE = re.compile(r"^[a-f0-9]{40}$")
MARKER_RE = re.compile(r"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$")
REPOSITORY_RE = re.compile(r"^[a-z0-9.-]+/[a-z0-9._-]+/[a-z0-9._-]+$")
MANIFEST_SCHEMA = "hexalith.release-evidence.v2"
CURRENT_MANIFEST_SCHEMA = "hexalith.release-evidence.v3"
GRAPH_SCHEMA = "hexalith.dependency-graph.v1"
POLICY_SCHEMA = "hexalith.dependency-graph-policy.v1"
CI_HANDOFF_SCHEMA = "hexalith.dependency-release-handoff.v1"
POLICY_PATH = "eng/dependency-graph-policy.json"
CI_WORKFLOW_PATH = ".github/workflows/ci.yml"
MAX_MANIFEST_BYTES = 16 * 1024 * 1024
MAX_HANDOFF_BYTES = 16 * 1024 * 1024
MAX_WORKFLOW_ACTIONS = 256
_MANIFEST_ROOT_DIAGNOSTIC = "--root must be an existing directory"
REQUIRED_ROW_FIELDS = [
    "package_id",
    "version",
    "commit_sha",
    "artifact_path",
    "checksum",
    "symbol_artifact",
    "sbom_component",
    "attestation_status",
    "publish_status",
]
CURRENT_PACKAGE_MEMBERS = set(REQUIRED_ROW_FIELDS) | {"symbol_checksum"}
LEGACY_SIGNED_PACKAGE_MEMBERS = CURRENT_PACKAGE_MEMBERS | {"signing_status", "timestamp_status"}
# CR-12-4-P124 (round-6): split release-definition surface from fallback-invalidation
# surface to close A8/D15. The root `Directory.Packages.props` import shim and the
# authoritative `references/Hexalith.Builds/Props/Directory.Packages.props` catalog
# participate in drift detection, but both are excluded from fallback invalidation so
# routine package-version bumps do NOT invalidate an active unsupported-attestation
# fallback (the D8 operational concern).
# Package-set drift specifically (rows in `release-package-inventory.json`) remains
# in BOTH surfaces and continues to invalidate fallbacks per AC34.
# CR-12-4-P103 (round-5): added `Directory.Build.targets` and `Directory.Build.props`
# because they encode symbol-package format, trim/IsTrimmable, and other release-relevant
# package policy. Files that are listed but missing on disk are simply skipped by
# `release_definition_fingerprints`.
# Correct-course 2026-06-29: `deps.nuget.props` is release-definition input because Release
# builds must consume published Hexalith packages rather than local submodule projects.
# CR-12-4-P215 (round-8, from CR-12-4-D16): removed `eng/release_evidence.py`. Routine
# helper refactors / type-hint additions / docstring polish previously invalidated every
# fallback approval and every prior sealed manifest. The helper is now bound via the
# sealed-manifest `helper_version` field (semver + content sha256) so a helper-bytes
# change without an intentional `__version__` bump still surfaces as drift, but
# refactors that bump `__version__` are recognized as deliberate and do not invalidate
# unrelated fallback approvals.
LEGACY_MANIFEST_RELEASE_DEFINITION_FILES = [
    ".github/workflows/ci.yml",
    ".github/workflows/release.yml",
    ".releaserc.json",
    "eng/dependency-graph-policy.json",
    "eng/dependency_graph.py",
    "eng/dependency_handoff.py",
    "eng/workflow_source_closure.py",
    "eng/release-package-inventory.json",
    "Directory.Build.props",
    "Directory.Build.targets",
    "Directory.Packages.props",
    "references/Hexalith.Builds/Props/Directory.Packages.props",
    "deps.nuget.props",
]
# DW-1461: explicit fail-closed static allowlist covering every workflow, release script,
# transitive local module, release contract, tooling manifest, and MSBuild package-policy
# file consumed by the operator release pipeline. Verified for completeness and hygiene
# against the live release workflow/script graph by `audit_release_definition_files` in
# `tests/eng/test_release_evidence_v2.py` (Gate 2b).
RELEASE_DEFINITION_FILES = [
    # Workflows (release entrypoints and required push-CI gates)
    ".github/workflows/ci.yml",
    ".github/workflows/quality.yml",
    ".github/workflows/release.yml",
    ".github/workflows/release-publish.yml",
    ".github/workflows/release-evidence.yml",
    # Release & tooling configuration
    ".config/dotnet-tools.json",
    ".gitmodules",
    ".releaserc.json",
    "global.json",
    "package.json",
    "package-lock.json",
    # Engineering scripts, policies & inventories
    "eng/dependency-graph-policy.json",
    "eng/dependency_graph.py",
    "eng/dependency_handoff.py",
    "eng/llm_benchmark.py",
    "eng/release-package-inventory.json",
    "eng/release_compatibility.py",
    "eng/release_contract.py",
    "eng/release_disposition.py",
    "eng/release_prepublish.py",
    "eng/semantic-release-plan.mjs",
    "eng/verify-candidate-packages.cs",
    "eng/workflow_source_closure.py",
    "tools/release-packages.json",
    # Packaging & consumer-validation scripts
    "scripts/pack-release-packages.py",
    "scripts/validate-consumer-package-references.py",
    "scripts/validate-nuget-packages.py",
    # Compatibility & benchmark contracts
    "docs/diagnostics/compatibility-suppressions.json",
    "docs/skills/frontcomposer/benchmark-prompts/v1/prompt-set.json",
    # Solution, NuGet & MSBuild package policy
    "Hexalith.FrontComposer.slnx",
    "nuget.config",
    "Directory.Build.props",
    "Directory.Build.targets",
    "Directory.Packages.props",
    "references/Hexalith.Builds/Props/Directory.Packages.props",
    "deps.nuget.props",
]
# CR-12-4-P124 (round-6): keys whose drift invalidates a `fallback-approved` release.
# Excludes the root package import shim and shared package catalog so package-version
# bumps do not force re-approval. Drift in these files is still detected by
# `manifest_diagnostics` but does not trigger `fallback_complete` rejection.
# CR-12-4-P215 (round-8): `eng/release_evidence.py` excluded for the same reason as in
# `RELEASE_DEFINITION_FILES`; drift is caught via the helper_version field instead.
# DW-1461: kept in exact parity with `RELEASE_DEFINITION_FILES` minus the two package
# catalog files (including `.github/workflows/release-publish.yml` and transitive release
# scripts), enforced by `audit_release_definition_files`.
FALLBACK_INVALIDATION_FILES = [
    # Workflows
    ".github/workflows/ci.yml",
    ".github/workflows/quality.yml",
    ".github/workflows/release.yml",
    ".github/workflows/release-publish.yml",
    ".github/workflows/release-evidence.yml",
    # Release & tooling configuration
    ".config/dotnet-tools.json",
    ".gitmodules",
    ".releaserc.json",
    "global.json",
    "package.json",
    "package-lock.json",
    # Engineering scripts, policies & inventories
    "eng/dependency-graph-policy.json",
    "eng/dependency_graph.py",
    "eng/dependency_handoff.py",
    "eng/llm_benchmark.py",
    "eng/release-package-inventory.json",
    "eng/release_compatibility.py",
    "eng/release_contract.py",
    "eng/release_disposition.py",
    "eng/release_prepublish.py",
    "eng/semantic-release-plan.mjs",
    "eng/verify-candidate-packages.cs",
    "eng/workflow_source_closure.py",
    "tools/release-packages.json",
    # Packaging & consumer-validation scripts
    "scripts/pack-release-packages.py",
    "scripts/validate-consumer-package-references.py",
    "scripts/validate-nuget-packages.py",
    # Compatibility & benchmark contracts
    "docs/diagnostics/compatibility-suppressions.json",
    "docs/skills/frontcomposer/benchmark-prompts/v1/prompt-set.json",
    # Solution, NuGet & MSBuild package policy (package catalogs excluded per CR-12-4-P124)
    "Hexalith.FrontComposer.slnx",
    "nuget.config",
    "Directory.Build.props",
    "Directory.Build.targets",
    "deps.nuget.props",
]

# Required fallback-record keys, in validation and approval-matrix order.
_REQUIRED_FALLBACK_RECORD_FIELDS = (
    "affected_artifact",
    "approved_at",
    "approver",
    "evidence",
    "expires_at",
    "reason",
    "release_note_impact",
    "reopen_event",
    "scope",
    "approved_against_fingerprints_sha256",
)


# CR-12-4-D7 (round-5): the AC26 approval matrix is now a machine-readable constant
# emitted in `classify_release_payload` so consumers can enumerate the seven approval-
# dependent action types without parsing prose. Each entry binds: the action, the
# required approver, the mechanism (exact-source dispatch / protected environment vs
# sealed fallback record), the evidence that must be present, and whether the action
# is `blocking` (no fallback) or has an `approved-unsupported` style fallback.
# CR-12-4-P131/P136/P140 (round-6): normalized vocabulary, removed env-var-style
# internal naming from `mechanism`, and added `gate_id` to surface the three shared
# semantic-release gates so consumers can group-by gate without conflating actions.
# `effect` is normalized to `{"blocking", "blocking-with-fallback", "fallback"}`;
# the `fallback_action` field names the fallback variant when applicable.
# CR-12-4-P179 (round-7): `mechanism_inputs` is a structured list of the actual input
# names a consumer must match to evaluate the gate, separate from the prose `mechanism`
# description. Machine consumers can dispatch on the input names without parsing English.
# REL-3 AC20 (2026-07-18): the matrix records the ACTUAL approved authorization
# mechanisms: operator workflow_dispatch, exact-source CI proof, publishable readiness
# evidence, and the protected production environment.
APPROVAL_MATRIX = [
    {
        "action": "nuget-publish",
        "gate_id": "semantic-release-publish",
        "owner": "release-owner",
        "mechanism": "operator workflow_dispatch from the exact current main SHA + protected production environment approval + publishable readiness evidence",
        "mechanism_inputs": ["github.event_name", "exact_source_ci", "environment:production", "release-readiness.publish_authorized"],
        "evidence": "release-readiness.json: classification=ready or fallback-approved, publish_authorized=true",
        "effect": "blocking",
        "fallback_action": None,
    },
    {
        "action": "exact-source-tag-push",
        "gate_id": "semantic-release-publish",
        "owner": "release-owner",
        "mechanism": "operator workflow_dispatch exact-source authorization + protected production environment approval",
        "mechanism_inputs": ["github.event_name", "exact_source_ci", "environment:production", "release-readiness.publish_authorized"],
        "evidence": "release-readiness.json: publish_authorized=true; GitHub Release tag resolves to dispatched SHA",
        "effect": "blocking",
        "fallback_action": None,
    },
    {
        "action": "github-release-create",
        "gate_id": "semantic-release-publish",
        "owner": "release-owner",
        "mechanism": "operator workflow_dispatch exact-source authorization + protected production environment approval",
        "mechanism_inputs": ["github.event_name", "exact_source_ci", "environment:production", "release-readiness.publish_authorized"],
        "evidence": "release-readiness.json: publish_authorized=true; semantic-release @semantic-release/github",
        "effect": "blocking",
        "fallback_action": None,
    },
    {
        "action": "attestation-upload",
        "gate_id": "attestation",
        "owner": "release-owner",
        "mechanism": "workflow attestations write permission + gh attestation verify",
        "mechanism_inputs": ["permissions.attestations", "gh_attestation_verify"],
        "evidence": "manifest.attestation_status=attested with attestation_bundle, OR fallback-approved",
        "effect": "blocking-with-fallback",
        "fallback_action": "attestation-fallback",
    },
    {
        "action": "attestation-fallback",
        "gate_id": "attestation",
        "owner": "release-owner",
        "mechanism": "ATTESTATION_UNSUPPORTED repository variable plus sealed fallback record (approver, expiry, approved_at, fingerprint baseline)",
        # CR-12-4-P208 (round-8): enumerate the actual workflow-env inputs that compose
        # the fallback record. The prior list collapsed every individual var into the
        # generic literal "fallback_record"; consumers parsing the matrix could not
        # know which inputs to inspect when an approval failed completeness validation.
        "mechanism_inputs": [
            "vars.ATTESTATION_UNSUPPORTED",
            "vars.RELEASE_ATTESTATION_FALLBACK_APPROVER",
            "vars.RELEASE_ATTESTATION_FALLBACK_APPROVED_AT",
            "vars.RELEASE_ATTESTATION_FALLBACK_EXPIRES_AT",
            "vars.RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256",
            "fallback_record",
        ],
        "evidence": "attestation-unavailable.md plus sealed fallback_record (affected_artifact, approved_at, approver, evidence, expires_at, reason, release_note_impact, reopen_event, scope, live approved_against_fingerprints_sha256)",
        "evidence_fields": list(_REQUIRED_FALLBACK_RECORD_FIELDS),
        "effect": "fallback",
        "fallback_action": None,
    },
    {
        "action": "partial-publish-recovery",
        "gate_id": "partial-publish-recovery",
        "owner": "release-owner",
        "mechanism": "manual owner review of partial-publish-incident.json plus a fresh exact-source dispatch, production approval, and re-affirmed release-owner approval",
        "mechanism_inputs": [
            "partial_publish_incident_review",
            "new workflow_dispatch",
            "environment:production",
            "approval.reaffirmed",
        ],
        "evidence": "partial-publish-incident.json (failed_phase != none) plus reconciled NuGet/symbol state and approval.reaffirmed=true with partial_publish_state=recovered",
        "effect": "blocking",
        "fallback_action": None,
    },
    {
        "action": "rerun-after-failed-or-partial-release",
        "gate_id": "rerun",
        "owner": "release-owner",
        "mechanism": "owner-authorized fresh exact-source dispatch (new run identity) and production approval",
        "mechanism_inputs": ["new workflow_dispatch", "environment:production", "release-readiness.publish_authorized"],
        "evidence": "release-readiness.json: classification != rerun-review with explicit owner approval",
        "effect": "blocking",
        "fallback_action": None,
    },
]
BLOCKING_CHECKS = {
    "checksums_status": "valid",
    "helper_state": "success",
    "inventory_status": "valid",
    "paths_status": "normalized",
    "redaction_status": {"passed", "sanitized"},
    "sbom_status": "present",
    "semantic_release_state": "matches",
    "test_status": "passed",
}
DANGEROUS_EVIDENCE_PATTERNS = [
    # DW-1561: require a 12+ char credential token after `Bearer` (matching the token-prefix
    # pattern below and eng/mutation-artifact-policy.ps1) so NuGet package descriptions such
    # as "OpenID Connect bearer token." in the CycloneDX SBOM do not false-positive once
    # top-level release-evidence/sbom.json enters the redaction scan.
    re.compile(r"(?i)\bbearer\s+[A-Za-z0-9._~+/=-]{12,}"),
    re.compile(r"\b(?:sk-|gh[opsur]_|github_pat_|xox[baprs]-)[-A-Za-z0-9_]{12,}\b"),
    # CR-12-4-P177 (round-7): accept both upper- and lower-case drive letters; a Windows
    # runner producing `c:\users\runner\...` paths previously slipped past the redaction
    # scan because the prior `[A-Z]:` only matched uppercase.
    re.compile(r"\b[A-Za-z]:[\\/][^ \r\n]+"),
    re.compile(r"(?<![\w/])/(?:home|Users|tmp|var)/[^ \r\n]+"),
    re.compile(r"(?i)\b(tenant|tenantid|user|userid|commandpayload)\s*[:=]\s*[^,; \r\n]+"),
    re.compile(r"^::", re.MULTILINE),
    # CR-12-4-Def106 (AC29): credentialed URLs of the form `scheme://user:pass@host/...`
    # leak embedded basic-auth credentials. The userinfo halves stop at the first
    # `/`, `?`, `#`, `&`, `@`, or whitespace, so neither a normal `https://host/path`
    # (no `@`) nor a path-less port URL whose query/fragment merely contains a later
    # `@` (e.g. `https://host:8080#a@b`) trips it — only real `user:pass@` userinfo.
    re.compile(r"(?i)\bhttps?://[^\s/@?#&]+:[^\s/@?#&]+@"),
    # CR-12-4-Def106 (AC29): PEM signing-material markers (private keys, certificates).
    re.compile(r"-----BEGIN (?:[A-Z0-9]+ )*(?:PRIVATE KEY|CERTIFICATE)-----"),
]
TRUTHY_LITERALS = {"true"}
FALSY_LITERALS = {"false"}
# Approval booleans accept ONLY the standard true/false serialization (the GitHub Actions
# boolean input type). CR-12-4-P184 (round-7, from CR-12-4-D12): the previous
# `approved`/`denied` aliases diverged from the bash gate at `.github/workflows/release.yml`
# Release-owner-approval-gate step, which rejects every value except literal `"true"`. A
# future refactor that routes approvals through Python first would silently widen the
# accepted token set; collapsing to the bash gate's contract removes that risk.
APPROVAL_TRUTHY = set(TRUTHY_LITERALS)
APPROVAL_FALSY = set(FALSY_LITERALS)
USER_FACING_EVIDENCE_FILES = {
    "attestation-unavailable.md",
    "concurrency-guard.json",
    "manifest-diagnostics.json",
    "package-inventory.json",
    "partial-publish-incident.json",
    "partial-publish-placeholder.json",
    "prior-release.json",
    "release-readiness.json",
    "release-verification.json",
    "sbom.json",
    "test-results.json",
}
# DW-1561 (CR-12-4-D26): size per-file and aggregate redaction-scan caps from measured
# CycloneDX SBOM output with >= 4x margin.
# Measured 2026-12-12 via `dotnet CycloneDX Hexalith.FrontComposer.slnx -o <tmp> -fn sbom.json -j -dpr`
# (CycloneDX 5.5.0, spec 1.6, 51/51 solution projects, 349 packages, 315 components):
#   sbom.json = 436,443 bytes (~426.2 KiB); 4x margin = 1,745,772 bytes (~1.66 MiB),
#   which exceeded the prior 1 MiB per-file cap.
# Per-file cap: 2 MiB (2,097,152 bytes; ~4.80x measured SBOM size).
# Aggregate cap (CR-12-4-P95): 16 MiB (8x per-file cap; matches MAX_MANIFEST_BYTES)
# accommodates a 4x-grown sbom.json alongside attestation bundles, user-facing helper
# reports, and any nested sbom/**/*.json files while still bounding canonical_sha256 input.
_EVIDENCE_MAX_BYTES = 2 * 1024 * 1024
EVIDENCE_AGGREGATE_BYTES = 16 * 1024 * 1024


def _redact_sensitive_text(text: str) -> str:
    text = re.sub(r"(?i)\bbearer\s+[A-Za-z0-9._~+/=-]{12,}", "Bearer [REDACTED]", text)
    text = re.sub(r"\b(?:sk-|gh[opsur]_|github_pat_|xox[baprs]-)[-A-Za-z0-9_]{12,}\b", "[REDACTED_TOKEN]", text)
    text = re.sub(r"\b[A-Za-z]:[\\/][^ ]+", "[LOCAL_PATH]", text)
    text = re.sub(r"(?<![\w/])/(?:home|Users|tmp|var)/[^ ]+", "[LOCAL_PATH]", text)
    text = re.sub(r"(?i)\b(tenant|tenantid|user|userid|commandpayload)\s*[:=]\s*[^,; ]+", r"\1=[REDACTED]", text)
    return text


def _strip_control_and_ansi(text: str, *, replace_breaks_with: str = " ") -> str:
    text = _ANSI_ESCAPE_RE.sub("", text)
    text = _CONTROL_LINE_BREAK_RE.sub(replace_breaks_with, text)
    text = _CONTROL_CHAR_RE.sub("", text)
    return "".join(
        ch for ch in text
        if unicodedata.category(ch) not in {"Cc", "Cf", "Cs", "Co", "Cn", "Zl", "Zp"}
    )


def sanitize(value: Any, max_len: int = MAX_FIELD) -> str:
    text = "" if value is None else str(value)
    text = _strip_control_and_ansi(text, replace_breaks_with=" ")
    text = _redact_sensitive_text(text)
    text = html.escape(text, quote=False).replace("|", "\\|")
    if text.startswith("::"):
        text = "\\" + text
    return text[:max_len] + ("..." if len(text) > max_len else "")


def sanitize_context_class(value: Any, *, max_len: int = MAX_CONTEXT_CLASS_LEN) -> str:
    """Defensively sanitize a release context_class token for messages and artifacts.

    DW-1545 (CR-12-4-Def86 / EC-42): preserves known valid context classes and clean
    slug tokens verbatim, strips ANSI escape sequences and C0/C1/Unicode control or
    line-separator characters, redacts sensitive tokens, restricts output to safe
    ASCII slug characters, bounds length, prevents dirty strings from spoofing
    `trusted-main-or-release`, and falls back to `unknown` when empty or invalid.
    """
    if not isinstance(value, str) or max_len < 1:
        return _UNKNOWN_CONTEXT_CLASS
    if value in _KNOWN_CONTEXT_CLASSES and len(value) <= max_len:
        return value
    cleaned = _strip_control_and_ansi(value, replace_breaks_with=" ")
    cleaned = _redact_sensitive_text(cleaned)
    cleaned = _CONTEXT_CLASS_UNSAFE_RE.sub("-", cleaned).strip("._-")
    if len(cleaned) > max_len:
        cleaned = cleaned[:max_len].rstrip("._-")
    if not cleaned or cleaned == _TRUSTED_CONTEXT_CLASS:
        return _UNKNOWN_CONTEXT_CLASS
    return cleaned


def format_candidate_blocker(context_class: Any) -> str:
    """Format the candidate-evidence blocking message with a sanitized context class."""
    return _CANDIDATE_BLOCKER_TEMPLATE.format(
        context_class=sanitize_context_class(context_class),
    )


def describe_evidence_status(status: Any) -> str:
    if status is None:
        return "null"
    if isinstance(status, str):
        return sanitize(status) if status.strip() else "blank string"
    return type(status).__name__


def read_json(path: str | pathlib.Path) -> Any:
    try:
        return json.loads(pathlib.Path(path).read_text(encoding="utf-8"))
    except Exception as exc:
        raise SystemExit(f"invalid JSON evidence {path}: {exc}") from exc


_REPLACE_MAX_ATTEMPTS = 5
_REPLACE_BASE_DELAY_SECONDS = 0.05
_WINDOWS_CROSS_DEVICE_WINERROR = 17  # ERROR_NOT_SAME_DEVICE
_WINDOWS_TRANSIENT_REPLACE_WINERRORS = frozenset({
    5,   # ERROR_ACCESS_DENIED
    32,  # ERROR_SHARING_VIOLATION
    33,  # ERROR_LOCK_VIOLATION
})
_NON_TRANSIENT_REPLACE_ERRNOS = frozenset(
    code
    for code in (
        getattr(errno, "ENOENT", None),
        getattr(errno, "EISDIR", None),
        getattr(errno, "ENOTDIR", None),
        getattr(errno, "EEXIST", None),
        getattr(errno, "ENOSPC", None),
        getattr(errno, "EXDEV", None),
        getattr(errno, "EINVAL", None),
        getattr(errno, "EROFS", None),
        getattr(errno, "ENAMETOOLONG", None),
    )
    if code is not None
)


def _is_transient_replace_error(exc: OSError) -> bool:
    """Return True only for transient access/sharing/lock errors on os.replace."""
    winerror = getattr(exc, "winerror", None)
    if isinstance(winerror, int) and not isinstance(winerror, bool):
        return winerror in _WINDOWS_TRANSIENT_REPLACE_WINERRORS
    if exc.errno in _NON_TRANSIENT_REPLACE_ERRNOS:
        return False
    if isinstance(exc, PermissionError):
        return True
    return exc.errno == errno.EACCES


def _is_cross_device_replace_error(exc: OSError) -> bool:
    """Return True only for cross-volume/cross-device errors on os.replace (EXDEV / winerror 17)."""
    winerror = getattr(exc, "winerror", None)
    if isinstance(winerror, int) and not isinstance(winerror, bool):
        return winerror == _WINDOWS_CROSS_DEVICE_WINERROR
    exdev = getattr(errno, "EXDEV", None)
    return (
        exdev is not None
        and isinstance(exc.errno, int)
        and not isinstance(exc.errno, bool)
        and exc.errno == exdev
    )


def _replace_across_devices(
    source: pathlib.Path,
    destination: pathlib.Path,
    *,
    original_error: OSError,
    max_attempts: int,
    base_delay_seconds: float,
    sleep: Callable[[float], Any],
) -> None:
    """Restage a regular file onto destination's resolved parent directory for a bounded single-hop replace."""
    source_dir = source.parent.resolve()
    destination_dir = destination.parent.resolve()
    if source_dir == destination_dir:
        raise original_error
    if not stat.S_ISREG(source.lstat().st_mode):
        raise original_error
    restaged = destination_dir / f".release-evidence-{secrets.token_hex(16)}.tmp"
    replaced = False
    try:
        with source.open("rb") as src_stream:
            with restaged.open("xb") as dst_stream:
                shutil.copyfileobj(src_stream, dst_stream)
                dst_stream.flush()
                os.fsync(dst_stream.fileno())
        _replace_file_with_retry(
            restaged,
            destination,
            max_attempts=max_attempts,
            base_delay_seconds=base_delay_seconds,
            sleep=sleep,
            allow_cross_device_fallback=False,
        )
        replaced = True
    finally:
        restaged.unlink(missing_ok=True)
        if replaced:
            source.unlink(missing_ok=True)


def _replace_file_with_retry(
    source: pathlib.Path,
    destination: pathlib.Path,
    *,
    max_attempts: int = _REPLACE_MAX_ATTEMPTS,
    base_delay_seconds: float = _REPLACE_BASE_DELAY_SECONDS,
    sleep: Callable[[float], Any] | None = None,
    allow_cross_device_fallback: bool = True,
) -> None:
    """Atomically replace ``destination`` with ``source``, retrying transient access/sharing errors
    and performing at most one destination-volume restage on cross-device errors."""
    if isinstance(max_attempts, bool) or not isinstance(max_attempts, int) or max_attempts < 1:
        raise ValueError(f"max_attempts must be an integer >= 1 (got {max_attempts!r})")
    if (
        isinstance(base_delay_seconds, bool)
        or not isinstance(base_delay_seconds, (int, float))
        or not math.isfinite(base_delay_seconds)
        or base_delay_seconds < 0
    ):
        raise ValueError(
            f"base_delay_seconds must be a finite number >= 0 (got {base_delay_seconds!r})"
        )
    if not isinstance(allow_cross_device_fallback, bool):
        raise ValueError(
            f"allow_cross_device_fallback must be a bool (got {allow_cross_device_fallback!r})"
        )
    sleep_fn = time.sleep if sleep is None else sleep
    if not callable(sleep_fn):
        raise ValueError("sleep must be callable")
    source_path = pathlib.Path(source)
    destination_path = pathlib.Path(destination)
    delay = float(base_delay_seconds)
    for attempt in range(max_attempts):
        try:
            os.replace(source_path, destination_path)
            return
        except OSError as exc:
            if allow_cross_device_fallback and _is_cross_device_replace_error(exc):
                _replace_across_devices(
                    source_path,
                    destination_path,
                    original_error=exc,
                    max_attempts=max_attempts,
                    base_delay_seconds=base_delay_seconds,
                    sleep=sleep_fn,
                )
                return
            if attempt + 1 >= max_attempts or not _is_transient_replace_error(exc):
                raise
            sleep_fn(delay)
            next_delay = delay * 2
            if math.isfinite(next_delay):
                delay = next_delay


def write_json(path: str | pathlib.Path, payload: Any, *, replace_existing: bool = True) -> None:
    """Stage a complete report and publish it atomically on the destination filesystem."""
    output = pathlib.Path(path)
    output.parent.mkdir(parents=True, exist_ok=True)
    staging_dir = output.parent.resolve()
    staged_report = staging_dir / f".release-evidence-{secrets.token_hex(16)}.tmp"
    stream = staged_report.open("x", encoding="utf-8")
    try:
        with stream:
            stream.write(json.dumps(payload, indent=2, sort_keys=True) + "\n")
        if replace_existing:
            _replace_file_with_retry(staged_report, output)
        else:
            os.link(staged_report, output)
    finally:
        staged_report.unlink(missing_ok=True)


def sha256_file(path: pathlib.Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def sha256_text(text: str) -> str:
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


def canonical_sha256(value: Any) -> str:
    canonical = json.dumps(
        value,
        ensure_ascii=True,
        allow_nan=False,
        sort_keys=True,
        separators=(",", ":"),
    )
    return sha256_text(canonical)


class DuplicateJsonMember(ValueError):
    """Raised when governed evidence contains the same JSON member more than once."""


def _reject_duplicate_members(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    result: dict[str, Any] = {}
    for key, value in pairs:
        if key in result:
            raise DuplicateJsonMember(f"duplicate JSON member {key!r}")
        result[key] = value
    return result


def _read_strict_json_bytes(raw: bytes, context: str) -> Any:
    try:
        return json.loads(
            raw.decode("utf-8"),
            object_pairs_hook=_reject_duplicate_members,
            parse_constant=lambda value: (_ for _ in ()).throw(
                ValueError(f"non-finite JSON number {value!r}")
            ),
        )
    except (UnicodeDecodeError, json.JSONDecodeError, DuplicateJsonMember, ValueError) as exc:
        raise ValueError(f"{context}: invalid duplicate-member-free UTF-8 JSON: {exc}") from exc


def _read_bounded_strict_json(
    path: str | pathlib.Path,
    context: str,
    *,
    max_bytes: int,
) -> tuple[bytes, Any]:
    candidate = pathlib.Path(path)
    if not candidate.is_file():
        raise ValueError(f"{context}: file is missing")
    size = candidate.stat().st_size
    if size > max_bytes:
        raise ValueError(f"{context}: {size} bytes exceeds the {max_bytes}-byte ceiling")
    raw = candidate.read_bytes()
    return raw, _read_strict_json_bytes(raw, context)


def _exact_members(
    value: Any,
    expected: set[str],
    context: str,
    diagnostics: list[str],
) -> dict[str, Any] | None:
    if not isinstance(value, dict):
        diagnostics.append(f"{context} must be an object")
        return None
    actual = set(value)
    missing = sorted(expected - actual)
    unknown = sorted(actual - expected)
    if missing:
        diagnostics.append(f"{context} missing member(s): {', '.join(missing)}")
    if unknown:
        diagnostics.append(f"{context} has unknown member(s): {', '.join(unknown)}")
    return value


def _is_ascii(value: str) -> bool:
    try:
        value.encode("ascii")
    except UnicodeEncodeError:
        return False
    return True


def _valid_path(value: Any) -> bool:
    if not isinstance(value, str) or not value or not _is_ascii(value):
        return False
    if value.startswith("/") or "\\" in value or any(ord(char) < 32 or ord(char) == 127 for char in value):
        return False
    return all(segment not in {"", ".", ".."} for segment in value.split("/"))


def _valid_repository(value: Any) -> bool:
    return isinstance(value, str) and _is_ascii(value) and REPOSITORY_RE.fullmatch(value) is not None


def _valid_commit(value: Any) -> bool:
    return isinstance(value, str) and COMMIT_RE.fullmatch(value) is not None


def _valid_sha256(value: Any) -> bool:
    return isinstance(value, str) and LOWER_SHA256_RE.fullmatch(value) is not None


def _positive_integer(value: Any) -> bool:
    return isinstance(value, int) and not isinstance(value, bool) and value >= 1


def _load_dependency_graph_engine() -> Any:
    engine_dir = str(pathlib.Path(__file__).resolve().parent)
    inserted = False
    if engine_dir not in sys.path:
        sys.path.insert(0, engine_dir)
        inserted = True
    try:
        return importlib.import_module("dependency_graph")
    finally:
        if inserted:
            sys.path.remove(engine_dir)


def _load_dependency_handoff_engine() -> Any:
    engine_dir = str(pathlib.Path(__file__).resolve().parent)
    inserted = False
    if engine_dir not in sys.path:
        sys.path.insert(0, engine_dir)
        inserted = True
    try:
        _load_dependency_graph_engine()
        return importlib.import_module("dependency_handoff")
    finally:
        if inserted:
            sys.path.remove(engine_dir)


def _validate_graph(graph: Any, diagnostics: list[str], context: str = "dependency_graph") -> dict[str, Any] | None:
    envelope = _exact_members(
        graph,
        {"schema", "root", "edge_count", "edges", "graph_digest"},
        context,
        diagnostics,
    )
    if envelope is None:
        return None
    if envelope.get("schema") != GRAPH_SCHEMA:
        diagnostics.append(f"{context}.schema must be {GRAPH_SCHEMA!r}")
    root = _exact_members(envelope.get("root"), {"repository", "commit"}, f"{context}.root", diagnostics)
    if root is not None:
        if not _valid_repository(root.get("repository")):
            diagnostics.append(f"{context}.root.repository must be a canonical lowercase ASCII repository identity")
        if not _valid_commit(root.get("commit")):
            diagnostics.append(f"{context}.root.commit must be a lowercase 40-hex Git SHA-1")
    edges = envelope.get("edges")
    if not isinstance(edges, list):
        diagnostics.append(f"{context}.edges must be an array")
        edge_items: list[Any] = []
    else:
        edge_items = edges
        if len(edge_items) > 4096:
            diagnostics.append(f"{context}.edges exceeds the 4096-edge ceiling")
    edge_count = envelope.get("edge_count")
    if not isinstance(edge_count, int) or isinstance(edge_count, bool) or edge_count < 0:
        diagnostics.append(f"{context}.edge_count must be a non-negative JSON integer")
    elif edge_count != len(edge_items):
        diagnostics.append(f"{context}.edge_count does not equal len(edges)")
    identities: set[tuple[str, str, str]] = set()
    sort_keys: list[tuple[Any, ...]] = []
    for index, edge_value in enumerate(edge_items):
        edge_context = f"{context}.edges[{index}]"
        if not isinstance(edge_value, dict):
            diagnostics.append(f"{edge_context} must be an object")
            continue
        is_builds = edge_value.get("repository") == "github.com/hexalith/hexalith.builds"
        expected = {"owner_repository", "owner_commit", "path", "repository", "commit", "depth"}
        if is_builds:
            expected |= {"catalog_sha256", "catalog_contract_version"}
        edge = _exact_members(edge_value, expected, edge_context, diagnostics)
        if edge is None:
            continue
        for name in ("owner_repository", "repository"):
            if not _valid_repository(edge.get(name)):
                diagnostics.append(f"{edge_context}.{name} must be a canonical lowercase ASCII repository identity")
        for name in ("owner_commit", "commit"):
            if not _valid_commit(edge.get(name)):
                diagnostics.append(f"{edge_context}.{name} must be a lowercase 40-hex Git SHA-1")
        if not _valid_path(edge.get("path")):
            diagnostics.append(f"{edge_context}.path must be a normalized relative ASCII POSIX path")
        depth = edge.get("depth")
        if not isinstance(depth, int) or isinstance(depth, bool) or depth not in {1, 2}:
            diagnostics.append(f"{edge_context}.depth must be JSON integer 1 or 2")
        if is_builds:
            if not _valid_sha256(edge.get("catalog_sha256")):
                diagnostics.append(f"{edge_context}.catalog_sha256 must be a lowercase 64-hex SHA-256")
            marker = edge.get("catalog_contract_version")
            if marker is not None and (not isinstance(marker, str) or MARKER_RE.fullmatch(marker) is None):
                diagnostics.append(f"{edge_context}.catalog_contract_version is malformed")
        identity = (str(edge.get("owner_repository")), str(edge.get("owner_commit")), str(edge.get("path")))
        if identity in identities:
            diagnostics.append(f"{edge_context} duplicates edge identity {identity!r}")
        identities.add(identity)
        sort_keys.append(
            (
                edge.get("depth"),
                edge.get("owner_repository"),
                edge.get("owner_commit"),
                edge.get("path"),
                edge.get("repository"),
                edge.get("commit"),
            )
        )
    if sort_keys != sorted(sort_keys):
        diagnostics.append(f"{context}.edges are not in canonical ordinal order")
    digest = envelope.get("graph_digest")
    if not _valid_sha256(digest):
        diagnostics.append(f"{context}.graph_digest must be a lowercase 64-hex SHA-256")
    elif isinstance(edges, list) and canonical_sha256(
        {
            "schema": envelope.get("schema"),
            "root": envelope.get("root"),
            "edge_count": envelope.get("edge_count"),
            "edges": edges,
        }
    ) != digest:
        diagnostics.append(f"{context}.graph_digest does not match canonical graph material")
    return envelope


def _validate_policy_projection(
    value: Any,
    diagnostics: list[str],
    context: str = "dependency_policy",
) -> dict[str, Any] | None:
    policy = _exact_members(value, {"schema", "repository", "path", "commit", "sha256"}, context, diagnostics)
    if policy is None:
        return None
    if policy.get("schema") != POLICY_SCHEMA:
        diagnostics.append(f"{context}.schema must be {POLICY_SCHEMA!r}")
    if not _valid_repository(policy.get("repository")):
        diagnostics.append(f"{context}.repository must be a canonical lowercase ASCII repository identity")
    if policy.get("path") != POLICY_PATH:
        diagnostics.append(f"{context}.path must be {POLICY_PATH!r}")
    if not _valid_commit(policy.get("commit")):
        diagnostics.append(f"{context}.commit must be a lowercase 40-hex Git SHA-1")
    if not _valid_sha256(policy.get("sha256")):
        diagnostics.append(f"{context}.sha256 must be a lowercase 64-hex SHA-256")
    return policy


def _validate_workflow_source(
    value: Any,
    diagnostics: list[str],
    context: str,
    *,
    action: bool = False,
) -> dict[str, Any] | None:
    path_member = "path" if action else "workflow_path"
    source = _exact_members(
        value,
        {"repository", path_member, "commit", "blob_sha256"},
        context,
        diagnostics,
    )
    if source is None:
        return None
    if not _valid_repository(source.get("repository")):
        diagnostics.append(f"{context}.repository must be a canonical lowercase ASCII repository identity")
    if not _valid_path(source.get(path_member)):
        diagnostics.append(f"{context}.{path_member} must be a normalized relative ASCII POSIX path")
    if not _valid_commit(source.get("commit")):
        diagnostics.append(f"{context}.commit must be a lowercase 40-hex Git SHA-1")
    if not _valid_sha256(source.get("blob_sha256")):
        diagnostics.append(f"{context}.blob_sha256 must be a lowercase 64-hex SHA-256")
    return source


def _validate_evaluator(
    value: Any,
    diagnostics: list[str],
    context: str,
) -> dict[str, Any] | None:
    evaluator = _exact_members(
        value,
        {"caller", "reusable", "actions", "definition_digest"},
        context,
        diagnostics,
    )
    if evaluator is None:
        return None
    _validate_workflow_source(evaluator.get("caller"), diagnostics, f"{context}.caller")
    _validate_workflow_source(evaluator.get("reusable"), diagnostics, f"{context}.reusable")
    actions = evaluator.get("actions")
    if not isinstance(actions, list):
        diagnostics.append(f"{context}.actions must be an array")
        action_items: list[Any] = []
    else:
        action_items = actions
        if len(action_items) > MAX_WORKFLOW_ACTIONS:
            diagnostics.append(f"{context}.actions exceeds the {MAX_WORKFLOW_ACTIONS}-source ceiling")
    action_keys: list[tuple[Any, ...]] = []
    for index, action_value in enumerate(action_items):
        action = _validate_workflow_source(
            action_value,
            diagnostics,
            f"{context}.actions[{index}]",
            action=True,
        )
        if action is not None:
            action_keys.append(
                (
                    action.get("repository"),
                    action.get("path"),
                    action.get("commit"),
                    action.get("blob_sha256"),
                )
            )
    if action_keys != sorted(action_keys):
        diagnostics.append(f"{context}.actions are not in canonical ordinal order")
    if len(action_keys) != len(set(action_keys)):
        diagnostics.append(f"{context}.actions must be unique")
    expected_digest = canonical_sha256(
        {
            "caller": evaluator.get("caller"),
            "reusable": evaluator.get("reusable"),
            "actions": evaluator.get("actions"),
        }
    )
    if evaluator.get("definition_digest") != expected_digest:
        diagnostics.append(f"{context}.definition_digest does not match canonical evaluator material")
    return evaluator


def _authorization_projection(evaluator: dict[str, Any], stage: str) -> dict[str, Any]:
    caller = evaluator["caller"]
    authorized_caller = {
        "repository": caller["repository"],
        "workflow_path": caller["workflow_path"],
        "blob_sha256": caller["blob_sha256"],
    }
    material = {
        "stage": stage,
        "caller": authorized_caller,
        "reusable": evaluator["reusable"],
        "actions": evaluator["actions"],
    }
    return {**material, "closure_digest": canonical_sha256(material)}


def _evaluator_authorization_diagnostics(
    policy: dict[str, Any],
    evaluator: dict[str, Any],
    stage: str,
) -> list[str]:
    try:
        handoff_engine = _load_dependency_handoff_engine()
        handoff_engine.require_evaluator_authorized(policy, stage, evaluator)
        return []
    except Exception as exc:
        return [str(exc)]


def _load_active_policy(
    graph_root: pathlib.Path,
    projection: dict[str, Any],
) -> tuple[bytes, dict[str, Any]]:
    engine = _load_dependency_graph_engine()
    policy, raw, expected_projection = engine.load_policy_at_commit(graph_root, projection["commit"])
    if expected_projection != projection:
        raise ValueError("dependency_policy raw-byte coordinate does not match the sealed projection")
    return raw, policy


def _workflow_provenance(
    handoff: dict[str, Any],
    handoff_sha256: str,
    release_evaluator: dict[str, Any],
) -> dict[str, Any]:
    """Build historical v2 evaluator provenance for audit fixtures; v3 uses _current_workflow_provenance."""
    ci_evaluator = handoff["evaluator"]
    run = handoff["run"]
    ci = {
        "run": {
            "repository": run["repository"],
            "workflow_path": run["workflow_path"],
            "run_id": run["run_id"],
            "head_sha": run["candidate"],
        },
        "evidence_sha256": handoff_sha256,
        "caller": ci_evaluator["caller"],
        "reusable": ci_evaluator["reusable"],
        "actions": ci_evaluator["actions"],
    }
    release = {
        "caller": release_evaluator["caller"],
        "reusable": release_evaluator["reusable"],
        "actions": release_evaluator["actions"],
    }
    definition_material = {
        "ci": {"caller": ci["caller"], "reusable": ci["reusable"], "actions": ci["actions"]},
        "release": release,
    }
    return {"ci": ci, "release": release, "definition_digest": canonical_sha256(definition_material)}


def _exact_workflow_bytes(repository: pathlib.Path, commit: str, workflow_path: str) -> bytes:
    result = subprocess.run(
        ["git", "-C", str(repository), "show", f"{commit}:{workflow_path}"],
        capture_output=True,
        check=False,
    )
    if result.returncode != 0:
        raise ValueError(f"cannot resolve exact workflow source {commit}:{workflow_path}")
    return result.stdout


def _repository_resolves_exact_commit(repository: pathlib.Path, commit: str) -> bool:
    if not repository.is_dir() or not os.path.lexists(repository / ".git"):
        return False
    top_level = subprocess.run(
        ["git", "-C", str(repository), "rev-parse", "--show-toplevel"],
        capture_output=True,
        text=True,
        check=False,
    )
    if top_level.returncode != 0 or not top_level.stdout.strip():
        return False
    if pathlib.Path(top_level.stdout.strip()).resolve() != repository.resolve():
        return False
    object_type = subprocess.run(
        ["git", "-C", str(repository), "cat-file", "-t", commit],
        capture_output=True,
        text=True,
        check=False,
    )
    return object_type.returncode == 0 and object_type.stdout.strip() == "commit"


def _builds_execution_repository(graph_root: pathlib.Path, builds_execution_sha: str) -> pathlib.Path:
    execution_checkout = graph_root / ".hexalith/builds-execution"
    if os.path.lexists(execution_checkout):
        if _repository_resolves_exact_commit(execution_checkout, builds_execution_sha):
            return execution_checkout
        raise ValueError(
            "cannot resolve exact Builds execution commit from .hexalith/builds-execution"
        )
    catalog_checkout = graph_root / "references/Hexalith.Builds"
    if _repository_resolves_exact_commit(catalog_checkout, builds_execution_sha):
        return catalog_checkout
    raise ValueError(
        "cannot resolve exact Builds execution commit from .hexalith/builds-execution "
        "or references/Hexalith.Builds"
    )


def _source_workflow_provenance(
    proof: dict[str, Any],
    proof_sha256: str,
    graph_root: pathlib.Path,
    builds_execution_sha: str,
) -> dict[str, Any]:
    if not _valid_commit(builds_execution_sha):
        raise ValueError("builds-execution-sha must be an exact lowercase 40-hex commit")
    run = proof["run"]
    candidate = run["candidate"]
    gitlink = subprocess.run(
        ["git", "-C", str(graph_root), "ls-tree", candidate, "references/Hexalith.Builds"],
        capture_output=True,
        text=True,
        check=False,
    )
    fields = gitlink.stdout.strip().split()
    if gitlink.returncode != 0 or len(fields) < 3 or fields[0] != "160000" or not _valid_commit(fields[2]):
        raise ValueError("cannot resolve the candidate Builds gitlink")
    caller_bytes = _exact_workflow_bytes(graph_root, candidate, ".github/workflows/release.yml")
    if b"uses: ./.github/workflows/release-publish.yml" in caller_bytes:
        reusable_repository = "github.com/hexalith/hexalith.frontcomposer"
        reusable_path = ".github/workflows/release-publish.yml"
        reusable_commit = candidate
        reusable_bytes = _exact_workflow_bytes(graph_root, candidate, reusable_path)
    else:
        # Preserve the provenance of already-sealed releases from the former
        # Builds-owned reusable publisher.
        builds_root = _builds_execution_repository(graph_root, builds_execution_sha)
        reusable_repository = "github.com/hexalith/hexalith.builds"
        reusable_path = ".github/workflows/domain-release.yml"
        reusable_commit = builds_execution_sha
        reusable_bytes = _exact_workflow_bytes(builds_root, builds_execution_sha, reusable_path)
    ci = {
        "run": {
            "repository": run["repository"],
            "workflow_path": run["workflow_path"],
            "run_id": run["run_id"],
            "run_attempt": run["run_attempt"],
            "event": run["event"],
            "branch": run["branch"],
            "head_sha": candidate,
        },
        "evidence_sha256": proof_sha256,
    }
    release = {
        "caller": {
            "repository": "github.com/hexalith/hexalith.frontcomposer",
            "workflow_path": ".github/workflows/release.yml",
            "commit": candidate,
            "blob_sha256": hashlib.sha256(caller_bytes).hexdigest(),
        },
        "reusable": {
            "repository": reusable_repository,
            "workflow_path": reusable_path,
            "commit": reusable_commit,
            "blob_sha256": hashlib.sha256(reusable_bytes).hexdigest(),
        },
        "builds_execution_sha": builds_execution_sha,
    }
    return {"ci": ci, "release": release, "definition_digest": canonical_sha256({"ci": ci, "release": release})}


def _current_workflow_provenance(
    handoff: dict[str, Any],
    handoff_sha256: str,
    release_evaluator: dict[str, Any],
    graph_root: pathlib.Path,
    builds_execution_sha: str,
) -> dict[str, Any]:
    """Project authenticated evaluator evidence into the current exact-source schema."""
    provenance = _source_workflow_provenance(
        handoff,
        handoff_sha256,
        graph_root,
        builds_execution_sha,
    )
    release = provenance["release"]
    if release_evaluator.get("caller") != release["caller"]:
        raise ValueError("Release evaluator caller differs from the exact release workflow source")
    evaluator_reusable = release_evaluator.get("reusable")
    exact_reusable = release["reusable"]
    if evaluator_reusable != exact_reusable:
        # The active policy can pin the commit that introduced an unchanged local
        # publisher, while the release source is the later caller commit. Match
        # the exact bytes and require that policy commit to be its ancestor.
        matching_local_source = (
            isinstance(evaluator_reusable, dict)
            and exact_reusable["repository"] == "github.com/hexalith/hexalith.frontcomposer"
            and evaluator_reusable.get("repository") == exact_reusable["repository"]
            and evaluator_reusable.get("workflow_path") == exact_reusable["workflow_path"]
            and evaluator_reusable.get("blob_sha256") == exact_reusable["blob_sha256"]
            and _valid_commit(evaluator_reusable.get("commit"))
            and subprocess.run(
                [
                    "git", "-C", str(graph_root), "merge-base", "--is-ancestor",
                    evaluator_reusable["commit"], release["caller"]["commit"],
                ],
                capture_output=True,
                check=False,
            ).returncode == 0
            and hashlib.sha256(
                _exact_workflow_bytes(graph_root, evaluator_reusable["commit"], exact_reusable["workflow_path"])
            ).hexdigest() == exact_reusable["blob_sha256"]
        )
        if not matching_local_source:
            raise ValueError("Release evaluator reusable differs from the exact publisher source")
    return provenance


def _validate_source_workflow_provenance(value: Any, diagnostics: list[str]) -> dict[str, Any] | None:
    provenance = _exact_members(value, {"ci", "release", "definition_digest"}, "workflow_provenance", diagnostics)
    if provenance is None:
        return None
    ci = _exact_members(provenance.get("ci"), {"run", "evidence_sha256"}, "workflow_provenance.ci", diagnostics)
    release = _exact_members(
        provenance.get("release"),
        {"caller", "reusable", "builds_execution_sha"},
        "workflow_provenance.release",
        diagnostics,
    )
    if ci is not None:
        run = _exact_members(
            ci.get("run"),
            {"repository", "workflow_path", "run_id", "run_attempt", "event", "branch", "head_sha"},
            "workflow_provenance.ci.run",
            diagnostics,
        )
        if run is not None:
            if run.get("repository") != "github.com/hexalith/hexalith.frontcomposer" or run.get("workflow_path") != CI_WORKFLOW_PATH:
                diagnostics.append("workflow_provenance.ci.run repository/workflow_path mismatch")
            if run.get("event") != "push" or run.get("branch") != "main":
                diagnostics.append("workflow_provenance.ci.run must identify push CI on main")
            if not _positive_integer(run.get("run_id")) or not _positive_integer(run.get("run_attempt")):
                diagnostics.append("workflow_provenance.ci.run identity must contain positive integers")
            if not _valid_commit(run.get("head_sha")):
                diagnostics.append("workflow_provenance.ci.run.head_sha must be lowercase 40-hex")
        if not _valid_sha256(ci.get("evidence_sha256")):
            diagnostics.append("workflow_provenance.ci.evidence_sha256 must be lowercase SHA-256")
    if release is not None:
        caller = _validate_workflow_source(release.get("caller"), diagnostics, "workflow_provenance.release.caller")
        reusable = _validate_workflow_source(release.get("reusable"), diagnostics, "workflow_provenance.release.reusable")
        builds_sha = release.get("builds_execution_sha")
        if not _valid_commit(builds_sha):
            diagnostics.append("workflow_provenance.release.builds_execution_sha must be lowercase 40-hex")
        if caller is not None and caller.get("repository") != "github.com/hexalith/hexalith.frontcomposer":
            diagnostics.append("workflow_provenance.release.caller repository mismatch")
        if reusable is not None:
            old_publisher = (
                reusable.get("repository") == "github.com/hexalith/hexalith.builds"
                and reusable.get("workflow_path") == ".github/workflows/domain-release.yml"
                and reusable.get("commit") == builds_sha
            )
            caller_publisher = (
                reusable.get("repository") == "github.com/hexalith/hexalith.frontcomposer"
                and reusable.get("workflow_path") == ".github/workflows/release-publish.yml"
                and caller is not None
                and reusable.get("commit") == caller.get("commit")
            )
            if not old_publisher and not caller_publisher:
                diagnostics.append("workflow_provenance.release reusable Builds identity mismatch")
    if ci is not None and release is not None:
        expected = canonical_sha256({"ci": ci, "release": release})
        if provenance.get("definition_digest") != expected:
            diagnostics.append("workflow_provenance.definition_digest mismatch")
    return provenance


def _validate_workflow_provenance(
    value: Any,
    diagnostics: list[str],
) -> dict[str, Any] | None:
    provenance = _exact_members(value, {"ci", "release", "definition_digest"}, "workflow_provenance", diagnostics)
    if provenance is None:
        return None
    ci = _exact_members(
        provenance.get("ci"),
        {"run", "evidence_sha256", "caller", "reusable", "actions"},
        "workflow_provenance.ci",
        diagnostics,
    )
    release = _exact_members(
        provenance.get("release"),
        {"caller", "reusable", "actions"},
        "workflow_provenance.release",
        diagnostics,
    )
    ci_evaluator: dict[str, Any] | None = None
    release_evaluator: dict[str, Any] | None = None
    if ci is not None:
        run = _exact_members(
            ci.get("run"),
            {"repository", "workflow_path", "run_id", "head_sha"},
            "workflow_provenance.ci.run",
            diagnostics,
        )
        if run is not None:
            if not _valid_repository(run.get("repository")) or run.get("workflow_path") != CI_WORKFLOW_PATH:
                diagnostics.append("workflow_provenance.ci.run repository/workflow_path is malformed")
            if not _positive_integer(run.get("run_id")):
                diagnostics.append("workflow_provenance.ci.run.run_id must be a JSON integer >= 1")
            if not _valid_commit(run.get("head_sha")):
                diagnostics.append("workflow_provenance.ci.run.head_sha must be a lowercase 40-hex Git SHA-1")
        if not _valid_sha256(ci.get("evidence_sha256")):
            diagnostics.append("workflow_provenance.ci.evidence_sha256 must be a lowercase 64-hex SHA-256")
        ci_evaluator_value = {
            "caller": ci.get("caller"),
            "reusable": ci.get("reusable"),
            "actions": ci.get("actions"),
        }
        ci_evaluator_value["definition_digest"] = canonical_sha256(ci_evaluator_value)
        ci_evaluator = _validate_evaluator(ci_evaluator_value, diagnostics, "workflow_provenance.ci evaluator")
    if release is not None:
        release_evaluator_value = {
            "caller": release.get("caller"),
            "reusable": release.get("reusable"),
            "actions": release.get("actions"),
        }
        release_evaluator_value["definition_digest"] = canonical_sha256(release_evaluator_value)
        release_evaluator = _validate_evaluator(
            release_evaluator_value,
            diagnostics,
            "workflow_provenance.release evaluator",
        )
    if ci is not None and release is not None:
        expected = canonical_sha256(
            {
                "ci": {"caller": ci.get("caller"), "reusable": ci.get("reusable"), "actions": ci.get("actions")},
                "release": release,
            }
        )
        if provenance.get("definition_digest") != expected:
            diagnostics.append("workflow_provenance.definition_digest does not match canonical CI/Release sources")
    elif not _valid_sha256(provenance.get("definition_digest")):
        diagnostics.append("workflow_provenance.definition_digest must be a lowercase 64-hex SHA-256")
    return provenance


def _provenance_evaluators(provenance: dict[str, Any]) -> tuple[dict[str, Any], dict[str, Any]]:
    ci = provenance["ci"]
    release = provenance["release"]
    ci_evaluator = {
        "caller": ci["caller"],
        "reusable": ci["reusable"],
        "actions": ci["actions"],
    }
    ci_evaluator["definition_digest"] = canonical_sha256(ci_evaluator)
    release_evaluator = {
        "caller": release["caller"],
        "reusable": release["reusable"],
        "actions": release["actions"],
    }
    release_evaluator["definition_digest"] = canonical_sha256(release_evaluator)
    return ci_evaluator, release_evaluator


def normalize_under_root(root: pathlib.Path, name: str) -> pathlib.Path:
    if os.path.isabs(name):
        raise SystemExit("evidence path must be relative")
    resolved_root = root.resolve()
    candidate = (resolved_root / name).resolve()
    if resolved_root != candidate and resolved_root not in candidate.parents:
        raise SystemExit("evidence path escapes approved root")
    return candidate


def require_trusted_context(args: argparse.Namespace) -> None:
    allowed_event = args.event_name in {"push", "schedule", "workflow_dispatch", "workflow_run"}
    protected = _cli_bool(args.ref_protected, field="ref_protected")
    trusted_ref = args.ref in {"refs/heads/main", "main"} or protected
    fork = _cli_bool(args.from_fork, field="from_fork")
    if not allowed_event or not trusted_ref or fork:
        raise SystemExit("release write rejected: trusted release/main context required")


def project_property(project: pathlib.Path, name: str) -> str:
    """Return the first nonblank, unconditional project-level property value."""
    root = ET.parse(project).getroot()
    # Groups nested in Choose or Target depend on MSBuild control flow.
    for group in root.findall("PropertyGroup"):
        if "Condition" in group.attrib:
            continue
        for prop in group.findall(name):
            if "Condition" not in prop.attrib and prop.text and prop.text.strip():
                return prop.text.strip()
    return ""


def package_id(project: pathlib.Path) -> str:
    return project_property(project, "PackageId") or project.stem


def is_packable(project: pathlib.Path) -> bool:
    value = project_property(project, "IsPackable")
    return value.lower() != "false"


# CR-12-4-P129 (round-6): two-tier denylist. `_INVENTORY_FIRST_COMPONENT_DENYLIST`
# matches only when the FIRST path component equals one of the entries — this fixes
# the prior `set(parts) & DENYLIST` bug that silently excluded any path containing
# `src`/`bin`/etc. as a nested component (e.g., `tools/src/foo.csproj`). The
# `_INVENTORY_ANY_COMPONENT_DENYLIST` keeps the broader pattern for genuine build
# artifact directories that may appear at any depth (`bin/`, `obj/`, etc.).
# `samples`, `tests`, `perf`, `tools` are now explicitly excluded from the
# unexpected-packable scan because they are first-class non-packable surfaces;
# previously the scan relied on every csproj declaring `<IsPackable>false</IsPackable>`,
# which `dotnet new` does not emit by default.
_INVENTORY_FIRST_COMPONENT_DENYLIST = {
    "src",          # primary inventory surface — scanned separately by discover_projects
    "samples",      # sample/demo projects
    "tests",        # test projects
    "perf",         # benchmark projects
    "tools",        # developer tooling
    "_bmad-output",
    "_bmad",
    "artifacts",    # generated docs snippets etc.
    "release-evidence",
    "nupkgs",
    # Ephemeral Hexalith.Builds checkout used by Release prepare-candidate /
    # domain-release (`.hexalith/builds-execution`). Not a FrontComposer package
    # surface; Builds ships its own packable tool projects (Evidence.Cli /
    # Module.Cli). Submodule roots under references/ are excluded separately.
    ".hexalith",
}
_INVENTORY_ANY_COMPONENT_DENYLIST = {
    "bin",
    "obj",
    "node_modules",
    ".git",
    "testresults",
}


def discover_projects(repo: pathlib.Path) -> list[pathlib.Path]:
    src = repo / "src"
    projects = []
    for project in src.rglob("*.csproj"):
        parts = {p.lower() for p in project.parts}
        if "bin" not in parts and "obj" not in parts:
            projects.append(project)
    return sorted(projects, key=lambda p: str(p.relative_to(repo)).replace("\\", "/"))


def _is_submodule_root(repo: pathlib.Path, directory: pathlib.Path) -> bool:
    """Return True when `directory` lies inside one of the repo's git submodule roots.

    CR-12-4-P139 (round-6): parse `.gitmodules` via `configparser` rather than naive
    `startswith("path")` + `partition("=")`. The prior parsing matched any key
    starting with "path" (e.g., `pathological = ...`), did not strip surrounding
    quotes, and ignored trailing comments.
    """
    import configparser
    gitmodules = repo / ".gitmodules"
    if not gitmodules.exists():
        return False
    try:
        text = gitmodules.read_text(encoding="utf-8")
    except OSError:
        return False
    parser = configparser.ConfigParser()
    parser.optionxform = str  # preserve case for key names
    try:
        parser.read_string(text)
    except configparser.Error:
        return False
    submodule_paths: set[str] = set()
    for section in parser.sections():
        path_value = parser.get(section, "path", fallback="").strip().strip('"').strip("'")
        if path_value:
            submodule_paths.add(path_value.replace("\\", "/"))
    rel = str(directory.relative_to(repo)).replace("\\", "/")
    return rel in submodule_paths or any(rel.startswith(path + "/") for path in submodule_paths)


def discover_unexpected_packable_outside_src(repo: pathlib.Path) -> list[pathlib.Path]:
    """Scan the repo for packable projects that should NOT be packable.

    CR-12-4-P104 (round-5): the primary inventory diff (`discover_projects`) is keyed on
    `src/` to preserve the expected-inventory contract. AC4 also requires that no
    unexpected project outside `src/` is packable, including by SDK default. Build
    artifacts, submodule roots, and generated trees are excluded. Engineering
    tool projects are scanned and must declare `IsPackable=false` to opt out.
    """
    unexpected = []
    for project in repo.rglob("*.csproj"):
        parts_lower = [p.lower() for p in project.relative_to(repo).parts]
        # CR-12-4-P129 (round-6): first-component check (anchored) plus any-component
        # check for build-artifact directories. See denylist comment above for
        # rationale.
        if parts_lower and parts_lower[0] in _INVENTORY_FIRST_COMPONENT_DENYLIST:
            continue
        if set(parts_lower) & _INVENTORY_ANY_COMPONENT_DENYLIST:
            continue
        if _is_submodule_root(repo, project.parent):
            continue
        if not is_packable(project):
            continue
        unexpected.append(project)
    return sorted(unexpected, key=lambda p: str(p.relative_to(repo)).replace("\\", "/"))


def is_placeholder(value: Any) -> bool:
    text = str(value or "")
    return not text or text.startswith("pending-")


def looks_like_sha256(value: Any) -> bool:
    return bool(SHA256_RE.fullmatch(str(value or "")))


def parse_strict_bool(value: Any, *, field: str, default: bool = False) -> tuple[bool, str | None]:
    """Strict security-flag boolean (true/false only, case-insensitive). Empty -> default.

    CR-12-4-P237 (round-10, EC-9): when the caller supplies ``None`` for a security-flag
    field (e.g., ``checks.concurrent_same_version`` missing from a direct-evidence payload),
    emit a typed diagnostic instead of silently returning ``default``. Direct-evidence mode
    previously fail-opened on missing keys; CLI mode defaulted to ``"true"`` which fails
    closed. The typed diagnostic forces the caller (``classify_release_payload``) to surface
    the missing-flag as a blocker. Callers that legitimately want a default on ``None`` can
    detect the diagnostic and choose to ignore it; the security-flag loop in
    ``classify_release_payload`` treats every diagnostic as blocking, restoring symmetry
    with the CLI-default fail-closed path.
    """
    if isinstance(value, bool):
        return value, None
    if value is None:
        return default, f"{field} must be true or false; actual=<missing>"
    text = str(value).strip().lower()
    if text == "":
        return default, f"{field} must be true or false; actual=<empty>"
    if text in TRUTHY_LITERALS:
        return True, None
    if text in FALSY_LITERALS:
        return False, None
    return default, f"{field} must be true or false; actual={sanitize(value)}"


def parse_approval_bool(value: Any, *, field: str, default: bool = False) -> tuple[bool, str | None]:
    """Approval-domain boolean (literal ``true``/``false`` only after CR-12-4-P184).

    CR-12-4-P199 (round-8): the prior docstring still listed ``yes/no/1/0/approved/denied``
    aliases. Round-7 CR-12-4-P184 collapsed ``APPROVAL_TRUTHY`` / ``APPROVAL_FALSY`` to
    the literal ``{"true"}`` / ``{"false"}`` sets — every other vocabulary now returns a
    typed diagnostic so this helper matches the bash gate at
    ``.github/workflows/release.yml`` (Release-owner-approval-gate step), which itself
    rejects any non-literal value.
    """
    if isinstance(value, bool):
        return value, None
    text = "" if value is None else str(value).strip().lower()
    if text == "":
        return default, None
    if text in APPROVAL_TRUTHY:
        return True, None
    if text in APPROVAL_FALSY:
        return False, None
    accepted = sorted(APPROVAL_TRUTHY | APPROVAL_FALSY)
    return default, f"{field} must be one of {accepted}; actual={sanitize(value)}"


def _is_iso_date_only(text: str) -> bool:
    """Recognize valid ISO calendar and week dates on either side of Python 3.11."""
    # Use the same separator throughout, and validate actual dates after shape matching.
    calendar = re.fullmatch(r"([0-9]{4})(-?)([0-9]{2})\2([0-9]{2})", text)
    week_date = re.fullmatch(r"([0-9]{4})(-?)W([0-9]{2})(?:\2([0-9]))?", text)
    try:
        if calendar:
            year, _, month, day = calendar.groups()
            dt.date(int(year), int(month), int(day))
            return True
        if week_date:
            year, _, week, weekday = week_date.groups()
            dt.date.fromisocalendar(int(year), int(week), int(weekday or "1"))
            return True
    except ValueError:
        pass
    return False


def _normalize_utc_now(now: dt.datetime) -> dt.datetime:
    """Validate and convert an injected clock instant to UTC."""
    if not isinstance(now, dt.datetime):
        raise TypeError("now must be a timezone-aware datetime")
    if now.tzinfo is None or now.utcoffset() is None:
        raise ValueError("now must be timezone-aware")
    try:
        return now.astimezone(dt.timezone.utc)
    except OverflowError as exc:
        raise ValueError("now is out of range when converted to UTC") from exc


def parse_expiry(value: Any) -> tuple[dt.datetime | None, str | None]:
    """Parse a timezone-aware ISO-8601 datetime into a UTC datetime.

    CR-12-4-P152 (round-7): returns the full UTC datetime rather than its `.date()`.
    Date-only comparison previously fired off-by-one for expiries with sub-day TZ
    offsets (e.g., `2026-12-31T00:00:00-12:00` is 2027-01-01 12:00Z, which compares
    against `dt.date(2027, 1, 1)` as already-expired even though the boundary clock
    moment is in the future). Returning the full datetime lets callers compare
    against `dt.datetime.now(dt.timezone.utc)` directly.
    """
    if value is None or str(value).strip() == "":
        return None, "expires_at is missing"
    text = str(value).strip()
    if _is_iso_date_only(text):
        return None, "expires_at must be a timezone-aware ISO-8601 datetime; date-only values are interpreted ambiguously across release-owner time zones"
    try:
        normalized = f"{text[:-1]}+00:00" if text.endswith("Z") else text
        parsed = dt.datetime.fromisoformat(normalized)
    except ValueError:
        return None, f"expires_at must be a timezone-aware ISO-8601 datetime; actual={sanitize(value)}"
    if parsed.tzinfo is None or parsed.utcoffset() is None:
        return None, "expires_at must include a timezone offset or Z suffix"
    try:
        return parsed.astimezone(dt.timezone.utc), None
    except OverflowError:
        return None, "expires_at is out of range when converted to UTC"


def parse_release_timestamp(value: Any, field: str, *, now: dt.datetime) -> tuple[dt.datetime | None, str | None]:
    """Parse a required release-governance timestamp.

    This mirrors the fallback-expiry parser's date-only rejection, but does not require
    the timestamp to be in the future. Fallback approval timestamps document when the
    owner accepted the risk; they must be precise enough to audit across time zones.
    """
    if value is None or str(value).strip() == "":
        return None, f"{field} is missing"
    text = str(value).strip()
    if _is_iso_date_only(text):
        return None, f"{field} must be a timezone-aware ISO-8601 datetime; date-only values are ambiguous"
    try:
        normalized = f"{text[:-1]}+00:00" if text.endswith("Z") else text
        parsed = dt.datetime.fromisoformat(normalized)
    except ValueError:
        return None, f"{field} must be a timezone-aware ISO-8601 datetime; actual={sanitize(value)}"
    if parsed.tzinfo is None or parsed.utcoffset() is None:
        return None, f"{field} must include a timezone offset or Z suffix"
    try:
        parsed_utc = parsed.astimezone(dt.timezone.utc)
    except OverflowError:
        return None, f"{field} is out of range when converted to UTC"
    if parsed_utc - now > _FALLBACK_APPROVAL_FUTURE_TOLERANCE:
        return None, f"{field} must not be in the future"
    return parsed_utc, None


def fingerprint_diff(current: dict[str, str], baseline: dict[str, str]) -> list[str]:
    """Compare two fingerprint maps and return per-file diagnostics for drift.

    The literal sentinel `"missing"` is always treated as drift, so deleting a required
    release-definition file fails closed even when the baseline also lost it.
    """
    diagnostics: list[str] = []
    for name, expected in baseline.items():
        actual = current.get(name, "missing")
        if actual == "missing":
            diagnostics.append(f"{name}: file is missing on disk (baseline={expected})")
        elif expected == "missing":
            diagnostics.append(f"{name}: baseline records file as missing (current={actual})")
        elif expected != actual:
            diagnostics.append(f"{name}: fingerprint {actual} != baseline {expected} (re-run prepare-manifest to refresh the baseline after legitimate release-definition changes)")
    for name in current:
        if name not in baseline:
            diagnostics.append(f"{name}: fingerprint has no baseline entry (re-run prepare-manifest to refresh the baseline after legitimate release-definition changes)")
    return diagnostics


def deep_merge(base: Any, override: Any) -> Any:
    """Overlay an offline verification fixture without mutating its inputs."""
    # The fixture runner defaults omitted case overrides to an empty root object.
    if isinstance(override, dict) and not override:
        return copy.deepcopy(base)
    return _merge_fixture_override(base, override)


def _merge_fixture_override(base: Any, override: Any) -> Any:
    if override is None:
        return copy.deepcopy(base)
    if isinstance(override, dict):
        if not override:
            return {}
        merged = copy.deepcopy(base) if isinstance(base, dict) else {}
        for key, value in override.items():
            if isinstance(value, dict) and len(value) == 1 and value.get("$delete") is True:
                merged.pop(key, None)
            else:
                merged[key] = _merge_fixture_override(merged.get(key), value)
        return merged
    if isinstance(override, list):
        if not override:
            return []
        merged = copy.deepcopy(base) if isinstance(base, list) else []
        for index, value in enumerate(override):
            if index < len(merged):
                merged[index] = _merge_fixture_override(merged[index], value)
            else:
                merged.append(_merge_fixture_override(None, value))
        return merged
    return override


def _manifest_v2_diagnostics(
    manifest: dict[str, Any],
    *,
    require_seal: bool,
) -> list[str]:
    diagnostics: list[str] = []
    required = {
        "manifest_schema",
        "commit_sha",
        "tag",
        "run_id",
        "workflow_ref",
        "sbom_hash",
        "benchmark_summary_hash",
        "packages",
        "release_definition_fingerprints",
        "package_set_fingerprint",
        "helper_version",
        "dependency_graph",
        "dependency_policy",
        "workflow_provenance",
    }
    optional = {"attestation_bundle", "test_count"}
    if require_seal:
        required.add("seal")
    else:
        optional.add("seal")
    missing_required = sorted(required - set(manifest))
    unknown = sorted(set(manifest) - required - optional)
    if missing_required:
        diagnostics.append(f"manifest missing required v2 member(s): {', '.join(missing_required)}")
    if unknown:
        diagnostics.append(f"manifest has unknown v2 member(s): {', '.join(unknown)}")
    if manifest.get("manifest_schema") not in {MANIFEST_SCHEMA, CURRENT_MANIFEST_SCHEMA}:
        diagnostics.append(f"manifest_schema must be {MANIFEST_SCHEMA!r} or {CURRENT_MANIFEST_SCHEMA!r}")
    if not _valid_commit(manifest.get("commit_sha")):
        diagnostics.append("manifest commit_sha must be a lowercase 40-hex Git SHA-1 and cannot be 'local'")
    graph = _validate_graph(manifest.get("dependency_graph"), diagnostics)
    policy = _validate_policy_projection(manifest.get("dependency_policy"), diagnostics)
    provenance = (
        _validate_source_workflow_provenance(manifest.get("workflow_provenance"), diagnostics)
        if manifest.get("manifest_schema") == CURRENT_MANIFEST_SCHEMA
        else _validate_workflow_provenance(manifest.get("workflow_provenance"), diagnostics)
    )
    if graph is not None:
        root = graph.get("root") if isinstance(graph.get("root"), dict) else {}
        if root.get("commit") != manifest.get("commit_sha"):
            diagnostics.append("manifest commit_sha does not match dependency_graph.root.commit")
        if policy is not None and policy.get("repository") != root.get("repository"):
            diagnostics.append("dependency_policy.repository does not match dependency_graph.root.repository")
        if provenance is not None:
            ci = provenance.get("ci") if isinstance(provenance.get("ci"), dict) else {}
            run = ci.get("run") if isinstance(ci.get("run"), dict) else {}
            if run.get("head_sha") != root.get("commit"):
                diagnostics.append("workflow_provenance CI head does not match dependency_graph.root.commit")
            if run.get("repository") != root.get("repository"):
                diagnostics.append("workflow_provenance CI repository does not match dependency_graph.root.repository")
    helper = _exact_members(
        manifest.get("helper_version"),
        {"version", "content_sha256"},
        "helper_version",
        diagnostics,
    )
    if helper is not None:
        version = helper.get("version")
        if not isinstance(version, str) or re.fullmatch(r"^\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?$", version) is None:
            diagnostics.append("helper_version.version must be a non-empty semantic version")
        if not _valid_sha256(helper.get("content_sha256")):
            diagnostics.append("helper_version.content_sha256 must be a lowercase 64-hex SHA-256")
    fingerprints = manifest.get("release_definition_fingerprints")
    if isinstance(fingerprints, dict):
        definition_files = RELEASE_DEFINITION_FILES
        if (
            manifest.get("manifest_schema") == MANIFEST_SCHEMA
            and set(fingerprints) == set(LEGACY_MANIFEST_RELEASE_DEFINITION_FILES)
        ):
            definition_files = LEGACY_MANIFEST_RELEASE_DEFINITION_FILES
        missing_fingerprints = sorted(set(definition_files) - set(fingerprints))
        unknown_fingerprints = sorted(set(fingerprints) - set(definition_files))
        if missing_fingerprints:
            diagnostics.append(
                "manifest release_definition_fingerprints missing required path(s): "
                + ", ".join(missing_fingerprints)
            )
        if unknown_fingerprints:
            diagnostics.append(
                "manifest release_definition_fingerprints has unknown path(s): "
                + ", ".join(unknown_fingerprints)
            )
        for name, value in fingerprints.items():
            if value != "missing" and not _valid_sha256(value):
                diagnostics.append(f"manifest release_definition_fingerprints[{name!r}] must be 'missing' or lowercase SHA-256")
    if not _valid_sha256(manifest.get("package_set_fingerprint")):
        diagnostics.append("manifest package_set_fingerprint must be a lowercase 64-hex SHA-256")
    packages = manifest.get("packages")
    if isinstance(packages, list):
        package_ids: set[str] = set()
        for index, row in enumerate(packages):
            package_members = (
                LEGACY_SIGNED_PACKAGE_MEMBERS
                if manifest.get("manifest_schema") == MANIFEST_SCHEMA
                else CURRENT_PACKAGE_MEMBERS
            )
            package = _exact_members(row, package_members, f"packages[{index}]", diagnostics)
            if package is None:
                continue
            package_id = package.get("package_id")
            if not isinstance(package_id, str) or not package_id or not _is_ascii(package_id):
                diagnostics.append(f"packages[{index}].package_id must be a non-empty ASCII string")
            elif package_id in package_ids:
                diagnostics.append(f"packages[{index}].package_id is duplicated")
            else:
                package_ids.add(package_id)
            if package.get("commit_sha") != manifest.get("commit_sha"):
                diagnostics.append(f"packages[{index}].commit_sha does not match manifest commit_sha")
    if (
        "attestation_bundle" in manifest
        and manifest.get("attestation_bundle") is not None
        and manifest.get("attestation_bundle") is not False
    ):
        bundle = _exact_members(
            manifest.get("attestation_bundle"),
            {"path", "sha256"},
            "attestation_bundle",
            diagnostics,
        )
        if bundle is not None:
            if not _valid_path(bundle.get("path")):
                diagnostics.append("attestation_bundle.path must be a normalized relative ASCII POSIX path")
            if not _valid_sha256(bundle.get("sha256")):
                diagnostics.append("attestation_bundle.sha256 must be a lowercase 64-hex SHA-256")
    if require_seal:
        seal = _exact_members(manifest.get("seal"), {"algorithm", "hash", "sealed_at"}, "seal", diagnostics)
        if seal is not None:
            if seal.get("algorithm") != "sha256" or not _valid_sha256(seal.get("hash")):
                diagnostics.append("seal must identify a lowercase SHA-256 hash")
            sealed_at = seal.get("sealed_at")
            if not isinstance(sealed_at, str) or not sealed_at:
                diagnostics.append("seal.sealed_at must be a non-empty timestamp string")
    return diagnostics


def _live_manifest_v2_diagnostics(
    manifest: dict[str, Any],
    graph_root: pathlib.Path,
) -> list[str]:
    diagnostics: list[str] = []
    graph = manifest.get("dependency_graph")
    projection = manifest.get("dependency_policy")
    provenance = manifest.get("workflow_provenance")
    if not isinstance(graph, dict) or not isinstance(projection, dict) or not isinstance(provenance, dict):
        return diagnostics
    try:
        _, policy = _load_active_policy(graph_root, projection)
        engine = _load_dependency_graph_engine()
        root = graph["root"]
        recomputed = engine.collect_graph(graph_root, root["repository"], manifest["commit_sha"], policy, event_base=projection["commit"])
        if recomputed != graph:
            diagnostics.append("dependency-graph drift: live exact-commit graph/catalog evidence differs from the sealed graph")
        if manifest.get("manifest_schema") == CURRENT_MANIFEST_SCHEMA:
            ci = provenance["ci"]
            release = provenance["release"]
            if ci["run"]["head_sha"] != manifest["commit_sha"]:
                diagnostics.append("exact-source CI head does not match manifest commit")
            proof_path = graph_root / "release-evidence/dependency-release-source.json"
            proof_raw, proof_value = _read_bounded_strict_json(
                proof_path,
                "exact-source CI proof",
                max_bytes=MAX_HANDOFF_BYTES,
            )
            if hashlib.sha256(proof_raw).hexdigest() != ci["evidence_sha256"]:
                diagnostics.append("exact-source CI proof bytes differ from sealed provenance")
            handoff_engine = _load_dependency_handoff_engine()
            if proof_value.get("schema") == handoff_engine.SOURCE_PROOF_SCHEMA:
                proof = handoff_engine.validate_source_proof(proof_value, root=graph_root)
            elif proof_value.get("schema") == handoff_engine.CI_HANDOFF_SCHEMA:
                proof = handoff_engine.validate_ci_handoff(proof_value, root=graph_root)
            else:
                raise ValueError("dependency release source evidence has an unsupported schema")
            if proof["run"]["candidate"] != manifest["commit_sha"] or proof["dependency_graph"] != graph or proof["dependency_policy"] != projection:
                diagnostics.append("exact-source CI proof projection differs from the sealed manifest")
            caller_bytes = _exact_workflow_bytes(
                graph_root, manifest["commit_sha"], release["caller"]["workflow_path"]
            )
            if hashlib.sha256(caller_bytes).hexdigest() != release["caller"]["blob_sha256"]:
                diagnostics.append("exact release caller workflow bytes differ from sealed provenance")
            gitlink = subprocess.run(
                ["git", "-C", str(graph_root), "ls-tree", manifest["commit_sha"], "references/Hexalith.Builds"],
                capture_output=True,
                text=True,
                check=False,
            )
            fields = gitlink.stdout.strip().split()
            builds_sha = release["builds_execution_sha"]
            if gitlink.returncode != 0 or len(fields) < 3 or fields[0] != "160000" or not _valid_commit(fields[2]):
                diagnostics.append("cannot resolve the candidate Builds gitlink")
            else:
                builds_root = _builds_execution_repository(graph_root, builds_sha)
                reusable = release["reusable"]
                if reusable["repository"] == "github.com/hexalith/hexalith.frontcomposer":
                    reusable_root = graph_root
                elif reusable["repository"] == "github.com/hexalith/hexalith.builds":
                    reusable_root = builds_root
                else:
                    raise ValueError("sealed reusable workflow repository is unsupported")
                reusable_bytes = _exact_workflow_bytes(
                    reusable_root,
                    reusable["commit"],
                    reusable["workflow_path"],
                )
                if hashlib.sha256(reusable_bytes).hexdigest() != reusable["blob_sha256"]:
                    diagnostics.append("exact reusable workflow bytes differ from sealed provenance")
        else:
            ci_evaluator, release_evaluator = _provenance_evaluators(provenance)
            diagnostics.extend(_evaluator_authorization_diagnostics(policy, ci_evaluator, "ci"))
            diagnostics.extend(_evaluator_authorization_diagnostics(policy, release_evaluator, "release"))
    except (KeyError, TypeError, ValueError, OSError, subprocess.SubprocessError) as exc:
        diagnostics.append(f"live dependency provenance verification failed: {sanitize(exc)}")
    except Exception as exc:
        diagnostics.append(f"live dependency provenance verification failed: {sanitize(exc)}")
    return diagnostics


def _parse_test_count(raw: Any, *, field: str) -> tuple[int | None, str | None]:
    """Strictly parse a test_count value as an integer, failing closed on booleans/floats/non-numeric values."""
    if isinstance(raw, bool):
        return None, f"{field} must not be boolean; actual={sanitize(raw)}"
    if raw is None:
        return None, f"{field} must be numeric; actual=null"
    if isinstance(raw, int):
        return raw, None
    if isinstance(raw, float):
        return None, f"{field} must be an integer; actual={sanitize(raw)}"
    if isinstance(raw, str):
        if re.fullmatch(r"-?[0-9]+", raw) is not None:
            return int(raw, 10), None
        return None, f"{field} must be numeric; actual={sanitize(raw)}"
    return None, f"{field} must be numeric; actual={sanitize(raw)}"


def manifest_diagnostics(
    manifest: dict[str, Any],
    root: pathlib.Path | None = None,
    *,
    graph_root: pathlib.Path | None = None,
    enforce_v2: bool = True,
) -> list[str]:
    if root is not None and not os.path.isdir(root):
        return [_MANIFEST_ROOT_DIAGNOSTIC]
    diagnostics: list[str] = []
    if enforce_v2:
        diagnostics.extend(_manifest_v2_diagnostics(manifest, require_seal=True))
    rows = manifest.get("packages", [])
    row_items = rows if isinstance(rows, list) else []
    typed_rows = [row for row in row_items if isinstance(row, dict)]
    if isinstance(rows, list) and len(typed_rows) != len(rows):
        diagnostics.append("package rows must be objects")
    if not isinstance(rows, list) or not rows:
        diagnostics.append("package rows are required")
    if isinstance(rows, list):
        versions = {row.get("version") for row in typed_rows}
        if None in versions or "" in versions:
            diagnostics.append("package version evidence is required for every row")
        if len(versions) > 1:
            diagnostics.append("lockstep version drift")
    for row in typed_rows:
        for field in REQUIRED_ROW_FIELDS:
            if not row.get(field):
                diagnostics.append(f"{row.get('package_id', '<unknown>')}: missing {field}")
        legacy_signed_row = manifest.get("manifest_schema") == MANIFEST_SCHEMA
        if legacy_signed_row:
            if row.get("signing_status") != "verified":
                diagnostics.append(f"{row.get('package_id')}: legacy author signing not verified")
            if row.get("timestamp_status") != "verified":
                diagnostics.append(f"{row.get('package_id')}: legacy author timestamp not verified")
        if row.get("attestation_status") not in {"attested", "approved-unsupported"}:
            diagnostics.append(f"{row.get('package_id')}: attestation state invalid")
        if str(row.get("checksum", "")).startswith("pending-") or not looks_like_sha256(row.get("checksum")):
            diagnostics.append(f"{row.get('package_id')}: checksum must be a concrete sha256")
        normalized_artifact_path = str(row.get("artifact_path", "")).replace("\\", "/")
        expected_directory = "nupkgs-signed" if legacy_signed_row else "nupkgs"
        if (
            not normalized_artifact_path.startswith(f"{expected_directory}/")
            or normalized_artifact_path.count("/") != 1
            or not normalized_artifact_path.endswith(".nupkg")
            or not _valid_path(normalized_artifact_path)
        ):
            diagnostics.append(
                f"{row.get('package_id')}: manifest artifact must be a normalized {expected_directory}/*.nupkg path"
            )
        elif root is not None:
            # The validated path has exactly one parent beneath the root. Check it
            # first so an artifact lookup cannot traverse a known symlink or junction.
            # Both checks must use unresolved paths: resolve() follows redirects.
            try:
                directory = root / expected_directory
                unresolved_candidate = root / normalized_artifact_path
                if any(path.is_symlink() or _is_reparse_point(path) for path in (directory, unresolved_candidate)):
                    diagnostics.append(f"{row.get('package_id')}: sealed artifact must not be a symlink or NTFS junction")
                    continue
                artifact = normalize_under_root(root, normalized_artifact_path)
                if not artifact.exists():
                    diagnostics.append(f"{row.get('package_id')}: sealed artifact missing on disk")
                elif not artifact.is_file():
                    diagnostics.append(f"{row.get('package_id')}: sealed artifact must be a file")
                elif artifact.stat().st_size == 0:
                    diagnostics.append(f"{row.get('package_id')}: sealed artifact must not be empty")
                elif looks_like_sha256(row.get("checksum")) and sha256_file(artifact) != row.get("checksum"):
                    diagnostics.append(f"{row.get('package_id')}: sealed artifact checksum does not match on-disk artifact")
            except SystemExit as exc:
                diagnostics.append(f"{row.get('package_id')}: artifact path invalid: {exc}")
            except OSError:
                diagnostics.append(f"{row.get('package_id')}: could not read sealed artifact from disk")
        # REL-3 review BH-1/VG-3/EC-6 (2026-07-18): symbol integrity is part of the
        # seal. A path-shaped symbol_artifact row MUST carry a concrete sealed
        # symbol_checksum; when a root is supplied the on-disk (or downloaded)
        # .snupkg bytes must hash-match it. A missing sealed hash is a hard
        # diagnostic, never a silent skip — the fail-open seam the review closed.
        symbol_artifact_value = str(row.get("symbol_artifact", "")).replace("\\", "/")
        if symbol_artifact_value.endswith(".snupkg"):
            symbol_checksum_value = row.get("symbol_checksum")
            if not looks_like_sha256(symbol_checksum_value):
                diagnostics.append(f"{row.get('package_id')}: symbol_checksum must be a concrete sha256 for symbol packages")
            elif root is not None:
                if os.path.isabs(symbol_artifact_value):
                    diagnostics.append(f"{row.get('package_id')}: symbol path invalid: evidence path must be relative")
                else:
                    try:
                        symbol_file = normalize_under_root(root, symbol_artifact_value)
                        if not symbol_file.is_file():
                            diagnostics.append(f"{row.get('package_id')}: sealed symbol package missing on disk")
                        elif sha256_file(symbol_file) != symbol_checksum_value:
                            diagnostics.append(f"{row.get('package_id')}: sealed symbol checksum does not match on-disk symbol package")
                    except SystemExit as exc:
                        diagnostics.append(f"{row.get('package_id')}: symbol path invalid: {exc}")
                    except OSError:
                        diagnostics.append(f"{row.get('package_id')}: could not read sealed symbol package from disk")
    for field in ["commit_sha", "tag", "run_id", "workflow_ref", "sbom_hash", "benchmark_summary_hash"]:
        if not manifest.get(field):
            diagnostics.append(f"manifest missing {field}")
    sbom_hash = manifest.get("sbom_hash")
    if sbom_hash and (str(sbom_hash).startswith("pending-") or not looks_like_sha256(sbom_hash)):
        diagnostics.append("manifest sbom_hash must be a concrete sha256")
    benchmark_hash = manifest.get("benchmark_summary_hash")
    if benchmark_hash and (str(benchmark_hash).startswith("pending-") or not looks_like_sha256(benchmark_hash)):
        diagnostics.append("manifest benchmark_summary_hash must be a concrete sha256")
    # CR-12-4-Def77 (DW-1536): when a manifest carries an optional test_count, validate
    # its integer type and positive value so malformed or boolean counts fail closed.
    if "test_count" in manifest:
        manifest_test_count, manifest_test_count_diag = _parse_test_count(
            manifest["test_count"],
            field="manifest.test_count",
        )
        if manifest_test_count_diag is not None:
            diagnostics.append(manifest_test_count_diag)
        elif manifest_test_count is not None and manifest_test_count <= 0:
            diagnostics.append(f"manifest.test_count must be positive; actual={manifest_test_count}")
    seal = manifest.get("seal", {})
    if not isinstance(seal, dict) or seal.get("algorithm") != "sha256" or not looks_like_sha256(seal.get("hash")):
        diagnostics.append("manifest seal with sha256 hash is required")
    else:
        canonical = json.dumps({k: v for k, v in manifest.items() if k != "seal"}, sort_keys=True, separators=(",", ":"))
        if seal.get("hash") != sha256_text(canonical):
            diagnostics.append("manifest seal hash does not match manifest contents")
    # Release-definition drift: when a root is provided, recompute current fingerprints
    # and compare to the manifest's embedded baseline. The baseline is written by
    # prepare_manifest, so absence from the manifest is itself a drift signal.
    # CR-12-4-Def23: enforce the structural presence + non-emptiness of
    # release_definition_fingerprints ALWAYS — including under --no-root offline
    # fixture verification — so replayed evidence carrying a missing or empty baseline
    # cannot authorize publishing. The drift comparison against on-disk files still
    # requires a root.
    embedded = manifest.get("release_definition_fingerprints")
    if embedded is None:
        diagnostics.append("manifest missing release_definition_fingerprints")
    elif not isinstance(embedded, dict):
        diagnostics.append("manifest release_definition_fingerprints must be an object")
    elif not embedded:
        diagnostics.append("manifest release_definition_fingerprints must not be empty")
    elif root is not None:
        current = release_definition_fingerprints(root)
        for drift in fingerprint_diff(current, embedded):
            diagnostics.append(f"release-definition drift: {drift}")
    if root is not None:
        # CR-12-4-P215 (round-8): verify the sealed `helper_version` against the live
        # helper. Mismatch on `version` OR `content_sha256` means either the helper
        # was edited post-seal or someone forgot to bump `__version__`. Both fail
        # closed via the existing `release-definition drift` blocking pipeline.
        embedded_helper = manifest.get("helper_version")
        if embedded_helper is None:
            diagnostics.append("manifest missing helper_version (CR-12-4-P215)")
        elif not isinstance(embedded_helper, dict):
            diagnostics.append("manifest helper_version must be an object with version + content_sha256")
        else:
            live_helper = helper_version_record()
            embedded_version = embedded_helper.get("version")
            embedded_content_sha256 = embedded_helper.get("content_sha256")
            if embedded_version != live_helper["version"]:
                diagnostics.append(
                    f"release-definition drift: helper_version.version drift (manifest={sanitize(embedded_version)}, live={sanitize(live_helper['version'])})"
                )
            if embedded_content_sha256 != live_helper["content_sha256"]:
                diagnostics.append(
                    "release-definition drift: helper_version.content_sha256 drift; bump __version__ in eng/release_evidence.py after deliberate helper changes and re-run prepare-manifest"
                )
        # CR-12-4-P121 (round-6): also detect package-set drift. AC30 explicitly names
        # `eng/release-package-inventory.json` as a drift surface that must mark the
        # result `blocked`. Round-5 wrote `package_set_fingerprint` into the manifest
        # but never compared it on verify — the gap is closed here.
        embedded_package_set = manifest.get("package_set_fingerprint")
        current_package_set = package_set_fingerprint(root)
        if embedded_package_set is None:
            diagnostics.append("manifest missing package_set_fingerprint")
        elif not isinstance(embedded_package_set, str):
            diagnostics.append("manifest package_set_fingerprint must be a string")
        elif current_package_set is None:
            diagnostics.append("package-set drift: release-package-inventory.json missing on disk")
        elif embedded_package_set != current_package_set:
            diagnostics.append("package-set drift: release-package-inventory.json hash does not match sealed baseline")
        if enforce_v2:
            diagnostics.extend(_live_manifest_v2_diagnostics(manifest, graph_root or root))
    return diagnostics


def evidence_status_file(path: pathlib.Path) -> tuple[str, list[str]]:
    if not path.exists():
        return "missing", [f"{path.name}: evidence file is missing"]
    try:
        payload = read_json(path)
    except SystemExit as exc:
        return "partial", [f"{path.name}: {exc}"]
    status = payload.get("status") if isinstance(payload, dict) else None
    raw_diagnostics = payload.get("diagnostics", []) if isinstance(payload, dict) else []
    diagnostics = raw_diagnostics if isinstance(raw_diagnostics, list) else []
    if status in {"valid", "success"}:
        return "success", []
    if status == "missing":
        return "missing", [f"{path.name}: status=missing", *[sanitize(d) for d in diagnostics[:10]]]
    if status in {"invalid", "partial"}:
        return "partial", [f"{path.name}: status={status}", *[sanitize(d) for d in diagnostics[:10]]]
    return "partial", [f"{path.name}: status is missing or unknown"]


_RELEASE_EVIDENCE_DIRECTORY = "release-evidence"


def _is_reparse_point(path: pathlib.Path) -> bool:
    """Detect Windows NTFS junctions and reparse points that pathlib.is_symlink() misses."""
    try:
        attrs = getattr(path.stat(follow_symlinks=False), "st_file_attributes", 0)
    except (AttributeError, OSError, TypeError):
        return False
    return bool(attrs & 0x400)  # FILE_ATTRIBUTE_REPARSE_POINT


def _is_user_facing_evidence_file(
    rel_path: pathlib.PurePath,
    selected_attestation: pathlib.PurePath | None,
) -> bool:
    """Match the redaction-scan allowlist by evidence-root-relative path components."""
    parts = rel_path.parts
    if len(parts) < 2:
        return rel_path.name in USER_FACING_EVIDENCE_FILES
    # CycloneDX output can span project and framework subdirectories. Keep direct
    # attestation JSON and an exact manifest-selected nested bundle, not other tooling JSON.
    if parts[0] == "sbom":
        return rel_path.name.endswith(".json")
    # Compare parts because Windows path equality would fold the casing of distinct files.
    selected = selected_attestation is not None and parts == selected_attestation.parts
    return _is_attestation_bundle_path(rel_path) and (len(parts) == 2 or selected)


def _is_attestation_bundle_path(path: pathlib.PurePath) -> bool:
    return len(path.parts) >= 2 and path.parts[0] == "attestations" and path.name.endswith(".json")


def _relative_attestation_path(value: Any) -> pathlib.PurePosixPath | None:
    if not _valid_path(value):
        return None
    parts = pathlib.PurePosixPath(value).parts
    if parts[0] != _RELEASE_EVIDENCE_DIRECTORY:
        return None
    relative = pathlib.PurePosixPath(*parts[1:])
    return relative if _is_attestation_bundle_path(relative) else None


def _evidence_root_diagnostic(root: pathlib.Path) -> str | None:
    try:
        if root.is_symlink() or _is_reparse_point(root):
            return "skipped symlinked or junction evidence root"
    except OSError:
        return "unable to inspect evidence root for the redaction scan"
    return None


def _has_exact_child(parent: pathlib.Path, name: str) -> bool:
    # Existence alone allows casing aliases (and on Windows, other aliases)
    # that will not match the path components emitted by the scanner's walk.
    return any(child.name == name for child in parent.iterdir())


def _read_classification_evidence(
    root: pathlib.Path,
    evidence_root: pathlib.Path | None,
    bundle: Any,
) -> tuple[str, list[str]]:
    if bundle is None or bundle is False:
        return read_bounded_evidence(evidence_root) if evidence_root is not None else ("", [])
    if evidence_root is None:
        return "", ["selected attestation bundle cannot be scanned without --evidence-root"]
    # Compare lexical absolute paths. Resolving a filesystem alias would let a
    # different evidence directory masquerade as the one used by preparation.
    canonical = pathlib.Path(os.path.abspath(root)) / _RELEASE_EVIDENCE_DIRECTORY
    if pathlib.Path(os.path.abspath(evidence_root)).parts != canonical.parts:
        return "", ["selected attestation bundle requires --evidence-root to be the release-evidence directory under --root"]
    root_diagnostic = _evidence_root_diagnostic(evidence_root)
    if root_diagnostic is not None:
        return "", [root_diagnostic]
    try:
        if evidence_root.is_dir() and not _has_exact_child(canonical.parent, canonical.name):
            return "", ["selected attestation bundle requires the exact release-evidence directory spelling"]
    except OSError:
        return "", ["unable to inspect evidence root for the redaction scan"]
    selected = _relative_attestation_path(bundle.get("path")) if isinstance(bundle, dict) else None
    if selected is None or not _valid_sha256(bundle.get("sha256")):
        return "", ["selected attestation bundle must have a valid digest and a normalized .json path under release-evidence/attestations"]
    return read_bounded_evidence(evidence_root, selected_attestation=selected)


def read_bounded_evidence(
    root: pathlib.Path,
    *,
    selected_attestation: pathlib.PurePath | None = None,
) -> tuple[str, list[str]]:
    """Scan evidence files for redaction. Per-file cap + aggregate cap fail closed.

    CR-12-4-P94 (round-5): the allowlist covers `attestation-unavailable.md`,
    attestation bundle JSON, and SBOM CycloneDX JSON in
    addition to the user-facing helper outputs.
    CR-12-4-P95 (round-5): an aggregate cap (`EVIDENCE_AGGREGATE_BYTES`) caps the total
    text scanned, so a pathological evidence directory cannot blow up the canonical hash
    or memory.
    """
    raw_parts: list[str] = []
    diagnostics: list[str] = []
    root_diagnostic = _evidence_root_diagnostic(root)
    if root_diagnostic is not None:
        return "", [root_diagnostic]
    try:
        root_resolved = root.resolve()
    except (OSError, RuntimeError):
        return "", ["unable to resolve evidence root for the redaction scan"]
    aggregate_bytes = 0
    aggregate_capped = False
    selected_read = False
    for current, dirs, files in os.walk(root, followlinks=False):
        current_path = pathlib.Path(current)
        kept_dirs = []
        for directory in dirs:
            candidate = current_path / directory
            try:
                if candidate.is_symlink() or _is_reparse_point(candidate):
                    diagnostics.append(f"{candidate.name}: skipped symlinked or junction evidence directory")
                    continue
            except OSError as exc:
                diagnostics.append(f"{candidate.name}: unable to inspect evidence directory: {sanitize(exc)}")
                continue
            kept_dirs.append(directory)
        dirs[:] = kept_dirs
        if aggregate_capped:
            break
        for file_name in files:
            child = current_path / file_name
            # CR-12-4-P125 (round-6): compute the relative path WITHOUT `.resolve()` so
            # the allowlist decision uses the symlink's own name, not the target it
            # may point to. Combined with the `is_symlink()` rejection below, this
            # prevents a symlink at e.g. `partial-publish-incident.json` pointing to
            # `junk.bin` from bypassing the redaction scan (target name `junk.bin`
            # would not match the allowlist).
            try:
                rel = child.relative_to(root)
            except (OSError, ValueError):
                continue
            if not _is_user_facing_evidence_file(rel, selected_attestation):
                continue
            # Defense-in-depth containment check: ensure the resolved target stays
            # under the resolved root. A symlink pointing outside root_resolved still
            # gets a diagnostic via the `is_symlink()` check below.
            try:
                resolved_target = child.resolve()
                resolved_target.relative_to(root_resolved)
            except (OSError, RuntimeError, ValueError):
                diagnostics.append(f"{child.name}: skipped evidence file with target outside root")
                continue
            try:
                if child.is_symlink() or _is_reparse_point(child):
                    diagnostics.append(f"{child.name}: skipped symlinked or junction evidence file")
                    continue
                if not child.is_file():
                    continue
                size = child.stat().st_size
                if size > _EVIDENCE_MAX_BYTES:
                    diagnostics.append(f"{child.name}: skipped oversized evidence file ({size} bytes; max {_EVIDENCE_MAX_BYTES})")
                    continue
                # CR-12-4-P154 (round-7): the aggregate cap must count the DECODED text
                # bytes, not the raw on-disk bytes. A UTF-16 file at `_EVIDENCE_MAX_BYTES`
                # read as UTF-8 with `errors="replace"` expands to ~3× via U+FFFD (3 bytes
                # per replacement char when re-encoded), so the aggregate text length could
                # exceed `EVIDENCE_AGGREGATE_BYTES` by ~3× and bloat canonical_sha256 input.
                # Read first, then measure the decoded result and re-check the aggregate cap.
                decoded = child.read_text(encoding="utf-8", errors="replace")
                decoded_size = len(decoded.encode("utf-8"))
                if aggregate_bytes + decoded_size > EVIDENCE_AGGREGATE_BYTES:
                    diagnostics.append(
                        f"evidence aggregate cap reached ({aggregate_bytes + decoded_size} decoded bytes; "
                        f"cap {EVIDENCE_AGGREGATE_BYTES}); skipping remaining files starting with {child.name}"
                    )
                    aggregate_capped = True
                    break
                raw_parts.append(decoded)
                aggregate_bytes += decoded_size
                if selected_attestation is not None and rel.parts == selected_attestation.parts:
                    selected_read = bool(decoded)
            except OSError as exc:
                diagnostics.append(f"{child.name}: unable to read evidence file: {sanitize(exc)}")
    if selected_attestation is not None and not selected_read:
        diagnostics.insert(0, "selected attestation bundle is missing, empty, or could not be read by the redaction scan")
    return "\n".join(raw_parts), diagnostics


def derive_release_checks(args: argparse.Namespace, manifest: dict[str, Any], test_payload: dict[str, Any]) -> tuple[dict[str, Any], list[str]]:
    diagnostics: list[str] = []
    test_status = test_payload.get("status", args.test_status)
    if not isinstance(test_status, str) or not test_status.strip():
        diagnostics.append(
            f"test results status must be a nonblank string; actual={describe_evidence_status(test_status)}"
        )
        test_status = "invalid"

    evidence_root = pathlib.Path(args.evidence_root) if args.evidence_root else None
    root = pathlib.Path(args.root)
    root_exists = root.is_dir()
    if not root_exists:
        diagnostics.append("--root must be an existing directory")

    inventory_status = args.inventory_status
    paths_status = args.paths_status
    redaction_status = args.redaction_status
    helper_state = args.helper_state
    # CR-12-4-P111 (round-5): work against a local snapshot of `raw_evidence` rather
    # than mutating the argparse namespace. The earlier in-place mutation meant a
    # second invocation in the same process saw pre-sanitized data; the new local
    # variable preserves the original arg for any downstream consumer (and for tests
    # that reuse the namespace).
    raw_evidence_input = str(args.raw_evidence or "")
    raw_evidence_output = raw_evidence_input
    scanned_evidence = raw_evidence_input
    # CR-12-4-P110 (round-5): cache the manifest_diagnostics result so the duplicate
    # call later (for release-definition-drift and post-seal-mutation detection) reuses
    # the same per-artifact sha256 work rather than re-reading every .nupkg twice.
    manifest_diags_cache: list[str] | None = None
    bundle = manifest.get("attestation_bundle") if isinstance(manifest, dict) else None
    if evidence_root:
        helper_diagnostics: list[str] = []
        root_diagnostic = _evidence_root_diagnostic(evidence_root)
        if root_diagnostic is not None:
            raw_text, read_diagnostics = "", [root_diagnostic]
            inventory_status = "invalid"
        else:
            _, verification_diags = evidence_status_file(evidence_root / "release-verification.json")
            inventory_state, inventory_diags = evidence_status_file(evidence_root / "package-inventory.json")
            helper_diagnostics.extend(verification_diags)
            helper_diagnostics.extend(inventory_diags)
            # Only valid inventory evidence can satisfy the release inventory check.
            inventory_status = "valid" if inventory_state == "success" else "invalid"
            raw_text, read_diagnostics = _read_classification_evidence(root, evidence_root, bundle)
        # CR-12-4-P122 (round-6): non-dict manifest must still surface the typed
        # "manifest evidence is required" diagnostic. Round-5 P110 introduced the cache
        # but defaulted the non-dict arm to `[]`, dropping the diagnostic and reporting
        # paths_status="normalized" when paths_status should be "invalid".
        manifest_diags_cache = (
            manifest_diagnostics(manifest, root) if isinstance(manifest, dict)
            else ["manifest evidence is required"]
        )
        paths_status = "normalized" if not manifest_diags_cache else "invalid"

        helper_diagnostics.extend(read_diagnostics)
        scanned_evidence = f"{raw_text}\n{raw_evidence_input}" if raw_evidence_input else raw_text
        redaction_status = "unsafe" if contains_dangerous_evidence(scanned_evidence) else "passed"
        raw_evidence_output = sanitize(raw_evidence_input) if raw_evidence_input else ""
        helper_state = "success" if not helper_diagnostics else "partial"
        diagnostics.extend(helper_diagnostics)
    else:
        _, read_diagnostics = _read_classification_evidence(root, None, bundle)
        if read_diagnostics:
            helper_state = "partial"
            diagnostics.extend(read_diagnostics)

    manifest_rows = manifest.get("packages", []) if isinstance(manifest, dict) else []

    sbom_hash = manifest.get("sbom_hash") if isinstance(manifest, dict) else None
    sbom_status = args.sbom_status
    if sbom_hash is not None:
        sbom_status = "present" if looks_like_sha256(sbom_hash) else "missing"

    checksum_status = args.checksums_status
    if isinstance(manifest_rows, list) and manifest_rows:
        checksum_status = "valid" if all(looks_like_sha256(row.get("checksum")) for row in manifest_rows if isinstance(row, dict)) else "mismatch"

    if manifest_diags_cache is None:
        manifest_diags = manifest_diagnostics(manifest, root) if isinstance(manifest, dict) else ["manifest evidence is required"]
    else:
        manifest_diags = manifest_diags_cache
    # CR-12-4-P121 (round-6): `package-set drift` diagnostics also signal
    # release_definition_drift so the existing BLOCKING_CHECKS pipeline catches them.
    release_definition_drift = args.release_definition_drift or any(
        "release-definition drift" in diagnostic or "package-set drift" in diagnostic
        for diagnostic in manifest_diags
    )
    post_seal_mutation = args.post_seal_artifact_mutation or any("sealed artifact checksum does not match" in diagnostic for diagnostic in manifest_diags)
    diagnostics.extend(
        diagnostic for diagnostic in manifest_diags
        if "release-definition drift" not in diagnostic
        and "package-set drift" not in diagnostic
        and "sealed artifact checksum does not match" not in diagnostic
    )

    # CR-12-4-P101 (round-5), CR-12-4-P206 (round-8), CR-12-4-Def77 (DW-1536):
    # defend against non-numeric/boolean/float test_count values and cross-check
    # manifest.test_count and explicit --test-count against test_payload.test_count
    # so conflicting or tampered counts fail closed.
    payload_has_test_count = "test_count" in test_payload
    payload_test_count: int | None = None
    cli_test_count_raw = getattr(args, "test_count", 0)
    if payload_has_test_count:
        payload_test_count, payload_test_count_diag = _parse_test_count(
            test_payload["test_count"],
            field="test_count",
        )
        if payload_test_count_diag is not None:
            diagnostics.append(payload_test_count_diag)
            coerced_test_count = 0
            test_count_valid = False
        else:
            assert payload_test_count is not None
            coerced_test_count = payload_test_count
            test_count_valid = True
        if cli_test_count_raw is not None and (isinstance(cli_test_count_raw, bool) or cli_test_count_raw != 0):
            cli_test_count, cli_test_count_diag = _parse_test_count(
                cli_test_count_raw,
                field="--test-count",
            )
            if cli_test_count_diag is not None:
                diagnostics.append(cli_test_count_diag)
            elif payload_test_count is not None and cli_test_count != payload_test_count:
                diagnostics.append(
                    f"test_count mismatch between --test-count ({cli_test_count}) "
                    f"and test_payload.test_count ({payload_test_count})"
                )
    else:
        parsed_cli_count, cli_test_count_diag = _parse_test_count(
            cli_test_count_raw,
            field="test_count",
        )
        if cli_test_count_diag is not None:
            diagnostics.append(cli_test_count_diag)
            coerced_test_count = 0
            test_count_valid = False
        else:
            assert parsed_cli_count is not None
            coerced_test_count = parsed_cli_count
            test_count_valid = True

    if isinstance(manifest, dict) and "test_count" in manifest:
        manifest_test_count, manifest_test_count_diag = _parse_test_count(
            manifest["test_count"],
            field="manifest.test_count",
        )
        if manifest_test_count_diag is not None:
            if manifest_test_count_diag not in diagnostics:
                diagnostics.append(manifest_test_count_diag)
        elif manifest_test_count is not None and manifest_test_count <= 0:
            positive_diag = f"manifest.test_count must be positive; actual={manifest_test_count}"
            if positive_diag not in diagnostics:
                diagnostics.append(positive_diag)
        elif manifest_test_count is not None:
            if payload_has_test_count:
                if payload_test_count is not None and manifest_test_count != payload_test_count:
                    diagnostics.append(
                        f"manifest.test_count ({manifest_test_count}) does not match "
                        f"test_payload.test_count ({payload_test_count})"
                    )
            elif test_count_valid and manifest_test_count != coerced_test_count:
                diagnostics.append(
                    f"manifest.test_count ({manifest_test_count}) does not match "
                    f"test_count ({coerced_test_count})"
                )

    # CR-12-4-P204 (round-8): route trx_present through `parse_strict_bool` so a JSON
    # producer writing `"trx_present": "false"` (non-empty string) is correctly read as
    # False rather than silently coerced to True via `bool("false")`. Emit a typed
    # diagnostic for unrecognized values.
    trx_present_raw = test_payload.get("trx_present", args.trx_present)
    trx_present_parsed, trx_present_diagnostic = parse_strict_bool(trx_present_raw, field="trx_present")
    if trx_present_diagnostic:
        diagnostics.append(trx_present_diagnostic)
    return {
        "checksums_status": checksum_status,
        "concurrent_same_version": args.concurrent_same_version,
        "dry_run_side_effect_attempt": args.dry_run_side_effect_attempt,
        "diagnostics": [sanitize(diagnostic) for diagnostic in diagnostics[:20]],
        "helper_state": helper_state,
        "inventory_status": inventory_status,
        "paths_status": paths_status,
        "post_seal_artifact_mutation": post_seal_mutation,
        "raw_evidence": raw_evidence_output,
        "raw_evidence_sha256": canonical_sha256(scanned_evidence),
        "recursive_submodule_command": args.recursive_submodule_command,
        "redaction_status": redaction_status,
        "release_definition_drift": release_definition_drift,
        "sbom_status": sbom_status,
        "semantic_release_state": args.semantic_release_state,
        "test_count": coerced_test_count,
        "test_status": "passed" if test_status == "valid" else test_status,
        "trx_present": trx_present_parsed,
    }, diagnostics


def safe_run_attempt(value: Any) -> tuple[int, str | None]:
    """Coerce a run_attempt value to int. Returns (value, diagnostic-or-None).

    CR-12-4-P160 (round-7): strip whitespace before parsing. `int(" 2")` and `int("2\\n")`
    used to succeed silently — a newline-padded `GITHUB_RUN_ATTEMPT` from a misconfigured
    dispatch slipped past the validator with no diagnostic. After stripping, any
    surrounding whitespace is rejected as a typed diagnostic.
    """
    if value is None or value == "":
        return 1, None
    # Python bool is a subtype of int; True/False would otherwise silently coerce to 1/0.
    if isinstance(value, bool):
        return 1, f"run_attempt must be numeric integer text; actual={sanitize(value)}"
    # CR-12-4-P160 (round-7): only strings need whitespace inspection — ints/floats
    # already have no whitespace. Reject inputs whose stripped form differs (catches
    # whitespace-only-around-digits AND empty-after-strip).
    if isinstance(value, str):
        stripped = value.strip()
        if stripped == "":
            return 1, None
        if stripped != value:
            return 1, f"run_attempt must not contain leading/trailing whitespace; actual={sanitize(value)}"
        value_for_parse: Any = stripped
    else:
        value_for_parse = value
    try:
        if isinstance(value_for_parse, float):
            return 1, f"run_attempt must be numeric integer text; actual={sanitize(value)}"
        coerced = int(value_for_parse)
    except (TypeError, ValueError):
        return 1, f"run_attempt must be numeric; actual={sanitize(value)}"
    # CR-12-4-P112 (round-5): reject negative or zero run_attempt values; semantic
    # `run_attempt >= 1` (GitHub Actions starts at 1) protects the rerun-review path
    # from being silently bypassed by, e.g., `--run-attempt -5`.
    # CR-12-4-P144 (round-6): keep coerced=1 (the canonical first-attempt floor) but
    # ensure all callers append the diagnostic to their blocking signal. `classify_context`
    # already appends to context-diagnostics; `partial_publish_incident` (P143) now
    # also forwards the diagnostic into the typed payload.
    # CR-12-4-P180 (round-7): keep the float `1` floor for the legacy return contract,
    # but the diagnostic stays attached so `classify_context` always emits a context
    # diagnostic when it fires; the floor itself never silently authorizes a rerun.
    # CR-12-4-P213 (round-8): the floor-with-diagnostic contract requires every caller
    # to propagate the diagnostic into a blocking signal — callers that ignore the
    # diagnostic would still see ``run_attempt=1`` and treat the run as a legitimate
    # first attempt. Current callers (`classify_context`, `partial_publish_incident`)
    # both forward the diagnostic; new callers MUST do the same. The unit-test surface
    # in ``CiGovernanceTests`` exercises both call sites; adding a new caller without
    # forwarding the diagnostic should be caught by review.
    if coerced < 1:
        return 1, f"run_attempt must be >= 1; actual={sanitize(value)}"
    return coerced, None


class _ReleaseContext(NamedTuple):
    context_class: str
    dry_run: bool | None
    diagnostics: tuple[str, ...]
    partial_publish_state: str = "none"
    recovery_resume: bool = False
    awaiting_recovery_reaffirmation: bool = False


def classify_context(
    context: dict[str, Any],
    *,
    approval_reaffirmed: bool = False,
) -> _ReleaseContext:
    """Classify a release context and preserve invalid dry-run flags as None."""
    diagnostics: list[str] = []
    event_name = str(context.get("event_name", "local"))
    ref = str(context.get("ref", "local"))
    protected, diag = parse_strict_bool(context.get("ref_protected"), field="ref_protected")
    if diag:
        diagnostics.append(diag)
    from_fork, diag = parse_strict_bool(context.get("from_fork"), field="from_fork")
    if diag:
        diagnostics.append(diag)
    dry_run_value, dry_run_diagnostic = parse_strict_bool(context.get("dry_run"), field="dry_run")
    dry_run = dry_run_value if dry_run_diagnostic is None else None
    if dry_run_diagnostic:
        diagnostics.append(dry_run_diagnostic)
    run_attempt, diag = safe_run_attempt(context.get("run_attempt", 1))
    if diag:
        diagnostics.append(diag)
    partial_publish_raw = context.get("partial_publish_state", "none")
    partial_publish = "none" if partial_publish_raw is None else str(partial_publish_raw).strip().lower()
    if partial_publish == "":
        partial_publish = "none"
    if partial_publish not in {"none", "partial", "full", "recovered"}:
        diagnostics.append(f"partial_publish_state must be one of ['full', 'none', 'partial', 'recovered']; actual={sanitize(partial_publish_raw)}")
        # Default to "none" + emit diagnostic. Earlier code coerced to "partial" which
        # silently misclassified successful publishes as partial recoveries.
        partial_publish = "none"
    # DW-1477: strict identity check so non-boolean truthy inputs cannot authorize
    # the partial -> recovered -> ready publish-resume transition.
    reaffirmed = approval_reaffirmed is True
    trusted_event = event_name in {"push", "workflow_dispatch", "workflow_run", "schedule"}
    trusted_ref = protected or ref in {"refs/heads/main", "main"} or ref.startswith("refs/tags/v")
    is_trusted_candidate = (
        dry_run is False
        and event_name not in {"pull_request", "pull_request_target", "local", ""}
        and ref != "local"
        and trusted_event
        and trusted_ref
    )
    recovery_resume = False
    awaiting_recovery_reaffirmation = False
    # Fork status takes precedence over rerun status: remediation paths differ.
    if from_fork:
        context_class = "fork-pr"
    elif partial_publish in {"partial", "full"}:
        context_class = "rerun-review"
    elif run_attempt > 1:
        if event_name in {"local", ""}:
            diagnostics.append("run_attempt greater than 1 requires a hosted release event")
            context_class = "local-candidate"
        else:
            context_class = "rerun-review"
    elif partial_publish == "recovered" and not reaffirmed:
        context_class = "rerun-review"
        awaiting_recovery_reaffirmation = is_trusted_candidate
    elif event_name in {"pull_request", "pull_request_target"}:
        context_class = "pr-same-repo"
    elif dry_run or event_name in {"local", ""} or ref == "local":
        context_class = "local-candidate"
    else:
        context_class = "trusted-main-or-release" if trusted_event and trusted_ref else "local-candidate"
        if context_class == "trusted-main-or-release" and dry_run is False and partial_publish == "recovered" and reaffirmed:
            recovery_resume = True
    return _ReleaseContext(
        context_class,
        dry_run,
        tuple(diagnostics),
        partial_publish,
        recovery_resume,
        awaiting_recovery_reaffirmation,
    )


# DW-1461: deterministic release-definition allowlist completeness and hygiene auditing.
# Kept after `APPROVAL_MATRIX` so package-catalog constants never sit inside the
# `FALLBACK_INVALIDATION_FILES` slice checked by `CiGovernanceTests`.
RELEASE_DEFINITION_ENTRYPOINTS: tuple[str, ...] = (
    ".github/workflows/release.yml",
    ".github/workflows/release-publish.yml",
    ".github/workflows/release-evidence.yml",
    ".releaserc.json",
)
FALLBACK_EXCLUDED_PACKAGE_CATALOG_FILES: tuple[str, ...] = (
    "Directory.Packages.props",
    "references/Hexalith.Builds/Props/Directory.Packages.props",
)
# Narrow, exact-path-only exclusions for repository files referenced by release
# workflows/scripts that are deliberately NOT entries in `RELEASE_DEFINITION_FILES`.
# Never add glob wildcards here.
RELEASE_DEFINITION_EXCLUSIONS: dict[str, str] = {
    "eng/release_evidence.py": (
        "Self-version-sealed via manifest helper_version (__version__ + content_sha256, "
        "CR-12-4-P215/CR-12-4-P232) and verified separately by manifest_diagnostics and "
        "tests/eng/test_release_evidence_v2.py."
    ),
    ".github/release-evidence-recovery.json": (
        "Per-incident operational push-trigger payload used to re-run release-evidence.yml "
        "against a historical completed Release run; not part of the active candidate release definition."
    ),
    # Packable product project files enumerated as inventory constants in release_contract.py /
    # release_prepublish.py. Product source membership and outputs are bound by exact commit_sha,
    # eng/release-package-inventory.json, tools/release-packages.json, package_set_fingerprint,
    # and package/SBOM checksums.
    "src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.Mcp/Hexalith.FrontComposer.Mcp.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.Schema/Hexalith.FrontComposer.Schema.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    "src/Hexalith.FrontComposer.Testing/Hexalith.FrontComposer.Testing.csproj": "Product package project bound by commit_sha and release-package-inventory.json.",
    # CI-authoritative test projects invoked in release_prepublish.py phase_tests. Test sources
    # are bound by commit_sha and test-results.json, not release-definition files.
    "tests/Hexalith.FrontComposer.Cli.Tests/Hexalith.FrontComposer.Cli.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
    "tests/Hexalith.FrontComposer.Contracts.Tests/Hexalith.FrontComposer.Contracts.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
    "tests/Hexalith.FrontComposer.Contracts.UI.Tests/Hexalith.FrontComposer.Contracts.UI.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
    "tests/Hexalith.FrontComposer.Mcp.Tests/Hexalith.FrontComposer.Mcp.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
    "tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
    "tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
    "tests/Hexalith.FrontComposer.Testing.Tests/Hexalith.FrontComposer.Testing.Tests.csproj": "Release test project bound by commit_sha and test-results.json.",
}
_RELEASE_PATH_TOKEN_RE = re.compile(r"(?:\./)?[A-Za-z0-9_.-]+(?:/[A-Za-z0-9_.-]+)*\.[A-Za-z0-9_-]+")
_WORKFLOW_API_REFERENCE_RE = re.compile(r"actions/workflows/([A-Za-z0-9_.-]+\.ya?ml)\b")
_EXACT_DOTFILE_TOKEN_RE = re.compile(r"(?<![A-Za-z0-9_./-])(\.[A-Za-z0-9_-]+)(?![A-Za-z0-9_./-])")
_JS_LOCAL_IMPORT_RE = re.compile(
    r"""(?x)
    (?:
        \b(?:import|export)\s+(?:[^'"]*?\s+from\s+)?
        | \bimport\s*\(\s*
    )
    (['"])(\.{1,2}/[^'"]+)\1
    """
)
_RELEASE_OWNED_SCRIPT_PREFIXES: tuple[str, ...] = (
    "eng/",
    "scripts/",
    "tools/",
    ".github/workflows/",
)
_EXCLUSION_WILDCARD_CHARS = frozenset("*?[")
_SELF_HELPER_PATH = "eng/release_evidence.py"


def _normalize_repo_candidate(raw: str) -> str | None:
    """Normalize a candidate repo-relative POSIX path, returning None if unsafe."""
    text = raw.strip()
    while text.startswith("./"):
        text = text[2:]
    if not text or "\\" in text or text.startswith("/"):
        return None
    if not _valid_path(text):
        return None
    normalized = pathlib.PurePosixPath(text).as_posix()
    return normalized if _valid_path(normalized) else None


def _strip_yaml_or_shell_comment(line: str) -> str:
    """Strip YAML or shell `#` comments outside quotes when preceded by whitespace or BOL."""
    in_single = False
    in_double = False
    escaped = False
    index = 0
    length = len(line)
    quote_open_preceders = " \t:([={,"
    while index < length:
        ch = line[index]
        if escaped:
            escaped = False
            index += 1
            continue
        if ch == "\\" and in_double:
            escaped = True
            index += 1
            continue
        if ch == "'" and not in_double:
            if in_single:
                if index + 1 < length and line[index + 1] == "'":
                    # YAML single-quoted escaped apostrophe (`''`).
                    index += 2
                    continue
                in_single = False
            elif index == 0 or line[index - 1] in quote_open_preceders:
                # Ignore mid-word apostrophes in unquoted YAML scalars (e.g. `owner's`).
                in_single = True
        elif ch == '"' and not in_single:
            if in_double:
                in_double = False
            elif index == 0 or line[index - 1] in quote_open_preceders:
                in_double = True
        elif ch == "#" and not in_single and not in_double:
            if index == 0 or line[index - 1].isspace():
                return line[:index]
        index += 1
    return line


def _strip_js_comments(source: str) -> str:
    """Strip `//` and `/* ... */` comments outside JS string/template literals."""
    out: list[str] = []
    index = 0
    length = len(source)
    quote: str | None = None
    escaped = False
    while index < length:
        ch = source[index]
        nxt = source[index + 1] if index + 1 < length else ""
        if quote is not None:
            out.append(ch)
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == quote:
                quote = None
            index += 1
            continue
        if ch in ("'", '"', "`"):
            quote = ch
            out.append(ch)
            index += 1
        elif ch == "/" and nxt == "/":
            index += 2
            while index < length and source[index] != "\n":
                index += 1
        elif ch == "/" and nxt == "*":
            index += 2
            while index + 1 < length and not (source[index] == "*" and source[index + 1] == "/"):
                if source[index] == "\n":
                    out.append("\n")
                index += 1
            index += 2
        else:
            out.append(ch)
            index += 1
    return "".join(out)


def _extract_mjs_local_imports(root: pathlib.Path, rel_path: str) -> set[str]:
    """Discover local relative ES module imports inside a `.mjs` or `.js` script."""
    source = (root / rel_path).read_text(encoding="utf-8")
    cleaned = _strip_js_comments(source)
    cur_dir = pathlib.PurePosixPath(rel_path).parent
    resolved_root = root.resolve()
    found: set[str] = set()
    for match in _JS_LOCAL_IMPORT_RE.finditer(cleaned):
        specifier = match.group(2)
        base_target = (root / cur_dir / specifier).resolve()
        candidates = [base_target]
        if base_target.suffix == "":
            candidates.extend(
                [
                    base_target.with_suffix(".mjs"),
                    base_target.with_suffix(".js"),
                    base_target / "index.mjs",
                    base_target / "index.js",
                ]
            )
        for candidate in candidates:
            if candidate.is_file() and candidate.is_relative_to(resolved_root):
                rel = candidate.relative_to(resolved_root).as_posix()
                if _valid_path(rel):
                    found.add(rel)
                break
    return found


def _python_docstring_value_ids(tree: ast.AST) -> set[int]:
    """Return object ids of AST string constants that are module/class/function docstrings."""
    doc_ids: set[int] = set()
    for node in ast.walk(tree):
        if isinstance(node, (ast.Module, ast.ClassDef, ast.FunctionDef, ast.AsyncFunctionDef)):
            if (
                node.body
                and isinstance(node.body[0], ast.Expr)
                and isinstance(node.body[0].value, ast.Constant)
                and isinstance(node.body[0].value.value, str)
            ):
                doc_ids.add(id(node.body[0].value))
    return doc_ids


def _resolve_python_module_candidates(
    root: pathlib.Path,
    current_rel: str,
    module_name: str | None,
    level: int,
    imported_names: Sequence[str] = (),
) -> set[str]:
    """Resolve local repository `.py` files referenced by an import statement."""
    cur_dir = pathlib.PurePosixPath(current_rel).parent
    if level > 0:
        # Relative import: `level == 1` is current directory, `level == 2` is parent, etc.
        if level - 1 > len(cur_dir.parts):
            return set()
        base = cur_dir
        for _ in range(level - 1):
            base = base.parent
        search_dirs = [base]
    else:
        search_dirs = [
            cur_dir,
            pathlib.PurePosixPath("eng"),
            pathlib.PurePosixPath("scripts"),
            pathlib.PurePosixPath("."),
        ]

    targets: list[tuple[str, ...]] = []
    mod_parts = tuple(part for part in (module_name or "").split(".") if part)
    if mod_parts:
        targets.append(mod_parts)
    for name in imported_names:
        if name and name != "*":
            targets.append((*mod_parts, name))

    found: set[str] = set()
    resolved_root = root.resolve()
    for search_dir in search_dirs:
        for parts in targets:
            for suffix_parts in (
                (*parts[:-1], f"{parts[-1]}.py"),
                (*parts, "__init__.py"),
            ):
                candidate_rel = search_dir.joinpath(*suffix_parts).as_posix()
                normalized = _normalize_repo_candidate(candidate_rel)
                if normalized is None:
                    continue
                candidate_path = root / normalized
                resolved = candidate_path.resolve()
                if candidate_path.is_file() and resolved.is_relative_to(resolved_root):
                    found.add(normalized)
    return found


def _resolve_python_local_imports(root: pathlib.Path, rel_path: str, tree: ast.AST) -> set[str]:
    """Collect local repository `.py` files imported statically or via `import_module`."""
    found: set[str] = set()
    for node in ast.walk(tree):
        if isinstance(node, ast.Import):
            for alias in node.names:
                found |= _resolve_python_module_candidates(root, rel_path, alias.name, 0)
        elif isinstance(node, ast.ImportFrom):
            names = [alias.name for alias in node.names]
            found |= _resolve_python_module_candidates(root, rel_path, node.module, node.level, names)
        elif isinstance(node, ast.Call):
            fn = node.func
            is_import_module = (
                (isinstance(fn, ast.Attribute) and fn.attr == "import_module")
                or (isinstance(fn, ast.Name) and fn.id == "import_module")
            )
            if (
                is_import_module
                and node.args
                and isinstance(node.args[0], ast.Constant)
                and isinstance(node.args[0].value, str)
            ):
                raw_target = node.args[0].value
                package_arg: str | None = None
                if len(node.args) >= 2 and isinstance(node.args[1], ast.Constant) and isinstance(node.args[1].value, str):
                    package_arg = node.args[1].value
                else:
                    for kw in node.keywords:
                        if kw.arg == "package" and isinstance(kw.value, ast.Constant) and isinstance(kw.value.value, str):
                            package_arg = kw.value.value
                            break
                if raw_target.startswith("."):
                    stripped = raw_target.lstrip(".")
                    dot_level = len(raw_target) - len(stripped)
                    if package_arg and dot_level == 1:
                        combined = f"{package_arg}.{stripped}" if stripped else package_arg
                        found |= _resolve_python_module_candidates(root, rel_path, combined, 0)
                    else:
                        found |= _resolve_python_module_candidates(root, rel_path, stripped or None, dot_level)
                else:
                    found |= _resolve_python_module_candidates(root, rel_path, raw_target, 0)
    return found


def _extract_python_code_path_candidates(root: pathlib.Path, tree: ast.AST) -> set[str]:
    """Extract existing repo-local file paths referenced by non-docstring Python code."""
    doc_ids = _python_docstring_value_ids(tree)
    raw_candidates: set[str] = set()
    const_path_bindings: dict[str, list[str]] = {}

    def trailing_constant_parts(node: ast.AST, *, resolve_names: bool = True) -> list[str] | None:
        if isinstance(node, ast.Constant) and isinstance(node.value, str) and id(node) not in doc_ids:
            return [node.value]
        if resolve_names and isinstance(node, ast.Name) and node.id in const_path_bindings:
            return list(const_path_bindings[node.id])
        if isinstance(node, ast.BinOp) and isinstance(node.op, ast.Div):
            right = trailing_constant_parts(node.right, resolve_names=resolve_names)
            if right is None:
                return None
            left = trailing_constant_parts(node.left, resolve_names=resolve_names)
            return (left or []) + right
        if isinstance(node, ast.Call):
            fn = node.func
            fn_name = fn.id if isinstance(fn, ast.Name) else (fn.attr if isinstance(fn, ast.Attribute) else "")
            if fn_name in {"Path", "PurePosixPath", "join"}:
                parts: list[str] = []
                for arg in node.args:
                    sub = trailing_constant_parts(arg, resolve_names=resolve_names)
                    if sub is None:
                        # Reset so a dynamic middle segment never glues surrounding literals.
                        parts = []
                    else:
                        parts.extend(sub)
                return parts or None
        return None

    # Record simple top-level path constants (e.g. `TOOLS_DIR = Path("tools")`) so
    # subsequent joins like `TOOLS_DIR / "new_manifest.json"` resolve accurately.
    if isinstance(tree, ast.Module):
        for stmt in tree.body:
            target_name: str | None = None
            value_node: ast.AST | None = None
            if isinstance(stmt, ast.Assign) and len(stmt.targets) == 1 and isinstance(stmt.targets[0], ast.Name):
                target_name = stmt.targets[0].id
                value_node = stmt.value
            elif isinstance(stmt, ast.AnnAssign) and isinstance(stmt.target, ast.Name) and stmt.value is not None:
                target_name = stmt.target.id
                value_node = stmt.value
            if target_name is not None and value_node is not None:
                bound = trailing_constant_parts(value_node, resolve_names=True)
                if bound:
                    const_path_bindings[target_name] = bound

    for node in ast.walk(tree):
        if isinstance(node, (ast.BinOp, ast.Call)):
            parts = trailing_constant_parts(node, resolve_names=True)
            if parts and len(parts) >= 2:
                joined = "/".join(part.strip("/") for part in parts if part and part != ".")
                if joined:
                    raw_candidates.add(joined)
        elif isinstance(node, ast.Constant) and isinstance(node.value, str) and id(node) not in doc_ids:
            value = node.value.strip()
            if value and "\n" not in value and len(value) < 240:
                raw_candidates.add(value)
                for token in _RELEASE_PATH_TOKEN_RE.findall(value):
                    raw_candidates.add(token)
        elif isinstance(node, (ast.List, ast.Tuple)):
            if (
                len(node.elts) >= 3
                and all(isinstance(elt, ast.Constant) and isinstance(elt.value, str) for elt in node.elts[:3])
                and [elt.value for elt in node.elts[:3]] == ["dotnet", "tool", "restore"]
            ):
                raw_candidates.add(".config/dotnet-tools.json")

    found: set[str] = set()
    resolved_root = root.resolve()
    for raw in raw_candidates:
        normalized = _normalize_repo_candidate(raw)
        if normalized is None:
            continue
        candidate_path = root / normalized
        resolved = candidate_path.resolve()
        if candidate_path.is_file() and resolved.is_relative_to(resolved_root):
            found.add(normalized)
    return found


def _scan_workflow_references(root: pathlib.Path, rel_path: str) -> set[str]:
    """Scan active (non-comment) workflow YAML and shell lines for repo-local references."""
    text = (root / rel_path).read_text(encoding="utf-8")
    resolved_root = root.resolve()
    found: set[str] = set()
    for raw_line in text.splitlines():
        line = _strip_yaml_or_shell_comment(raw_line)
        if not line.strip():
            continue
        for match in _WORKFLOW_API_REFERENCE_RE.finditer(line):
            wf = _normalize_repo_candidate(f".github/workflows/{match.group(1)}")
            if wf is not None:
                found.add(wf)
        for token in _RELEASE_PATH_TOKEN_RE.findall(line):
            normalized = _normalize_repo_candidate(token)
            if normalized is None:
                continue
            target_path = root / normalized
            resolved = target_path.resolve()
            if target_path.is_file() and resolved.is_relative_to(resolved_root):
                found.add(normalized)
            elif normalized.startswith(_RELEASE_OWNED_SCRIPT_PREFIXES):
                found.add(normalized)
        for match in _EXACT_DOTFILE_TOKEN_RE.finditer(line):
            normalized = _normalize_repo_candidate(match.group(1))
            if normalized is None:
                continue
            target_path = root / normalized
            resolved = target_path.resolve()
            if target_path.is_file() and resolved.is_relative_to(resolved_root):
                found.add(normalized)
        if re.search(r"\bnpm\s+ci\b", line):
            for manifest in ("package.json", "package-lock.json"):
                if (root / manifest).is_file():
                    found.add(manifest)
        if re.search(r"\bnpx\s+semantic-release\b", line) and (root / ".releaserc.json").is_file():
            found.add(".releaserc.json")
        if re.search(r"\bdotnet\s+tool\s+restore\b", line) and (root / ".config/dotnet-tools.json").is_file():
            found.add(".config/dotnet-tools.json")
    return found


def _scan_releaserc_references(root: pathlib.Path, rel_path: str) -> set[str]:
    """Structurally parse `.releaserc.json` and collect repo-local script/config references."""
    payload = json.loads((root / rel_path).read_text(encoding="utf-8"))
    resolved_root = root.resolve()
    found: set[str] = set()

    def walk(value: Any) -> None:
        if isinstance(value, dict):
            for item in value.values():
                walk(item)
        elif isinstance(value, list):
            for item in value:
                walk(item)
        elif isinstance(value, str):
            for token in _RELEASE_PATH_TOKEN_RE.findall(value):
                normalized = _normalize_repo_candidate(token)
                if normalized is None:
                    continue
                target_path = root / normalized
                resolved = target_path.resolve()
                if target_path.is_file() and resolved.is_relative_to(resolved_root):
                    found.add(normalized)
                elif normalized.startswith(_RELEASE_OWNED_SCRIPT_PREFIXES):
                    found.add(normalized)

    walk(payload)
    return found


def discover_release_definition_files(
    root: pathlib.Path,
    *,
    entry_points: Sequence[str] = RELEASE_DEFINITION_ENTRYPOINTS,
) -> set[str]:
    """Discover repository-local files referenced directly or transitively by release entrypoints."""
    entry_workflows = {
        path for path in entry_points if path.startswith(".github/workflows/")
    }
    queue: list[str] = list(entry_points)
    visited: set[str] = set()
    discovered: set[str] = set()

    while queue:
        current = queue.pop(0)
        if current in visited:
            continue
        visited.add(current)
        discovered.add(current)
        current_path = root / current
        if not current_path.is_file():
            continue

        refs: set[str] = set()
        if current in entry_workflows:
            refs = _scan_workflow_references(root, current)
        elif current == ".releaserc.json":
            refs = _scan_releaserc_references(root, current)
        elif current.endswith(".py"):
            tree = ast.parse(current_path.read_text(encoding="utf-8"), filename=current)
            refs = _resolve_python_local_imports(root, current, tree)
            if current != _SELF_HELPER_PATH:
                # Skip scanning string literals in release_evidence.py itself so the
                # static allowlist constants cannot circularly validate themselves.
                refs |= _extract_python_code_path_candidates(root, tree)
        elif current.endswith((".mjs", ".js")):
            refs = _extract_mjs_local_imports(root, current)

        for ref in sorted(refs):
            discovered.add(ref)
            if ref in visited:
                continue
            if (
                ref in entry_workflows
                or ref == ".releaserc.json"
                or ref.endswith((".py", ".mjs", ".js"))
            ):
                queue.append(ref)

    return discovered


def _is_git_tracked_regular_file(root: pathlib.Path, rel_path: str) -> tuple[bool, str | None]:
    """Verify `rel_path` is tracked in Git (supporting root-declared submodule files)."""
    result = subprocess.run(
        ["git", "-C", str(root), "ls-files", "--error-unmatch", "--", rel_path],
        capture_output=True,
        text=True,
        check=False,
    )
    if result.returncode == 0:
        return True, None

    parts = pathlib.PurePosixPath(rel_path).parts
    for split_index in range(len(parts) - 1, 0, -1):
        prefix = "/".join(parts[:split_index])
        gitlink = subprocess.run(
            ["git", "-C", str(root), "ls-files", "--stage", "--", prefix],
            capture_output=True,
            text=True,
            check=False,
        )
        if gitlink.returncode == 0 and gitlink.stdout.strip().startswith("160000 "):
            subpath = "/".join(parts[split_index:])
            sub_result = subprocess.run(
                ["git", "-C", str(root / prefix), "ls-files", "--error-unmatch", "--", subpath],
                capture_output=True,
                text=True,
                check=False,
            )
            if sub_result.returncode == 0:
                return True, None
            return False, f"{rel_path} is not tracked inside submodule {prefix}"
    return False, f"{rel_path} is not tracked in Git"


def audit_release_definition_files(
    root: pathlib.Path,
    *,
    definition_files: Sequence[str] = RELEASE_DEFINITION_FILES,
    fallback_files: Sequence[str] | None = FALLBACK_INVALIDATION_FILES,
    entry_points: Sequence[str] = RELEASE_DEFINITION_ENTRYPOINTS,
    exclusions: Mapping[str, str] = RELEASE_DEFINITION_EXCLUSIONS,
    verify_git_tracked: bool = True,
) -> dict[str, Any]:
    """Audit `RELEASE_DEFINITION_FILES` (and optional `FALLBACK_INVALIDATION_FILES`) for drift and hygiene."""
    diagnostics: list[str] = []

    if not entry_points:
        diagnostics.append("entry_points must not be empty")
    for entry in entry_points:
        if not isinstance(entry, str) or not _valid_path(entry):
            diagnostics.append(f"invalid entry_point path: {entry!r}")
            continue
        target = root / entry
        if target.is_symlink() or not target.is_file():
            diagnostics.append(f"missing release entrypoint file on disk: {entry}")

    for excluded_path, rationale in exclusions.items():
        if any(char in excluded_path for char in _EXCLUSION_WILDCARD_CHARS):
            diagnostics.append(f"exclusion path must not use wildcards: {excluded_path!r}")
        elif not _valid_path(excluded_path):
            diagnostics.append(f"exclusion path must be a normalized relative POSIX path: {excluded_path!r}")
        if not isinstance(rationale, str) or not rationale.strip():
            diagnostics.append(f"exclusion {excluded_path!r} must include a non-empty rationale")

    if not definition_files:
        diagnostics.append("RELEASE_DEFINITION_FILES must not be empty")

    seen_definitions: set[str] = set()
    for entry in definition_files:
        if not isinstance(entry, str) or not _valid_path(entry) or pathlib.PurePosixPath(entry).as_posix() != entry:
            diagnostics.append(f"RELEASE_DEFINITION_FILES entry is not a normalized forward-slash relative path: {entry!r}")
            continue
        if entry in seen_definitions:
            diagnostics.append(f"duplicate RELEASE_DEFINITION_FILES entry: {entry}")
            continue
        seen_definitions.add(entry)
        if entry == _SELF_HELPER_PATH:
            diagnostics.append(
                f"{_SELF_HELPER_PATH} must not appear in RELEASE_DEFINITION_FILES (self-version-sealed via helper_version)"
            )
        target = root / entry
        if target.is_symlink():
            diagnostics.append(f"RELEASE_DEFINITION_FILES entry must be a regular file, not a symlink: {entry}")
        elif not target.is_file():
            diagnostics.append(f"RELEASE_DEFINITION_FILES entry is missing on disk: {entry}")
        elif verify_git_tracked:
            tracked, reason = _is_git_tracked_regular_file(root, entry)
            if not tracked:
                diagnostics.append(f"RELEASE_DEFINITION_FILES entry is untracked: {reason}")

    overlap = sorted(set(exclusions) & seen_definitions)
    if overlap:
        diagnostics.append(
            "RELEASE_DEFINITION_FILES overlaps with RELEASE_DEFINITION_EXCLUSIONS: "
            + ", ".join(overlap)
        )

    try:
        discovered = discover_release_definition_files(root, entry_points=entry_points)
    except (SyntaxError, json.JSONDecodeError, UnicodeDecodeError, OSError) as exc:
        discovered = set()
        diagnostics.append(f"failed to parse release definition source during discovery: {exc}")
    required = discovered - set(exclusions)
    missing_from_allowlist = sorted(required - seen_definitions)
    if missing_from_allowlist:
        diagnostics.append(
            "RELEASE_DEFINITION_FILES is missing discovered release-critical path(s): "
            + ", ".join(missing_from_allowlist)
        )

    if fallback_files is not None:
        seen_fallback: set[str] = set()
        for entry in fallback_files:
            if not isinstance(entry, str) or not _valid_path(entry) or pathlib.PurePosixPath(entry).as_posix() != entry:
                diagnostics.append(
                    f"FALLBACK_INVALIDATION_FILES entry is not a normalized forward-slash relative path: {entry!r}"
                )
                continue
            if entry in seen_fallback:
                diagnostics.append(f"duplicate FALLBACK_INVALIDATION_FILES entry: {entry}")
                continue
            seen_fallback.add(entry)
        expected_fallback = seen_definitions - set(FALLBACK_EXCLUDED_PACKAGE_CATALOG_FILES)
        missing_fallback = sorted(expected_fallback - seen_fallback)
        unexpected_fallback = sorted(seen_fallback - expected_fallback)
        if missing_fallback:
            diagnostics.append(
                "FALLBACK_INVALIDATION_FILES is missing release-definition path(s): "
                + ", ".join(missing_fallback)
            )
        if unexpected_fallback:
            diagnostics.append(
                "FALLBACK_INVALIDATION_FILES contains excluded or unlisted path(s): "
                + ", ".join(unexpected_fallback)
            )

    return {
        "ok": not diagnostics,
        "discovered": sorted(discovered),
        "missing_from_allowlist": missing_from_allowlist,
        "diagnostics": diagnostics,
    }


def release_definition_fingerprints(root: pathlib.Path) -> dict[str, str]:
    fingerprints: dict[str, str] = {}
    for name in RELEASE_DEFINITION_FILES:
        path = root / name
        fingerprints[name] = sha256_file(path) if path.exists() else "missing"
    return fingerprints


def helper_version_record() -> dict[str, str]:
    """Return the helper's semantic version plus its content sha256.

    CR-12-4-P215 (round-8, from CR-12-4-D16): the helper file (this module) is no
    longer in `RELEASE_DEFINITION_FILES`. Instead the sealed manifest carries a
    structured `helper_version` field containing the module's `__version__` constant
    and the running module's content sha256. `manifest_diagnostics` re-computes the
    record at verify time and emits `release-definition drift` when either field
    differs from the sealed baseline. Helper edits that bump `__version__` produce a
    new baseline that matches; edits that forget to bump the version still fail closed.
    """
    helper_path = pathlib.Path(__file__)
    return {
        "version": __version__,
        "content_sha256": sha256_file(helper_path) if helper_path.exists() else "missing",
    }


def package_set_fingerprint(root: pathlib.Path) -> str | None:
    """Compute a fingerprint of the expected package set only.

    CR-12-4-D8 (round-5): split out from `release_definition_fingerprints` so routine
    package-version bumps in `Directory.Packages.props` do not invalidate fallback
    approvals. Drift in the package set (new/removed/renamed packages, exception status
    changes, lockstep version contract) is captured here from `release-package-inventory.json`.

    CR-12-4-P145 (round-6): return `None` (not the sentinel string `"missing"`) when
    the inventory file is absent so downstream comparators (which expect 64-char hex)
    do not confuse "missing" with a corrupted digest.
    """
    inventory_path = root / "eng" / "release-package-inventory.json"
    if not inventory_path.exists():
        return None
    return sha256_file(inventory_path)


def fallback_invalidation_fingerprints(root: pathlib.Path) -> dict[str, str]:
    """Subset of `release_definition_fingerprints` that drives fallback invalidation.

    CR-12-4-P124 (round-6): see `FALLBACK_INVALIDATION_FILES` comment — excludes
    `Directory.Packages.props` so routine Dependabot bumps do not invalidate fallbacks,
    while including all other release-definition files plus the package set inventory.

    CR-12-4-P232 (round-9, from CR-12-4-D18): include `helper_version` (the helper's
    semver `__version__` constant) so a deliberate operator-driven version bump
    invalidates the fallback approval digest. Content-only refactors keep the same
    `__version__` and DO NOT require re-approval; deliberate behavior changes MUST
    bump `__version__` to force re-approval. The `content_sha256` is NOT included —
    routine helper edits stay invisible to the digest until the operator signals
    intent via the version bump. This couples AC34's "release-definition drift
    invalidates fallback" invariant to an explicit operator action, matching D16's
    "intentional version bump" contract.

    CR-12-4-P245 (round-10, BH-F13): hash the version string before insertion so every
    value in the fingerprints dict is a 64-char sha256 hex. The original P232 placed
    the literal `"1.0.0"` alongside file-content hashes — operator forensic tools
    auditing the digest input saw a non-hex entry and assumed corruption. The hash is
    deterministic per version, so the consumer side computes the same value when
    `manifest.helper_version.version` matches; a future audit tool validating
    "every fingerprint is sha256-hex" now passes uniformly.

    CR-12-4-P261 (round-11, AA-006): also hash the `missing` sentinel for files that
    are absent on disk so the "every value is sha256-hex" invariant holds for the
    full dict. The hash of the literal `missing` is deterministic, so a future
    inventory-rebuild that legitimately removes a file produces the same digest
    contribution on both sides.
    """
    fingerprints: dict[str, str] = {}
    missing_sentinel_hash = hashlib.sha256(b"missing").hexdigest()
    for rel in FALLBACK_INVALIDATION_FILES:
        target = root / rel
        fingerprints[rel] = sha256_file(target) if target.exists() else missing_sentinel_hash
    helper_version = helper_version_record()["version"]
    fingerprints["helper_version"] = hashlib.sha256(helper_version.encode("utf-8")).hexdigest()
    return fingerprints


def fallback_v2_digest(
    fingerprints: dict[str, str],
    *,
    package_set: str,
    dependency_graph_digest: str,
    dependency_policy_sha256: str,
    workflow_definition_digest: str,
) -> str:
    """Canonical digest recorded for an unsupported-attestation fallback approval."""
    return canonical_sha256(
        {
            "definition": fingerprints,
            "package_set": package_set,
            "dependency_graph": dependency_graph_digest,
            "dependency_policy": dependency_policy_sha256,
            "workflow_definition": workflow_definition_digest,
        }
    )


def fallback_complete(
    fallback: dict[str, Any],
    fingerprints: dict[str, str] | None = None,
    *,
    evidence_root: pathlib.Path | None = None,
    package_set: str | None = None,
    dependency_graph_digest: str | None = None,
    dependency_policy_sha256: str | None = None,
    workflow_definition_digest: str | None = None,
    now: dt.datetime | None = None,
) -> tuple[bool, str | None]:
    """Validate fallback completeness. Returns (complete, reason-or-None).

    On success, the optional reason is a non-blocking clock skew advisory.

    CR-12-4-P120 (round-6): when `package_set` (the current `package_set_fingerprint`)
    is supplied, fold it into the digest the fallback was approved against so a
    package-set drift (per AC34) invalidates the fallback. The approved digest is
    compared against `canonical_sha256({"definition": fingerprints, "package_set": package_set})`.
    Callers that omit `package_set` retain the prior behavior (compare against
    `fingerprints` only).
    """
    missing = []
    invalid = []
    for field in _REQUIRED_FALLBACK_RECORD_FIELDS:
        value = fallback.get(field)
        if value is None or (isinstance(value, str) and not value.strip()):
            missing.append(field)
        elif not isinstance(value, str):
            invalid.append(field)
    if missing:
        return False, f"fallback missing required field(s): {', '.join(missing)}"
    if invalid:
        return False, f"fallback required field(s) must be strings: {', '.join(invalid)}"
    # CR-12-4-P108 (round-5): validate the digest is a well-formed sha256 hex string
    # before comparing. A malformed value (truncated, non-hex, swapped algorithm) used
    # to be reported as a generic "drifted release definition" — operators could spend
    # significant time chasing a release-definition drift that doesn't exist. Now they
    # get a typed reason and a clear corrective action.
    approved_digest_raw = fallback["approved_against_fingerprints_sha256"].strip()
    if not SHA256_RE.fullmatch(approved_digest_raw):
        return False, f"fallback approved_against_fingerprints_sha256 must be a 64-char hex sha256; actual={sanitize(approved_digest_raw)}"
    expiry, expiry_diagnostic = parse_expiry(fallback["expires_at"])
    if expiry is None:
        return False, expiry_diagnostic
    current_now = dt.datetime.now(dt.timezone.utc) if now is None else _normalize_utc_now(now)
    approved_at, approved_at_diagnostic = parse_release_timestamp(fallback["approved_at"], "approved_at", now=current_now)
    if approved_at is None:
        return False, approved_at_diagnostic
    # CR-12-4-P243 (round-10, BH-F21/EC-6): the parser rejects future-skewed
    # `approved_at` values (>5 min in future) but the original code accepted any past
    # value — `0001-01-01T00:00:00Z` would satisfy structural completeness. Document
    # WHEN the owner accepted the risk requires the timestamp to be (a) before
    # `expires_at`, and (b) within the last 365 days (a bounded one-year approval window).
    # CR-12-4-Def102: the approved_at < expires_at ordering invariant is checked BEFORE
    # the expiry-in-the-past check so the precise "approved_at must be before expires_at"
    # diagnostic fires on an `approved_at == expires_at` operator footgun even when both
    # instants are in the past — a static fixture cannot place them in the future without
    # tripping the >5-min future-skew guard in `parse_release_timestamp`.
    if approved_at >= expiry:
        return False, f"approved_at ({approved_at.isoformat()}) must be before expires_at ({expiry.isoformat()})"
    # CR-12-4-P152 (round-7): full-datetime comparison so a sub-day TZ offset cannot
    # silently shift expiry by a calendar day.
    if expiry <= current_now:
        return False, f"fallback expired on {expiry.isoformat()}"
    # CR-12-4-Def51 / DW-1494: fail closed within the sub-second runner-UTC clock-drift
    # margin so an `expires_at` boundary cannot race NTP jitter across runners.
    if expiry - current_now <= _FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN:
        return (
            False,
            f"fallback expired on {expiry.isoformat()} (within sub-second clock-drift margin of {current_now.isoformat()})",
        )
    approval_age = current_now - approved_at
    # CR-12-4-P259 (round-11, blind+edge): use `>=` so an approval at exactly
    # 365 days, 0 microseconds old is rejected. The prior `>` allowed the exact
    # boundary, contradicting the comment claim of strict 365-day enforcement.
    if approval_age >= _FALLBACK_APPROVAL_WINDOW:
        return False, f"approved_at is 365+ days old ({approved_at.isoformat()}); re-approve the fallback"
    if expiry - approved_at > _FALLBACK_APPROVAL_WINDOW:
        return False, "expires_at must be no more than 365 days after approved_at"
    # CR-12-4-P109 (round-5): path-check the evidence pointer. A fallback record with
    # `evidence: "release-evidence/attestation-unavailable.md"` is meaningless if the
    # file is not present — the document is the record. Phantom evidence pointers used
    # to silently authorize releases under `fallback-approved`; now they fail closed.
    if evidence_root is not None:
        evidence_name = fallback["evidence"]
        try:
            evidence_path = normalize_under_root(evidence_root, evidence_name)
        except SystemExit as exc:
            return False, f"fallback evidence path is not normalizable under root: {sanitize(exc)}"
        has_evidence_file = evidence_path.is_file()
        # A real child directory may share the root's name. Offer the legacy
        # double-prefix hint only when the supplied relative path has no file.
        evidence_root_name = evidence_root.name
        if not has_evidence_file and evidence_root_name and evidence_name.replace("\\", "/").startswith(
            evidence_root_name + "/"
        ):
            return False, (
                f"fallback evidence path duplicates evidence-root prefix '{sanitize(evidence_root_name)}/': "
                f"use the path relative to the evidence root (e.g., 'attestation-unavailable.md'); "
                f"actual={sanitize(evidence_name)}"
            )
        if not has_evidence_file or evidence_path.stat().st_size == 0:
            return False, f"fallback evidence file missing or empty: {sanitize(evidence_name)}"
    if fingerprints is not None:
        approved_digest = approved_digest_raw.lower()
        v2_values = (
            dependency_graph_digest,
            dependency_policy_sha256,
            workflow_definition_digest,
        )
        if any(value is not None for value in v2_values) and not all(
            _valid_sha256(value) for value in v2_values
        ):
            return False, "fallback v2 graph/policy/workflow invalidation inputs are missing or malformed"
        if all(_valid_sha256(value) for value in v2_values):
            if not _valid_sha256(package_set):
                return False, "fallback v2 package_set_fingerprint is missing or malformed"
            current_digest = canonical_sha256(
                {
                    "definition": fingerprints,
                    "package_set": package_set,
                    "dependency_graph": dependency_graph_digest,
                    "dependency_policy": dependency_policy_sha256,
                    "workflow_definition": workflow_definition_digest,
                }
            ).lower()
        elif package_set is not None:
            current_digest = canonical_sha256(
                {"definition": fingerprints, "package_set": package_set}
            ).lower()
        else:
            current_digest = canonical_sha256(fingerprints).lower()
        if approved_digest != current_digest:
            # CR-12-4-P260 (round-11, edge): distinguish "real drift" (file content
            # changed) from "structural malformation" (e.g., `manifest.helper_version
            # is null` — caught by `manifest_diagnostics` upstream but still
            # contributes a sentinel hash here). When the consumer-side helper version
            # sentinel `<missing>` is in play, the digest mismatch is a STRUCTURAL
            # consequence of the upstream manifest defect, not a real drift event.
            # The operator already sees the structural blocker from
            # `manifest_diagnostics`; the secondary message scopes the diagnostic to
            # the digest layer rather than incorrectly naming drift.
            sentinel_helper_hash = hashlib.sha256(b"<missing>").hexdigest()
            if fingerprints.get("helper_version") == sentinel_helper_hash:
                return False, "fallback digest mismatch caused by malformed manifest.helper_version (see manifest diagnostics)"
            return False, "fallback approved against drifted release definition or package set"
    if approval_age < dt.timedelta(0):
        return True, _FALLBACK_APPROVAL_SKEW_NOTE
    return True, None


def contains_dangerous_evidence(value: Any) -> bool:
    text = json.dumps(value, sort_keys=True) if isinstance(value, (dict, list)) else str(value or "")
    return any(pattern.search(text) for pattern in DANGEROUS_EVIDENCE_PATTERNS)


def evidence_section(evidence: dict[str, Any], name: str, diagnostics: list[str]) -> dict[str, Any]:
    # CR-12-4-P242 (round-10, BH-F10/EC-13): distinguish missing-section vs malformed.
    # Operator forensic message previously couldn't tell whether `"checks": {}` was
    # a deliberate empty payload, a missing key, or a malformed non-dict value.
    # CR-12-4-P258 (round-11, blind): removed the "section is empty" diagnostic. A
    # deliberately-empty dict is semantically distinct from missing/malformed AND
    # was inconsistent with the `manifest_raw` branch which never went through
    # `evidence_section`. The empty diagnostic also multiplied blockers for
    # sparse-evidence dry-runs and could prevent the carve-out from firing for
    # legitimate sparse-evidence cases. Sections that need
    # required fields (e.g., `checks.concurrent_same_version`) still fail closed
    # via the security-flag loop and P237's `parse_strict_bool(None)` diagnostic.
    if name not in evidence:
        diagnostics.append(f"{name} section missing")
        return {}
    value = evidence[name]
    if isinstance(value, dict):
        return value
    diagnostics.append(f"{name} section must be an object")
    return {}


def classify_release_payload(
    evidence: dict[str, Any],
    root: pathlib.Path,
    *,
    verify_drift: bool = True,
    evidence_root: pathlib.Path | None = None,
    attestation_scan_diagnostics: list[str] | None = None,
    now: dt.datetime | None = None,
) -> dict[str, Any]:
    resolved_now = None if now is None else _normalize_utc_now(now)
    section_diagnostics: list[str] = []
    # CR-12-4-P235 (round-10, EC-2): guard against non-dict top-level evidence. P223
    # guarded only the `manifest` sub-section; an evidence file with `[]`, `null`, or
    # scalar at top level still reached `evidence_section(evidence, ...)` and crashed
    # with AttributeError on the first `evidence.get(name, {})` call. Treat the
    # malformed payload the same way as malformed sub-sections: typed diagnostic,
    # empty-dict fallthrough, classification=blocked via the section_diagnostics path.
    if not isinstance(evidence, dict):
        section_diagnostics.append("evidence payload must be an object")
        evidence = {}
    context = evidence_section(evidence, "context", section_diagnostics)
    checks = evidence_section(evidence, "checks", section_diagnostics)
    approval = evidence_section(evidence, "approval", section_diagnostics)
    attestation = evidence_section(evidence, "attestation", section_diagnostics)
    # CR-12-4-P223 (round-9, BH-026/EC-4): the prior `manifest_raw if isinstance(...)
    # else manifest_raw` was a no-op ternary that let a non-dict manifest section
    # (list, scalar, null) leak through to downstream code. Existing isinstance
    # guards prevented crashes but the operator-facing forensic JSON missed the
    # typed diagnostic. Treat malformed manifest the same way as malformed
    # approval/attestation sections.
    manifest_raw = evidence.get("manifest", {})
    if isinstance(manifest_raw, dict):
        manifest = manifest_raw
    else:
        manifest = {}
        section_diagnostics.append("manifest section must be an object")
    blocking: list[str] = []
    fallback_reasons: list[str] = []
    bool_diagnostics: list[str] = []

    approval_approved, approval_diagnostic = parse_approval_bool(approval.get("approved"), field="approval.approved")
    if approval_diagnostic:
        bool_diagnostics.append(approval_diagnostic)
    # CR-12-4-Def105: `approval.approved` must be a real JSON boolean. `parse_approval_bool`
    # leniently interprets a stringly-typed "true"/"false" (P184 robustness vs. the bash
    # gate), but on this publish-authorizing field a non-boolean type is a coercion/tamper
    # signal — fail closed so a producer that emits any non-empty string cannot ride a
    # string "true" into an authorized publish.
    raw_approved = approval.get("approved")
    if raw_approved is not None and not isinstance(raw_approved, bool):
        bool_diagnostics.append(f"approval.approved must be a JSON boolean, not a string; actual={sanitize(raw_approved)}")
    # DW-1477: `approval.reaffirmed` governs the partial -> recovered -> ready
    # publish-resume transition. Enforce the same strict JSON-boolean discipline
    # as `approval.approved`, and fail closed to False on any non-boolean input.
    raw_reaffirmed = approval.get("reaffirmed")
    approval_reaffirmed, reaffirmed_diagnostic = parse_approval_bool(raw_reaffirmed, field="approval.reaffirmed")
    if reaffirmed_diagnostic:
        bool_diagnostics.append(reaffirmed_diagnostic)
    if raw_reaffirmed is not None and not isinstance(raw_reaffirmed, bool):
        bool_diagnostics.append(f"approval.reaffirmed must be a JSON boolean; actual={sanitize(raw_reaffirmed)}")
        approval_reaffirmed = False
    approver_raw = approval.get("approver")
    approver_valid = isinstance(approver_raw, str) and bool(approver_raw.strip())
    reaffirmed_approval_valid = raw_reaffirmed is True and raw_approved is True and approver_valid

    release_context = classify_context(context, approval_reaffirmed=reaffirmed_approval_valid)
    context_class = release_context.context_class
    bool_checks: dict[str, bool] = {}
    for key in [
        "dry_run_side_effect_attempt",
        "recursive_submodule_command",
        "release_definition_drift",
        "post_seal_artifact_mutation",
        "concurrent_same_version",
        "trx_present",
    ]:
        parsed, diagnostic = parse_strict_bool(checks.get(key), field=key)
        bool_checks[key] = parsed
        if diagnostic:
            bool_diagnostics.append(diagnostic)
    # CR-12-4-Def105: the same JSON-boolean strictness for the concurrent-publish guard.
    # `concurrent_same_version` gates the same-version side-effect path; a stringly-typed
    # value (even "false") is a type/coercion signal that must fail closed rather than be
    # leniently coerced by `parse_strict_bool`.
    raw_concurrent = checks.get("concurrent_same_version")
    if raw_concurrent is not None and not isinstance(raw_concurrent, bool):
        bool_diagnostics.append(f"concurrent_same_version must be a JSON boolean, not a string; actual={sanitize(raw_concurrent)}")

    for diag in release_context.diagnostics:
        blocking.append(f"context: {diag}")
    for diag in section_diagnostics:
        blocking.append(f"evidence: {diag}")
    for diag in bool_diagnostics:
        blocking.append(f"evidence: {diag}")
    check_diagnostics = checks.get("diagnostics", [])
    if isinstance(check_diagnostics, list):
        for diag in check_diagnostics[:20]:
            blocking.append(f"evidence: {sanitize(diag)}")
    elif check_diagnostics:
        blocking.append("evidence: checks.diagnostics must be an array")
    for diag in (attestation_scan_diagnostics or [])[:20]:
        blocking.append(f"evidence: {sanitize(diag)}")

    # Keep the candidate blocker separate until the other gates finish, and retain
    # its original position in reports that do not qualify for the carve-out.
    safe_context_class = sanitize_context_class(context_class)
    candidate_blocker = (
        format_candidate_blocker(context_class)
        if context_class != _TRUSTED_CONTEXT_CLASS else None
    )
    candidate_blocker_index = len(blocking)
    if not approval_approved or not approver_valid:
        blocking.append("explicit release-owner approval is required before side effects")
    if release_context.awaiting_recovery_reaffirmation:
        blocking.append("recovered partial publish requires re-affirmed release-owner approval before publish resume")

    for key, expected in BLOCKING_CHECKS.items():
        actual = checks.get(key)
        if isinstance(expected, set):
            if actual not in expected:
                blocking.append(f"{key} must be one of {sorted(expected)}; actual={sanitize(actual)}")
        elif actual != expected:
            blocking.append(f"{key} must be {expected}; actual={sanitize(actual)}")

    # CR-12-4-P206 (round-8), CR-12-4-Def77 (DW-1536): strictly parse checks.test_count
    # (rejecting booleans, floats, and non-numeric values) before gating and cross-checking
    # against manifest.test_count.
    if "test_count" not in checks:
        test_count = 0
        test_count_diag: str | None = None
    else:
        parsed_test_count, test_count_diag = _parse_test_count(checks["test_count"], field="test_count")
        if test_count_diag is not None:
            blocking.append(f"evidence: {test_count_diag}")
            test_count = 0
        else:
            assert parsed_test_count is not None
            test_count = parsed_test_count
    if test_count <= 0:
        blocking.append("release tests must record at least one executed test")
    if not bool_checks["trx_present"]:
        blocking.append("release TRX evidence is required")
    if bool_checks["dry_run_side_effect_attempt"]:
        blocking.append("dry-run side-effect attempt was detected")
    if bool_checks["recursive_submodule_command"]:
        blocking.append("recursive nested submodule command is not allowed")
    if bool_checks["release_definition_drift"]:
        blocking.append("release-definition fingerprints drifted after evidence generation")
    if bool_checks["post_seal_artifact_mutation"]:
        blocking.append("post-seal artifact mutation detected")
    if bool_checks["concurrent_same_version"]:
        blocking.append("same-version concurrent or stale release attempt requires owner review")
    if contains_dangerous_evidence(checks.get("raw_evidence")) and checks.get("redaction_status") != "sanitized":
        blocking.append("redaction scan found unsafe raw evidence")

    if isinstance(manifest, dict):
        # Fixtures and offline classifiers pin a static manifest and cannot exercise
        # release-definition drift against the live disk. Production runs always pass
        # verify_drift=True so post-seal repository edits are caught.
        drift_root = root if verify_drift else None
        for diagnostic in manifest_diagnostics(manifest, drift_root):
            blocking.append(f"manifest: {diagnostic}")
        # CR-12-4-Def77 (DW-1536): cross-check manifest.test_count against checks.test_count
        # on the typed-evidence classification path as well so disagreement fails closed.
        if "test_count" in manifest:
            manifest_test_count, manifest_test_count_diag = _parse_test_count(
                manifest["test_count"],
                field="manifest.test_count",
            )
            if (
                manifest_test_count_diag is None
                and manifest_test_count is not None
                and manifest_test_count > 0
                and test_count_diag is None
                and manifest_test_count != test_count
            ):
                blocking.append(
                    f"manifest: manifest.test_count ({manifest_test_count}) does not match "
                    f"checks.test_count ({test_count})"
                )
    else:
        blocking.append("manifest evidence is required")

    status = attestation.get("status")
    # CR-12-4-P271 (round-13, EH-R13-8 from D30): enforce top-level `attestation.status`
    # and per-row `manifest.packages[*].attestation_status` agreement. A hand-crafted or
    # tampered manifest with top-level `attested` but per-row `approved-unsupported`
    # (or vice versa) could route through one gate while slipping the other:
    #   - status="attested" routes to the bundle-required branch (L1738) but per-row
    #     `approved-unsupported` would never surface its own missing-fallback evidence.
    #   - status="approved-unsupported" routes to the fallback-validation branch
    #     (L1626) but per-row `attested` would never surface its own missing-bundle
    #     evidence.
    # The producer (`prepare_manifest`) always writes them in lockstep from a single
    # source (`RELEASE_ATTESTATION_STATUS`), so any divergence at classify time is a
    # tampering signal. Reject before either branch fires.
    if status in ("attested", "approved-unsupported") and isinstance(manifest, dict):
        manifest_packages = manifest.get("packages") if isinstance(manifest.get("packages"), list) else []
        discordant = [
            str(row.get("package_id", "<unknown>"))
            for row in manifest_packages
            if isinstance(row, dict) and row.get("attestation_status") not in {None, status}
        ]
        if discordant:
            blocking.append(
                f"manifest: per-row attestation_status disagrees with top-level attestation.status={sanitize(status)}; "
                f"packages={','.join(sanitize(p) for p in discordant[:5])}"
            )
    fallback_record: dict[str, str] | None = None
    if status == "approved-unsupported":
        # CR-12-4-P219 (round-9, BH-010): inverse of the `attested` bundle-presence
        # check below. A stale or hand-crafted manifest carrying both
        # `attestation_status=approved-unsupported` AND a populated
        # `manifest.attestation_bundle` is internally inconsistent — the fallback path
        # is by definition the no-bundle path. Reject so an attacker cannot smuggle a
        # stale bundle through alongside an approved fallback record.
        #
        # CR-12-4-P238 (round-10, EC-7): the original check only rejected dicts that
        # ALSO carried a `sha256` field. A hand-crafted bundle like
        # `{"path": "x.json", "kind": "..."}` (dict present, no sha256) slipped past.
        # The symmetric inverse for the `attested` branch's "dict + sha256 required"
        # is "any non-empty bundle is forbidden under approved-unsupported". Reject
        # any non-empty dict, plus any non-dict truthy value (string, list, number).
        leftover_bundle = manifest.get("attestation_bundle") if isinstance(manifest, dict) else None
        if isinstance(leftover_bundle, dict):
            if leftover_bundle:  # non-empty dict
                blocking.append("approved-unsupported fallback must not carry attestation_bundle evidence")
        elif leftover_bundle:  # non-dict truthy (string, list, number)
            blocking.append("approved-unsupported fallback must not carry attestation_bundle evidence (non-dict value)")
        fallback = attestation.get("fallback", {})
        if not isinstance(fallback, dict):
            blocking.append("unsupported-attestation fallback is missing, stale, or incomplete")
        else:
            manifest_fingerprints = manifest.get("release_definition_fingerprints") if isinstance(manifest, dict) else None
            if not isinstance(manifest_fingerprints, dict):
                blocking.append("manifest release_definition_fingerprints baseline is missing or malformed")
                fingerprints_for_drift = None
            else:
                # CR-12-4-P124 (round-6): use the narrower fallback-invalidation
                # surface so Dependabot churn in Directory.Packages.props does not
                # invalidate fallbacks. AC34 package-set drift still invalidates via
                # the package_set kwarg below.
                fingerprints_for_drift = {
                    k: v for k, v in manifest_fingerprints.items()
                    if k in set(FALLBACK_INVALIDATION_FILES)
                }
                # CR-12-4-P232 (round-9, from CR-12-4-D18): fold the helper's semver
                # `__version__` into the fallback digest input so a deliberate operator-
                # driven version bump invalidates the fallback approval. The producer
                # side (`fallback_invalidation_fingerprints`) embeds the same key/value
                # shape; both sides must agree for `fallback_complete` to validate.
                #
                # CR-12-4-P233 (round-10, BH-F3): the original consumer code only
                # appended `helper_version` to `fingerprints_for_drift` when
                # `manifest.helper_version` was a dict. A manifest with `helper_version:
                # null` (or scalar/missing) would compute a digest WITHOUT the key while
                # the producer ALWAYS adds it — guaranteed digest mismatch with no
                # actionable diagnostic. Now: always include `helper_version` (default
                # empty string when manifest field is missing or malformed) and append
                # a typed diagnostic so the operator sees the structural cause.
                #
                # CR-12-4-P245 (round-10, BH-F13): hash the version string for type
                # uniformity with the file-content hashes; mirrors the producer.
                # `manifest_diagnostics` (called above for both attested and
                # approved-unsupported paths) already emits a `manifest:` blocker when
                # `helper_version` is missing or non-dict — we don't re-raise. We only
                # need to compute the consumer-side digest contribution: hash an empty
                # version string when the field is malformed so the digest is
                # deterministically wrong and `fallback_complete` rejects via its
                # canonical_sha256 comparison rather than via a phantom-key mismatch.
                # CR-12-4-P257 (round-11, blind): use a non-empty sentinel when the
                # manifest field is malformed (missing/non-dict/missing-version-key)
                # so that an operator typo `__version__ = ""` cannot silently collide
                # with the consumer's default empty string. The sentinel `<missing>`
                # is not a valid semver (rejected at module load by the assertion at
                # `eng/release_evidence.py:36`), so the producer hash and consumer
                # hash of `<missing>` differ from any real `__version__`.
                manifest_helper_version = manifest.get("helper_version") if isinstance(manifest, dict) else None
                helper_version_value = "<missing>"
                if isinstance(manifest_helper_version, dict):
                    raw_version = manifest_helper_version.get("version")
                    if isinstance(raw_version, str) and raw_version:
                        helper_version_value = raw_version
                fingerprints_for_drift["helper_version"] = hashlib.sha256(helper_version_value.encode("utf-8")).hexdigest()
            # CR-12-4-P120 (round-6): bind the current package-set fingerprint so the
            # fallback is invalidated by inventory drift per AC34/D19.
            current_package_set = manifest.get("package_set_fingerprint") if isinstance(manifest, dict) else None
            dependency_graph_digest = (
                manifest.get("dependency_graph", {}).get("graph_digest")
                if isinstance(manifest.get("dependency_graph"), dict)
                else None
            )
            dependency_policy_sha256 = (
                manifest.get("dependency_policy", {}).get("sha256")
                if isinstance(manifest.get("dependency_policy"), dict)
                else None
            )
            workflow_definition_digest = (
                manifest.get("workflow_provenance", {}).get("definition_digest")
                if isinstance(manifest.get("workflow_provenance"), dict)
                else None
            )
            # The approval is immutable input. Recomputing the expected digest must
            # never refresh the owner's recorded value or authorize changed evidence.
            # CR-12-4-P109 (round-5): pass the evidence root so `fallback_complete`
            # can path-check the `evidence` pointer. A fallback that references a
            # missing or empty `attestation-unavailable.md` is treated as incomplete.
            complete, fallback_note = fallback_complete(
                fallback,
                fingerprints_for_drift,
                evidence_root=evidence_root,
                package_set=current_package_set if isinstance(current_package_set, str) else None,
                dependency_graph_digest=dependency_graph_digest,
                dependency_policy_sha256=dependency_policy_sha256,
                workflow_definition_digest=workflow_definition_digest,
                now=resolved_now,
            )
            if complete:
                fallback_reasons.append("GitHub artifact attestation unavailable; approved unsupported-attestation fallback is in force")
                if fallback_note is not None:
                    fallback_reasons.append(fallback_note)
                fallback_record = {
                    key: sanitize(fallback.get(key, ""))
                    for key in _REQUIRED_FALLBACK_RECORD_FIELDS
                }
            else:
                blocking.append(fallback_note or "unsupported-attestation fallback is missing, stale, or incomplete")
            # CR-12-4-Def107 (AC34): when the approved fallback is scoped to a SPECIFIC
            # package artifact, the sealed manifest must actually ship that artifact — a
            # changed/mismatched affected artifact is a distinct invalidation trigger
            # requiring re-approval. `fallback_complete` only validates presence of
            # `affected_artifact`, never its value against the shipped rows, so the
            # cross-check lives here where the manifest rows are in scope.
            #
            # Scope rules (post-review hardening):
            #   - Only a value naming a concrete package artifact (a .nupkg/.snupkg
            #     filename) is artifact-scoped. The default sentinel ("release package
            #     set") and any non-filename label scope the approval to the whole
            #     inventory — whose drift is covered by the package-set fingerprint — so
            #     they are NOT cross-checked here. (Without this gate the production
            #     default "release package set" would block EVERY fallback release.)
            #   - Compare by normalized BASENAME EQUALITY, not suffix: a truncated or
            #     coincidental tail (e.g. "Contracts.1.2.3.nupkg" vs the real
            #     "Hexalith.FrontComposer.Contracts.1.2.3.nupkg") must NOT pass, and a
            #     leading "./" or "\\" path prefix must NOT falsely block.
            affected_artifact = str(fallback.get("affected_artifact", "")).strip()
            if affected_artifact.lower().endswith((".nupkg", ".snupkg")):
                affected_basename = affected_artifact.replace("\\", "/").rsplit("/", 1)[-1]
                shipped_basenames = {
                    str(row.get("artifact_path", "")).replace("\\", "/").rsplit("/", 1)[-1]
                    for row in (manifest.get("packages") if isinstance(manifest.get("packages"), list) else [])
                    if isinstance(row, dict)
                }
                if affected_basename not in shipped_basenames:
                    blocking.append(
                        f"fallback affected_artifact does not match any sealed manifest artifact; affected_artifact={sanitize(affected_artifact)}"
                    )
    elif status == "attested":
        # CR-12-4-P173 (round-7): when the sealed manifest claims `attestation_status=attested`
        # but carries no `attestation_bundle`, the bundle integrity proof is missing.
        # `prepare_manifest` enforces this on production runs, but a hand-crafted manifest
        # or a stale fixture could otherwise pass `ready` without bundle evidence. Reject
        # at classify time too.
        attestation_bundle = manifest.get("attestation_bundle") if isinstance(manifest, dict) else None
        if not isinstance(attestation_bundle, dict) or not attestation_bundle.get("sha256"):
            blocking.append("attested release missing manifest.attestation_bundle evidence")
    else:
        actual = describe_evidence_status(status) if "status" in attestation else "missing"
        blocking.append(f"attestation status must be attested or approved-unsupported; actual={actual}")

    # P247/P264: valid dry-run evidence may report readiness (including approved
    # fallback) when its only remaining restriction is the local candidate context.
    # The candidate restriction remains an advisory and cannot authorize publication.
    dry_run_carve_out = (
        release_context.dry_run is True
        and context_class == "local-candidate"
        and not blocking
    )
    carve_out_advisory: list[str] = []
    if candidate_blocker is not None:
        if dry_run_carve_out:
            carve_out_advisory.append(candidate_blocker)
        else:
            blocking.insert(candidate_blocker_index, candidate_blocker)
    classification = "blocked" if blocking else ("fallback-approved" if fallback_reasons else "ready")
    dry_run_ready_carve_out = dry_run_carve_out and classification == "ready"
    dry_run_fallback_carve_out = dry_run_carve_out and classification == "fallback-approved"
    publish_authorized = classification in {"ready", "fallback-approved"} and context_class == "trusted-main-or-release" and approval_approved
    if publish_authorized:
        next_action = (
            "publish-resume after partial-publish recovery may proceed with re-affirmed owner approval"
            if release_context.recovery_resume
            else "publish may proceed with approved owner action"
        )
    else:
        next_action = "resolve blocking release gates before publishing"
    if context_class == "rerun-review":
        if release_context.awaiting_recovery_reaffirmation:
            next_action = (
                "recovered partial publish requires explicit re-affirmed release-owner approval "
                "to resume publishing, or create a fresh dispatch or new tag"
            )
        else:
            next_action = "rerun-review contexts are never publish-authorized; create a fresh dispatch or new tag to retry"
    elif classification == "blocked" and release_context.dry_run is not True:
        if context_class == "fork-pr":
            next_action = (
                "fork PR evidence cannot authorize publishing; "
                "have a maintainer review and merge the changes into main, then request fresh validation on trusted main"
            )
        elif context_class == "pr-same-repo":
            next_action = (
                "same-repository PR evidence cannot authorize publishing; "
                "finish PR checks and merge through the normal review process before requesting owner-approved release validation"
            )
        elif context_class == "local-candidate":
            next_action = (
                "candidate evidence is advisory; "
                "fix any local validation failures before requesting owner-approved validation from a trusted ref"
            )
    if classification == "fallback-approved":
        next_action = (
            "release owner must consciously accept the approved fallback before publish-resume after partial-publish recovery"
            if release_context.recovery_resume
            else "release owner must consciously accept the approved fallback before publish"
        )
    if dry_run_ready_carve_out:
        next_action = "dry-run carve-out: classification=ready with publish_authorized=false; merge to trusted-main-or-release to publish"
    elif dry_run_fallback_carve_out:
        next_action = "dry-run carve-out (fallback): classification=fallback-approved with publish_authorized=false; merge to trusted-main-or-release with explicit owner approval to publish"

    # CR-12-4-P251 (round-11): emit `helper_state` for the carve-out so auditors can
    # see the trail without inferring it from `classification` + `grouped_reasons`.
    helper_state_value = _DRY_RUN_CARVE_OUT_STATES[classification] if dry_run_carve_out else None

    return {
        "approval": {
            "approved": approval_approved,
            "approver": sanitize(approval.get("approver", "")),
            "mechanism": sanitize(approval.get("mechanism", "")),
            "reaffirmed": approval_reaffirmed,
        },
        # CR-12-4-D7 (round-5): emit the AC26 approval matrix as a top-level field so
        # consumers can enumerate the seven approval-dependent action types without
        # parsing the story-doc prose. The matrix is the constant `APPROVAL_MATRIX`
        # defined at module scope. Each result gets its own copy of the metadata.
        "approval_matrix": copy.deepcopy(APPROVAL_MATRIX),
        "advisory_artifacts": [
            "release-evidence/release-readiness.json",
            "release-evidence/test-results.json",
        ],
        "candidate_evidence_used": context_class != "trusted-main-or-release",
        # CR-12-4-P251 (round-11): when the carve-out fires, surface the original
        # candidate-evidence blocker as a structured advisory rather than letting it
        # contradict `classification`. Consumers reading the audit trail can still
        # see what would have blocked publish in a trusted context.
        "carve_out_advisory": [sanitize(reason) for reason in carve_out_advisory],
        "classification": classification,
        "context_class": safe_context_class,
        "decision_contract": "frontcomposer.release-readiness.v1",
        "grouped_reasons": {
            "blocking": [sanitize(reason) for reason in blocking],
            "fallback": [sanitize(reason) for reason in fallback_reasons],
        },
        "fallback_record": fallback_record,
        "helper_state": helper_state_value,
        "next_owner_action": next_action,
        # CR-12-4-D8 (round-5): publish the package-set fingerprint as a separate
        # fingerprint surface so consumers can distinguish "package set changed" (new
        # or removed packages, exception status drift) from generic release-definition
        # drift (workflow/helper/inventory file edits). Routine Dependabot bumps inside
        # `Directory.Packages.props` no longer invalidate approved fallbacks because
        # that file is no longer in `RELEASE_DEFINITION_FILES`.
        # CR-12-4-P170 (round-7): when `verify_drift=False` (fixture mode) the live
        # fingerprints are environment-dependent and would leak per-machine hashes into
        # test output; an empty map keeps the contract field present but
        # value-stable across runners.
        "package_set_fingerprint": package_set_fingerprint(root) if verify_drift else None,
        "publish_authorized": publish_authorized,
        "release_definition_fingerprints": release_definition_fingerprints(root) if verify_drift else {},
        # CR-12-4-P230 (round-9, AA-005): AC30 lists `eng/release_evidence.py` as an
        # input that must be bound by an immutable identifier. P215 (round-8) moved
        # the helper out of `release_definition_fingerprints` and tracked it via the
        # sealed-manifest `helper_version` field, but the release-readiness audit
        # JSON did not expose the binding. Surface it alongside the other
        # release-definition fingerprints so release owners can verify all
        # release-definition identifiers from a single audit artifact.
        "helper_version": helper_version_record() if verify_drift else {},
        "sanitized_raw_evidence": sanitize(checks.get("raw_evidence", "")),
    }


def inventory(args: argparse.Namespace) -> int:
    repo = pathlib.Path(args.root)
    expected = read_json(args.expected)
    rows: list[dict[str, Any]] = []
    diagnostics: list[str] = []
    expected_items = expected.get("packages", [])
    expected_by_path = {
        str(item["project"]).replace("\\", "/"): item
        for item in expected_items
        if isinstance(item, dict) and item.get("project")
    }
    discovered_by_path = {
        str(project.relative_to(repo)).replace("\\", "/"): project
        for project in discover_projects(repo)
    }
    for path in sorted(discovered_by_path):
        if path not in expected_by_path:
            state = "packable" if is_packable(discovered_by_path[path]) else "non-packable"
            diagnostics.append(f"{path}: unexpected {state} project missing from release package inventory")
    # CR-12-4-P104 (round-5): in addition to the src/-keyed inventory diff above,
    # report unexpected packable projects outside src/, including SDK defaults.
    # AC4 requires unexpected packable projects to fail closed. Build artifacts,
    # generated docs snippets, and submodule roots are excluded by
    # `discover_unexpected_packable_outside_src`.
    for project in discover_unexpected_packable_outside_src(repo):
        rel = str(project.relative_to(repo)).replace("\\", "/")
        diagnostics.append(f"{rel}: packable project outside src/ is not allowed by AC4 inventory contract")
    for path in sorted(expected_by_path):
        item = expected_by_path[path]
        project = repo / item["project"]
        if not project.exists():
            diagnostics.append(f"{item['project']}: expected project missing")
            continue
        actual_packable = is_packable(project)
        actual_id = package_id(project)
        expected_packable = bool(item.get("packable"))
        expected_id = item.get("package_id", "")
        if actual_packable != expected_packable:
            diagnostics.append(f"{item['project']}: packable drift")
        if actual_id != expected_id:
            diagnostics.append(f"{item['project']}: package id drift {actual_id} != {expected_id}")
        if actual_packable and project_property(project, "Version"):
            diagnostics.append(f"{item['project']}: per-project Version drift is not allowed")
        rows.append({
            "project": item["project"],
            "package_id": actual_id,
            "packable": actual_packable,
            "symbol_required": bool(item.get("symbol_required", False)),
            "exception": sanitize(item.get("exception", "")),
        })
    payload = {
        "status": "valid" if not diagnostics else "invalid",
        "expected_version_source": "semantic-release",
        "rows": rows,
        "diagnostics": diagnostics,
    }
    if args.output:
        write_json(args.output, payload)
    return 0 if not diagnostics else 1


def checksums(args: argparse.Namespace) -> int:
    root = pathlib.Path(args.root)
    if any(
        not pattern or pathlib.Path(pattern).anchor or pathlib.PureWindowsPath(pattern).is_absolute()
        for pattern in args.pattern
    ):
        raise SystemExit("--pattern must be a relative glob")
    files = [p for pattern in args.pattern for p in root.glob(pattern)]
    payload = [{"path": str(p.relative_to(root)).replace("\\", "/"), "sha256": sha256_file(p)} for p in sorted(files)]
    write_json(args.output, {"files": payload})
    return 0 if payload else 1


def test_results(args: argparse.Namespace) -> int:
    results_dir = pathlib.Path(args.results_dir)
    diagnostics: list[str] = []
    trx_files = sorted(results_dir.rglob("*.trx")) if results_dir.exists() else []
    executed = 0
    total = 0
    # CR-12-4-P167 (round-7): typed per-category counters. The release-readiness
    # consumer can now count failures by category without re-parsing the free-form
    # diagnostics strings.
    total_failed = 0
    total_errors = 0
    total_aborted = 0
    total_timeout = 0
    for trx in trx_files:
        try:
            root = ET.parse(trx).getroot()
        except ET.ParseError as exc:
            diagnostics.append(f"{trx.name}: invalid TRX XML: {exc}")
            continue
        counters = next((element for element in root.iter() if element.tag.endswith("Counters")), None)
        if counters is None:
            diagnostics.append(f"{trx.name}: missing Counters element")
            continue
        # CR-12-4-P92 (round-5): read failed/error/aborted/timeout counters and fail
        # closed if ANY are non-zero. The previous implementation only checked
        # `executed > 0`, which meant a TRX with `failed=100` would still classify
        # `test_status: valid` and `test_count: 100`. Combined with a workflow change
        # to `continue-on-error` (or a future helper invocation that doesn't depend on
        # `dotnet test` exiting non-zero), failing tests could bypass AC3.
        def _counter(attr_name: str) -> int:
            raw = counters.attrib.get(attr_name, "0")
            try:
                return int(raw)
            except (TypeError, ValueError):
                diagnostics.append(f"{trx.name}: counter '{attr_name}' is not numeric: {sanitize(raw)}")
                return 0

        # CR-12-4-P196 (round-8): detect skipped/not-executed tests. A TRX with
        # ``executed=50, total=100`` previously classified ``test_status: passed`` with
        # ``test_count=50`` because the per-counter failure gates only checked
        # ``failed``/``error``/``aborted``/``timeout``. A workflow change that adds
        # ``--filter`` exclusions beyond the documented set, or a future regression that
        # skips tests silently, would slip past the test gate. Compare ``executed`` to
        # ``total`` per TRX and emit a typed diagnostic — failing closed via the same
        # diagnostics list that drives the test_status invalid signal.
        executed_per_trx = _counter("executed") if "executed" in counters.attrib else _counter("total")
        total_per_trx = _counter("total")
        if total_per_trx > executed_per_trx:
            skipped = total_per_trx - executed_per_trx
            diagnostics.append(
                f"{trx.name}: TRX records {skipped} skipped/not-executed test(s) "
                f"({executed_per_trx}/{total_per_trx} executed); release tests must all run"
            )
        executed += executed_per_trx
        total += total_per_trx
        failed_count = _counter("failed")
        error_count = _counter("error")
        aborted_count = _counter("aborted")
        timeout_count = _counter("timeout")
        total_failed += failed_count
        total_errors += error_count
        total_aborted += aborted_count
        total_timeout += timeout_count
        if failed_count > 0:
            diagnostics.append(f"{trx.name}: TRX records {failed_count} failed test(s); release tests must all pass")
        if error_count > 0:
            diagnostics.append(f"{trx.name}: TRX records {error_count} error test(s); release tests must all pass")
        if aborted_count > 0:
            diagnostics.append(f"{trx.name}: TRX records {aborted_count} aborted test(s); release tests must all pass")
        if timeout_count > 0:
            diagnostics.append(f"{trx.name}: TRX records {timeout_count} timed-out test(s); release tests must all pass")
    if not trx_files:
        diagnostics.append("release TRX evidence is missing")
    if executed <= 0:
        diagnostics.append("release tests executed zero tests")
    payload = {
        "aborted_count": total_aborted,
        "diagnostics": [sanitize(diagnostic) for diagnostic in diagnostics],
        "error_count": total_errors,
        "failed_count": total_failed,
        "status": "valid" if not diagnostics else "invalid",
        "test_count": executed,
        "timeout_count": total_timeout,
        "total_count": total,
        "trx_files": [sanitize(str(path.relative_to(results_dir)).replace("\\", "/")) for path in trx_files],
        "trx_present": bool(trx_files),
    }
    if args.output:
        write_json(args.output, payload)
    return 0 if not diagnostics else 1


def _report_manifest_verification(output: str | None, diagnostics: list[str]) -> int:
    if output:
        write_json(output, {"status": "invalid" if diagnostics else "valid", "diagnostics": diagnostics})
    else:
        for diagnostic in diagnostics:
            print(diagnostic)
    return 1 if diagnostics else 0


def _is_release_checksum_asset(value: str, *, legacy_signed: bool) -> bool:
    if not _valid_path(value):
        return False
    parts = value.split("/")
    if len(parts) < 2 or any(re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._+-]*", part) is None for part in parts):
        return False
    if parts[0] == "nupkgs" or (legacy_signed and parts[0] == "nupkgs-signed"):
        return len(parts) == 2 and parts[-1].endswith((".nupkg", ".snupkg"))
    if parts[0] != _RELEASE_EVIDENCE_DIRECTORY:
        return False
    if len(parts) == 2:
        return parts[-1].endswith((".json", ".txt", ".md"))
    return parts[1] == "sbom" and parts[-1].endswith(".json")


def _is_confined_release_asset_path(root: pathlib.Path, relative: pathlib.PurePosixPath) -> bool:
    target = root
    for component in relative.parts:
        parent = target
        target /= component
        try:
            target.lstat()
        except (FileNotFoundError, NotADirectoryError):
            # Reconciliation reports missing assets; only guard what could be read.
            break
        if target.is_symlink() or _is_reparse_point(target) or not _has_exact_child(parent, component):
            return False
    return (root / relative).resolve().is_relative_to(root)


def _release_checksum_path_diagnostics(root: pathlib.Path, *, legacy_signed: bool) -> list[str]:
    """Guard the canonical checksum sidecar and its path rows before reconciliation reads them."""
    relative = pathlib.PurePosixPath(_RELEASE_EVIDENCE_DIRECTORY, "checksums.json")
    try:
        root = root.resolve(strict=True)
        if not _is_confined_release_asset_path(root, relative):
            return ["release checksum evidence must use the exact, non-linked release-evidence/checksums.json path"]
        path = root / relative
        try:
            path.lstat()
        except FileNotFoundError:
            # Local and historical manifests did not all include this sidecar.
            return []
        _, payload = _read_bounded_strict_json(path, "release checksum evidence", max_bytes=_EVIDENCE_MAX_BYTES)
        rows = payload.get("files") if isinstance(payload, dict) else None
        if not isinstance(rows, list):
            return ["release checksum evidence must contain a files array"]
        for index, row in enumerate(rows, start=1):
            value = row.get("path") if isinstance(row, dict) else None
            if not isinstance(value, str) or not _is_release_checksum_asset(value, legacy_signed=legacy_signed):
                return [f"checksum row {index} must use a normalized release asset path"]
            if not _is_confined_release_asset_path(root, pathlib.PurePosixPath(value)):
                return [f"checksum row {index} must stay within the release asset roots without aliases or links"]
    except (OSError, RuntimeError, ValueError):
        return ["release checksum evidence could not be read as bounded UTF-8 JSON with confined paths"]
    return []


def _report_available_readiness_problem(root: pathlib.Path) -> None:
    """Explain malformed sidecar evidence without changing manifest or authorization status."""
    relative = pathlib.PurePosixPath(_RELEASE_EVIDENCE_DIRECTORY, "release-readiness.json")
    try:
        root = root.resolve(strict=True)
        path = root / relative
        if not _is_confined_release_asset_path(root, relative):
            print("release readiness evidence is unreadable", file=sys.stderr)
            return
        path.lstat()
    except FileNotFoundError:
        # The prepare phase verifies the manifest before it produces readiness.
        # Independent Release Evidence requires the asset at its download boundary.
        return
    except (OSError, RuntimeError):
        print("release readiness evidence is unreadable", file=sys.stderr)
        return

    # Load the shared parser only when live readiness evidence is available.
    from release_contract import ReadinessEvidenceError, read_release_readiness

    try:
        read_release_readiness(path)
    except ReadinessEvidenceError as exc:
        print(str(exc), file=sys.stderr)


def verify_manifest(args: argparse.Namespace) -> int:
    root = None
    if args.root is not None:
        root = pathlib.Path(args.root)
        if not args.root or not os.path.isdir(root):
            return _report_manifest_verification(args.output, [_MANIFEST_ROOT_DIAGNOSTIC])
    diagnostics: list[str] = []
    try:
        _, manifest = _read_bounded_strict_json(
            args.manifest,
            "sealed manifest",
            max_bytes=MAX_MANIFEST_BYTES,
        )
    except ValueError as exc:
        diagnostics.append(str(exc))
        manifest = None
    # CR-12-4-P236 (round-10, EC-8): guard against non-dict top-level manifest. The
    # workflow's pre-classify JSON parse check (P227) validates parseability but not
    # dict shape. A sealed-manifest.json with top-level `[]`, `null`, or scalar
    # previously crashed via AttributeError on the first `manifest.get(...)` call in
    # `manifest_diagnostics` (exit 2 with traceback) instead of producing a typed
    # release-definition blocker. Treat as invalid and surface a typed diagnostic.
    if not isinstance(manifest, dict):
        diagnostics.append("sealed manifest must be an object")
        return _report_manifest_verification(args.output, diagnostics)
    if manifest.get("manifest_schema") not in {MANIFEST_SCHEMA, CURRENT_MANIFEST_SCHEMA} and args.audit_legacy:
        audit_diagnostics = manifest_diagnostics(manifest, None, enforce_v2=False)
        audit_diagnostics.append(
            "legacy manifest is audit-only, non-publishable, non-fallback-eligible, and cannot be upgraded or resealed"
        )
        payload = {"status": "audit-only", "publishable": False, "diagnostics": audit_diagnostics}
        if args.output:
            write_json(args.output, payload)
        else:
            for diagnostic in audit_diagnostics:
                print(diagnostic)
        return 0
    if root is None and not args.no_root:
        diagnostics.append("--root is required for live manifest verification; pass --no-root only for offline fixture verification")
    graph_root = pathlib.Path(args.graph_root) if args.graph_root else pathlib.Path(".")
    if root is not None and not graph_root.is_dir():
        diagnostics.append("--graph-root must be an existing directory")
    if root is not None:
        # Release Evidence runs this live check before opening any checksum row target.
        checksum_diagnostics = _release_checksum_path_diagnostics(
            root, legacy_signed=manifest.get("manifest_schema") == MANIFEST_SCHEMA,
        )
        if checksum_diagnostics:
            diagnostics.extend(checksum_diagnostics)
            return _report_manifest_verification(args.output, diagnostics)
    diagnostics.extend(manifest_diagnostics(manifest, root, graph_root=graph_root))
    if root is not None and not diagnostics:
        _report_available_readiness_problem(root)
    return _report_manifest_verification(args.output, diagnostics)


def seal_manifest(args: argparse.Namespace) -> int:
    try:
        _, manifest = _read_bounded_strict_json(
            args.manifest,
            "unsealed manifest",
            max_bytes=MAX_MANIFEST_BYTES,
        )
    except ValueError as exc:
        print(str(exc))
        return 1
    if not isinstance(manifest, dict):
        print("unsealed manifest must be an object")
        return 1
    if manifest.get("manifest_schema") not in {MANIFEST_SCHEMA, CURRENT_MANIFEST_SCHEMA}:
        print("legacy manifests are audit-only and cannot be sealed, resealed, or upgraded in place")
        return 1
    if "seal" in manifest:
        print("sealed v2 manifests cannot be resealed")
        return 1
    diagnostics = _manifest_v2_diagnostics(manifest, require_seal=False)
    # Sealing is an integrity operation, not authorization. A v2 fixture may seal an
    # intentionally incomplete fingerprint map so offline verification can prove the
    # precise fail-closed diagnostic. Production preparation never reaches this point
    # with incomplete fingerprints because prepare-manifest exits nonzero first.
    diagnostics = [
        diagnostic
        for diagnostic in diagnostics
        if not diagnostic.startswith("manifest release_definition_fingerprints missing required path(s):")
    ]
    if diagnostics:
        for diagnostic in diagnostics:
            print(diagnostic)
        return 1
    canonical = json.dumps({k: v for k, v in manifest.items() if k != "seal"}, sort_keys=True, separators=(",", ":"))
    manifest["seal"] = {
        "algorithm": "sha256",
        "hash": hashlib.sha256(canonical.encode("utf-8")).hexdigest(),
        "sealed_at": dt.datetime.now(dt.timezone.utc).isoformat(),
    }
    write_json(args.output, manifest)
    return 0


def _verify_build_metadata_archive(
    root: pathlib.Path, relative: str, package_id: str, version: str, checksum: str
) -> None:
    """Check exact embedded identity when multiple local versions share an archive name."""
    path = normalize_under_root(root, relative)
    if sha256_file(path) != checksum:
        raise ValueError(f"{relative}: archive bytes do not match the candidate checksum")
    with zipfile.ZipFile(path) as archive:
        nuspecs = [entry for entry in archive.infolist() if entry.filename.lower().endswith(".nuspec")]
        if len(nuspecs) != 1 or nuspecs[0].filename != f"{package_id}.nuspec":
            raise ValueError(f"{relative}: expected exactly one root nuspec")
        with archive.open(nuspecs[0]) as stream:
            raw = stream.read(1024 * 1024 + 1)
    if len(raw) > 1024 * 1024:
        raise ValueError(f"{relative}: nuspec exceeds 1 MiB")
    text = raw.decode("utf-8-sig")
    if "\0" in text:
        raise ValueError(f"{relative}: nuspec must be UTF-8 XML")
    if "<!DOCTYPE" in text:
        raise ValueError(f"{relative}: nuspec DTD declarations are forbidden")
    document = ET.fromstring(text)
    namespace = document.tag[:document.tag.index("}") + 1] if document.tag.startswith("{") else ""
    metadata = document.findall(f"{namespace}metadata") if document.tag == f"{namespace}package" else []
    ids = metadata[0].findall(f"{namespace}id") if len(metadata) == 1 else []
    versions = metadata[0].findall(f"{namespace}version") if len(metadata) == 1 else []
    if (len(ids) != 1 or len(ids[0]) or ids[0].text != package_id
            or len(versions) != 1 or len(versions[0]) or versions[0].text != version):
        raise ValueError(f"{relative}: nuspec id/version does not match the exact manifest version")


def _prepare_attestation_bundle(root: pathlib.Path, name: str) -> dict[str, str]:
    normalized_name = name.replace("\\", "/") if os.sep == "\\" else name
    relative = _relative_attestation_path(normalized_name)
    if relative is None:
        raise ValueError("attestation bundle path must be a normalized .json path under release-evidence/attestations")

    # Keep the lexical path selected by classification. Resolving a link to
    # another file at preparation would conceal an entry the scanner skips.
    bundle_path = root
    for part in (_RELEASE_EVIDENCE_DIRECTORY, *relative.parts):
        if not bundle_path.is_dir() or not _has_exact_child(bundle_path, part):
            raise ValueError("attestation bundle evidence is missing or does not match the path's exact spelling")
        bundle_path /= part
        if bundle_path.is_symlink() or _is_reparse_point(bundle_path):
            raise ValueError("attestation bundle path must not use a symlink or junction")
    if not bundle_path.is_file():
        raise ValueError("attestation bundle evidence is missing or is not a regular file")
    with bundle_path.open("rb") as stream:
        content = stream.read(_EVIDENCE_MAX_BYTES + 1)
    if not content:
        raise ValueError("attestation bundle evidence must not be empty")
    if len(content) > _EVIDENCE_MAX_BYTES:
        raise ValueError(f"attestation bundle evidence exceeds the redaction scan's {_EVIDENCE_MAX_BYTES}-byte limit")
    return {
        "path": (pathlib.PurePosixPath(_RELEASE_EVIDENCE_DIRECTORY) / relative).as_posix(),
        "sha256": hashlib.sha256(content).hexdigest(),
    }


def prepare_manifest(args: argparse.Namespace) -> int:
    inventory_payload = read_json(args.inventory)
    checksums_payload = read_json(args.checksums)
    checksums_by_path = {
        item["path"].replace("\\", "/"): item["sha256"]
        for item in checksums_payload.get("files", [])
        if isinstance(item, dict)
    }
    packages = []
    diagnostics: list[str] = []
    graph_root = pathlib.Path(args.graph_root or ".").resolve()
    dependency_graph: dict[str, Any] | None = None
    dependency_policy: dict[str, Any] | None = None
    workflow_provenance: dict[str, Any] | None = None
    commit_sha = args.commit_sha
    if commit_sha == "local" or not _valid_commit(commit_sha):
        diagnostics.append("commit_sha must be an explicit lowercase 40-hex Git SHA-1; the local sentinel is forbidden")
    elif not graph_root.is_dir():
        diagnostics.append("--graph-root must be an existing directory")
    has_handoff_inputs = bool(args.ci_handoff or args.release_evaluator)
    if args.source_proof and has_handoff_inputs:
        diagnostics.append("--source-proof cannot be combined with --ci-handoff or --release-evaluator")
    elif not args.source_proof:
        if not args.ci_handoff:
            diagnostics.append("authenticated dependency-release CI handoff evidence is required")
        if not args.release_evaluator:
            diagnostics.append("active-policy-authorized Release evaluator evidence is required")
    if args.source_proof and not has_handoff_inputs and _valid_commit(commit_sha) and graph_root.is_dir():
        try:
            proof_raw, proof_value = _read_bounded_strict_json(
                args.source_proof,
                "exact-source CI proof",
                max_bytes=MAX_HANDOFF_BYTES,
            )
            handoff_engine = _load_dependency_handoff_engine()
            proof = handoff_engine.validate_source_proof(proof_value, root=graph_root)
            if proof["run"]["candidate"] != commit_sha:
                diagnostics.append("prepare-manifest commit_sha does not match the exact-source CI proof")
            elif not args.builds_execution_sha:
                diagnostics.append("builds-execution-sha is required with exact-source CI proof")
            else:
                dependency_graph = proof["dependency_graph"]
                dependency_policy = proof["dependency_policy"]
                workflow_provenance = _source_workflow_provenance(
                    proof,
                    hashlib.sha256(proof_raw).hexdigest(),
                    graph_root,
                    args.builds_execution_sha,
                )
        except (KeyError, TypeError, ValueError, OSError, subprocess.SubprocessError) as exc:
            diagnostics.append(f"exact-source provenance preparation failed: {sanitize(exc)}")
        except Exception as exc:
            diagnostics.append(f"exact-source provenance preparation failed: {sanitize(exc)}")
    elif not args.source_proof and args.ci_handoff and args.release_evaluator and _valid_commit(commit_sha) and graph_root.is_dir():
        try:
            handoff_raw, handoff_value = _read_bounded_strict_json(
                args.ci_handoff,
                "CI handoff",
                max_bytes=MAX_HANDOFF_BYTES,
            )
            _, release_value = _read_bounded_strict_json(
                args.release_evaluator,
                "Release evaluator",
                max_bytes=MAX_HANDOFF_BYTES,
            )
            provenance_diagnostics: list[str] = []
            handoff_engine = _load_dependency_handoff_engine()
            try:
                handoff = handoff_engine.validate_ci_handoff(handoff_value)
                ci_evaluator = handoff_engine.validate_evaluator(
                    handoff["evaluator"],
                    "CI handoff evaluator",
                )
                release_evaluator = handoff_engine.validate_evaluator(
                    release_value,
                    "Release evaluator",
                )
            except Exception as exc:
                provenance_diagnostics.append(str(exc))
                handoff = None
                ci_evaluator = None
                release_evaluator = None
            if handoff is not None and handoff.get("run", {}).get("candidate") != commit_sha:
                provenance_diagnostics.append("prepare-manifest commit_sha does not match the authenticated CI candidate")
            if not args.builds_execution_sha:
                provenance_diagnostics.append("builds-execution-sha is required with authenticated CI handoff evidence")
            if not provenance_diagnostics and handoff is not None and ci_evaluator is not None and release_evaluator is not None:
                projection = handoff["dependency_policy"]
                _, policy = _load_active_policy(graph_root, projection)
                provenance_diagnostics.extend(_evaluator_authorization_diagnostics(policy, ci_evaluator, "ci"))
                provenance_diagnostics.extend(_evaluator_authorization_diagnostics(policy, release_evaluator, "release"))
                ci_caller_bytes = _exact_workflow_bytes(graph_root, commit_sha, CI_WORKFLOW_PATH)
                if hashlib.sha256(ci_caller_bytes).hexdigest() != ci_evaluator["caller"]["blob_sha256"]:
                    provenance_diagnostics.append(
                        f"CI handoff evaluator caller hash differs from committed candidate workflow {commit_sha}:{CI_WORKFLOW_PATH}"
                    )
                engine = _load_dependency_graph_engine()
                root_identity = handoff["dependency_graph"]["root"]["repository"]
                recomputed_graph = engine.collect_graph(graph_root, root_identity, commit_sha, policy, event_base=projection["commit"])
                if recomputed_graph != handoff["dependency_graph"]:
                    provenance_diagnostics.append(
                        "authenticated CI handoff graph differs from the exact prepare-manifest candidate graph/catalog evidence"
                    )
                if not provenance_diagnostics:
                    dependency_graph = recomputed_graph
                    dependency_policy = dict(projection)
                    workflow_provenance = _current_workflow_provenance(
                        handoff,
                        hashlib.sha256(handoff_raw).hexdigest(),
                        release_evaluator,
                        graph_root,
                        args.builds_execution_sha,
                    )
            diagnostics.extend(provenance_diagnostics)
        except (KeyError, TypeError, ValueError, OSError, subprocess.SubprocessError) as exc:
            diagnostics.append(f"dependency provenance preparation failed: {sanitize(exc)}")
        except Exception as exc:
            diagnostics.append(f"dependency provenance preparation failed: {sanitize(exc)}")
    sbom_hash = args.sbom_hash
    if not sbom_hash:
        sbom_hash = checksums_by_path.get("release-evidence/sbom.json") or next(
            (v for k, v in checksums_by_path.items() if k.startswith("release-evidence/sbom/")),
            "",
        )
    if not looks_like_sha256(sbom_hash):
        diagnostics.append("sbom checksum evidence is required before sealing the manifest")
    prepare_root = pathlib.Path(args.root) if getattr(args, "root", None) else pathlib.Path(".")
    attestation_bundle: dict[str, str] | None = None
    if args.attestation_status == "attested":
        if not args.attestation_bundle:
            diagnostics.append("attestation bundle evidence is required for attested releases")
        else:
            try:
                attestation_bundle = _prepare_attestation_bundle(prepare_root, args.attestation_bundle)
            except ValueError as exc:
                diagnostics.append(str(exc))
            except OSError:
                diagnostics.append("could not read attestation bundle evidence from disk")
    # NuGet omits build metadata from the archive filenames; the sealed version below
    # still records the exact release coordinate, including any local build metadata.
    filename_version = args.version.partition("+")[0]
    for row in inventory_payload.get("rows", []):
        if not row.get("packable"):
            continue
        package_id = row["package_id"]
        nupkg = f"nupkgs/{package_id}.{filename_version}.nupkg"
        snupkg = f"nupkgs/{package_id}.{filename_version}.snupkg"
        checksum = checksums_by_path.get(nupkg, "")
        if not looks_like_sha256(checksum):
            diagnostics.append(f"{package_id}: sealed package checksum is missing")
        # REL-3 review BH-1/VG-3 (2026-07-18): the symbol hash is SEALED into the
        # manifest row. Publishers and verifiers previously compared .snupkg bytes
        # against checksums.json, a side file the seal never covered — a post-seal
        # edit could swap symbol bytes undetected, and a missing row silently
        # skipped the audit entirely (fail-open).
        symbol_checksum = checksums_by_path.get(snupkg, "") if row.get("symbol_required") else "not-required"
        if row.get("symbol_required") and not looks_like_sha256(symbol_checksum):
            diagnostics.append(f"{package_id}: symbol package checksum is missing")
        if filename_version != args.version:
            # Standalone evidence preparation cannot assume that the C# verifier
            # already checked both archives against the full, non-filename version.
            artifacts = [(nupkg, checksum)]
            if row.get("symbol_required"):
                artifacts.append((snupkg, symbol_checksum))
            for artifact, artifact_checksum in artifacts:
                if not looks_like_sha256(artifact_checksum):
                    continue
                try:
                    _verify_build_metadata_archive(prepare_root, artifact, package_id, args.version, artifact_checksum)
                except (SystemExit, OSError, ValueError, RuntimeError, zipfile.BadZipFile, ET.ParseError) as error:
                    diagnostics.append(f"build metadata archive validation failed: {sanitize(error)}")
        packages.append({
            "package_id": package_id,
            "version": args.version,
            "commit_sha": commit_sha,
            "artifact_path": nupkg,
            "checksum": checksum,
            "symbol_artifact": snupkg if row.get("symbol_required") else row.get("exception", "not-required"),
            "symbol_checksum": symbol_checksum,
            "sbom_component": package_id,
            "attestation_status": args.attestation_status,
            "publish_status": "pending",
        })
    manifest = {
        "manifest_schema": CURRENT_MANIFEST_SCHEMA,
        "commit_sha": commit_sha,
        "tag": args.tag,
        "run_id": args.run_id,
        "workflow_ref": args.workflow_ref,
        "sbom_hash": sbom_hash or "pending-sbom-hash",
        "benchmark_summary_hash": args.benchmark_summary_hash,
        "packages": packages,
        "release_definition_fingerprints": release_definition_fingerprints(pathlib.Path(args.root)),
        # CR-12-4-D8 (round-5): separate fingerprint scope for the package set so a
        # routine Dependabot bump in Directory.Packages.props no longer invalidates
        # active unsupported-attestation fallbacks. Package-set drift is still caught
        # by inventory + this fingerprint.
        "package_set_fingerprint": package_set_fingerprint(pathlib.Path(args.root)),
        # CR-12-4-P215 (round-8, from CR-12-4-D16): bind the helper's semantic version
        # AND content sha256. Replaces the prior `eng/release_evidence.py` entry in
        # `release_definition_fingerprints`. Helper-bytes change without a deliberate
        # `__version__` bump still fails closed via `manifest_diagnostics`.
        "helper_version": helper_version_record(),
        "dependency_graph": dependency_graph,
        "dependency_policy": dependency_policy,
        "workflow_provenance": workflow_provenance,
    }
    manifest_test_count: int | None = None
    payload_test_count: int | None = None
    cli_test_count: int | None = None
    test_results_arg = getattr(args, "test_results", "") or ""
    if test_results_arg:
        test_payload = read_json(test_results_arg)
        if not isinstance(test_payload, dict):
            diagnostics.append("test results evidence must be a JSON object")
        elif "test_count" not in test_payload:
            diagnostics.append("test results evidence is missing test_count")
        else:
            parsed_payload_count, payload_count_diag = _parse_test_count(
                test_payload["test_count"],
                field="test_payload.test_count",
            )
            if payload_count_diag is not None:
                diagnostics.append(payload_count_diag)
            elif parsed_payload_count is not None and parsed_payload_count <= 0:
                diagnostics.append(f"test_payload.test_count must be positive; actual={parsed_payload_count}")
            else:
                payload_test_count = parsed_payload_count
    cli_test_count_arg = getattr(args, "test_count", None)
    if cli_test_count_arg is not None:
        parsed_cli_count, cli_count_diag = _parse_test_count(
            cli_test_count_arg,
            field="--test-count",
        )
        if cli_count_diag is not None:
            diagnostics.append(cli_count_diag)
        elif parsed_cli_count is not None and parsed_cli_count <= 0:
            diagnostics.append(f"--test-count must be positive; actual={parsed_cli_count}")
        else:
            cli_test_count = parsed_cli_count
    if payload_test_count is not None and cli_test_count is not None and payload_test_count != cli_test_count:
        diagnostics.append(
            f"prepare-manifest --test-count ({cli_test_count}) does not match "
            f"test_payload.test_count ({payload_test_count})"
        )
    elif payload_test_count is not None:
        manifest_test_count = payload_test_count
    elif cli_test_count is not None:
        manifest_test_count = cli_test_count
    if attestation_bundle:
        manifest["attestation_bundle"] = attestation_bundle
    if manifest_test_count is not None:
        manifest["test_count"] = manifest_test_count
    write_json(args.output, manifest)
    if diagnostics:
        if args.diagnostics_output:
            write_json(args.diagnostics_output, {"status": "invalid", "diagnostics": diagnostics})
        return 1
    return 0


def _parse_budget_timestamp(value: str, option: str) -> dt.datetime:
    diagnostic = f"{option} must be an ISO 8601 timestamp"
    try:
        dt.date.fromisoformat(value)
    except ValueError:
        pass
    else:
        raise SystemExit(diagnostic)
    try:
        parsed = dt.datetime.fromisoformat(value.replace("Z", "+00:00"))
        if parsed.tzinfo is not None and not value.endswith("Z"):
            # datetime.fromisoformat normalizes out-of-range offset minutes and seconds.
            dt.time.fromisoformat(re.split(r"[+-]", value)[-1])
    except ValueError:
        raise SystemExit(diagnostic) from None
    return parsed


def _read_budget_manifest(args: argparse.Namespace) -> Any:
    if args.manifest is None:
        return {}
    manifest_path = sanitize(args.manifest) if args.manifest else "(empty path)"
    if args.manifest:
        try:
            return read_json(args.manifest)
        except SystemExit as exc:
            if not isinstance(exc.__cause__, (FileNotFoundError, NotADirectoryError)):
                reason = f"release budget --manifest could not be read as JSON: {manifest_path}"
                if args.diagnostics_output:
                    _write_budget_skip_record(args, reason)
                raise SystemExit(reason) from None
    if args.append_current:
        print(f"release budget --manifest is missing: {manifest_path}. Using CLI tag and package count.", file=sys.stderr)
    return {}


def _write_budget_skip_record(args: argparse.Namespace, reason: str) -> None:
    try:
        diagnostics_path = pathlib.Path(args.diagnostics_output).resolve()
        protected_paths = (args.evidence, args.manifest, args.output)
        if any(diagnostics_path == pathlib.Path(path).resolve() for path in protected_paths if path):
            raise SystemExit(f"{reason}. --diagnostics-output must name a separate file.")
        write_json(args.diagnostics_output, {
            "decision_contract": "frontcomposer.release-budget-skipped.v1",
            "classification": "budget-unavailable",
            "reason": reason,
            "skipped_at": dt.datetime.now(dt.timezone.utc).isoformat(),
        })
    except (OSError, RuntimeError, ValueError) as exc:
        raise SystemExit(f"{reason}. Could not write --diagnostics-output ({type(exc).__name__}).") from None


def release_budget(args: argparse.Namespace) -> int:
    if pathlib.Path(args.evidence).exists():
        raw = read_json(args.evidence)
    elif args.append_current:
        raw = []
    else:
        raise SystemExit(f"release budget evidence is missing: {args.evidence}")
    releases = raw.get("releases", raw) if isinstance(raw, dict) else raw
    if not isinstance(releases, list):
        raise SystemExit("invalid release budget evidence: expected releases list")
    manifest_payload = _read_budget_manifest(args)
    if args.append_current:
        if args.started_at is None:
            raise SystemExit("--started-at or RELEASE_STARTED_AT must be set before --append-current")
        started = _parse_budget_timestamp(args.started_at, "--started-at")
        ended = (
            dt.datetime.now(dt.timezone.utc)
            if args.ended_at is None
            else _parse_budget_timestamp(args.ended_at, "--ended-at")
        )
        if (started.tzinfo is None) != (ended.tzinfo is None):
            raise SystemExit(
                "--started-at and --ended-at must both include a UTC offset or both omit it. "
                "When omitted, --ended-at defaults to the current UTC time."
            )
        if ended < started:
            raise SystemExit("--ended-at must be at or after --started-at")
        minutes = (ended - started).total_seconds() / 60
        if not isinstance(manifest_payload, dict):
            raise SystemExit("release budget manifest must be an object")
        manifest_tag = manifest_payload.get("tag", "")
        if not isinstance(manifest_tag, str):
            raise SystemExit("release budget manifest tag must be a string")
        tag = manifest_tag if manifest_tag.strip() else args.tag
        if not tag.strip():
            raise SystemExit("--tag or a manifest tag must be nonblank")
        package_count = int(args.package_count)
        if "packages" in manifest_payload:
            packages = manifest_payload["packages"]
            if not isinstance(packages, list):
                raise SystemExit("release budget manifest packages must be a list")
            package_count = len(packages)
        if package_count < 0:
            raise SystemExit("--package-count must be a non-negative integer")
        releases = [
            *releases,
            {
                "tag": tag,
                "run_id": args.run_id,
                "package_count": package_count,
                "slow_jobs": args.slow_job or [],
                "publish_status": args.publish_status,
                "billable_minutes": minutes,
                "publish_latency_minutes": args.publish_latency_minutes if args.publish_latency_minutes is not None else minutes,
            },
        ]
    normalized = []
    for row_number, release in enumerate(releases, start=1):
        if not isinstance(release, dict):
            raise SystemExit(f"invalid release budget evidence: release row {row_number} must be an object")
        count = release.get("package_count", 0)
        if isinstance(count, str):
            try:
                count = int(count)
            except ValueError:
                count = None
        elif isinstance(count, float) and count.is_integer():
            count = int(count)
        if type(count) is not int or count < 0:
            raise SystemExit(f"invalid release budget evidence: release row {row_number} package_count must be a non-negative integer")
        minutes = float(release.get("billable_minutes", 0))
        latency = float(release.get("publish_latency_minutes", 0))
        breach = minutes > 90 or latency > 120
        normalized.append({
            "tag": sanitize(release.get("tag", "")),
            "run_id": sanitize(release.get("run_id", "")),
            "package_count": count,
            "slow_jobs": [sanitize(v) for v in release.get("slow_jobs", [])[:10]],
            "publish_status": sanitize(release.get("publish_status", "")),
            "billable_minutes": minutes,
            "publish_latency_minutes": latency,
            "breach": breach,
        })
    last_three = normalized[-3:]
    action = "open-or-update-package-count-collapse-issue" if len(last_three) == 3 and all(r["breach"] for r in last_three) else "record-only"
    payload = {
        "marker": PACKAGE_COLLAPSE_MARKER,
        "action": action,
        "releases": normalized,
        "recommendation": "evaluate package-count collapse from 8 packages to 5" if action != "record-only" else "",
    }
    if args.output:
        write_json(args.output, payload)
    if args.apply and action != "record-only":
        require_trusted_context(args)
    return 0


def path_check(args: argparse.Namespace) -> int:
    candidate = normalize_under_root(pathlib.Path(args.root), args.name)
    if args.output:
        write_json(args.output, {"path": str(candidate)})
    return 0


_PARTIAL_PUBLISH_CLASSIFICATIONS = {"none", "partial-publish-incident", "recovered"}
# CR-12-4-P115 (round-5): validate --phase against an enum so operator typos like
# `packagepush` vs `package-push` are caught instead of silently landing in forensic JSON.
# REL-3 (2026-07-18): live producers are now `none`/`package-push`/`symbol-push`/
# `post-seal-verification` (eng/release_prepublish.py cmd_publish pre-push audit and
# push loop) and `github-release`/`tag-push`/`post-seal-verification` (the independent
# verifier in release-evidence.yml: missing release, deleted-tag orphan probe, and
# downloaded-byte divergence). `attestation-upload` remains reserved for the upstream
# governed attestation phase (AC18) and manual owner recovery records.
_PARTIAL_PUBLISH_PHASES = {
    "none",
    "package-push",
    "symbol-push",
    "tag-push",
    "github-release",
    "attestation-upload",
    "post-seal-verification",
}


def partial_publish_incident(args: argparse.Namespace) -> int:
    classification = str(args.classification).strip().lower()
    if classification not in _PARTIAL_PUBLISH_CLASSIFICATIONS:
        accepted = sorted(_PARTIAL_PUBLISH_CLASSIFICATIONS)
        raise SystemExit(f"--classification must be one of {accepted}; actual={sanitize(args.classification)}")
    phase = str(args.phase).strip().lower()
    if phase not in _PARTIAL_PUBLISH_PHASES:
        accepted_phases = sorted(_PARTIAL_PUBLISH_PHASES)
        raise SystemExit(f"--phase must be one of {accepted_phases}; actual={sanitize(args.phase)}")
    output_path = pathlib.Path(args.output)
    separators = (os.sep, os.altsep) if os.altsep else (os.sep,)
    if args.output.endswith(separators) or output_path.is_dir():
        raise SystemExit("--output must name a file for the partial-publish incident")
    # CR-12-4-P143 (round-6): validate --run-attempt via safe_run_attempt so a typo
    # or negative value gets a typed diagnostic instead of landing unsanitized in
    # forensic JSON. Placeholders (classification=none) use 1 because they have no
    # real attempt to record.
    run_attempt_value, run_attempt_diag = safe_run_attempt(args.run_attempt)
    manifest_diagnostic = ""
    try:
        manifest = read_json(args.manifest) if args.manifest else {}
    except SystemExit as exc:
        manifest = {}
        manifest_diagnostic = f"manifest unreadable: {sanitize(exc)}"
    # CR-12-4-P207 (round-8): a non-dict manifest (list, scalar, null) previously slipped
    # past existing isinstance checks because later code already uses `if isinstance(...)`
    # guards, but the operator-facing forensic JSON ended up missing the diagnostic. Emit
    # a typed `manifest is not an object` reason so downstream readers see WHY the
    # incident record has an empty manifest_seal.
    if not isinstance(manifest, dict):
        manifest_diagnostic = "manifest is not an object"
        manifest = {}
    seal_diagnostic = ""
    raw_seal = manifest.get("seal")
    if raw_seal is None:
        manifest_seal: dict[str, Any] = {}
        if "seal" in manifest:
            seal_diagnostic = "manifest seal is not an object"
    elif isinstance(raw_seal, dict):
        manifest_seal = raw_seal
    else:
        manifest_seal = {}
        seal_diagnostic = "manifest seal is not an object"
    if classification == "none":
        # CR-12-4-P127 (round-6): placeholder records must be reproducible across
        # runs so semantic-release's `@semantic-release/github` asset upload sees
        # stable checksums. Drop run-bound fields (manifest_seal sealed_at, run_id,
        # tag) from the placeholder. Real incidents keep all forensic provenance.
        # CR-12-4-P169 (round-7): split placeholder vs real-incident contract names so
        # consumers can dispatch on `decision_contract` instead of having to read
        # `failed_phase` / `classification` to disambiguate.
        payload = {
            "classification": "none",
            "decision_contract": "frontcomposer.partial-publish-placeholder.v1",
            "failed_phase": "none",
            "manifest_seal": {},
            "next_owner_action": "no partial publish incident recorded",
            "run_attempt": 1,
            "run_id": "",
            "tag": "",
        }
    else:
        incident_next_action = (
            "partial publish recovered; re-affirm release-owner approval on a fresh trusted dispatch to resume publishing"
            if classification == "recovered"
            else "release owner must reconcile NuGet packages, symbols, tags, changelog, GitHub Release assets, and attestations before retry"
        )
        payload = {
            "classification": classification,
            "decision_contract": "frontcomposer.partial-publish-incident.v1",
            "failed_phase": phase,
            "manifest_seal": manifest_seal,
            "next_owner_action": incident_next_action,
            "run_attempt": run_attempt_value,
            "run_id": sanitize(args.run_id),
            "tag": sanitize(args.tag),
            "timestamp_utc": dt.datetime.now(dt.timezone.utc).isoformat(),
        }
    diagnostics: list[str] = []
    if manifest_diagnostic:
        diagnostics.append(manifest_diagnostic)
    if seal_diagnostic:
        diagnostics.append(seal_diagnostic)
    if classification != "none" and run_attempt_diag:
        diagnostics.append(run_attempt_diag)
    if diagnostics:
        payload["diagnostics"] = diagnostics
    if classification != "none":
        write_json(output_path, payload)
        return 0

    # A placeholder has lower precedence than every existing report. An atomic
    # create protects a real incident that lands while the placeholder is staged.
    try:
        write_json(output_path, payload, replace_existing=False)
    except FileExistsError:
        output_label = sanitize(str(output_path))
        if not output_path.is_file() or output_path.is_symlink():
            raise SystemExit(
                f"--classification none refuses to overwrite a non-regular file at {output_label}; "
                "pick a different --output path"
            ) from None
        try:
            existing = read_json(output_path)
        except SystemExit:
            raise SystemExit(
                f"--classification none refuses to overwrite an unreadable existing file at {output_label}; "
                "investigate before clearing it"
            ) from None
        if not (
            isinstance(existing, dict)
            and type(existing.get("run_attempt")) is int
            and all(existing.get(key) == value for key, value in payload.items() if key != "diagnostics")
        ):
            raise SystemExit(
                f"--classification none refuses to overwrite existing partial-publish evidence at {output_label}; "
                "pick a different --output path"
            ) from None
    return 0


def _cli_bool(value: Any, *, field: str, approval: bool = False) -> bool:
    """Parse a CLI boolean flag, failing loudly on unrecognized input.

    Used by `require_trusted_context` for release-budget --apply where any parse error
    must abort with exit 2 rather than degrade to a default.
    """
    parser = parse_approval_bool if approval else parse_strict_bool
    parsed, diagnostic = parser(value, field=field)
    if diagnostic:
        print(f"release_evidence: invalid --{field.replace('_', '-')}: {diagnostic}", file=sys.stderr)
        raise SystemExit(2)
    return parsed


def fallback_digest(args: argparse.Namespace) -> int:
    """Print the canonical digest a fallback approval must record.

    CR-12-4-P163 (round-7): release owners previously had to reproduce the
    `canonical_sha256({"definition": filtered, "package_set": ...})` formula by hand to
    populate `vars.RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256`. Any mismatch was
    silently reported as `fallback approved against drifted release definition` which
    could send operators chasing a release-definition drift that did not exist.

    The subcommand emits the exact 64-char hex digest for the current on-disk
    `FALLBACK_INVALIDATION_FILES` + `package_set_fingerprint` so operators paste the
    value directly into the repository variable.
    """
    root = pathlib.Path(args.root)
    if not root.is_dir():
        raise SystemExit(f"--root must be an existing directory: {sanitize(str(root))}")
    fingerprints = fallback_invalidation_fingerprints(root)
    package_set = package_set_fingerprint(root)
    manifest_path = pathlib.Path(args.manifest) if args.manifest else root / "release-evidence" / "sealed-manifest.json"
    try:
        _, manifest = _read_bounded_strict_json(
            manifest_path,
            "fallback manifest",
            max_bytes=MAX_MANIFEST_BYTES,
        )
    except ValueError as exc:
        raise SystemExit(str(exc)) from exc
    if not isinstance(manifest, dict) or manifest.get("manifest_schema") not in {MANIFEST_SCHEMA, CURRENT_MANIFEST_SCHEMA}:
        raise SystemExit("fallback digest requires a sealed current release-evidence manifest")
    structure = _manifest_v2_diagnostics(manifest, require_seal=True)
    if structure:
        raise SystemExit("fallback digest manifest is invalid: " + "; ".join(structure))
    graph_digest = manifest["dependency_graph"]["graph_digest"]
    policy_sha256 = manifest["dependency_policy"]["sha256"]
    workflow_digest = manifest["workflow_provenance"]["definition_digest"]
    digest = fallback_v2_digest(
        fingerprints,
        package_set=package_set,
        dependency_graph_digest=graph_digest,
        dependency_policy_sha256=policy_sha256,
        workflow_definition_digest=workflow_digest,
    )
    payload = {
        "decision_contract": "frontcomposer.fallback-digest.v2",
        "digest_sha256": digest,
        "fallback_invalidation_fingerprints": fingerprints,
        "package_set_fingerprint": package_set,
        "dependency_graph_digest": graph_digest,
        "dependency_policy_sha256": policy_sha256,
        "workflow_definition_digest": workflow_digest,
    }
    if args.output:
        write_json(args.output, payload)
    print(digest)
    return 0


def classify_release(args: argparse.Namespace) -> int:
    cli_diagnostics: list[str] = []
    attestation_scan_diagnostics: list[str] = []
    root = pathlib.Path(args.root)
    evidence_root_arg = pathlib.Path(args.evidence_root) if getattr(args, "evidence_root", None) else None

    def parse_cli_bool(value: Any, *, field: str, approval: bool = False) -> bool:
        parser = parse_approval_bool if approval else parse_strict_bool
        parsed, diagnostic = parser(value, field=field)
        if diagnostic:
            cli_diagnostics.append(f"classify-release: invalid --{field.replace('_', '-')}: {diagnostic}")
        return parsed

    evidence_cross_check_diagnostics: list[str] = []
    if args.evidence:
        evidence = read_json(args.evidence)
        if isinstance(evidence, dict):
            attestation = evidence.get("attestation")
            manifest = evidence.get("manifest")
            bundle = manifest.get("attestation_bundle") if isinstance(manifest, dict) else None
            if isinstance(attestation, dict) and attestation.get("status") == "attested" and bundle is not None and bundle is not False:
                # Check the on-disk bundle independently of precomputed facts.
                # The pure fixture classifier deliberately does not read it.
                scanned, attestation_scan_diagnostics = _read_classification_evidence(root, evidence_root_arg, bundle)
                if contains_dangerous_evidence(scanned):
                    attestation_scan_diagnostics.insert(0, "attestation redaction scan found unsafe evidence")
            if getattr(args, "test_results", None):
                extra_test_payload = read_json(args.test_results)
                if not isinstance(extra_test_payload, dict):
                    evidence_cross_check_diagnostics.append("test-results payload must be a JSON object")
                elif "test_count" in extra_test_payload:
                    payload_count, payload_diag = _parse_test_count(
                        extra_test_payload["test_count"],
                        field="test_payload.test_count",
                    )
                    if payload_diag is not None:
                        evidence_cross_check_diagnostics.append(payload_diag)
                    elif payload_count is not None:
                        evidence_checks = evidence.get("checks")
                        if isinstance(evidence_checks, dict) and "test_count" in evidence_checks:
                            checks_count, checks_diag = _parse_test_count(
                                evidence_checks["test_count"],
                                field="checks.test_count",
                            )
                            if checks_diag is None and checks_count is not None and checks_count != payload_count:
                                evidence_cross_check_diagnostics.append(
                                    f"checks.test_count ({checks_count}) does not match "
                                    f"test_payload.test_count ({payload_count})"
                                )
                        if isinstance(manifest, dict) and "test_count" in manifest:
                            manifest_count, manifest_diag = _parse_test_count(
                                manifest["test_count"],
                                field="manifest.test_count",
                            )
                            if manifest_diag is None and manifest_count is not None and manifest_count != payload_count:
                                evidence_cross_check_diagnostics.append(
                                    f"manifest.test_count ({manifest_count}) does not match "
                                    f"test_payload.test_count ({payload_count})"
                                )
    else:
        manifest = read_json(args.manifest) if args.manifest else {}
        test_payload = read_json(args.test_results) if args.test_results else {}
        args.concurrent_same_version = parse_cli_bool(args.concurrent_same_version, field="concurrent_same_version")
        args.dry_run_side_effect_attempt = parse_cli_bool(args.dry_run_side_effect_attempt, field="dry_run_side_effect_attempt")
        args.post_seal_artifact_mutation = parse_cli_bool(args.post_seal_artifact_mutation, field="post_seal_artifact_mutation")
        args.recursive_submodule_command = parse_cli_bool(args.recursive_submodule_command, field="recursive_submodule_command")
        args.release_definition_drift = parse_cli_bool(args.release_definition_drift, field="release_definition_drift")
        args.trx_present = parse_cli_bool(args.trx_present, field="trx_present")
        # Validate flag text at the CLI boundary so malformed input keeps exit 2.
        args.dry_run = parse_cli_bool(args.dry_run, field="dry_run")
        args.from_fork = parse_cli_bool(args.from_fork, field="from_fork")
        args.ref_protected = parse_cli_bool(args.ref_protected, field="ref_protected")
        checks, helper_diagnostics = derive_release_checks(args, manifest, test_payload if isinstance(test_payload, dict) else {})
        if args.test_results and not isinstance(test_payload, dict):
            helper_diagnostics.append("test-results payload must be a JSON object")
        helper_diagnostics.extend(cli_diagnostics)
        if helper_diagnostics and checks["helper_state"] == "success":
            checks["helper_state"] = "partial"
        if helper_diagnostics:
            checks["diagnostics"] = [*checks.get("diagnostics", []), *[sanitize(diagnostic) for diagnostic in helper_diagnostics[:20]]]
        evidence = {
            "approval": {
                "approved": parse_cli_bool(args.owner_approved, field="owner_approved", approval=True),
                "approver": args.approver,
                "mechanism": args.approval_mechanism,
                "reaffirmed": parse_cli_bool(args.approval_reaffirmed, field="approval_reaffirmed", approval=True),
            },
            "attestation": {
                "fallback": {
                    "affected_artifact": args.fallback_affected_artifact,
                    "approved_at": args.fallback_approved_at,
                    "approver": args.fallback_approver,
                    "evidence": args.fallback_evidence,
                    "expires_at": args.fallback_expires_at,
                    "reason": args.fallback_reason,
                    "release_note_impact": args.fallback_release_note_impact,
                    "reopen_event": args.fallback_reopen_event,
                    "scope": args.fallback_scope,
                    "approved_against_fingerprints_sha256": args.fallback_approved_against_fingerprints_sha256,
                },
                "status": args.attestation_status,
            },
            "checks": checks,
            # Boolean flags are normalized above; other context inputs are still raw.
            "context": {
                "dry_run": args.dry_run,
                "event_name": args.event_name,
                "from_fork": args.from_fork,
                "partial_publish_state": args.partial_publish_state,
                "ref": args.ref,
                "ref_protected": args.ref_protected,
                "run_attempt": args.run_attempt,
            },
            "manifest": manifest,
        }
    # CR-12-4-P109 (round-5): forward `--evidence-root` to the payload classifier so
    # `fallback_complete` can path-check the `evidence` pointer against the same root
    # that `read_bounded_evidence` scanned.
    # CR-12-4-P132 (round-6): load concurrency-guard probe diagnostics so they
    # propagate into the typed readiness payload.
    concurrency_probe_diagnostics: list[str] = []
    guard_path_arg = getattr(args, "concurrency_guard", "") or ""
    if guard_path_arg:
        guard_path = pathlib.Path(guard_path_arg)
        if guard_path.is_file():
            try:
                guard_payload = read_json(guard_path)
            except SystemExit:
                concurrency_probe_diagnostics.append("concurrency-guard.json unreadable")
            else:
                if isinstance(guard_payload, dict):
                    raw_diags = guard_payload.get("probe_diagnostics")
                    if isinstance(raw_diags, list):
                        concurrency_probe_diagnostics = [
                            f"concurrency-probe: {sanitize(d)}" for d in raw_diags if d
                        ]
                    elif raw_diags is not None:
                        # CR-12-4-P205 (round-8): a producer writing a non-list
                        # ``probe_diagnostics`` (string, dict, scalar) previously silently
                        # iterated one character at a time (string case) or raised
                        # (other types). Emit a typed diagnostic and force fail-closed
                        # via concurrent_same_version=True so the malformed payload does
                        # not silently authorize a publish.
                        concurrency_probe_diagnostics = [
                            f"concurrency-probe: malformed probe_diagnostics type {type(raw_diags).__name__}"
                        ]
        else:
            concurrency_probe_diagnostics.append(
                f"concurrency-probe: --concurrency-guard path missing: {sanitize(guard_path_arg)}"
            )
    # CR-12-4-P246 (round-10, BH-F12): build augmented checks in a local dict and
    # spread `{**evidence, "checks": augmented}` into the classifier call rather than
    # mutating `evidence["checks"]` in place. The mutation pattern leaked state into
    # the caller's dict — a future refactor that calls `classify_release_payload`
    # twice for comparison would see the second call's evidence already mutated.
    # Mutation-free spread also pairs with the typed-evidence-as-read-only convention.
    if concurrency_probe_diagnostics or evidence_cross_check_diagnostics:
        existing_checks = evidence.get("checks") if isinstance(evidence, dict) else None
        extra_diagnostics = [*concurrency_probe_diagnostics, *evidence_cross_check_diagnostics]
        if not isinstance(existing_checks, dict):
            existing_checks = {}
            missing_checks_reason = (
                "checks section missing or malformed while applying concurrency guard"
                if concurrency_probe_diagnostics
                else "checks section missing or malformed while applying evidence diagnostics"
            )
            extra_diagnostics.insert(0, missing_checks_reason)
        raw_check_diagnostics = existing_checks.get("diagnostics", [])
        check_diagnostics = raw_check_diagnostics if isinstance(raw_check_diagnostics, list) else []
        augmented_checks = {
            **existing_checks,
            "helper_state": "partial",
            "diagnostics": [
                *check_diagnostics,
                *extra_diagnostics,
            ],
        }
        if concurrency_probe_diagnostics:
            augmented_checks["concurrent_same_version"] = True
        evidence_for_classify = {**evidence, "checks": augmented_checks} if isinstance(evidence, dict) else {"checks": augmented_checks}
    else:
        evidence_for_classify = evidence
    decision = classify_release_payload(
        evidence_for_classify,
        root,
        evidence_root=evidence_root_arg,
        attestation_scan_diagnostics=attestation_scan_diagnostics,
    )
    # CR-12-4-P209 (round-8): release owners reading only `grouped_reasons.blocking`
    # need to distinguish PROBE-DEGRADED (infrastructure issue → retry) from a REAL
    # concurrent run (operational issue → wait). The headline reason emitted by
    # `classify_release_payload` is the generic "same-version concurrent or stale
    # release attempt requires owner review"; rewrite it to a probe-degraded variant
    # when the blocking trail originated from concurrency_probe_diagnostics. The full
    # diagnostic detail is already in `checks.diagnostics`.
    if concurrency_probe_diagnostics:
        grouped_reasons = decision["grouped_reasons"]
        decision = {
            **decision,
            "grouped_reasons": {
                **grouped_reasons,
                "blocking": [
                    (
                        "concurrency-probe-degraded: same-version probe failed (see checks.diagnostics) "
                        "and cannot rule out concurrent release run"
                        if "same-version concurrent or stale release attempt" in reason
                        else reason
                    )
                    for reason in grouped_reasons.get("blocking", [])
                ],
            },
        }
    # If the caller omitted --output but CLI parse errors occurred, still write a typed
    # readiness JSON to a default path so downstream tooling can distinguish CLI-parse
    # exit 2 from "helper crashed" exit 2 by reading the typed contract.
    output_path = args.output or ("./release-evidence/release-readiness.json" if cli_diagnostics else None)
    if output_path:
        try:
            write_json(output_path, decision)
        except OSError as exc:
            print(f"classify-release: failed to write readiness output to {output_path}: {sanitize(exc)}", file=sys.stderr)
            return 3
    if cli_diagnostics:
        for diagnostic in cli_diagnostics:
            print(diagnostic, file=sys.stderr)
        return 2
    if _FALLBACK_APPROVAL_SKEW_NOTE in decision["grouped_reasons"]["fallback"]:
        print(_FALLBACK_APPROVAL_SKEW_NOTE, file=sys.stderr)
    if args.require_publishable and not decision["publish_authorized"]:
        blocking = decision["grouped_reasons"]["blocking"]
        # A healthy dry-run can exit cleanly without permission to publish. Use the
        # explicit classifier outcome and keep any remaining blocker fatal.
        carve_out_state = _DRY_RUN_CARVE_OUT_STATES.get(decision["classification"])
        if (
            getattr(args, "dry_run_clean_exit", False)
            and decision["context_class"] == "local-candidate"
            and carve_out_state is not None
            and decision["helper_state"] == carve_out_state
            and not blocking
        ):
            print(
                "Classification: would-be-publishable in trusted context "
                "(dry-run; publish blocked pending owner approval)",
                file=sys.stderr,
            )
            return 0
        print("; ".join(blocking) or decision["classification"], file=sys.stderr)
        return 1
    return 0


def classify_fixtures(args: argparse.Namespace) -> int:
    payload = read_json(args.fixtures)
    base = payload.get("base_evidence", {})
    results = []
    mismatches = []
    for case in payload.get("cases", []):
        evidence = deep_merge(base, case.get("override", {}))
        # Fixtures pin static manifests; skip release-definition drift to keep them
        # decoupled from the live release-definition file hashes.
        decision = classify_release_payload(evidence, pathlib.Path(args.root), verify_drift=False)
        result = {
            "classification": decision["classification"],
            "context_class": decision["context_class"],
            # CR-12-4-Def22/25/102/103/106/107: surface the typed reason groups so the
            # fixture corpus can assert WHICH diagnostic fired (not just the headline
            # classification), e.g. "package rows are required" or the affected_artifact
            # mismatch. Without this the red-phase tests cannot read grouped_reasons.blocking.
            "grouped_reasons": decision["grouped_reasons"],
            "name": case.get("name", ""),
            "next_owner_action": decision["next_owner_action"],
            "publish_authorized": decision["publish_authorized"],
        }
        expected_classification = case.get("expected_classification")
        expected_context = case.get("expected_context_class")
        expected_publish = case.get("expected_publish_authorized")
        expected_next_owner_action_contains = case.get("expected_next_owner_action_contains")
        case_label = sanitize(case.get("name", ""))
        if expected_classification and decision["classification"] != expected_classification:
            mismatches.append(
                f"{case_label}: classification {sanitize(decision['classification'])} != {sanitize(expected_classification)}"
            )
        if expected_context and decision["context_class"] != expected_context:
            mismatches.append(
                f"{case_label}: context {sanitize_context_class(decision['context_class'])} != {sanitize(expected_context)}"
            )
        if expected_publish is not None and decision["publish_authorized"] != expected_publish:
            mismatches.append(
                f"{case_label}: publish_authorized {decision['publish_authorized']} != {sanitize(expected_publish)}"
            )
        if expected_next_owner_action_contains and expected_next_owner_action_contains not in decision["next_owner_action"]:
            mismatches.append(
                f"{case_label}: next_owner_action missing {sanitize(expected_next_owner_action_contains)}"
            )
        results.append(result)
    output = {
        "diagnostics": mismatches,
        "results": results,
        "status": "valid" if not mismatches else "invalid",
    }
    if args.output:
        write_json(args.output, output)
    return 0 if not mismatches else 1


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)

    inv = sub.add_parser("inventory")
    inv.add_argument("--root", default=".")
    inv.add_argument("--expected", default="eng/release-package-inventory.json")
    inv.add_argument("--output")
    inv.set_defaults(func=inventory)

    chk = sub.add_parser("checksums")
    chk.add_argument("--root", default=".")
    chk.add_argument("--pattern", action="append", required=True)
    chk.add_argument("--output", required=True)
    chk.set_defaults(func=checksums)

    tests = sub.add_parser("test-results")
    tests.add_argument("--results-dir", required=True)
    tests.add_argument("--output")
    tests.set_defaults(func=test_results)

    ver = sub.add_parser("verify-manifest")
    ver.add_argument("--manifest", required=True)
    verification_mode = ver.add_mutually_exclusive_group()
    verification_mode.add_argument("--root")
    verification_mode.add_argument("--no-root", action="store_true")
    ver.add_argument("--graph-root")
    ver.add_argument("--audit-legacy", action="store_true")
    ver.add_argument("--output")
    ver.set_defaults(func=verify_manifest)

    seal = sub.add_parser("seal-manifest")
    seal.add_argument("--manifest", required=True)
    seal.add_argument("--output", required=True)
    seal.set_defaults(func=seal_manifest)

    prep = sub.add_parser("prepare-manifest")
    prep.add_argument("--inventory", required=True)
    prep.add_argument("--checksums", required=True)
    prep.add_argument("--output", required=True)
    prep.add_argument("--version", required=True)
    prep.add_argument("--root", default=".")
    prep.add_argument("--graph-root", default=os.environ.get("RELEASE_GRAPH_ROOT", "."))
    prep.add_argument("--commit-sha", default=os.environ.get("GITHUB_SHA", "local"))
    prep.add_argument("--ci-handoff", default=os.environ.get("DEPENDENCY_RELEASE_HANDOFF", ""))
    prep.add_argument("--release-evaluator", default=os.environ.get("RELEASE_EVALUATOR", ""))
    prep.add_argument("--source-proof", default=os.environ.get("DEPENDENCY_RELEASE_SOURCE_PROOF", ""))
    prep.add_argument("--builds-execution-sha", default=os.environ.get("HEXALITH_BUILDS_EXECUTION_SHA", ""))
    prep.add_argument("--tag", required=True)
    prep.add_argument("--run-id", default=os.environ.get("GITHUB_RUN_ID", "local"))
    prep.add_argument("--workflow-ref", default=os.environ.get("GITHUB_WORKFLOW_REF", "local"))
    prep.add_argument("--sbom-hash", default="")
    prep.add_argument("--benchmark-summary-hash", default="")
    prep.add_argument("--attestation-status", default=os.environ.get("RELEASE_ATTESTATION_STATUS", "approved-unsupported"))
    prep.add_argument("--attestation-bundle", default="")
    prep.add_argument("--test-results", default="")
    prep.add_argument("--test-count", default=None)
    prep.add_argument("--diagnostics-output")
    prep.set_defaults(func=prepare_manifest)

    budget = sub.add_parser("release-budget")
    budget.add_argument("--evidence", required=True)
    budget.add_argument("--output")
    budget.add_argument("--apply", action="store_true")
    budget.add_argument("--append-current", action="store_true")
    budget.add_argument("--started-at", default=os.environ.get("RELEASE_STARTED_AT"))
    budget.add_argument("--ended-at")
    budget.add_argument("--tag", default=os.environ.get("GITHUB_REF_NAME", "local"))
    budget.add_argument("--run-id", default=os.environ.get("GITHUB_RUN_ID", "local"))
    budget.add_argument("--package-count", type=int, default=0)
    budget.add_argument("--manifest", help="Use release metadata from this manifest when present")
    budget.add_argument(
        "--diagnostics-output",
        help="Write a budget-unavailable record on a manifest JSON read error. A successful run leaves earlier records intact.",
    )
    budget.add_argument("--publish-status", default="unknown")
    budget.add_argument("--publish-latency-minutes", type=float)
    budget.add_argument("--slow-job", action="append")
    budget.add_argument("--event-name", default=os.environ.get("GITHUB_EVENT_NAME", ""))
    budget.add_argument("--ref", default=os.environ.get("GITHUB_REF", ""))
    budget.add_argument("--ref-protected", default=os.environ.get("GITHUB_REF_PROTECTED", "false"))
    budget.add_argument("--from-fork", default="false")
    budget.set_defaults(func=release_budget)

    path = sub.add_parser("path-check")
    path.add_argument("--root", required=True)
    path.add_argument("--name", required=True)
    path.add_argument("--output")
    path.set_defaults(func=path_check)

    incident = sub.add_parser("partial-publish-incident")
    incident.add_argument("--manifest", required=True)
    incident.add_argument("--output", required=True)
    incident.add_argument("--phase", required=True)
    incident.add_argument("--classification", default="partial-publish-incident")
    incident.add_argument("--run-id", default=os.environ.get("GITHUB_RUN_ID", "local"))
    incident.add_argument("--run-attempt", default=os.environ.get("GITHUB_RUN_ATTEMPT", "1"))
    incident.add_argument("--tag", default=os.environ.get("GITHUB_REF_NAME", "local"))
    incident.set_defaults(func=partial_publish_incident)

    classify = sub.add_parser("classify-release")
    classify.add_argument("--root", default=".")
    classify.add_argument("--evidence-root", default="")
    # CR-12-4-P132 (round-6): consume `concurrency-guard.json` so the upstream probe's
    # `probe_diagnostics` propagate into the single typed `release-readiness.json`
    # contract instead of being visible only in step summary and the guard file.
    classify.add_argument("--concurrency-guard", default="")
    classify.add_argument("--evidence")
    classify.add_argument("--manifest")
    classify.add_argument("--output")
    classify.add_argument("--require-publishable", action="store_true")
    # CR-12-4-P214 (round-8, from CR-12-4-D14): allow the dry-run branch to exit 0 when
    # the only blockers are the dry-run / local-candidate context state. Off by default
    # so the existing trusted-context publish path (which expects ANY blocker to fail
    # closed) is unchanged.
    classify.add_argument("--dry-run-clean-exit", action="store_true")
    classify.add_argument("--test-results")
    classify.add_argument("--event-name", default=os.environ.get("GITHUB_EVENT_NAME", "local"))
    classify.add_argument("--ref", default=os.environ.get("GITHUB_REF", "local"))
    classify.add_argument("--ref-protected", default=os.environ.get("GITHUB_REF_PROTECTED", "false"))
    classify.add_argument("--from-fork", default="false")
    classify.add_argument("--dry-run", default="false")
    classify.add_argument("--run-attempt", default=os.environ.get("GITHUB_RUN_ATTEMPT", "1"))
    classify.add_argument("--partial-publish-state", default="none")
    classify.add_argument("--owner-approved", default=os.environ.get("RELEASE_OWNER_APPROVED", "false"))
    classify.add_argument("--approval-reaffirmed", default=os.environ.get("RELEASE_APPROVAL_REAFFIRMED", "false"))
    classify.add_argument("--approver", default=os.environ.get("RELEASE_APPROVER", ""))
    classify.add_argument("--approval-mechanism", default=os.environ.get("RELEASE_APPROVAL_MECHANISM", ""))
    classify.add_argument("--attestation-status", default=os.environ.get("RELEASE_ATTESTATION_STATUS", "approved-unsupported"))
    classify.add_argument("--fallback-affected-artifact", default="release package set")
    classify.add_argument("--fallback-approved-at", default=os.environ.get("RELEASE_ATTESTATION_FALLBACK_APPROVED_AT", ""))
    classify.add_argument("--fallback-approver", default=os.environ.get("RELEASE_ATTESTATION_FALLBACK_APPROVER", ""))
    # CR-12-4-P118 (round-6): default is the filename only; `fallback_complete`
    # resolves it under `--evidence-root` (typically `./release-evidence`). The
    # previous default `"release-evidence/attestation-unavailable.md"` was
    # double-prefixed under that root and silently broke every production
    # fallback-approved release.
    classify.add_argument("--fallback-evidence", default="attestation-unavailable.md")
    classify.add_argument("--fallback-expires-at", default=os.environ.get("RELEASE_ATTESTATION_FALLBACK_EXPIRES_AT", ""))
    classify.add_argument("--fallback-reason", default="GitHub artifact attestations unavailable in this repository context")
    classify.add_argument("--fallback-release-note-impact", default="Release notes must mention checksum, SBOM, commit, tag, run, workflow provenance, and post-publication NuGet.org repository-signature verification without GitHub attestation.")
    classify.add_argument("--fallback-reopen-event", default="GitHub artifact attestations become available or release evidence contract changes")
    classify.add_argument("--fallback-scope", default="current release attempt")
    classify.add_argument("--fallback-approved-against-fingerprints-sha256", default=os.environ.get("RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256", ""))
    classify.add_argument("--checksums-status", default="missing")
    classify.add_argument("--concurrent-same-version", default="true")
    classify.add_argument("--dry-run-side-effect-attempt", default="false")
    classify.add_argument("--helper-state", default="missing")
    classify.add_argument("--inventory-status", default="missing")
    classify.add_argument("--paths-status", default="missing")
    classify.add_argument("--post-seal-artifact-mutation", default="false")
    classify.add_argument("--raw-evidence", default="")
    classify.add_argument("--recursive-submodule-command", default="false")
    classify.add_argument("--redaction-status", default="missing")
    classify.add_argument("--release-definition-drift", default="false")
    classify.add_argument("--sbom-status", default="missing")
    classify.add_argument("--semantic-release-state", default="missing")
    classify.add_argument("--test-count", type=int, default=0)
    classify.add_argument("--test-status", default="missing")
    classify.add_argument("--trx-present", default="false")
    classify.set_defaults(func=classify_release)

    fixtures = sub.add_parser("classify-fixtures")
    fixtures.add_argument("--root", default=".")
    fixtures.add_argument("--fixtures", required=True)
    fixtures.add_argument("--output")
    fixtures.set_defaults(func=classify_fixtures)

    # CR-12-4-P163 (round-7): expose the fallback canonical digest so release owners
    # can read the value without reimplementing the formula by hand.
    fdigest = sub.add_parser("fallback-digest")
    fdigest.add_argument("--root", default=".")
    fdigest.add_argument("--manifest", default="")
    fdigest.add_argument("--output")
    fdigest.set_defaults(func=fallback_digest)

    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    try:
        sys.exit(main())
    except SystemExit:
        raise
    except Exception as exc:  # pragma: no cover - final guard for release scripts.
        print(f"release_evidence helper crashed: {sanitize(str(exc))}", file=sys.stderr)
        sys.exit(2)
