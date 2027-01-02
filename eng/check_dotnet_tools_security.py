#!/usr/bin/env python3
"""Fail-closed security and manifest-integrity validator for `.config/dotnet-tools.json`.

GitHub's dependency graph / dependency-review action does not parse repository-local
.NET tool manifests (`.config/dotnet-tools.json`), and neither `dotnet tool restore`
nor `PackageDownload` performs NuGet vulnerability auditing on `DotnetTool` packages
(while `PackageReference` rejects `DotnetTool` packages with NU1212).

This script closes that gap (DW-1584) by enforcing:
  1. Strict offline manifest schema & pinning policy:
     - `version == 1`, `isRoot == true`, non-empty `tools` object, no unknown or
       duplicate keys (including case-insensitive NuGet package ID collisions).
     - Exact SemVer 2.0 version pins (no empty, whitespace, wildcard `*`, or range
       syntax), explicit `rollForward: false`, and non-empty unique `commands`.
  2. Fail-closed NuGet vulnerability auditing against NuGet's official v3
     `VulnerabilityInfo` advisory database (the same GHSA-backed database queried by
     `NuGetAudit` and `dotnet list package --vulnerable`):
     - Audits every installed tool and source-tool base pin. The repository
       manifest requires both source builds, including their resolved runtimes.
     - Audits bundled runtime NuGet dependencies from each tool's active TFM
       `*.deps.json` (restoring into an isolated temporary directory if not already
       cached in the NuGet global packages folder).
     - Fails closed on any matching advisory at or above `--min-severity`, or on any
       network, HTTP, TLS, schema, parse, or restore error.
"""

from __future__ import annotations

import argparse
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass
import gzip
import hashlib
import io
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
from typing import Any, Callable
import urllib.error
import urllib.parse
import urllib.request


DEFAULT_MANIFEST_PATH = Path(".config/dotnet-tools.json")
DEFAULT_SERVICE_INDEX = "https://api.nuget.org/v3/index.json"
DEFAULT_TIMEOUT_SECONDS = 30.0
MAX_RESPONSE_BYTES = 32 * 1024 * 1024  # 32 MiB hard cap on advisory payloads

ALLOWED_MANIFEST_KEYS = frozenset({"version", "isRoot", "tools"})
REQUIRED_TOOL_KEYS = frozenset({"version", "commands", "rollForward"})

# Standard NuGet package ID grammar (no path traversal segments, no whitespace).
PACKAGE_ID_RE = re.compile(r"^[A-Za-z0-9](?:[A-Za-z0-9._-]*[A-Za-z0-9])?$")

# Strict exact SemVer 2.0 pin for `.config/dotnet-tools.json` entries.
EXACT_SEMVER_RE = re.compile(
    r"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)"
    r"(?:-(?:0|[1-9]\d*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)"
    r"(?:\.(?:0|[1-9]\d*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*)?"
    r"(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$"
)

# Full NuGetVersion grammar (1..4 numeric segments + optional prerelease + build).
NUGET_VERSION_RE = re.compile(
    r"^(?P<nums>\d+(?:\.\d+){0,3})"
    r"(?:-(?P<pre>[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?"
    r"(?:\+(?P<build>[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?$"
)

# NuGet bracketed version range syntax used in VulnerabilityInfo feeds.
NUGET_RANGE_RE = re.compile(
    r"^(?P<lb>[\[(])\s*(?P<min>[^,\[\]()]*?)\s*"
    r"(?:(?P<comma>,)\s*(?P<max>[^,\[\]()]*?)\s*)?"
    r"(?P<rb>[\])])$"
)

NET_TFM_RE = re.compile(r"^net(?P<major>\d+)\.(?P<minor>\d+)$", re.IGNORECASE)

SEVERITY_TO_NAME: dict[int, str] = {
    0: "low",
    1: "moderate",
    2: "high",
    3: "critical",
}
NAME_TO_SEVERITY: dict[str, int] = {name: code for code, name in SEVERITY_TO_NAME.items()}


class DotnetToolsSecurityError(Exception):
    """Base error for manifest validation and vulnerability auditing failures."""


@dataclass(frozen=True)
class ToolEntry:
    tool_id: str
    version: str
    commands: tuple[str, ...]
    roll_forward: bool


@dataclass(frozen=True)
class ParsedManifest:
    manifest_path: str
    version: int
    is_root: bool
    tools: tuple[ToolEntry, ...]


@dataclass(frozen=True)
class NuGetVersion:
    major: int
    minor: int
    patch: int
    revision: int
    prerelease: tuple[str, ...]
    raw: str

    def _compare_key(self) -> tuple[int, int, int, int, int]:
        return (
            self.major,
            self.minor,
            self.patch,
            self.revision,
            1 if not self.prerelease else 0,
        )

    def compare(self, other: NuGetVersion) -> int:
        left_base = self._compare_key()
        right_base = other._compare_key()
        if left_base != right_base:
            return -1 if left_base < right_base else 1
        if not self.prerelease and not other.prerelease:
            return 0
        for left_part, right_part in zip(self.prerelease, other.prerelease):
            left_num = left_part.isdigit()
            right_num = right_part.isdigit()
            if left_num and right_num:
                li, ri = int(left_part), int(right_part)
                if li != ri:
                    return -1 if li < ri else 1
            elif left_num != right_num:
                # Per SemVer 2.0 / NuGet.Versioning: numeric < non-numeric.
                return -1 if left_num else 1
            else:
                # Per NuGet.Versioning: prerelease identifiers compare ASCII case-insensitively.
                ll, rl = left_part.lower(), right_part.lower()
                if ll != rl:
                    return -1 if ll < rl else 1
        if len(self.prerelease) != len(other.prerelease):
            return -1 if len(self.prerelease) < len(other.prerelease) else 1
        return 0

    def __eq__(self, other: object) -> bool:
        if not isinstance(other, NuGetVersion):
            return NotImplemented
        return self.compare(other) == 0

    def __lt__(self, other: NuGetVersion) -> bool:
        return self.compare(other) < 0

    def __le__(self, other: NuGetVersion) -> bool:
        return self.compare(other) <= 0

    def __gt__(self, other: NuGetVersion) -> bool:
        return self.compare(other) > 0

    def __ge__(self, other: NuGetVersion) -> bool:
        return self.compare(other) >= 0


@dataclass(frozen=True)
class NuGetVersionRange:
    raw: str
    min_version: NuGetVersion | None
    min_inclusive: bool
    max_version: NuGetVersion | None
    max_inclusive: bool

    def contains(self, version: NuGetVersion) -> bool:
        if self.min_version is not None:
            cmp_min = version.compare(self.min_version)
            if cmp_min < 0 or (cmp_min == 0 and not self.min_inclusive):
                return False
        if self.max_version is not None:
            cmp_max = version.compare(self.max_version)
            if cmp_max > 0 or (cmp_max == 0 and not self.max_inclusive):
                return False
        return True


@dataclass(frozen=True)
class Advisory:
    package_id: str
    severity: int
    url: str
    version_range: NuGetVersionRange


@dataclass(frozen=True)
class VulnerabilityFinding:
    source: str
    tool_id: str
    package_id: str
    package_version: str
    severity: str
    advisory_url: str
    vulnerable_range: str
    tfm: str | None = None
    deps_file: str | None = None

    def to_dict(self) -> dict[str, Any]:
        payload: dict[str, Any] = {
            "source": self.source,
            "tool_id": self.tool_id,
            "package_id": self.package_id,
            "package_version": self.package_version,
            "severity": self.severity,
            "advisory_url": self.advisory_url,
            "vulnerable_range": self.vulnerable_range,
        }
        if self.tfm is not None:
            payload["tfm"] = self.tfm
        if self.deps_file is not None:
            payload["deps_file"] = self.deps_file
        return payload


@dataclass(frozen=True)
class AuditReport:
    manifest: ParsedManifest
    audit_performed: bool
    bundled_deps_audited: bool
    service_index: str | None
    min_severity: str
    advisory_database_packages: int
    audited_tool_count: int
    audited_bundled_package_count: int
    findings: tuple[VulnerabilityFinding, ...]
    diagnostics: tuple[str, ...]

    @property
    def ok(self) -> bool:
        return not self.findings and not self.diagnostics

    def to_dict(self) -> dict[str, Any]:
        return {
            "status": "passed" if self.ok else "failed",
            "manifest": self.manifest.manifest_path,
            "audit_performed": self.audit_performed,
            "bundled_deps_audited": self.bundled_deps_audited,
            "service_index": self.service_index,
            "min_severity": self.min_severity,
            "advisory_database_packages": self.advisory_database_packages,
            "audited_tool_count": self.audited_tool_count,
            "audited_bundled_package_count": self.audited_bundled_package_count,
            "tools": [
                {
                    "id": tool.tool_id,
                    "version": tool.version,
                    "commands": list(tool.commands),
                    "rollForward": tool.roll_forward,
                }
                for tool in self.manifest.tools
            ],
            "findings": [finding.to_dict() for finding in self.findings],
            "diagnostics": list(self.diagnostics),
        }


FetchJsonFn = Callable[[str, float], Any]
RestoreToolFn = Callable[[Path, Path, str], subprocess.CompletedProcess[str]]


def parse_nuget_version(value: str) -> NuGetVersion:
    if not isinstance(value, str) or not value or value != value.strip():
        raise DotnetToolsSecurityError(f"Invalid NuGet version: {value!r}")
    match = NUGET_VERSION_RE.match(value)
    if match is None:
        raise DotnetToolsSecurityError(f"Invalid NuGet version syntax: {value!r}")
    parts = [int(segment) for segment in match.group("nums").split(".")]
    while len(parts) < 4:
        parts.append(0)
    pre_raw = match.group("pre")
    prerelease = tuple(pre_raw.split(".")) if pre_raw else ()
    return NuGetVersion(
        major=parts[0],
        minor=parts[1],
        patch=parts[2],
        revision=parts[3],
        prerelease=prerelease,
        raw=value,
    )


def parse_nuget_version_range(spec: str) -> NuGetVersionRange:
    if not isinstance(spec, str) or not spec.strip():
        raise DotnetToolsSecurityError(f"Invalid empty NuGet version range: {spec!r}")
    trimmed = spec.strip()
    match = NUGET_RANGE_RE.match(trimmed)
    if match is None:
        raise DotnetToolsSecurityError(f"Unsupported or malformed NuGet version range: {spec!r}")

    lb = match.group("lb")
    rb = match.group("rb")
    comma = match.group("comma")
    min_text = match.group("min").strip()
    max_text = (match.group("max") or "").strip()

    if comma is None:
        # Exact single-version range `[1.2.3]` only.
        if lb != "[" or rb != "]" or not min_text:
            raise DotnetToolsSecurityError(f"Malformed single-version NuGet range: {spec!r}")
        exact = parse_nuget_version(min_text)
        return NuGetVersionRange(
            raw=trimmed,
            min_version=exact,
            min_inclusive=True,
            max_version=exact,
            max_inclusive=True,
        )

    if not min_text and not max_text:
        raise DotnetToolsSecurityError(f"Unbounded empty NuGet version range: {spec!r}")

    min_ver = parse_nuget_version(min_text) if min_text else None
    max_ver = parse_nuget_version(max_text) if max_text else None
    if min_ver is not None and max_ver is not None and min_ver > max_ver:
        raise DotnetToolsSecurityError(f"Inverted NuGet version range (min > max): {spec!r}")
    if (
        min_ver is not None
        and max_ver is not None
        and min_ver == max_ver
        and not (lb == "[" and rb == "]")
    ):
        raise DotnetToolsSecurityError(f"Empty exclusive NuGet version range: {spec!r}")

    return NuGetVersionRange(
        raw=trimmed,
        min_version=min_ver,
        min_inclusive=(lb == "["),
        max_version=max_ver,
        max_inclusive=(rb == "]"),
    )


def _strict_object_pairs_hook(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    obj: dict[str, Any] = {}
    for key, value in pairs:
        if key in obj:
            raise DotnetToolsSecurityError(f"Duplicate JSON key detected: {key!r}")
        obj[key] = value
    return obj


def _validate_https_url(url: str, context: str) -> str:
    if not isinstance(url, str) or not url.strip() or url != url.strip():
        raise DotnetToolsSecurityError(f"{context} must be a non-empty HTTPS URL: {url!r}")
    parsed = urllib.parse.urlparse(url)
    if parsed.scheme != "https" or not parsed.netloc:
        raise DotnetToolsSecurityError(f"{context} must use HTTPS with a host: {url!r}")
    return url


def _is_valid_package_id(package_id: str) -> bool:
    if not isinstance(package_id, str) or not package_id or package_id != package_id.strip():
        return False
    if ".." in package_id or "/" in package_id or "\\" in package_id:
        return False
    return PACKAGE_ID_RE.match(package_id) is not None


def _is_exact_semver(version: str) -> bool:
    if not isinstance(version, str) or not version or version != version.strip():
        return False
    if any(token in version for token in ("*", "[", "]", "(", ")", ",", " ", "\t", "\r", "\n")):
        return False
    return EXACT_SEMVER_RE.match(version) is not None


def parse_and_validate_manifest(manifest_path: Path) -> ParsedManifest:
    """Parse and strictly validate a repository-local `.config/dotnet-tools.json` manifest."""
    if not manifest_path.exists():
        raise DotnetToolsSecurityError(f"Manifest file does not exist: {manifest_path}")
    if not manifest_path.is_file():
        raise DotnetToolsSecurityError(f"Manifest path is not a regular file: {manifest_path}")

    raw_bytes = manifest_path.read_bytes()
    if raw_bytes.startswith(b"\xef\xbb\xbf"):
        raise DotnetToolsSecurityError(
            f"Manifest file must not contain a UTF-8 BOM: {manifest_path}"
        )

    try:
        raw_text = raw_bytes.decode("utf-8")
    except UnicodeDecodeError as exc:
        raise DotnetToolsSecurityError(f"Manifest file is not valid UTF-8: {exc}") from exc

    try:
        payload = json.loads(raw_text, object_pairs_hook=_strict_object_pairs_hook)
    except json.JSONDecodeError as exc:
        raise DotnetToolsSecurityError(f"Manifest file is not valid JSON: {exc}") from exc

    if not isinstance(payload, dict):
        raise DotnetToolsSecurityError("Manifest root must be a JSON object.")

    unknown_top = sorted(set(payload.keys()) - ALLOWED_MANIFEST_KEYS)
    if unknown_top:
        raise DotnetToolsSecurityError(
            f"Manifest contains unsupported top-level keys: {', '.join(unknown_top)}"
        )

    missing_top = sorted(ALLOWED_MANIFEST_KEYS - set(payload.keys()))
    if missing_top:
        raise DotnetToolsSecurityError(
            f"Manifest is missing required top-level keys: {', '.join(missing_top)}"
        )

    version = payload["version"]
    if type(version) is not int or version != 1:
        raise DotnetToolsSecurityError(
            f"Manifest 'version' must be integer 1, got {version!r} ({type(version).__name__})."
        )

    is_root = payload["isRoot"]
    if type(is_root) is not bool or is_root is not True:
        raise DotnetToolsSecurityError(
            f"Manifest 'isRoot' must be boolean true, got {is_root!r}."
        )

    tools_raw = payload["tools"]
    if not isinstance(tools_raw, dict) or len(tools_raw) == 0:
        raise DotnetToolsSecurityError("Manifest 'tools' must be a non-empty JSON object.")

    entries: list[ToolEntry] = []
    seen_tool_ids: dict[str, str] = {}
    seen_commands: dict[str, str] = {}

    for tool_id, entry in tools_raw.items():
        if not _is_valid_package_id(tool_id):
            raise DotnetToolsSecurityError(f"Invalid NuGet tool package ID: {tool_id!r}")

        lowered = tool_id.lower()
        if lowered in seen_tool_ids:
            raise DotnetToolsSecurityError(
                f"Duplicate tool package ID (case-insensitive collision): "
                f"{seen_tool_ids[lowered]!r} and {tool_id!r}"
            )
        seen_tool_ids[lowered] = tool_id

        if not isinstance(entry, dict):
            raise DotnetToolsSecurityError(f"Tool '{tool_id}' entry must be a JSON object.")

        unknown_entry_keys = sorted(set(entry.keys()) - REQUIRED_TOOL_KEYS)
        if unknown_entry_keys:
            raise DotnetToolsSecurityError(
                f"Tool '{tool_id}' contains unsupported keys: {', '.join(unknown_entry_keys)}"
            )

        missing_entry_keys = sorted(REQUIRED_TOOL_KEYS - set(entry.keys()))
        if missing_entry_keys:
            raise DotnetToolsSecurityError(
                f"Tool '{tool_id}' is missing required keys: {', '.join(missing_entry_keys)}"
            )

        tool_version = entry["version"]
        if not _is_exact_semver(tool_version):
            raise DotnetToolsSecurityError(
                f"Tool '{tool_id}' version must be an exact SemVer 2.0 pin "
                f"(no wildcards, ranges, or whitespace), got {tool_version!r}."
            )

        roll_forward = entry["rollForward"]
        if type(roll_forward) is not bool or roll_forward is not False:
            raise DotnetToolsSecurityError(
                f"Tool '{tool_id}' must explicitly set 'rollForward': false, got {roll_forward!r}."
            )

        commands_raw = entry["commands"]
        if not isinstance(commands_raw, list) or len(commands_raw) == 0:
            raise DotnetToolsSecurityError(
                f"Tool '{tool_id}' must declare a non-empty 'commands' list."
            )

        commands: list[str] = []
        for command in commands_raw:
            if (
                not isinstance(command, str)
                or not command
                or command != command.strip()
                or any(ord(ch) < 32 for ch in command)
            ):
                raise DotnetToolsSecurityError(
                    f"Tool '{tool_id}' contains an invalid command name: {command!r}"
                )
            if command in seen_commands:
                raise DotnetToolsSecurityError(
                    f"Duplicate command {command!r} declared by tools "
                    f"{seen_commands[command]!r} and {tool_id!r}."
                )
            seen_commands[command] = tool_id
            commands.append(command)

        entries.append(
            ToolEntry(
                tool_id=tool_id,
                version=tool_version,
                commands=tuple(commands),
                roll_forward=roll_forward,
            )
        )

    entries.sort(key=lambda item: item.tool_id.lower())
    return ParsedManifest(
        manifest_path=manifest_path.as_posix(),
        version=version,
        is_root=is_root,
        tools=tuple(entries),
    )


class _HttpsOnlyRedirectHandler(urllib.request.HTTPRedirectHandler):
    def redirect_request(
        self,
        req: urllib.request.Request,
        fp: Any,
        code: int,
        msg: str,
        headers: Any,
        newurl: str,
    ) -> urllib.request.Request | None:
        _validate_https_url(newurl, "NuGet redirect target")
        return super().redirect_request(req, fp, code, msg, headers, newurl)


def _decompress_bounded_gzip(raw: bytes, url: str) -> bytes:
    try:
        with gzip.GzipFile(fileobj=io.BytesIO(raw)) as stream:
            decompressed = stream.read(MAX_RESPONSE_BYTES + 1)
    except (OSError, EOFError) as exc:
        raise DotnetToolsSecurityError(f"Invalid gzip payload from {url}: {exc}") from exc
    if len(decompressed) > MAX_RESPONSE_BYTES:
        raise DotnetToolsSecurityError(
            f"Decompressed payload from {url} exceeded {MAX_RESPONSE_BYTES} byte limit."
        )
    return decompressed


def default_fetch_json(url: str, timeout: float = DEFAULT_TIMEOUT_SECONDS) -> Any:
    """Fetch a bounded HTTPS JSON payload (transparently handling gzip encoding)."""
    _validate_https_url(url, "NuGet endpoint")
    opener = urllib.request.build_opener(_HttpsOnlyRedirectHandler)
    request = urllib.request.Request(
        url,
        headers={
            "Accept": "application/json",
            "Accept-Encoding": "gzip",
            "User-Agent": "Hexalith.FrontComposer.DotnetToolsSecurity/1.0",
        },
    )
    try:
        with opener.open(request, timeout=timeout) as response:
            final_url = response.geturl()
            if final_url:
                _validate_https_url(final_url, "NuGet final endpoint")
            status = getattr(response, "status", 200)
            if status != 200:
                raise DotnetToolsSecurityError(f"HTTP {status} fetching {url}")
            raw = response.read(MAX_RESPONSE_BYTES + 1)
            if len(raw) > MAX_RESPONSE_BYTES:
                raise DotnetToolsSecurityError(
                    f"Response from {url} exceeded {MAX_RESPONSE_BYTES} byte limit."
                )
            content_encoding = (response.headers.get("Content-Encoding") or "").lower()
    except urllib.error.URLError as exc:
        raise DotnetToolsSecurityError(f"Network error fetching {url}: {exc}") from exc
    except OSError as exc:
        raise DotnetToolsSecurityError(f"I/O error fetching {url}: {exc}") from exc

    if raw[:2] == b"\x1f\x8b" or "gzip" in content_encoding:
        raw = _decompress_bounded_gzip(raw, url)

    try:
        return json.loads(raw.decode("utf-8"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise DotnetToolsSecurityError(f"Malformed JSON response from {url}: {exc}") from exc


def load_nuget_vulnerability_database(
    service_index_url: str = DEFAULT_SERVICE_INDEX,
    *,
    fetch_json: FetchJsonFn = default_fetch_json,
    timeout: float = DEFAULT_TIMEOUT_SECONDS,
) -> dict[str, list[Advisory]]:
    """Load and validate NuGet's official v3 VulnerabilityInfo advisory database."""
    _validate_https_url(service_index_url, "NuGet service index")
    service_index = fetch_json(service_index_url, timeout)
    if not isinstance(service_index, dict) or not isinstance(service_index.get("resources"), list):
        raise DotnetToolsSecurityError(
            f"NuGet service index {service_index_url} did not return a valid 'resources' list."
        )

    vuln_index_url: str | None = None
    for resource in service_index["resources"]:
        if not isinstance(resource, dict):
            continue
        res_type = resource.get("@type")
        if isinstance(res_type, str) and (
            res_type == "VulnerabilityInfo" or res_type.startswith("VulnerabilityInfo/")
        ):
            res_id = resource.get("@id")
            if isinstance(res_id, str) and res_id.strip():
                vuln_index_url = res_id.strip()
                break

    if vuln_index_url is None:
        raise DotnetToolsSecurityError(
            f"NuGet service index {service_index_url} does not expose a VulnerabilityInfo resource."
        )

    _validate_https_url(vuln_index_url, "NuGet VulnerabilityInfo index")
    pages = fetch_json(vuln_index_url, timeout)
    if not isinstance(pages, list) or len(pages) == 0:
        raise DotnetToolsSecurityError(
            f"NuGet VulnerabilityInfo index {vuln_index_url} must return a non-empty page list."
        )

    database: dict[str, list[Advisory]] = {}
    for index, page in enumerate(pages):
        if not isinstance(page, dict) or not isinstance(page.get("@id"), str):
            raise DotnetToolsSecurityError(
                f"NuGet VulnerabilityInfo page[{index}] is missing a valid '@id' URL."
            )
        page_url = _validate_https_url(page["@id"], f"NuGet VulnerabilityInfo page[{index}]")
        page_data = fetch_json(page_url, timeout)
        if not isinstance(page_data, dict):
            raise DotnetToolsSecurityError(
                f"NuGet VulnerabilityInfo page {page_url} must be a JSON object."
            )
        for pkg_id, advisories in page_data.items():
            if not isinstance(pkg_id, str) or not pkg_id.strip() or not isinstance(advisories, list):
                raise DotnetToolsSecurityError(
                    f"Malformed advisory entry for package {pkg_id!r} in {page_url}."
                )
            lowered = pkg_id.strip().lower()
            bucket = database.setdefault(lowered, [])
            for adv_idx, adv in enumerate(advisories):
                if not isinstance(adv, dict):
                    raise DotnetToolsSecurityError(
                        f"Advisory {pkg_id}[{adv_idx}] in {page_url} must be an object."
                    )
                adv_url = adv.get("url")
                severity = adv.get("severity")
                versions = adv.get("versions")
                if not isinstance(adv_url, str) or not adv_url.strip():
                    raise DotnetToolsSecurityError(
                        f"Advisory {pkg_id}[{adv_idx}] in {page_url} is missing 'url'."
                    )
                if type(severity) is not int or severity not in SEVERITY_TO_NAME:
                    raise DotnetToolsSecurityError(
                        f"Advisory {pkg_id}[{adv_idx}] in {page_url} has invalid severity {severity!r}."
                    )
                if not isinstance(versions, str) or not versions.strip():
                    raise DotnetToolsSecurityError(
                        f"Advisory {pkg_id}[{adv_idx}] in {page_url} is missing 'versions'."
                    )
                parsed_range = parse_nuget_version_range(versions)
                bucket.append(
                    Advisory(
                        package_id=lowered,
                        severity=severity,
                        url=adv_url.strip(),
                        version_range=parsed_range,
                    )
                )

    return database


def resolve_global_packages_dir(explicit_dir: Path | None = None) -> Path:
    if explicit_dir is not None:
        return explicit_dir
    env_dir = (os.environ.get("NUGET_PACKAGES") or "").strip()
    if env_dir:
        return Path(env_dir)
    try:
        completed = subprocess.run(
            ["dotnet", "nuget", "locals", "global-packages", "--list"],
            capture_output=True,
            text=True,
            check=False,
            timeout=15,
        )
        if completed.returncode == 0:
            for line in completed.stdout.splitlines():
                if ":" in line and "global-packages" in line.lower():
                    candidate = line.split(":", 1)[1].strip()
                    if candidate:
                        return Path(candidate)
    except OSError:
        pass
    return Path.home() / ".nuget" / "packages"


def detect_target_tfm_major(repo_root: Path) -> int:
    """Infer target .NET major version from global.json when present; default to 11."""
    global_json = repo_root / "global.json"
    if global_json.is_file():
        try:
            payload = json.loads(global_json.read_text(encoding="utf-8"))
            sdk_version = payload.get("sdk", {}).get("version")
            if isinstance(sdk_version, str):
                match = re.match(r"^(\d+)\.", sdk_version.strip())
                if match:
                    return int(match.group(1))
        except (OSError, json.JSONDecodeError, ValueError):
            pass
    return 11


def _normalized_cache_version(version: str) -> str:
    # NuGet strips build metadata and lowercases versions in the global packages cache.
    return version.split("+", 1)[0].lower()


def _find_cached_tool_dir(packages_dir: Path, tool: ToolEntry) -> Path | None:
    pkg_root = packages_dir / tool.tool_id.lower()
    for candidate_version in (_normalized_cache_version(tool.version), tool.version.lower()):
        candidate = pkg_root / candidate_version
        if candidate.is_dir():
            return candidate
    return None


def _xml_escape_attr(value: str) -> str:
    return (
        value.replace("&", "&amp;")
        .replace('"', "&quot;")
        .replace("<", "&lt;")
        .replace(">", "&gt;")
    )


def default_restore_tool_manifest(
    manifest_path: Path,
    packages_dir: Path,
    service_index_url: str = DEFAULT_SERVICE_INDEX,
) -> subprocess.CompletedProcess[str]:
    _validate_https_url(service_index_url, "NuGet service index")
    work_root = manifest_path.parent.parent
    cli_home = work_root / "dotnet-cli-home"
    cli_home.mkdir(parents=True, exist_ok=True)
    nuget_config = work_root / "NuGet.Config"
    nuget_config.write_text(
        '<?xml version="1.0" encoding="utf-8"?>\n'
        "<configuration>\n"
        "  <config>\n"
        f'    <add key="globalPackagesFolder" value="{_xml_escape_attr(str(packages_dir))}" />\n'
        "  </config>\n"
        "  <packageSources>\n"
        "    <clear />\n"
        f'    <add key="audit-source" value="{_xml_escape_attr(service_index_url)}" />\n'
        "  </packageSources>\n"
        "</configuration>\n",
        encoding="utf-8",
    )
    env = dict(os.environ)
    env["NUGET_PACKAGES"] = str(packages_dir)
    env["DOTNET_CLI_HOME"] = str(cli_home)
    env["DOTNET_NOLOGO"] = "1"
    env["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1"
    env["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
    try:
        return subprocess.run(
            [
                "dotnet",
                "tool",
                "restore",
                "--tool-manifest",
                str(manifest_path),
                "--configfile",
                str(nuget_config),
            ],
            cwd=str(work_root),
            env=env,
            capture_output=True,
            text=True,
            check=False,
            timeout=180,
        )
    except (subprocess.TimeoutExpired, OSError) as exc:
        raise DotnetToolsSecurityError(
            f"Isolated 'dotnet tool restore' could not complete: {exc}"
        ) from exc


def select_active_tfm_dir(tools_dir: Path, target_tfm_major: int) -> tuple[str, Path]:
    """Select the active TFM directory under a DotnetTool package's `tools/` folder."""
    if not tools_dir.is_dir():
        raise DotnetToolsSecurityError(f"Tool package is missing 'tools/' directory: {tools_dir}")

    tfm_dirs = sorted(entry for entry in tools_dir.iterdir() if entry.is_dir())
    if not tfm_dirs:
        raise DotnetToolsSecurityError(f"Tool package has no TFM directories under {tools_dir}")

    net_tfms: list[tuple[int, int, Path]] = []
    other_tfms: list[Path] = []
    for entry in tfm_dirs:
        match = NET_TFM_RE.match(entry.name)
        if match:
            net_tfms.append((int(match.group("major")), int(match.group("minor")), entry))
        else:
            other_tfms.append(entry)

    if net_tfms:
        compatible = [item for item in net_tfms if item[0] <= target_tfm_major]
        if compatible:
            chosen = max(compatible, key=lambda item: (item[0], item[1]))[2]
        else:
            chosen = min(net_tfms, key=lambda item: (item[0], item[1]))[2]
        return chosen.name, chosen

    chosen = other_tfms[0]
    return chosen.name, chosen


def collect_bundled_dependencies(
    tool_dir: Path,
    tool: ToolEntry,
    *,
    target_tfm_major: int,
) -> tuple[str, list[tuple[str, str, str]]]:
    """Extract bundled NuGet packages from the selected TFM's `*.deps.json` files."""
    tfm_name, tfm_dir = select_active_tfm_dir(tool_dir / "tools", target_tfm_major)
    return tfm_name, collect_runtime_dependencies(tool_dir, tfm_dir, tool)


def collect_runtime_dependencies(tool_dir: Path, tfm_dir: Path, tool: ToolEntry) -> list[tuple[str, str, str]]:
    """Read the actual dependency manifests for installed and source-built tools alike."""
    deps_files = sorted(tfm_dir.rglob("*.deps.json"))
    if not deps_files:
        raise DotnetToolsSecurityError(
            f"Tool '{tool.tool_id}' ({tool.version}) runtime '{tfm_dir.name}' contains no '*.deps.json' files."
        )

    discovered: list[tuple[str, str, str]] = []
    seen: set[tuple[str, str, str]] = set()
    for deps_file in deps_files:
        rel_deps = deps_file.relative_to(tool_dir).as_posix()
        try:
            payload = json.loads(deps_file.read_text(encoding="utf-8"))
        except (OSError, UnicodeDecodeError, json.JSONDecodeError) as exc:
            raise DotnetToolsSecurityError(
                f"Failed to parse bundled deps manifest '{rel_deps}' for tool '{tool.tool_id}': {exc}"
            ) from exc

        if not isinstance(payload, dict) or not isinstance(payload.get("libraries"), dict):
            raise DotnetToolsSecurityError(
                f"Bundled deps manifest '{rel_deps}' for tool '{tool.tool_id}' is missing 'libraries' object."
            )

        for lib_key, meta in sorted(payload["libraries"].items()):
            if not isinstance(meta, dict):
                continue
            if meta.get("type") != "package":
                continue
            if "/" not in lib_key:
                raise DotnetToolsSecurityError(
                    f"Malformed package library key {lib_key!r} in '{rel_deps}' for tool '{tool.tool_id}'."
                )
            pkg_id, pkg_ver = lib_key.split("/", 1)
            if not pkg_id or pkg_id != pkg_id.strip():
                raise DotnetToolsSecurityError(
                    f"Malformed package ID in library key {lib_key!r} in '{rel_deps}' for tool '{tool.tool_id}'."
                )
            # Validate version syntax strictly so an unparseable version cannot bypass audit.
            parse_nuget_version(pkg_ver)
            record = (pkg_id, pkg_ver, rel_deps)
            if record not in seen:
                seen.add(record)
                discovered.append(record)

    return discovered


ROOT = Path(__file__).resolve().parents[1]
# SHA-256 of lib/net10.0/YamlDotNet.dll in the locked 18.1.2 NuGet package.
YAML_SHA256 = "e8540564580cf8cf319dcfe6273a871e27a1a829067180a2495b9688d5863c18"


def repository_source_tools(manifest_path: Path, installed: ParsedManifest) -> tuple[ToolEntry, ...]:
    if manifest_path.resolve() != (ROOT / DEFAULT_MANIFEST_PATH).resolve():
        return ()
    sources = parse_and_validate_manifest(ROOT / ".config/source-tools.json").tools
    if {t.tool_id for t in sources} != {"docfx", "dotnet-stryker"}:
        raise DotnetToolsSecurityError("Expected both DocFX and Stryker source pins.")
    all_tools = installed.tools + sources
    commands = [command for tool in all_tools for command in tool.commands]
    if len({t.tool_id.lower() for t in all_tools}) != len(all_tools) or len(set(commands)) != len(commands):
        raise DotnetToolsSecurityError("Duplicate tool or command across the installed and source manifests.")
    return sources


def source_dependencies(runtime: Path, tool: ToolEntry, entrypoint: str) -> list[tuple[str, str, str]]:
    for name in (entrypoint + ".dll", entrypoint + ".deps.json", "YamlDotNet.dll"):
        path = runtime / name
        if not path.is_file() or path.is_symlink():
            raise DotnetToolsSecurityError(f"{tool.tool_id}: missing or symlinked runtime file {name}")
    packages = collect_runtime_dependencies(runtime, runtime, tool)
    versions = {(name.lower(), version) for name, version, _ in packages}
    if {v for name, v in versions if name == "yamldotnet"} != {"18.1.2"} or (
        hashlib.sha256((runtime / "YamlDotNet.dll").read_bytes()).hexdigest() != YAML_SHA256
    ):
        raise DotnetToolsSecurityError(f"{tool.tool_id}: expected the locked YamlDotNet 18.1.2 assembly and dependency")
    if tool.tool_id == "docfx" and not {("docfx.app", tool.version), ("docfx.dotnet", tool.version)} <= versions:
        raise DotnetToolsSecurityError("DocFX runtime differs from its upstream pin.")
    return packages


def build_source_dependencies(tools: tuple[ToolEntry, ...]) -> dict[str, tuple[str, list[tuple[str, str, str]]]]:
    """Build the same locked projects used by the documentation and mutation gates."""
    pins = {tool.tool_id: tool for tool in tools}
    try:
        with tempfile.TemporaryDirectory(prefix="fc-source-audit-") as work:
            scratch = Path(work)
            env = dict(os.environ, TMPDIR=work, TMP=work, TEMP=work)
            if env.get("GITHUB_ACTIONS") == "true":
                env["RUNNER_TEMP"] = work
            commands = (
                ["dotnet", "build", "eng/docfx/FrontComposer.Docfx.csproj", "-c", "Release",
                 "--artifacts-path", str(scratch / "docs")],
                [sys.executable, "-B", "eng/stryker_compat.py", "prepare"],
            )

            def _run_source_build(command: list[str]) -> subprocess.CompletedProcess[str]:
                return subprocess.run(command, cwd=ROOT, env=env, stdin=subprocess.DEVNULL,
                                      capture_output=True, text=True, timeout=900, check=False)

            with ThreadPoolExecutor(max_workers=len(commands)) as executor:
                for result in executor.map(_run_source_build, commands):
                    if result.returncode:
                        raise DotnetToolsSecurityError(
                            f"Source tool build failed: {(result.stdout + result.stderr)[-3000:]}"
                        )
            # Preparation authenticates the upstream version, lockfiles, patched sources and build receipt.
            stryker, = scratch.glob("hfcst-*/runtime")
            docs = scratch / "docs/bin/FrontComposer.Docfx/release"
            return {
                "docfx": ("net11.0", source_dependencies(docs, pins["docfx"], "FrontComposer.Docfx")),
                "dotnet-stryker": ("net10.0", source_dependencies(stryker, pins["dotnet-stryker"], "Stryker.CLI")),
            }
    except (OSError, ValueError, subprocess.SubprocessError) as exc:
        raise DotnetToolsSecurityError(f"Cannot audit source tool runtimes: {exc}") from exc


def _match_advisories(
    database: dict[str, list[Advisory]],
    package_id: str,
    package_version: str,
    min_severity: int,
) -> list[Advisory]:
    advisories = database.get(package_id.lower(), [])
    if not advisories:
        return []
    parsed_version = parse_nuget_version(package_version)
    return [
        advisory
        for advisory in advisories
        if advisory.severity >= min_severity and advisory.version_range.contains(parsed_version)
    ]


def audit_manifest(
    manifest_path: Path,
    *,
    perform_audit: bool = True,
    include_bundled_deps: bool = True,
    service_index_url: str = DEFAULT_SERVICE_INDEX,
    min_severity_name: str = "low",
    global_packages_dir: Path | None = None,
    target_tfm_major: int | None = None,
    timeout: float = DEFAULT_TIMEOUT_SECONDS,
    fetch_json: FetchJsonFn = default_fetch_json,
    restore_tool_manifest: RestoreToolFn = default_restore_tool_manifest,
) -> AuditReport:
    """Validate manifest integrity and optionally run a fail-closed vulnerability audit."""
    if min_severity_name not in NAME_TO_SEVERITY:
        raise DotnetToolsSecurityError(
            f"Unsupported min severity {min_severity_name!r}; expected one of "
            f"{', '.join(NAME_TO_SEVERITY)}."
        )
    min_severity = NAME_TO_SEVERITY[min_severity_name]

    installed = parse_and_validate_manifest(manifest_path)
    sources = repository_source_tools(manifest_path, installed)
    manifest = ParsedManifest(installed.manifest_path, installed.version, installed.is_root, installed.tools + sources)
    if not perform_audit:
        return AuditReport(
            manifest=manifest,
            audit_performed=False,
            bundled_deps_audited=False,
            service_index=None,
            min_severity=min_severity_name,
            advisory_database_packages=0,
            audited_tool_count=len(manifest.tools),
            audited_bundled_package_count=0,
            findings=(),
            diagnostics=(),
        )

    database = load_nuget_vulnerability_database(
        service_index_url=service_index_url,
        fetch_json=fetch_json,
        timeout=timeout,
    )

    findings: list[VulnerabilityFinding] = []
    for tool in manifest.tools:
        for advisory in _match_advisories(database, tool.tool_id, tool.version, min_severity):
            findings.append(
                VulnerabilityFinding(
                    source="manifest-tool",
                    tool_id=tool.tool_id,
                    package_id=tool.tool_id,
                    package_version=tool.version,
                    severity=SEVERITY_TO_NAME[advisory.severity],
                    advisory_url=advisory.url,
                    vulnerable_range=advisory.version_range.raw,
                )
            )

    audited_bundled_count = 0
    if include_bundled_deps:
        resolved_packages_dir = resolve_global_packages_dir(global_packages_dir)
        resolved_tfm_major = (
            target_tfm_major
            if target_tfm_major is not None
            else detect_target_tfm_major(manifest_path.resolve().parent.parent)
        )

        cached_dirs: dict[str, Path] = {}
        missing_tools: list[ToolEntry] = []
        for tool in installed.tools:
            found = _find_cached_tool_dir(resolved_packages_dir, tool)
            if found is not None:
                cached_dirs[tool.tool_id] = found
            else:
                missing_tools.append(tool)

        temp_context: tempfile.TemporaryDirectory[str] | None = None
        try:
            if missing_tools:
                temp_context = tempfile.TemporaryDirectory(prefix="fc-dotnet-tools-audit-")
                temp_root = Path(temp_context.name)
                isolated_manifest = temp_root / ".config" / "dotnet-tools.json"
                isolated_manifest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(manifest_path, isolated_manifest)
                isolated_packages = temp_root / "packages"
                isolated_packages.mkdir(parents=True, exist_ok=True)

                restore_result = restore_tool_manifest(
                    isolated_manifest, isolated_packages, service_index_url
                )
                if restore_result.returncode != 0:
                    detail = (restore_result.stderr or restore_result.stdout or "").strip()
                    raise DotnetToolsSecurityError(
                        f"Isolated 'dotnet tool restore' failed with exit code "
                        f"{restore_result.returncode}: {detail}"
                    )

                for tool in missing_tools:
                    restored_dir = _find_cached_tool_dir(isolated_packages, tool)
                    if restored_dir is None:
                        raise DotnetToolsSecurityError(
                            f"Tool '{tool.tool_id}' ({tool.version}) was not found in isolated "
                            f"restore cache after 'dotnet tool restore'."
                        )
                    cached_dirs[tool.tool_id] = restored_dir

            built = build_source_dependencies(sources) if sources else {}
            for tool in manifest.tools:
                if tool in sources:
                    tfm_name, bundled_packages = built[tool.tool_id]
                else:
                    tfm_name, bundled_packages = collect_bundled_dependencies(
                        cached_dirs[tool.tool_id], tool, target_tfm_major=resolved_tfm_major,
                    )
                audited_bundled_count += len(bundled_packages)
                for pkg_id, pkg_ver, rel_deps in bundled_packages:
                    for advisory in _match_advisories(database, pkg_id, pkg_ver, min_severity):
                        findings.append(
                            VulnerabilityFinding(
                                source="bundled-dependency",
                                tool_id=tool.tool_id,
                                package_id=pkg_id,
                                package_version=pkg_ver,
                                severity=SEVERITY_TO_NAME[advisory.severity],
                                advisory_url=advisory.url,
                                vulnerable_range=advisory.version_range.raw,
                                tfm=tfm_name,
                                deps_file=rel_deps,
                            )
                        )
        finally:
            if temp_context is not None:
                temp_context.cleanup()

    findings.sort(
        key=lambda item: (
            item.tool_id.lower(),
            item.source,
            item.package_id.lower(),
            item.package_version,
            item.advisory_url,
            item.vulnerable_range,
        )
    )

    return AuditReport(
        manifest=manifest,
        audit_performed=True,
        bundled_deps_audited=include_bundled_deps,
        service_index=service_index_url,
        min_severity=min_severity_name,
        advisory_database_packages=len(database),
        audited_tool_count=len(manifest.tools),
        audited_bundled_package_count=audited_bundled_count,
        findings=tuple(findings),
        diagnostics=(),
    )


def _format_text_report(report: AuditReport) -> str:
    lines: list[str] = []
    mode = "manifest+audit" if report.audit_performed else "manifest-only"
    lines.append(
        f"dotnet-tools security check ({mode}): "
        f"{'PASSED' if report.ok else 'FAILED'} "
        f"[{report.audited_tool_count} tool(s)"
        + (
            f", {report.audited_bundled_package_count} bundled dep(s), "
            f"{report.advisory_database_packages} advisory package(s), "
            f"min-severity={report.min_severity}"
            if report.audit_performed
            else ""
        )
        + "]"
    )
    for tool in report.manifest.tools:
        lines.append(
            f"  - {tool.tool_id}@{tool.version} "
            f"(commands={','.join(tool.commands)}, rollForward={str(tool.roll_forward).lower()})"
        )
    for finding in report.findings:
        location = (
            f" via {finding.tool_id} ({finding.tfm}: {finding.deps_file})"
            if finding.source == "bundled-dependency"
            else ""
        )
        lines.append(
            f"  VULNERABILITY [{finding.severity.upper()}] "
            f"{finding.package_id}@{finding.package_version}{location}: "
            f"range {finding.vulnerable_range} -> {finding.advisory_url}"
        )
    for diagnostic in report.diagnostics:
        lines.append(f"  ERROR: {diagnostic}")
    return "\n".join(lines)


def build_argument_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description=(
            "Validate repository-local .NET tool manifest integrity and audit pinned tools "
            "(plus active bundled runtime dependencies) against NuGet VulnerabilityInfo."
        )
    )
    parser.add_argument(
        "--manifest",
        type=Path,
        default=DEFAULT_MANIFEST_PATH,
        help="Path to the .NET tool manifest (default: .config/dotnet-tools.json).",
    )
    mode_group = parser.add_mutually_exclusive_group()
    mode_group.add_argument(
        "--audit",
        action="store_true",
        help="Run manifest validation and live NuGet vulnerability audit (default).",
    )
    mode_group.add_argument(
        "--manifest-only",
        action="store_true",
        help="Run offline manifest schema and pinning validation without network audit.",
    )
    parser.add_argument(
        "--service-index",
        default=DEFAULT_SERVICE_INDEX,
        help=f"HTTPS NuGet v3 service index URL (default: {DEFAULT_SERVICE_INDEX}).",
    )
    parser.add_argument(
        "--min-severity",
        choices=tuple(NAME_TO_SEVERITY.keys()),
        default="low",
        help="Minimum advisory severity to fail on (default: low).",
    )
    parser.add_argument(
        "--no-bundled-deps",
        action="store_true",
        help="Audit only direct manifest tool packages (skip bundled *.deps.json inspection).",
    )
    parser.add_argument(
        "--global-packages-dir",
        type=Path,
        default=None,
        help="Optional NuGet global packages cache directory.",
    )
    parser.add_argument(
        "--target-tfm-major",
        type=int,
        default=None,
        help="Override target .NET major version used to select tool TFM (default: global.json).",
    )
    parser.add_argument(
        "--timeout",
        type=float,
        default=DEFAULT_TIMEOUT_SECONDS,
        help=f"HTTP timeout in seconds (default: {DEFAULT_TIMEOUT_SECONDS}).",
    )
    parser.add_argument(
        "--format",
        choices=("text", "json"),
        default="text",
        help="Output format (default: text).",
    )
    return parser


def main(argv: list[str] | None = None) -> int:
    parser = build_argument_parser()
    args = parser.parse_args(argv)

    perform_audit = not args.manifest_only
    try:
        report = audit_manifest(
            args.manifest,
            perform_audit=perform_audit,
            include_bundled_deps=not args.no_bundled_deps,
            service_index_url=args.service_index,
            min_severity_name=args.min_severity,
            global_packages_dir=args.global_packages_dir,
            target_tfm_major=args.target_tfm_major,
            timeout=args.timeout,
        )
    except DotnetToolsSecurityError as exc:
        if args.format == "json":
            print(
                json.dumps(
                    {
                        "status": "failed",
                        "manifest": args.manifest.as_posix(),
                        "audit_performed": perform_audit,
                        "diagnostics": [str(exc)],
                        "findings": [],
                    },
                    indent=2,
                )
            )
        else:
            print(f"dotnet-tools security check: FAILED\n  ERROR: {exc}", file=sys.stderr)
        return 1

    if args.format == "json":
        print(json.dumps(report.to_dict(), indent=2))
    else:
        stream = sys.stdout if report.ok else sys.stderr
        print(_format_text_report(report), file=stream)
    return 0 if report.ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
