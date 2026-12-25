from __future__ import annotations

import copy
import gzip
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock
import urllib.request
from typing import Any

ROOT = Path(__file__).resolve().parents[2]
ENG_DIR = ROOT / "eng"
if str(ENG_DIR) not in sys.path:
    sys.path.insert(0, str(ENG_DIR))

import check_dotnet_tools_security as mod  # noqa: E402


SCRIPT = ENG_DIR / "check_dotnet_tools_security.py"
REPO_MANIFEST = ROOT / ".config/dotnet-tools.json"

VALID_MANIFEST_DATA: dict[str, Any] = {
    "version": 1,
    "isRoot": True,
    "tools": {
        "docfx": {
            "version": "2.81.0",
            "commands": ["docfx"],
            "rollForward": False,
        },
        "dotnet-stryker": {
            "version": "5.1.0",
            "commands": ["dotnet-stryker"],
            "rollForward": False,
        },
    },
}


def _make_fake_fetcher(
    advisories: dict[str, list[dict[str, Any]]],
    *,
    service_index_url: str = "https://nuget.test/v3/index.json",
    vuln_index_url: str = "https://nuget.test/v3/vulnerabilities/index.json",
    page_url: str = "https://nuget.test/v3/vulnerabilities/base.json",
) -> mod.FetchJsonFn:
    routes: dict[str, Any] = {
        service_index_url: {
            "version": "3.0.0",
            "resources": [
                {
                    "@id": vuln_index_url,
                    "@type": "VulnerabilityInfo/6.7.0",
                }
            ],
        },
        vuln_index_url: [
            {
                "@name": "base",
                "@id": page_url,
            }
        ],
        page_url: advisories,
    }

    def _fetch(url: str, _timeout: float) -> Any:
        if url not in routes:
            raise mod.DotnetToolsSecurityError(f"Unexpected URL requested: {url}")
        return copy.deepcopy(routes[url])

    return _fetch


def _write_fake_tool_cache(
    packages_dir: Path,
    tool_id: str,
    version: str,
    tfm: str,
    libraries: dict[str, Any],
    *,
    deps_filename: str = "tool.deps.json",
) -> Path:
    tfm_dir = packages_dir / tool_id.lower() / version.split("+", 1)[0].lower() / "tools" / tfm / "any"
    tfm_dir.mkdir(parents=True, exist_ok=True)
    (tfm_dir / deps_filename).write_text(
        json.dumps({"libraries": libraries}),
        encoding="utf-8",
    )
    return packages_dir / tool_id.lower() / version.split("+", 1)[0].lower()


class ManifestIntegrityTests(unittest.TestCase):
    def setUp(self) -> None:
        self._temp = tempfile.TemporaryDirectory()
        self.addCleanup(self._temp.cleanup)
        self.work = Path(self._temp.name)

    def _write_manifest(self, content: str | bytes, name: str = "dotnet-tools.json") -> Path:
        path = self.work / name
        if isinstance(content, bytes):
            path.write_bytes(content)
        else:
            path.write_text(content, encoding="utf-8")
        return path

    def test_repo_manifest_passes_offline_validation(self) -> None:
        parsed = mod.parse_and_validate_manifest(REPO_MANIFEST)
        self.assertEqual(parsed.version, 1)
        self.assertTrue(parsed.is_root)
        sources = mod.repository_source_tools(REPO_MANIFEST, parsed)
        tool_ids = [tool.tool_id for tool in parsed.tools + sources]
        self.assertIn("dotnet-serve", tool_ids)
        self.assertIn("docfx", tool_ids)
        self.assertIn("dotnet-stryker", tool_ids)
        for tool in parsed.tools + sources:
            self.assertFalse(tool.roll_forward)
            self.assertTrue(tool.commands)

    def test_valid_prerelease_and_build_metadata_pin_passes(self) -> None:
        data = copy.deepcopy(VALID_MANIFEST_DATA)
        data["tools"]["docfx"]["version"] = "2.81.0-preview.1+sha.abcdef"
        path = self._write_manifest(json.dumps(data))
        parsed = mod.parse_and_validate_manifest(path)
        self.assertEqual(parsed.tools[0].version, "2.81.0-preview.1+sha.abcdef")

    def test_missing_directory_bom_and_invalid_json_fail_closed(self) -> None:
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "does not exist"):
            mod.parse_and_validate_manifest(self.work / "missing.json")

        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "regular file"):
            mod.parse_and_validate_manifest(self.work)

        bom_file = self._write_manifest(b"\xef\xbb\xbf" + json.dumps(VALID_MANIFEST_DATA).encode("utf-8"))
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "UTF-8 BOM"):
            mod.parse_and_validate_manifest(bom_file)

        bad_json = self._write_manifest("{not valid json")
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "not valid JSON"):
            mod.parse_and_validate_manifest(bad_json)

        non_object = self._write_manifest("[]")
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "JSON object"):
            mod.parse_and_validate_manifest(non_object)

    def test_duplicate_keys_and_case_insensitive_tool_collisions_fail_closed(self) -> None:
        dup_key = self._write_manifest(
            '{"version": 1, "version": 1, "isRoot": true, "tools": {"docfx": {"version": "2.81.0", "commands": ["docfx"], "rollForward": false}}}'
        )
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Duplicate JSON key"):
            mod.parse_and_validate_manifest(dup_key)

        case_collision = copy.deepcopy(VALID_MANIFEST_DATA)
        case_collision["tools"]["DocFX"] = {
            "version": "2.81.0",
            "commands": ["docfx2"],
            "rollForward": False,
        }
        path = self._write_manifest(json.dumps(case_collision))
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "case-insensitive collision"):
            mod.parse_and_validate_manifest(path)

    def test_top_level_schema_violations_fail_closed(self) -> None:
        cases: list[tuple[str, dict[str, Any], str]] = [
            ("bool_version", {**VALID_MANIFEST_DATA, "version": True}, "must be integer 1"),
            ("wrong_version", {**VALID_MANIFEST_DATA, "version": 2}, "must be integer 1"),
            ("string_version", {**VALID_MANIFEST_DATA, "version": "1"}, "must be integer 1"),
            ("is_root_false", {**VALID_MANIFEST_DATA, "isRoot": False}, "must be boolean true"),
            ("is_root_int", {**VALID_MANIFEST_DATA, "isRoot": 1}, "must be boolean true"),
            ("empty_tools", {**VALID_MANIFEST_DATA, "tools": {}}, "non-empty JSON object"),
            ("list_tools", {**VALID_MANIFEST_DATA, "tools": []}, "non-empty JSON object"),
            ("extra_key", {**VALID_MANIFEST_DATA, "extra": True}, "unsupported top-level keys"),
            ("missing_is_root", {"version": 1, "tools": VALID_MANIFEST_DATA["tools"]}, "missing required top-level keys"),
        ]
        for label, payload, pattern in cases:
            with self.subTest(case=label):
                path = self._write_manifest(json.dumps(payload), name=f"{label}.json")
                with self.assertRaisesRegex(mod.DotnetToolsSecurityError, pattern):
                    mod.parse_and_validate_manifest(path)

    def test_invalid_tool_versions_roll_forward_ids_and_commands_fail_closed(self) -> None:
        bad_versions = [
            "",
            "   ",
            " 2.81.0",
            "2.81.0 ",
            "2.*",
            "2.81.*",
            "*",
            "[2.81.0]",
            "[2.81.0, 3.0.0)",
            ">=2.81.0",
            "^2.81.0",
            "~2.81.0",
            "2.81",
            "02.81.0",
            "2.81.0.0",
            281,
            None,
        ]
        for idx, bad_ver in enumerate(bad_versions):
            with self.subTest(bad_version=bad_ver):
                payload = copy.deepcopy(VALID_MANIFEST_DATA)
                payload["tools"]["docfx"]["version"] = bad_ver
                path = self._write_manifest(json.dumps(payload), name=f"ver-{idx}.json")
                with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "exact SemVer 2.0 pin"):
                    mod.parse_and_validate_manifest(path)

        for idx, bad_rf in enumerate((True, "false", 0, None)):
            with self.subTest(bad_roll_forward=bad_rf):
                payload = copy.deepcopy(VALID_MANIFEST_DATA)
                payload["tools"]["docfx"]["rollForward"] = bad_rf
                path = self._write_manifest(json.dumps(payload), name=f"rf-{idx}.json")
                with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "rollForward"):
                    mod.parse_and_validate_manifest(path)

        missing_rf = copy.deepcopy(VALID_MANIFEST_DATA)
        del missing_rf["tools"]["docfx"]["rollForward"]
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "missing required keys"):
            mod.parse_and_validate_manifest(self._write_manifest(json.dumps(missing_rf), "missing-rf.json"))

        for idx, bad_id in enumerate(("", " docfx", "../escape", "foo/bar", "-bad")):
            with self.subTest(bad_id=bad_id):
                payload = copy.deepcopy(VALID_MANIFEST_DATA)
                payload["tools"][bad_id] = payload["tools"].pop("docfx")
                path = self._write_manifest(json.dumps(payload), name=f"id-{idx}.json")
                with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Invalid NuGet tool package ID"):
                    mod.parse_and_validate_manifest(path)

        bad_commands_cases = [
            ([], "non-empty 'commands' list"),
            ("docfx", "non-empty 'commands' list"),
            ([""], "invalid command name"),
            ([" docfx"], "invalid command name"),
            (["docfx\n"], "invalid command name"),
            (["docfx", "docfx"], "Duplicate command"),
        ]
        for idx, (bad_cmds, pattern) in enumerate(bad_commands_cases):
            with self.subTest(bad_commands=bad_cmds):
                payload = copy.deepcopy(VALID_MANIFEST_DATA)
                payload["tools"]["docfx"]["commands"] = bad_cmds
                path = self._write_manifest(json.dumps(payload), name=f"cmd-{idx}.json")
                with self.assertRaisesRegex(mod.DotnetToolsSecurityError, pattern):
                    mod.parse_and_validate_manifest(path)

        cross_dup = copy.deepcopy(VALID_MANIFEST_DATA)
        cross_dup["tools"]["dotnet-stryker"]["commands"] = ["docfx"]
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Duplicate command"):
            mod.parse_and_validate_manifest(self._write_manifest(json.dumps(cross_dup), "cross-cmd.json"))


class NuGetVersionRangeTests(unittest.TestCase):
    def test_version_ordering_handles_four_part_and_prerelease(self) -> None:
        self.assertEqual(mod.parse_nuget_version("1.0"), mod.parse_nuget_version("1.0.0.0"))
        self.assertEqual(
            mod.parse_nuget_version("1.2.3-ALPHA+build.1"),
            mod.parse_nuget_version("1.2.3-alpha+build.2"),
        )
        ordered = [
            "1.0.0-1",
            "1.0.0-2",
            "1.0.0-10",
            "1.0.0-alpha",
            "1.0.0-alpha.1",
            "1.0.0-beta",
            "1.0.0",
            "4.0.3.3",
            "4.0.102.19",
        ]
        parsed = [mod.parse_nuget_version(item) for item in ordered]
        for i in range(len(parsed) - 1):
            self.assertLess(parsed[i], parsed[i + 1], f"Expected {ordered[i]} < {ordered[i + 1]}")

    def test_version_range_containment_and_boundaries(self) -> None:
        r_excl_upper = mod.parse_nuget_version_range("(, 13.0.1)")
        self.assertTrue(r_excl_upper.contains(mod.parse_nuget_version("13.0.0")))
        self.assertFalse(r_excl_upper.contains(mod.parse_nuget_version("13.0.1")))

        r_incl_upper = mod.parse_nuget_version_range("(, 4.3.2]")
        self.assertTrue(r_incl_upper.contains(mod.parse_nuget_version("4.3.2")))
        self.assertFalse(r_incl_upper.contains(mod.parse_nuget_version("4.3.3")))

        r_exact = mod.parse_nuget_version_range("[4.5.0]")
        self.assertTrue(r_exact.contains(mod.parse_nuget_version("4.5.0")))
        self.assertFalse(r_exact.contains(mod.parse_nuget_version("4.5.1")))

        r_half_open = mod.parse_nuget_version_range("[13.2.0, 13.6.5)")
        self.assertFalse(r_half_open.contains(mod.parse_nuget_version("13.1.9")))
        self.assertTrue(r_half_open.contains(mod.parse_nuget_version("13.2.0")))
        self.assertTrue(r_half_open.contains(mod.parse_nuget_version("13.6.4")))
        self.assertFalse(r_half_open.contains(mod.parse_nuget_version("13.6.5")))

        r_open_upper = mod.parse_nuget_version_range("[2.0.0, )")
        self.assertFalse(r_open_upper.contains(mod.parse_nuget_version("1.9.9")))
        self.assertTrue(r_open_upper.contains(mod.parse_nuget_version("2.0.0")))
        self.assertTrue(r_open_upper.contains(mod.parse_nuget_version("99.0.0")))

    def test_malformed_version_ranges_fail_closed(self) -> None:
        for bad in ("", "(,)", "[2.0.0, 1.0.0]", "(1.0.0, 1.0.0)", "(1.0.0]", "1.0.0", "[1.0.0, 2.0.0, 3.0.0]"):
            with self.subTest(bad_range=bad):
                with self.assertRaises(mod.DotnetToolsSecurityError):
                    mod.parse_nuget_version_range(bad)


class VulnerabilityAuditTests(unittest.TestCase):
    def setUp(self) -> None:
        self._temp = tempfile.TemporaryDirectory()
        self.addCleanup(self._temp.cleanup)
        self.work = Path(self._temp.name)
        self.manifest = self.work / ".config" / "dotnet-tools.json"
        self.manifest.parent.mkdir(parents=True)
        self.manifest.write_text(json.dumps(VALID_MANIFEST_DATA), encoding="utf-8")
        self.packages_dir = self.work / "packages"
        self.packages_dir.mkdir()

    def _populate_clean_cache(self) -> None:
        _write_fake_tool_cache(
            self.packages_dir,
            "docfx",
            "2.81.0",
            "net11.0",
            {
                "Newtonsoft.Json/13.0.4": {"type": "package"},
                "docfx/2.81.0": {"type": "project"},
            },
        )
        _write_fake_tool_cache(
            self.packages_dir,
            "dotnet-stryker",
            "5.1.0",
            "net10.0",
            {
                "AWSSDK.Core/4.0.102.19": {"type": "package"},
            },
        )

    def test_source_pins_and_every_runtime_share_the_live_audit_policy(self) -> None:
        _write_fake_tool_cache(self.packages_dir, "dotnet-serve", "1.10.194", "net10.0",
                               {"Preview.Core/1.0.0": {"type": "package"}})
        advisory = [{"url": "https://github.com/advisories/GHSA-test-source", "severity": 0, "versions": "(,99.0.0)"}]
        fetcher = _make_fake_fetcher({name: advisory for name in
                                     ("dotnet-serve", "docfx", "dotnet-stryker", "Preview.Core", "YamlDotNet")})
        built = {
            "docfx": ("net11.0", [("YamlDotNet", "18.1.2", "FrontComposer.Docfx.deps.json")]),
            "dotnet-stryker": ("net10.0", [("YamlDotNet", "18.1.2", "Stryker.CLI.deps.json")]),
        }
        with mock.patch.object(mod, "build_source_dependencies", return_value=built) as build:
            report = mod.audit_manifest(REPO_MANIFEST, global_packages_dir=self.packages_dir,
                                        service_index_url="https://nuget.test/v3/index.json", fetch_json=fetcher)
        build.assert_called_once()
        self.assertFalse(report.ok)
        self.assertEqual(len(report.findings), 6)
        for tool in ("docfx", "dotnet-stryker", "dotnet-serve"):
            self.assertEqual({f.source for f in report.findings if f.tool_id == tool},
                             {"manifest-tool", "bundled-dependency"})

    def test_source_build_requires_both_locked_yaml_metadata_and_binary(self) -> None:
        tool = mod.ToolEntry("dotnet-stryker", "5.1.0", ("dotnet-stryker",), False)
        (self.work / "Stryker.CLI.dll").write_bytes(b"fixture")
        deps = self.work / "Stryker.CLI.deps.json"
        binary = self.work / "YamlDotNet.dll"
        for version in ("18.1.0", "18.1.2"):
            deps.write_text(json.dumps({"libraries": {"YamlDotNet/" + version: {"type": "package"}}}))
            binary.write_bytes(b"wrong assembly")
            with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "locked YamlDotNet"):
                mod.source_dependencies(self.work, tool, "Stryker.CLI")
        binary.unlink()
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "missing or symlinked"):
            mod.source_dependencies(self.work, tool, "Stryker.CLI")

    def test_missing_source_manifest_is_fatal_even_offline(self) -> None:
        with mock.patch.object(mod, "ROOT", self.work):
            with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "source-tools.json"):
                mod.audit_manifest(self.manifest, perform_audit=False)

    def test_clean_manifest_and_bundled_deps_pass_audit(self) -> None:
        self._populate_clean_cache()
        fetcher = _make_fake_fetcher(
            {
                "Newtonsoft.Json": [
                    {
                        "url": "https://github.com/advisories/GHSA-5crp-9r3c-p9vr",
                        "severity": 2,
                        "versions": "(, 13.0.1)",
                    }
                ],
                "AWSSDK.Core": [
                    {
                        "url": "https://github.com/advisories/GHSA-9cvc-h2w8-phrp",
                        "severity": 0,
                        "versions": "[4.0.0, 4.0.3.3)",
                    }
                ],
            }
        )
        report = mod.audit_manifest(
            self.manifest,
            perform_audit=True,
            include_bundled_deps=True,
            service_index_url="https://nuget.test/v3/index.json",
            global_packages_dir=self.packages_dir,
            target_tfm_major=11,
            fetch_json=fetcher,
        )
        self.assertTrue(report.ok)
        self.assertEqual(report.audited_tool_count, 2)
        self.assertEqual(report.audited_bundled_package_count, 2)
        self.assertEqual(report.advisory_database_packages, 2)
        self.assertEqual(report.findings, ())

    def test_vulnerable_direct_tool_fails_closed(self) -> None:
        self._populate_clean_cache()
        fetcher = _make_fake_fetcher(
            {
                "DocFX": [
                    {
                        "url": "https://github.com/advisories/GHSA-test-docfx",
                        "severity": 2,
                        "versions": "[2.80.0, 2.82.0)",
                    }
                ]
            }
        )
        report = mod.audit_manifest(
            self.manifest,
            perform_audit=True,
            include_bundled_deps=True,
            service_index_url="https://nuget.test/v3/index.json",
            global_packages_dir=self.packages_dir,
            target_tfm_major=11,
            fetch_json=fetcher,
        )
        self.assertFalse(report.ok)
        self.assertEqual(len(report.findings), 1)
        finding = report.findings[0]
        self.assertEqual(finding.source, "manifest-tool")
        self.assertEqual(finding.tool_id, "docfx")
        self.assertEqual(finding.severity, "high")
        self.assertEqual(finding.advisory_url, "https://github.com/advisories/GHSA-test-docfx")

    def test_vulnerable_bundled_dependency_in_active_tfm_fails_closed_while_inactive_legacy_tfm_ignored(self) -> None:
        # Active net11.0 is clean; legacy net8.0 has vulnerable lib; active net10.0 in stryker has vulnerable lib.
        _write_fake_tool_cache(
            self.packages_dir,
            "docfx",
            "2.81.0",
            "net8.0",
            {"Newtonsoft.Json/12.0.1": {"type": "package"}},
        )
        _write_fake_tool_cache(
            self.packages_dir,
            "docfx",
            "2.81.0",
            "net11.0",
            {"Newtonsoft.Json/13.0.4": {"type": "package"}},
        )
        _write_fake_tool_cache(
            self.packages_dir,
            "dotnet-stryker",
            "5.1.0",
            "net10.0",
            {"Newtonsoft.Json/12.0.1": {"type": "package"}},
        )
        fetcher = _make_fake_fetcher(
            {
                "Newtonsoft.Json": [
                    {
                        "url": "https://github.com/advisories/GHSA-5crp-9r3c-p9vr",
                        "severity": 2,
                        "versions": "(, 13.0.1)",
                    }
                ]
            }
        )
        report = mod.audit_manifest(
            self.manifest,
            perform_audit=True,
            include_bundled_deps=True,
            service_index_url="https://nuget.test/v3/index.json",
            global_packages_dir=self.packages_dir,
            target_tfm_major=11,
            fetch_json=fetcher,
        )
        self.assertFalse(report.ok)
        self.assertEqual(len(report.findings), 1)
        finding = report.findings[0]
        self.assertEqual(finding.source, "bundled-dependency")
        self.assertEqual(finding.tool_id, "dotnet-stryker")
        self.assertEqual(finding.package_id, "Newtonsoft.Json")
        self.assertEqual(finding.package_version, "12.0.1")
        self.assertEqual(finding.tfm, "net10.0")

    def test_min_severity_threshold_filters_lower_advisories(self) -> None:
        self._populate_clean_cache()
        fetcher = _make_fake_fetcher(
            {
                "docfx": [
                    {
                        "url": "https://github.com/advisories/GHSA-low-only",
                        "severity": 0,
                        "versions": "[2.81.0]",
                    }
                ]
            }
        )
        report_low = mod.audit_manifest(
            self.manifest,
            service_index_url="https://nuget.test/v3/index.json",
            min_severity_name="low",
            global_packages_dir=self.packages_dir,
            target_tfm_major=11,
            fetch_json=fetcher,
        )
        self.assertFalse(report_low.ok)

        report_high = mod.audit_manifest(
            self.manifest,
            service_index_url="https://nuget.test/v3/index.json",
            min_severity_name="high",
            global_packages_dir=self.packages_dir,
            target_tfm_major=11,
            fetch_json=fetcher,
        )
        self.assertTrue(report_high.ok)

    def test_cold_cache_invokes_isolated_restore_and_fails_closed_on_restore_errors(self) -> None:
        fetcher = _make_fake_fetcher({})

        # Failing restore must fail closed.
        def _failing_restore(
            _manifest: Path, _pkgs: Path, _source: str
        ) -> subprocess.CompletedProcess[str]:
            return subprocess.CompletedProcess(["dotnet"], 1, "", "restore exploded")

        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "restore exploded"):
            mod.audit_manifest(
                self.manifest,
                service_index_url="https://nuget.test/v3/index.json",
                global_packages_dir=self.packages_dir,
                target_tfm_major=11,
                fetch_json=fetcher,
                restore_tool_manifest=_failing_restore,
            )

        # Succeeding restore that leaves tool missing must fail closed.
        def _empty_restore(
            _manifest: Path, _pkgs: Path, _source: str
        ) -> subprocess.CompletedProcess[str]:
            return subprocess.CompletedProcess(["dotnet"], 0, "ok", "")

        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "was not found in isolated restore cache"):
            mod.audit_manifest(
                self.manifest,
                service_index_url="https://nuget.test/v3/index.json",
                global_packages_dir=self.packages_dir,
                target_tfm_major=11,
                fetch_json=fetcher,
                restore_tool_manifest=_empty_restore,
            )

        # Succeeding restore that populates isolated packages succeeds and cleans up temp dir.
        observed_isolated_dirs: list[Path] = []

        def _working_restore(
            _manifest: Path, pkgs: Path, _source: str
        ) -> subprocess.CompletedProcess[str]:
            observed_isolated_dirs.append(pkgs)
            _write_fake_tool_cache(pkgs, "docfx", "2.81.0", "net11.0", {"PkgA/1.0.0": {"type": "package"}})
            _write_fake_tool_cache(pkgs, "dotnet-stryker", "5.1.0", "net10.0", {"PkgB/2.0.0": {"type": "package"}})
            return subprocess.CompletedProcess(["dotnet"], 0, "ok", "")

        report = mod.audit_manifest(
            self.manifest,
            service_index_url="https://nuget.test/v3/index.json",
            global_packages_dir=self.packages_dir,
            target_tfm_major=11,
            fetch_json=fetcher,
            restore_tool_manifest=_working_restore,
        )
        self.assertTrue(report.ok)
        self.assertEqual(report.audited_bundled_package_count, 2)
        self.assertEqual(len(observed_isolated_dirs), 1)
        self.assertFalse(observed_isolated_dirs[0].exists(), "isolated temp restore directory must be cleaned up")

    def test_malformed_advisory_feed_and_non_https_urls_fail_closed(self) -> None:
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "must use HTTPS"):
            mod.load_nuget_vulnerability_database("http://api.nuget.org/v3/index.json")

        # Non-HTTPS VulnerabilityInfo resource URL rejected.
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "must use HTTPS"):
            mod.load_nuget_vulnerability_database(
                "https://nuget.test/v3/index.json",
                fetch_json=lambda _u, _t: {
                    "resources": [{"@type": "VulnerabilityInfo/6.7.0", "@id": "http://insecure.test/index.json"}]
                },
            )

        # Missing VulnerabilityInfo resource rejected.
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "does not expose a VulnerabilityInfo"):
            mod.load_nuget_vulnerability_database(
                "https://nuget.test/v3/index.json",
                fetch_json=lambda _u, _t: {"resources": [{"@type": "SearchQueryService", "@id": "https://nuget.test/s"}]},
            )

        # Empty pages list rejected.
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "non-empty page list"):
            mod.load_nuget_vulnerability_database(
                "https://nuget.test/v3/index.json",
                fetch_json=lambda url, _t: (
                    {"resources": [{"@type": "VulnerabilityInfo/6.7.0", "@id": "https://nuget.test/v.json"}]}
                    if url.endswith("index.json")
                    else []
                ),
            )

        # Malformed advisory severity rejected.
        bad_severity_fetcher = _make_fake_fetcher(
            {"docfx": [{"url": "https://github.com/advisories/GHSA-1", "severity": True, "versions": "[2.81.0]"}]}
        )
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "invalid severity"):
            mod.load_nuget_vulnerability_database(
                "https://nuget.test/v3/index.json",
                fetch_json=bad_severity_fetcher,
            )

        # Malformed advisory version range rejected.
        bad_range_fetcher = _make_fake_fetcher(
            {"docfx": [{"url": "https://github.com/advisories/GHSA-1", "severity": 2, "versions": "not-a-range"}]}
        )
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Unsupported or malformed NuGet version range"):
            mod.load_nuget_vulnerability_database(
                "https://nuget.test/v3/index.json",
                fetch_json=bad_range_fetcher,
            )

    def test_missing_or_malformed_bundled_deps_fail_closed(self) -> None:
        # Missing tools/ dir
        (self.packages_dir / "docfx" / "2.81.0").mkdir(parents=True)
        _write_fake_tool_cache(self.packages_dir, "dotnet-stryker", "5.1.0", "net10.0", {})
        fetcher = _make_fake_fetcher({})
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "missing 'tools/'"):
            mod.audit_manifest(
                self.manifest,
                service_index_url="https://nuget.test/v3/index.json",
                global_packages_dir=self.packages_dir,
                target_tfm_major=11,
                fetch_json=fetcher,
            )

        # Malformed deps.json
        deps_dir = self.packages_dir / "docfx" / "2.81.0" / "tools" / "net11.0" / "any"
        deps_dir.mkdir(parents=True)
        (deps_dir / "docfx.deps.json").write_text("{broken", encoding="utf-8")
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Failed to parse bundled deps manifest"):
            mod.audit_manifest(
                self.manifest,
                service_index_url="https://nuget.test/v3/index.json",
                global_packages_dir=self.packages_dir,
                target_tfm_major=11,
                fetch_json=fetcher,
            )

        # Malformed library key with empty package ID
        (deps_dir / "docfx.deps.json").write_text(
            json.dumps({"libraries": {"/1.0.0": {"type": "package"}}}),
            encoding="utf-8",
        )
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Malformed package ID in library key"):
            mod.audit_manifest(
                self.manifest,
                service_index_url="https://nuget.test/v3/index.json",
                global_packages_dir=self.packages_dir,
                target_tfm_major=11,
                fetch_json=fetcher,
            )

    def test_https_redirect_downgrade_and_bounded_gzip_fail_closed(self) -> None:
        handler = mod._HttpsOnlyRedirectHandler()
        request = urllib.request.Request("https://api.nuget.org/v3/index.json")
        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "NuGet redirect target must use HTTPS"):
            handler.redirect_request(
                request,
                None,
                302,
                "Found",
                {},
                "http://insecure.example/index.json",
            )

        with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "Invalid gzip payload"):
            mod._decompress_bounded_gzip(b"\x1f\x8bnot-actually-gzip", "https://nuget.test/base.json")

        compressed = gzip.compress(b"A" * 1024)
        with mock.patch.object(mod, "MAX_RESPONSE_BYTES", 128):
            with self.assertRaisesRegex(mod.DotnetToolsSecurityError, "exceeded 128 byte limit"):
                mod._decompress_bounded_gzip(compressed, "https://nuget.test/base.json")


class CliIntegrationTests(unittest.TestCase):
    def test_cli_manifest_only_passes_for_repo_manifest_in_text_and_json(self) -> None:
        text_run = subprocess.run(
            ["python3", str(SCRIPT), "--manifest", str(REPO_MANIFEST), "--manifest-only"],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(text_run.returncode, 0, text_run.stderr)
        self.assertIn("PASSED", text_run.stdout)
        self.assertIn("docfx@", text_run.stdout)

        json_run = subprocess.run(
            ["python3", str(SCRIPT), "--manifest", str(REPO_MANIFEST), "--manifest-only", "--format", "json"],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(json_run.returncode, 0, json_run.stderr)
        payload = json.loads(json_run.stdout)
        self.assertEqual(payload["status"], "passed")
        self.assertFalse(payload["audit_performed"])
        self.assertGreaterEqual(payload["audited_tool_count"], 3)

    def test_cli_fails_closed_on_invalid_manifest_in_json_and_text(self) -> None:
        with tempfile.TemporaryDirectory() as td:
            bad_manifest = Path(td) / "dotnet-tools.json"
            bad_manifest.write_text(
                json.dumps(
                    {
                        "version": 1,
                        "isRoot": True,
                        "tools": {
                            "docfx": {
                                "version": "2.*",
                                "commands": ["docfx"],
                                "rollForward": True,
                            }
                        },
                    }
                ),
                encoding="utf-8",
            )
            run_json = subprocess.run(
                ["python3", str(SCRIPT), "--manifest", str(bad_manifest), "--manifest-only", "--format", "json"],
                cwd=ROOT,
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(run_json.returncode, 1)
            payload = json.loads(run_json.stdout)
            self.assertEqual(payload["status"], "failed")
            self.assertTrue(payload["diagnostics"])

    def test_cli_rejects_mutually_exclusive_audit_and_manifest_only(self) -> None:
        run = subprocess.run(
            ["python3", str(SCRIPT), "--audit", "--manifest-only"],
            cwd=ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertNotEqual(run.returncode, 0)


if __name__ == "__main__":
    unittest.main()
