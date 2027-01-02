#!/usr/bin/env python3
"""Focused tests for the live release packer and compatibility lifecycle policy."""

from __future__ import annotations

import contextlib
import importlib.util
import io
import json
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
import zipfile
from collections.abc import Iterator
from unittest import mock


ROOT = pathlib.Path(__file__).resolve().parents[2]
SCRIPT = ROOT / "scripts" / "pack-release-packages.py"
RETIRED_SCRIPT = ROOT / "eng" / "pack_release_packages.py"
sys.path.insert(0, str(ROOT / "eng"))

import release_compatibility  # noqa: E402
from release_compatibility import (  # noqa: E402
    PUBLISHED_BASELINE_VERSION,
    ReleaseCompatibilityError,
    validate_release_policy,
    xml_values,
)


VALIDATION_PROPERTY = "-p:EnableFrontComposerPackageValidation=true"
BASELINE_PROPERTY = f"-p:FrontComposerPackageValidationBaselineVersion={PUBLISHED_BASELINE_VERSION}"
SKIP_BASELINE_PROPERTY = "-p:FrontComposerPackageValidationSkipBaseline=false"
VERSION = "4.3.0-review.compat"
# The fixture ledger plans v4.3, so its checked-in baseline must sit on the preceding v4.2
# line. The real repository plans a different line; its baseline is asserted separately.
FIXTURE_BASELINE = "4.2.0"
MAJOR_VERSION = "5.0.0-review.compat"
MAJOR_LINE = "v5.0"
MAJOR_EXPIRY = "v5.1"
# Synthetic fixtures remain on the published baseline's hotfix line. Real-tree checks
# use the explicitly planned major release so a stale currentRelease fails closed.
CHECKED_IN_RELEASE_VERSION = "6.4.0"
_BASELINE_MAJOR, _BASELINE_MINOR, _BASELINE_PATCH = PUBLISHED_BASELINE_VERSION.split(".")
HOTFIX_VERSION = f"{_BASELINE_MAJOR}.{_BASELINE_MINOR}.{int(_BASELINE_PATCH) + 1}"
PRODUCTION_VERSION = f"{HOTFIX_VERSION}-review.compat"
EXPIRED_PKV006 = {
    "package": "Hexalith.FrontComposer.Shell",
    "tfm": "net10.0",
    "oldSignature": "net10.0",
    "newState": "net11.0 required; net10.0 runtime target removed",
    "apiCompatDiagnosticId": "PKV006",
    "targetRelease": "v6.0",
    "reviewerRationale": "Fixture for the expired v6.0 PKV006 shape.",
    "ownerStory": "net11-major-release-compatibility-2026-11-14",
    "expiresAfter": "v6.1",
    "reason": "intentional-major-break",
}
EXPIRED_CP0008 = {
    "package": "Hexalith.FrontComposer.Contracts",
    "tfm": "net10.0",
    "oldSignature": "T:Hexalith.FrontComposer.Contracts.Attributes.BadgeSlot",
    "newState": "netstandard2.0 enum metadata lacks inherited System.ISpanFormattable; net11.0 retains it",
    "apiCompatDiagnosticId": "CP0008",
    "targetRelease": "v6.0",
    "reviewerRationale": "Fixture for the expired v6.0 CP0008 shape.",
    "ownerStory": "net11-major-release-compatibility-2026-11-14",
    "expiresAfter": "v6.1",
    "reason": "intentional-major-break",
    "comparisonTfm": "netstandard2.0",
}
EXPIRED_PKV006_XML = """<?xml version="1.0" encoding="utf-8"?>
<Suppressions>
  <Suppression>
    <DiagnosticId>PKV006</DiagnosticId>
    <Target>net10.0</Target>
  </Suppression>
</Suppressions>
"""
EXPIRED_CP0008_XML = """<?xml version="1.0" encoding="utf-8"?>
<Suppressions>
  <Suppression>
    <DiagnosticId>CP0008</DiagnosticId>
    <Target>T:Hexalith.FrontComposer.Contracts.Attributes.BadgeSlot</Target>
    <Left>lib/net10.0/Hexalith.FrontComposer.Contracts.dll</Left>
    <Right>lib/netstandard2.0/Hexalith.FrontComposer.Contracts.dll</Right>
    <IsBaselineSuppression>true</IsBaselineSuppression>
  </Suppression>
</Suppressions>
"""


class PackReleasePackagesTests(unittest.TestCase):
    _runtime_fixture_tmp: tempfile.TemporaryDirectory[str] | None = None
    _runtime_fixture_work: pathlib.Path | None = None
    _runtime_fixture_snapshot: pathlib.Path | None = None
    _runtime_fixture_original: str = (
        "namespace Example; public class RetainedApi { public void Stable(int originalName) {} }"
        " public class UnrelatedRemovedApi {}"
    )

    @classmethod
    def tearDownClass(cls) -> None:
        if cls._runtime_fixture_tmp is not None:
            cls._runtime_fixture_tmp.cleanup()
            cls._runtime_fixture_tmp = None
            cls._runtime_fixture_work = None
            cls._runtime_fixture_snapshot = None

    def _ensure_runtime_pack_template(self) -> tuple[pathlib.Path, pathlib.Path, pathlib.Path, list[str], str]:
        cls = type(self)
        original = cls._runtime_fixture_original
        if cls._runtime_fixture_work is None:
            cls._runtime_fixture_tmp = tempfile.TemporaryDirectory(prefix="fc-runtime-pack-fixture-")
            base = pathlib.Path(cls._runtime_fixture_tmp.name)
            work = base / "work"
            snapshot = base / "snapshot"
            baseline = work / "baseline"
            candidate = work / "candidate"
            baseline.mkdir(parents=True)
            candidate.mkdir(parents=True)
            baseline_package = work / "baseline-packages" / "Hexalith.FrontComposer.Mcp.6.0.1.nupkg"
            for location in (baseline, candidate):
                project = f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <PackageId>Hexalith.FrontComposer.Mcp</PackageId>
    <AssemblyName>Hexalith.FrontComposer.Mcp</AssemblyName>
    <IsPackable>true</IsPackable>
  </PropertyGroup>
  <Import Project="{ROOT / 'Directory.Build.targets'}" />
</Project>
"""
                (location / "Runtime.csproj").write_text(project)
                (location / "Api.cs").write_text(original)
            (candidate / "CompatibilitySuppressions.xml").write_bytes(
                (ROOT / "src/Hexalith.FrontComposer.Mcp/CompatibilitySuppressions.xml").read_bytes()
            )
            result = subprocess.run([
                "dotnet", "pack", str(baseline / "Runtime.csproj"), "-c", "Release",
                "-o", str(baseline_package.parent), "-p:Version=6.0.1",
            ], capture_output=True, text=True, timeout=90)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            command = [
                "dotnet", "pack", str(candidate / "Runtime.csproj"), "-c", "Release",
                "-o", str(work / "candidate-packages"), "-p:Version=6.1.0",
                "-p:EnableFrontComposerPackageValidation=true",
                f"-p:PackageValidationBaselinePath={baseline_package}",
            ]
            result = subprocess.run(command, capture_output=True, text=True, timeout=90)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            self.assertIn("public runtime API: published net11.0 to candidate net11.0", result.stdout)
            shutil.copytree(work, snapshot)
            cls._runtime_fixture_work = work
            cls._runtime_fixture_snapshot = snapshot

        assert cls._runtime_fixture_work is not None and cls._runtime_fixture_snapshot is not None
        work = cls._runtime_fixture_work
        baseline_package = work / "baseline-packages" / "Hexalith.FrontComposer.Mcp.6.0.1.nupkg"
        command = [
            "dotnet", "pack", str(work / "candidate" / "Runtime.csproj"), "-c", "Release", "--no-restore",
            "-o", str(work / "candidate-packages"), "-p:Version=6.1.0",
            "-p:EnableFrontComposerPackageValidation=true",
            f"-p:PackageValidationBaselinePath={baseline_package}",
        ]
        return work, cls._runtime_fixture_snapshot, baseline_package, command, original

    def run_plan(self, version: str, *, release_policy: bool) -> subprocess.CompletedProcess[str]:
        command = [sys.executable, str(SCRIPT), str(ROOT / "unused-plan-output"), version]
        if release_policy:
            command.append("--release-policy")
        command.append("--plan")
        return subprocess.run(command, cwd=ROOT, check=False, capture_output=True, text=True)

    def test_production_plan_rechecks_policy_and_validates_every_live_pack(self) -> None:
        # Driven against an inventory-shaped fixture repository rather than the working tree: the
        # pack-time rule ties the baseline to the candidate's own release line, so a checked-in
        # ledger that has not yet advanced to the next line would make this assertion transient.
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}",
                baseline=PUBLISHED_BASELINE_VERSION,
            )
            solution = root / "Hexalith.FrontComposer.slnx"
            solution.write_text("<Solution />", encoding="utf-8")
            argv = [
                str(SCRIPT),
                str(root / "nupkgs"),
                PRODUCTION_VERSION,
                "--release-policy",
                "--plan",
            ]
            stdout = io.StringIO()
            with mock.patch.object(module, "REPO_ROOT", root), \
                    mock.patch.object(module, "INVENTORY_PATH", root / "eng" / "release-package-inventory.json"), \
                    mock.patch.object(module, "SOLUTION_PATH", solution), \
                    mock.patch.object(sys, "argv", argv), \
                    contextlib.redirect_stdout(stdout):
                self.assertEqual(0, module.main())
            payload = json.loads(stdout.getvalue())
            solution_path = str(solution)

        self.assertTrue(payload["releasePolicy"])
        self.assertEqual(f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}", payload["releaseLine"])
        restore = payload["restoreCommand"]
        self.assertEqual(["dotnet", "restore"], restore[:2])
        self.assertEqual(solution_path, restore[2])
        self.assertIn("-p:Configuration=Release", restore)
        # Pin the baseline-resolving properties on the restore itself. Asserting them only
        # through a positional slice goes vacuously green if release_properties(version) is
        # ever dropped from restore_command, which is the cold-cache regression this guards.
        restore_properties = release_compatibility.release_properties(PRODUCTION_VERSION)
        self.assertIn(f"-p:Version={PRODUCTION_VERSION}", restore)
        self.assertIn(f"-p:PackageVersion={PRODUCTION_VERSION}", restore)
        self.assertIn("-p:ContinuousIntegrationBuild=true", restore)
        self.assertIn(VALIDATION_PROPERTY, restore)
        self.assertIn(BASELINE_PROPERTY, restore)
        self.assertIn(SKIP_BASELINE_PROPERTY, restore)
        self.assertEqual(8, len(payload["commands"]))
        for command in payload["commands"]:
            self.assertEqual(["dotnet", "pack"], command[:2])
            self.assertIn("--no-build", command)
            self.assertIn(f"-p:Version={PRODUCTION_VERSION}", command)
            self.assertIn(f"-p:PackageVersion={PRODUCTION_VERSION}", command)
            self.assertIn("-p:ContinuousIntegrationBuild=true", command)
            self.assertIn(VALIDATION_PROPERTY, command)
            self.assertIn(BASELINE_PROPERTY, command)
            self.assertIn(SKIP_BASELINE_PROPERTY, command)
            for property_value in restore_properties:
                self.assertIn(property_value, command)

    def test_real_script_packs_the_checked_in_release_line_under_release_policy(self) -> None:
        # The production plan test runs against a synthetic fixture, so this is the only guard
        # that the REAL script exits 0 with --release-policy against the REAL tree. A tree that
        # cannot pack any version -- the pass-1 regression -- fails here.
        result = self.run_plan(CHECKED_IN_RELEASE_VERSION, release_policy=True)

        self.assertEqual(0, result.returncode, result.stderr)
        payload = json.loads(result.stdout)
        self.assertTrue(payload["releasePolicy"])
        self.assertEqual("v6.4", payload["releaseLine"])
        self.assertEqual(8, len(payload["commands"]))

    def test_synthetic_ci_positional_contract_skips_only_release_line_matching(self) -> None:
        result = self.run_plan("0.0.0-ci-test", release_policy=False)

        self.assertEqual(0, result.returncode, result.stderr)
        payload = json.loads(result.stdout)
        self.assertFalse(payload["releasePolicy"])
        self.assertIsNone(payload["releaseLine"])
        self.assertEqual(8, len(payload["commands"]))
        for command in payload["commands"]:
            self.assertNotIn("--no-build", command)
            self.assertIn(f"-p:Version={PUBLISHED_BASELINE_VERSION}-ci", command)
            self.assertIn("-p:PackageVersion=0.0.0-ci-test", command)
            self.assertIn(VALIDATION_PROPERTY, command)
            self.assertIn(BASELINE_PROPERTY, command)
            self.assertIn(SKIP_BASELINE_PROPERTY, command)

    def test_flagless_pack_plan_rejects_a_minor_patch_with_a_previous_line_baseline(self) -> None:
        minor = int(_BASELINE_MINOR) + 1
        line = f"{_BASELINE_MAJOR}.{minor}"
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{line}",
                baseline=PUBLISHED_BASELINE_VERSION,
            )
            for relative in ("scripts/pack-release-packages.py", "eng/release_compatibility.py"):
                fixture_file = root / relative
                fixture_file.parent.mkdir(parents=True, exist_ok=True)
                fixture_file.write_bytes((ROOT / relative).read_bytes())
            output = root / "nupkgs"
            command = [sys.executable, str(root / "scripts/pack-release-packages.py"), str(output)]
            candidate = f"{line}.1"
            result = subprocess.run(
                [*command, candidate, "--plan"], cwd=root, check=False, capture_output=True, text=True,
            )
            self.assertNotEqual(0, result.returncode)
            self.assertIn(
                f"must be a stable v{line} release before patch 1 for --version '{candidate}'; "
                f"found '{PUBLISHED_BASELINE_VERSION}'",
                result.stderr,
            )
            self.assertEqual("", result.stdout)
            self.assertFalse(output.exists())

            synthetic = subprocess.run(
                [*command, "0.0.0-ci-test", "--plan"], cwd=root, check=False, capture_output=True, text=True,
            )
            self.assertEqual(0, synthetic.returncode, synthetic.stderr)
            self.assertFalse(json.loads(synthetic.stdout)["releasePolicy"])

    def test_candidate_semver_accepts_prerelease_and_optional_build_metadata(self) -> None:
        for version in ("4.3.0", "4.3.0-rc.1", "4.3.0-rc.1+build.7"):
            with self.subTest(version=version), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger())
                self.assertEqual("v4.3", validate_release_policy(root, version, **paths))

    def test_candidate_semver_rejects_incomplete_or_empty_identifiers(self) -> None:
        invalid = (
            "4.2",
            "v4.2.0",
            "4.2.0-",
            "4.2.0-alpha..1",
            "4.2.0+build..1",
            "4.2.0-01",
        )
        for version in invalid:
            with self.subTest(version=version), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger())
                with self.assertRaisesRegex(ReleaseCompatibilityError, "strict SemVer"):
                    validate_release_policy(root, version, **paths)

    def test_policy_rejects_duplicate_ledger_members_even_when_the_values_agree(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            row = self.suppression(MAJOR_LINE, MAJOR_EXPIRY)
            paths = self.write_policy_fixture(
                root, self.ledger(current_release=MAJOR_LINE, suppressions=[row]),
                mcp_xml=self.suppression_xml(row),
            )
            ledger = root / "compatibility-suppressions.json"
            valid = ledger.read_text(encoding="utf-8")
            self.assertEqual(MAJOR_LINE, validate_release_policy(root, MAJOR_VERSION, **paths))
            for member in (f'"currentRelease": "{MAJOR_LINE}"', '"ownerStory": "fixture-story"'):
                with self.subTest(member=member):
                    ledger.write_text(valid.replace(member, f"{member}, {member}"), encoding="utf-8")
                    with self.assertRaisesRegex(ReleaseCompatibilityError, "duplicate JSON member"):
                        validate_release_policy(root, MAJOR_VERSION, **paths)

    def test_policy_rejects_obsolete_baseline_prose_without_echoing_it(self) -> None:
        prose = "Untrusted fixture baseline explanation."
        for case, value in (("prose", prose), ("empty", ""), ("null", None)):
            with self.subTest(case=case), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                payload = self.ledger()
                paths = self.write_policy_fixture(root, payload)
                self.assertEqual("v4.3", validate_release_policy(root, VERSION, **paths))

                payload["baselinePolicy"] = value
                self.write_policy_fixture(root, payload)
                with self.assertRaisesRegex(ReleaseCompatibilityError, r"obsolete baselinePolicy member") as caught:
                    validate_release_policy(root, VERSION, **paths)
                self.assertNotIn(prose, str(caught.exception))

    def test_policy_withholds_duplicate_member_names_inside_obsolete_baseline_policy(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            sentinel = "untrusted fixture duplicate member"
            payload = self.ledger()
            paths = self.write_policy_fixture(root, payload)
            ledger = root / "compatibility-suppressions.json"
            ledger.write_text(
                json.dumps(payload)[:-1] + f', "baselinePolicy": {{"{sentinel}": 1, "{sentinel}": 2}}}}',
                encoding="utf-8",
            )
            with self.assertRaisesRegex(ReleaseCompatibilityError, r"duplicate JSON member") as caught:
                validate_release_policy(root, VERSION, **paths)
            self.assertNotIn(sentinel, str(caught.exception))

    def test_unsupported_ledger_schema_precedes_the_obsolete_baseline_policy_check(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            payload = {**self.ledger(), "schemaVersion": "1.0", "baselinePolicy": "legacy schema prose"}
            paths = self.write_policy_fixture(root, payload)
            with self.assertRaisesRegex(ReleaseCompatibilityError, r"schemaVersion must be 2\.0") as caught:
                validate_release_policy(root, VERSION, **paths)
            self.assertNotIn("baselinePolicy", str(caught.exception))

    def test_checked_in_policy_keeps_the_baseline_current_with_the_planned_release(self) -> None:
        # The checked-in baseline is no longer compared against a literal restated by this test.
        # The static repository rule fails closed as soon as the ledger's planned release line
        # moves past it, so this assertion cannot go green on a stale baseline.
        self.assertIsNone(
            validate_release_policy(ROOT, "0.0.0-ci-test", match_candidate_release=False)
        )
        for path in (
            ROOT / "Directory.Build.targets",
            ROOT / "src" / "Hexalith.FrontComposer.Contracts.UI"
            / "Hexalith.FrontComposer.Contracts.UI.csproj",
        ):
            with self.subTest(path=path.name):
                self.assertEqual(
                    [PUBLISHED_BASELINE_VERSION],
                    xml_values(path, "FrontComposerPackageValidationBaselineVersion"),
                )

    def test_checked_in_baseline_fails_closed_once_the_planned_release_advances(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            ledger = pathlib.Path(directory) / "compatibility-suppressions.json"
            ledger.write_text(
                json.dumps({
                    "schemaVersion": "2.0",
                    "currentRelease": "v9.9",
                    "suppressions": [],
                }),
                encoding="utf-8",
            )
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                rf"release line for currentRelease v9\.9; "
                rf"found '{re.escape(PUBLISHED_BASELINE_VERSION)}'",
            ):
                validate_release_policy(
                    ROOT,
                    "0.0.0-ci-test",
                    suppressions_path=ledger,
                    match_candidate_release=False,
                )

    def test_published_baseline_cli_returns_single_source_and_fails_closed_when_malformed(self) -> None:
        policy_script = ROOT / "eng" / "release_compatibility.py"
        live = subprocess.run(
            [sys.executable, str(policy_script), "published-baseline"],
            cwd=ROOT,
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(0, live.returncode, live.stderr)
        self.assertEqual(f"{PUBLISHED_BASELINE_VERSION}\n", live.stdout)

        source = policy_script.read_text(encoding="utf-8")
        with tempfile.TemporaryDirectory() as directory:
            temp_script = pathlib.Path(directory) / "release_compatibility.py"
            mutated = re.sub(
                r'(?m)^PUBLISHED_BASELINE_VERSION\s*=\s*"[^"]+"',
                'PUBLISHED_BASELINE_VERSION = "7.2.0"',
                source,
            )
            self.assertNotEqual(source, mutated)
            temp_script.write_text(mutated, encoding="utf-8")
            updated = subprocess.run(
                [sys.executable, str(temp_script), "published-baseline"],
                cwd=directory,
                check=False,
                capture_output=True,
                text=True,
            )
            self.assertEqual(0, updated.returncode, updated.stderr)
            self.assertEqual("7.2.0\n", updated.stdout)

            malformed = re.sub(
                r'(?m)^PUBLISHED_BASELINE_VERSION\s*=\s*"[^"]+"',
                'PUBLISHED_BASELINE_VERSION = "not-a-semver"',
                source,
            )
            temp_script.write_text(malformed, encoding="utf-8")
            rejected = subprocess.run(
                [sys.executable, str(temp_script), "published-baseline"],
                cwd=directory,
                check=False,
                capture_output=True,
                text=True,
            )
            self.assertNotEqual(0, rejected.returncode)
            self.assertEqual("", rejected.stdout)

    def test_policy_rejects_wrong_current_release(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, self.ledger(current_release="v9.9"))
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"release line v4\.3 does not match currentRelease v9\.9",
            ):
                validate_release_policy(root, VERSION, **paths)

    def test_lifecycle_fields_require_exact_vmajor_minor_tokens(self) -> None:
        payloads = (
            self.ledger(current_release="4.2"),
            self.ledger(suppressions=[self.suppression("v4.2.0", "v4.3")]),
        )
        for payload in payloads:
            with self.subTest(payload=payload), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, payload)
                with self.assertRaisesRegex(ReleaseCompatibilityError, "vMAJOR.MINOR"):
                    validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_pre_target_suppression(self) -> None:
        payload = self.ledger(suppressions=[self.suppression("v4.4", "v4.5")])
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, payload)
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"targetRelease v4\.4 is later than --version v4\.3",
            ):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_expiry_equal_to_target_release(self) -> None:
        suppression = self.suppression("v4.3", "v4.3")
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(
                root,
                self.ledger(suppressions=[suppression]),
                mcp_xml=self.suppression_xml(suppression),
            )
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"expiresAfter v4\.3 must be later than targetRelease v4\.3",
            ):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_expired_suppression(self) -> None:
        payload = self.ledger(suppressions=[self.suppression("v4.2", "v4.3")])
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, payload)
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"expiresAfter v4\.3 has been reached by --version v4\.3",
            ):
                validate_release_policy(root, VERSION, **paths)

    def test_synthetic_policy_checks_suppressions_against_checked_in_current_release(self) -> None:
        suppression = self.suppression(MAJOR_LINE, MAJOR_EXPIRY)
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(
                root,
                self.ledger(current_release=MAJOR_LINE, suppressions=[suppression]),
                mcp_xml=self.suppression_xml(suppression),
            )

            self.assertIsNone(validate_release_policy(
                root,
                "0.0.0-ci-test",
                match_candidate_release=False,
                **paths,
            ))

    def test_major_break_policy_rejects_non_major_comparisons_and_stale_targets(self) -> None:
        cases = (
            # A minor candidate cannot activate a new exception or retain an unexpired old one.
            ("5.1.0", "v5.1", "5.0.9", "v5.1"),
            ("5.1.0", "v5.1", "5.0.9", "v5.0"),
            # A hotfix on the opening line stops qualifying after the baseline advances.
            ("5.0.1", MAJOR_LINE, "5.0.0", MAJOR_LINE),
            # A genuine major move cannot borrow an exception approved for an earlier major.
            ("5.0.0", MAJOR_LINE, "4.9.9", "v4.0"),
            # The first release is not a transition from a previous major.
            ("0.0.1", "v0.0", "0.0.0", "v0.0"),
        )
        for version, current, baseline, target in cases:
            for match_candidate in (True, False):
                with self.subTest(version=version, target=target, match_candidate=match_candidate), \
                        tempfile.TemporaryDirectory() as directory:
                    root = pathlib.Path(directory)
                    row = self.suppression(target, "v5.2")
                    paths = self.write_policy_fixture(
                        root,
                        self.ledger(current_release=current, suppressions=[row]),
                        baseline=baseline,
                        mcp_xml=self.suppression_xml(row),
                    )
                    with self.assertRaisesRegex(ReleaseCompatibilityError, "next major-opening release line"):
                        validate_release_policy(
                            root, version if match_candidate else "0.0.0-ci-test",
                            match_candidate_release=match_candidate, **paths,
                        )

    def test_policy_rejects_unsupported_schema(self) -> None:
        payload = self.ledger()
        payload["schemaVersion"] = "9.0"
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, payload)
            with self.assertRaisesRegex(ReleaseCompatibilityError, "schemaVersion must be 2.0"):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_a_baseline_more_than_one_line_behind(self) -> None:
        # Two or more lines back fails closed and the diagnostic names the found value and the
        # accepted range.
        for baseline in ("4.0.0", "4.1.1", "3.9.0"):
            with self.subTest(baseline=baseline), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(), baseline=baseline)
                with self.assertRaisesRegex(
                    ReleaseCompatibilityError,
                    r"must be on the v4\.2 or v4\.3 release line for --version v4\.3; "
                    rf"found '{re.escape(baseline)}'",
                ):
                    validate_release_policy(root, VERSION, **paths)

    def test_policy_accepts_the_candidate_line_or_the_one_before_it(self) -> None:
        # A patch-zero candidate still uses the line-based policy.
        for baseline in ("4.2.0", "4.2.7", "4.3.0", "4.3.9"):
            with self.subTest(baseline=baseline), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(), baseline=baseline)
                self.assertEqual("v4.3", validate_release_policy(root, VERSION, **paths))

    def test_minor_line_patch_rejects_a_previous_line_or_nonpreceding_stable_baseline(self) -> None:
        for baseline, candidate in (
            ("4.2.7", "4.3.1"),
            ("4.2.7", "4.3.1-rc.1"),
            ("4.3.0-rc.1", "4.3.1"),
            ("4.3.1", "4.3.1"),
            ("4.3.2", "4.3.1"),
        ):
            with self.subTest(baseline=baseline, candidate=candidate), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(), baseline=baseline)
                with self.assertRaisesRegex(
                    ReleaseCompatibilityError,
                    rf"must be a stable v4\.3 release before patch 1 for --version '{re.escape(candidate)}'; "
                    rf"found '{re.escape(baseline)}'",
                ):
                    validate_release_policy(root, candidate, **paths)

    def test_minor_line_patch_accepts_an_earlier_stable_baseline(self) -> None:
        for baseline, candidate in (
            ("4.3.0", "4.3.1"),
            ("4.3.2", "4.3.10"),
            ("4.3.0", "4.3.1-rc.1+build.7"),
            ("4.3.2", f"4.3.{'1' * 4301}"),
        ):
            with self.subTest(baseline=baseline, candidate=candidate), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(), baseline=baseline)
                self.assertEqual("v4.3", validate_release_policy(root, candidate, **paths))

    def test_policy_accepts_the_opening_candidate_against_the_checked_in_tree(self) -> None:
        # The checked-in baseline remains valid for the planned opening release.
        self.assertEqual("v6.4", validate_release_policy(ROOT, "6.4.0"))

    def test_major_bump_accepts_any_minor_of_the_previous_major(self) -> None:
        # Documented limitation of `is_preceding_release_line`: the previous major's last minor
        # cannot be derived from the candidate version and the ledger records no published
        # history, so `5.0.0` is accepted against a stale `4.0.x`. Major-bump baselines stay a
        # reviewed step. Anything two majors back still fails closed.
        for baseline, accepted in (("5.0.0", True), ("4.0.0", True), ("4.9.3", True), ("3.9.0", False)):
            with self.subTest(baseline=baseline), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(
                    root,
                    self.ledger(current_release="v5.0"),
                    baseline=baseline,
                )
                if accepted:
                    self.assertEqual("v5.0", validate_release_policy(root, "5.0.0", **paths))
                else:
                    with self.assertRaisesRegex(
                        ReleaseCompatibilityError,
                        r"must be on the v4\.x or v5\.0 release line",
                    ):
                        validate_release_policy(root, "5.0.0", **paths)

    def test_zero_release_line_has_no_preceding_line(self) -> None:
        # v0.0 is the one line with no predecessor: the same-line case still passes, and any other
        # baseline fails with the explicit "no preceding published release line" diagnostic.
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(
                root,
                self.ledger(current_release="v0.0"),
                baseline="0.0.4",
            )
            self.assertEqual("v0.0", validate_release_policy(root, "0.0.9", **paths))

        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(
                root,
                self.ledger(current_release="v0.0"),
                baseline="1.0.0",
            )
            # v0.0 has no preceding line, so the accepted range is just v0.0 -- but the
            # diagnostic must still name both the found and the accepted baseline.
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"must be on the v0\.0 release line for --version v0\.0; found '1\.0\.0'",
            ):
                validate_release_policy(root, "0.0.9", **paths)

    def test_static_policy_rejects_a_baseline_that_lags_current_release(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, self.ledger(), baseline="4.1.1")
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"must be on the v4\.2 or v4\.3 release line for currentRelease v4\.3; "
                r"found '4\.1\.1'",
            ):
                validate_release_policy(
                    root,
                    "0.0.0-ci-test",
                    match_candidate_release=False,
                    **paths,
                )

    def test_static_policy_accepts_the_planned_or_preceding_release_line(self) -> None:
        for baseline in ("4.2.0", "4.3.9"):
            with self.subTest(baseline=baseline), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(), baseline=baseline)
                self.assertIsNone(validate_release_policy(
                    root,
                    "0.0.0-ci-test",
                    match_candidate_release=False,
                    **paths,
                ))

    def test_unmatched_patch_enforces_candidate_and_planned_baseline_rules(self) -> None:
        for planned, accepted in (("v4.4", True), ("v4.5", False)):
            with self.subTest(planned=planned), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(current_release=planned), baseline="4.3.0")
                if accepted:
                    self.assertIsNone(validate_release_policy(root, "4.3.1", match_candidate_release=False, **paths))
                else:
                    with self.assertRaisesRegex(ReleaseCompatibilityError, "currentRelease v4.5"):
                        validate_release_policy(root, "4.3.1", match_candidate_release=False, **paths)

    def test_policy_rejects_baseline_sites_that_disagree(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, self.ledger(), override_baseline="4.2.7")
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                "package-validation baseline sites disagree",
            ):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_a_pack_property_that_drifts_from_the_checked_in_baseline(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, self.ledger())
            paths["published_baseline"] = "4.2.9"
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"'4\.2\.0' must equal the published baseline '4\.2\.9'",
            ):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_enumerates_suppression_sites_from_the_release_inventory(self) -> None:
        # Closes the 3-of-8 blind spot: an unreviewed suppression file under any packable project
        # is compared against the ledger, not ignored because it is outside a hardcoded tuple.
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}",
                baseline=PUBLISHED_BASELINE_VERSION,
            )
            (root / "src" / "Package3" / "CompatibilitySuppressions.xml").write_text(
                """<?xml version="1.0" encoding="utf-8"?>
<Suppressions>
  <Suppression>
    <DiagnosticId>CP0001</DiagnosticId>
    <Target>T:Acme.UnreviewedRemoval</Target>
    <Left>lib/net10.0/Package.3.dll</Left>
    <Right>lib/net10.0/Package.3.dll</Right>
    <IsBaselineSuppression>true</IsBaselineSuppression>
  </Suppression>
</Suppressions>
""",
                encoding="utf-8",
            )
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                r"stale XML rows=.*Acme\.UnreviewedRemoval",
            ):
                validate_release_policy(root, PRODUCTION_VERSION)

    def test_policy_rejects_a_deleted_reviewed_suppression_file(self) -> None:
        # A packable project that never carried a suppression file contributes no rows, but a
        # reviewed site the inventory flags must fail closed when its file is deleted.
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}",
                baseline=PUBLISHED_BASELINE_VERSION,
                reviewed_suppression_packages=("Package.3",),
            )
            reviewed = root / "src" / "Package3" / "CompatibilitySuppressions.xml"
            reviewed.write_text("<Suppressions />\n", encoding="utf-8")
            self.assertEqual(f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}", validate_release_policy(root, PRODUCTION_VERSION))

            reviewed.unlink()
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                "required compatibility policy XML file is missing",
            ):
                validate_release_policy(root, PRODUCTION_VERSION)

    def test_policy_rejects_a_deleted_reviewed_baseline_override(self) -> None:
        # A packable project flagged `baseline_override` must keep its pin: dropping it used to
        # fall through to the shared default and pass, hiding the removal of a reviewed site.
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}",
                baseline=PUBLISHED_BASELINE_VERSION,
                required_baseline_packages=("Package.5",),
            )
            override = root / "src" / "Package5" / "Package5.csproj"
            override.write_text(
                "<Project><PropertyGroup><FrontComposerPackageValidationBaselineVersion>"
                f"{PUBLISHED_BASELINE_VERSION}</FrontComposerPackageValidationBaselineVersion>"
                "</PropertyGroup></Project>",
                encoding="utf-8",
            )
            self.assertEqual(f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}", validate_release_policy(root, PRODUCTION_VERSION))

            override.write_text("<Project />", encoding="utf-8")
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                "required FrontComposerPackageValidationBaselineVersion declaration is missing",
            ):
                validate_release_policy(root, PRODUCTION_VERSION)

    def test_checked_in_contracts_ui_baseline_override_is_required(self) -> None:
        self.assertIn(
            ROOT / "src" / "Hexalith.FrontComposer.Contracts.UI"
            / "Hexalith.FrontComposer.Contracts.UI.csproj",
            release_compatibility.inventory_required_baseline_paths(ROOT),
        )

    def test_inventory_flags_must_be_json_booleans(self) -> None:
        for flag in ("compatibility_suppressions", "baseline_override", "pack_as_tool"):
            with self.subTest(flag=flag), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                rows = self.inventory_rows(root)
                rows[0][flag] = "true"
                inventory = root / "inventory.json"
                inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
                with self.assertRaisesRegex(
                    ReleaseCompatibilityError,
                    rf"{flag} must be the JSON boolean true when present",
                ):
                    release_compatibility.packable_packages(root, inventory)

    def test_pack_as_tool_row_must_document_its_reason(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            rows = self.inventory_rows(root)
            rows[0]["pack_as_tool"] = True
            inventory = root / "inventory.json"
            inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                "must document pack_as_tool_reason",
            ):
                release_compatibility.packable_packages(root, inventory)

    def test_checked_in_reviewed_suppression_files_are_required(self) -> None:
        self.assertEqual(
            {
                "Hexalith.FrontComposer.Contracts",
                "Hexalith.FrontComposer.Contracts.UI",
                "Hexalith.FrontComposer.Mcp",
                "Hexalith.FrontComposer.Shell",
                "Hexalith.FrontComposer.Testing",
            },
            release_compatibility.inventory_required_suppression_files(ROOT),
        )

    def test_packable_library_projects_exclude_the_pack_as_tool_row(self) -> None:
        # Quality Gate 4 packs exactly these; the CLI is excluded because the SDK disables
        # package validation for a PackAsTool layout.
        libraries = release_compatibility.packable_library_projects(ROOT)
        self.assertEqual(7, len(libraries))
        self.assertEqual(8, len(release_compatibility.packable_projects(ROOT)))
        self.assertNotIn(
            "Hexalith.FrontComposer.Cli.csproj",
            {path.name for path in libraries},
        )

    def test_policy_rejects_suppression_files_outside_the_packable_inventory(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}",
                baseline=PUBLISHED_BASELINE_VERSION,
            )
            stray = root / "src" / "NotPackable" / "CompatibilitySuppressions.xml"
            stray.parent.mkdir(parents=True, exist_ok=True)
            stray.write_text("<Suppressions />\n", encoding="utf-8")
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                "outside the packable release inventory",
            ):
                validate_release_policy(root, PRODUCTION_VERSION)

    def test_policy_enumerates_baseline_overrides_from_the_release_inventory(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            self.write_repository_fixture(
                root,
                current_release=f"v{_BASELINE_MAJOR}.{_BASELINE_MINOR}",
                baseline=PUBLISHED_BASELINE_VERSION,
            )
            (root / "src" / "Package5" / "Package5.csproj").write_text(
                "<Project><PropertyGroup><FrontComposerPackageValidationBaselineVersion>4.1.1"
                "</FrontComposerPackageValidationBaselineVersion></PropertyGroup></Project>",
                encoding="utf-8",
            )
            with self.assertRaisesRegex(
                ReleaseCompatibilityError,
                "package-validation baseline sites disagree",
            ):
                validate_release_policy(root, PRODUCTION_VERSION)

    def test_policy_rejects_stale_mcp_xml_after_ledger_cleanup(self) -> None:
        stale = self.suppression("v4.3", "v4.4")
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, self.ledger(), mcp_xml=self.suppression_xml(stale))
            with self.assertRaisesRegex(ReleaseCompatibilityError, r"stale XML rows=.*SkillBenchmarkPrompt"):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_accepts_exact_non_empty_ledger_xml_parity(self) -> None:
        suppression = self.suppression(MAJOR_LINE, MAJOR_EXPIRY)
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(
                root,
                self.ledger(current_release=MAJOR_LINE, suppressions=[suppression]),
                mcp_xml=self.suppression_xml(suppression),
            )

            for version in (MAJOR_VERSION, "5.0.0", "5.0.1"):
                with self.subTest(version=version):
                    self.assertEqual(MAJOR_LINE, validate_release_policy(root, version, **paths))

    def test_policy_rejects_wildcard_signature_diagnostic_and_unapproved_reason(self) -> None:
        mutations = {
            "oldSignature": "T:Hexalith.FrontComposer.Mcp.*",
            "apiCompatDiagnosticId": "CP*",
            "reason": "temporary-exception",
        }
        for field, value in mutations.items():
            suppression = self.suppression("v4.3", "v4.4")
            suppression[field] = value
            with self.subTest(field=field), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger(suppressions=[suppression]))
                with self.assertRaises(ReleaseCompatibilityError):
                    validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_malformed_diagnostic_id(self) -> None:
        suppression = self.suppression("v4.3", "v4.4")
        suppression["apiCompatDiagnosticId"] = "CP12"
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(root, self.ledger(suppressions=[suppression]))
            with self.assertRaisesRegex(ReleaseCompatibilityError, "four digits"):
                validate_release_policy(root, VERSION, **paths)

    def test_policy_rejects_wrong_xml_root_and_unknown_or_duplicate_fields(self) -> None:
        exact = self.suppression(MAJOR_LINE, MAJOR_EXPIRY)
        valid = self.suppression_xml(exact)
        invalid_documents = {
            "root": valid.replace("<Suppressions>", "<Policy>").replace("</Suppressions>", "</Policy>"),
            "unknown": valid.replace("</Suppression>", "    <Comment>no</Comment>\n  </Suppression>"),
            "duplicate": valid.replace(
                "</Suppression>",
                "    <DiagnosticId>CP0001</DiagnosticId>\n  </Suppression>",
            ),
        }
        for failure, document in invalid_documents.items():
            with self.subTest(failure=failure), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(
                    root,
                    self.ledger(current_release=MAJOR_LINE, suppressions=[exact]),
                    mcp_xml=document,
                )
                with self.assertRaises(ReleaseCompatibilityError):
                    validate_release_policy(root, MAJOR_VERSION, **paths)

    def test_policy_rejects_xml_assembly_that_does_not_match_package_id(self) -> None:
        suppression = self.suppression(MAJOR_LINE, MAJOR_EXPIRY)
        document = self.suppression_xml(suppression).replace(
            "Hexalith.FrontComposer.Mcp.dll",
            "Hexalith.FrontComposer.Other.dll",
        )
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            paths = self.write_policy_fixture(
                root,
                self.ledger(current_release=MAJOR_LINE, suppressions=[suppression]),
                mcp_xml=document,
            )
            with self.assertRaisesRegex(ReleaseCompatibilityError, "assembly must be"):
                validate_release_policy(root, MAJOR_VERSION, **paths)

    @contextlib.contextmanager
    def runtime_pack_fixture(self) -> Iterator[tuple[pathlib.Path, pathlib.Path, list[str], str]]:
        """Build and successfully qualify the same-TFM net11.0 runtime comparison."""
        root, snapshot, baseline_package, command, original = self._ensure_runtime_pack_template()
        try:
            yield root, baseline_package, command, original
        finally:
            shutil.rmtree(root)
            shutil.copytree(snapshot, root)

    def test_net10_to_net11_runtime_pack_refuses_unrelated_api_removal(self) -> None:
        with self.runtime_pack_fixture() as (root, _, command, original):
            (root / "candidate/Api.cs").write_text(original.replace(" public class UnrelatedRemovedApi {}", ""))
            result = subprocess.run(command, capture_output=True, text=True, timeout=90)
            output = result.stdout + result.stderr
            self.assertNotEqual(0, result.returncode, output)
            self.assertIn("error CP0001", output)
            self.assertIn("Example.UnrelatedRemovedApi", output)
            self.assertNotIn("error PKV006", output)

    def test_runtime_comparison_honors_parameter_name_rule(self) -> None:
        with self.runtime_pack_fixture() as (root, _, command, original):
            (root / "candidate/Api.cs").write_text(original.replace("originalName", "renamed"))
            result = subprocess.run(command, capture_output=True, text=True, timeout=90)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            result = subprocess.run(
                command + ["-p:ApiCompatEnableRuleCannotChangeParameterName=true"],
                capture_output=True, text=True, timeout=90,
            )
            output = result.stdout + result.stderr
            self.assertNotEqual(0, result.returncode, output)
            self.assertRegex(output, r"error CP[0-9]{4}:")
            self.assertIn("originalName", output)
            self.assertIn("renamed", output)
            self.assertIn("Directory.Build.targets", output)

    def test_baseline_free_pack_does_not_require_a_baseline_archive(self) -> None:
        with self.runtime_pack_fixture() as (_, baseline_package, command, _):
            baseline_package.unlink()
            command = [argument for argument in command if not argument.startswith("-p:PackageValidationBaselinePath=")]
            command += [
                "-p:FrontComposerPackageValidationSkipBaseline=true",
                "-p:FrontComposerPackageValidationBaselineVersion=9999.0.0-missing",
            ]
            result = subprocess.run(command, capture_output=True, text=True, timeout=90)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            self.assertNotIn("public runtime API: published net11.0", result.stdout)

    def test_runtime_comparison_rejects_missing_assets_after_a_warm_success(self) -> None:
        for side, tfm in (("baseline", "net11.0"), ("candidate", "net11.0")):
            with self.subTest(side=side), self.runtime_pack_fixture() as (root, baseline_package, _, _):
                candidate = root / "candidate"
                assembly = "Hexalith.FrontComposer.Mcp.dll"
                extracted = list(candidate.rglob(f"frontcomposer-runtime-apicompat/{side}/lib/{tfm}/{assembly}"))
                self.assertEqual(1, len(extracted), "The successful qualification must warm this exact extraction site.")
                package = baseline_package if side == "baseline" else root / "candidate-packages/Hexalith.FrontComposer.Mcp.6.1.0.nupkg"
                replacement = package.with_suffix(".missing-asset")
                with zipfile.ZipFile(package) as source, zipfile.ZipFile(replacement, "w") as target:
                    for entry in source.infolist():
                        if entry.filename != f"lib/{tfm}/{assembly}":
                            target.writestr(entry, source.read(entry.filename))
                replacement.replace(package)
                # Invoke the real target on the already-packed bytes, avoiding a repack that
                # would restore the deliberately missing candidate asset before qualification.
                project = candidate / "Runtime.csproj"
                candidate_package = root / "candidate-packages/Hexalith.FrontComposer.Mcp.6.1.0.nupkg"
                project.write_text(project.read_text().replace(
                    "</Project>", f'<ItemGroup><NuGetPackOutput Include="{candidate_package}" /></ItemGroup></Project>',
                ))
                result = subprocess.run([
                    "dotnet", "msbuild", str(project), "-t:ValidateFrontComposerRuntimeApiCompatibility",
                    "-p:Configuration=Release", "-p:Version=6.1.0",
                    "-p:EnableFrontComposerPackageValidation=true",
                    f"-p:PackageValidationBaselinePath={baseline_package}",
                ], capture_output=True, text=True, timeout=90)
                output = result.stdout + result.stderr
                self.assertNotEqual(0, result.returncode, output)
                self.assertIn("Runtime API validation requires both the published", output)
                self.assertFalse(extracted[0].exists(), "A missing asset must not reuse its warm extracted DLL.")

    def test_framework_records_require_exact_approved_scope_and_lifecycle(self) -> None:
        live = json.loads((ROOT / "docs/diagnostics/compatibility-suppressions.json").read_text())
        self.assertEqual([], live["suppressions"])
        examples = [EXPIRED_PKV006, EXPIRED_CP0008]
        for example in examples:
            mutations = {
                "package": "Hexalith.FrontComposer.Unknown",
                "tfm": "net9.0",
                "oldSignature": "net9.0" if example["apiCompatDiagnosticId"] == "PKV006" else "T:Acme.OtherEnum",
                "newState": "removed",
                "apiCompatDiagnosticId": "PKV007",
                "targetRelease": "v5.0",
                "expiresAfter": "v6.2",
                "reason": "temporary-exception",
                "comparisonTfm": "net11.0",
            }
            for field, value in mutations.items():
                row = {**example, field: value}
                with self.subTest(diagnostic=example["apiCompatDiagnosticId"], field=field):
                    with self.assertRaises(ReleaseCompatibilityError):
                        release_compatibility._validate_rows(ROOT / "fixture.json", [row], (6, 0), "v6.0", (5, 0))
            with self.assertRaisesRegex(ReleaseCompatibilityError, "has been reached"):
                release_compatibility._validate_rows(ROOT / "fixture.json", [example], (6, 1), "v6.1", (5, 0))

    def test_framework_xml_requires_exact_sdk_shape(self) -> None:
        examples = {
            "Hexalith.FrontComposer.Mcp": EXPIRED_PKV006_XML,
            "Hexalith.FrontComposer.Contracts": EXPIRED_CP0008_XML,
        }
        for package, document in examples.items():
            mutations = {
                "framework": document.replace("net10.0", "net9.0"),
                "diagnostic": document.replace("PKV006", "PKV007").replace("CP0008", "CP0001"),
                "wildcard": document.replace("net10.0", "*"),
                "target": document.replace("</Target>", "?</Target>"),
            }
            if package.endswith(".Mcp"):
                mutations["baseline-attribute"] = document.replace(
                    "</Target>", "</Target><IsBaselineSuppression>true</IsBaselineSuppression>"
                )
                mutations["empty-left"] = document.replace("</Target>", "</Target><Left />")
            else:
                mutations["right-framework"] = document.replace("lib/netstandard2.0/", "lib/net11.0/")
                mutations["right-assembly"] = document.replace(
                    "<Right>lib/netstandard2.0/Hexalith.FrontComposer.Contracts.dll",
                    "<Right>lib/netstandard2.0/Other.dll",
                )
                mutations["non-baseline"] = document.replace(
                    "<IsBaselineSuppression>true", "<IsBaselineSuppression>false"
                )
            for mutation, invalid in mutations.items():
                with self.subTest(package=package, mutation=mutation), tempfile.TemporaryDirectory() as directory:
                    path = pathlib.Path(directory) / "CompatibilitySuppressions.xml"
                    path.write_text(invalid)
                    with self.assertRaises(ReleaseCompatibilityError):
                        release_compatibility._suppression_xml_rows({package: path}, {package})

    def test_framework_ledger_and_xml_cannot_diverge(self) -> None:
        for example, document in (
            (EXPIRED_PKV006, EXPIRED_PKV006_XML),
            (EXPIRED_CP0008, EXPIRED_CP0008_XML),
        ):
            diagnostic = example["apiCompatDiagnosticId"]
            package = example["package"]
            for missing in ("ledger", "xml", "comparison-tfm"):
                if missing == "comparison-tfm" and diagnostic == "PKV006":
                    continue
                with self.subTest(diagnostic=diagnostic, missing=missing), tempfile.TemporaryDirectory() as directory:
                    root = pathlib.Path(directory)
                    row = dict(example)
                    if missing == "comparison-tfm":
                        del row["comparisonTfm"]
                    payload = self.ledger(current_release="v6.0", suppressions=[] if missing == "ledger" else [row])
                    paths = self.write_policy_fixture(root, payload, baseline="5.0.0")
                    path = root / "Framework.CompatibilitySuppressions.xml"
                    path.write_text("<Suppressions />" if missing == "xml" else document)
                    paths["suppression_files"] = {package: path}
                    with self.assertRaisesRegex(ReleaseCompatibilityError, "ledger/XML mismatch"):
                        validate_release_policy(root, "6.0.0", **paths)

    def test_policy_wraps_xml_io_failure(self) -> None:
        for failure in (OSError("denied"), UnicodeError("invalid text")):
            with self.subTest(failure=type(failure).__name__), tempfile.TemporaryDirectory() as directory:
                root = pathlib.Path(directory)
                paths = self.write_policy_fixture(root, self.ledger())
                with mock.patch.object(release_compatibility.ET, "parse", side_effect=failure):
                    with self.assertRaisesRegex(
                        ReleaseCompatibilityError,
                        "cannot read compatibility policy XML",
                    ):
                        validate_release_policy(root, VERSION, **paths)

    def test_policy_failure_precedes_package_output_cleanup(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            output = pathlib.Path(directory)
            sentinel = output / "existing.nupkg"
            sentinel.write_bytes(b"do not delete")
            argv = [str(SCRIPT), str(output), VERSION, "--release-policy"]
            with mock.patch.object(
                module,
                "validate_release_policy",
                side_effect=ReleaseCompatibilityError("stale release policy"),
            ), mock.patch.object(sys, "argv", argv):
                with self.assertRaisesRegex(ReleaseCompatibilityError, "stale release policy"):
                    module.main()

            self.assertEqual(b"do not delete", sentinel.read_bytes())

    def test_synthetic_policy_failure_also_precedes_package_output_cleanup(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            output = pathlib.Path(directory)
            sentinel = output / "existing.nupkg"
            sentinel.write_bytes(b"do not delete")
            argv = [str(SCRIPT), str(output), "0.0.0-ci-test"]
            with mock.patch.object(
                module,
                "validate_release_policy",
                side_effect=ReleaseCompatibilityError("static policy mismatch"),
            ), mock.patch.object(sys, "argv", argv):
                with self.assertRaisesRegex(ReleaseCompatibilityError, "static policy mismatch"):
                    module.main()

            self.assertEqual(b"do not delete", sentinel.read_bytes())

    def test_inventory_failure_precedes_package_output_cleanup(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            inventory = root / "inventory.json"
            rows = self.inventory_rows(root)
            rows[0].pop("package_id")
            inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            output = root / "output"
            output.mkdir()
            sentinel = output / "existing.nupkg"
            sentinel.write_bytes(b"do not delete")
            argv = [str(SCRIPT), str(output), "0.0.0-ci-test"]
            with mock.patch.object(module, "INVENTORY_PATH", inventory), \
                    mock.patch.object(module, "REPO_ROOT", root), \
                    mock.patch.object(module, "validate_release_policy", return_value=None), \
                    mock.patch.object(sys, "argv", argv):
                with self.assertRaisesRegex(ValueError, "missing fields"):
                    module.main()

            self.assertEqual(b"do not delete", sentinel.read_bytes())

    def test_inventory_rejects_duplicate_ids_and_projects_outside_repo(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory) / "repo"
            root.mkdir()
            inventory = root / "inventory.json"
            rows = self.inventory_rows(root)
            inventory.write_text(json.dumps({"packages": rows[:-1]}), encoding="utf-8")
            with mock.patch.object(module, "INVENTORY_PATH", inventory), \
                    mock.patch.object(module, "REPO_ROOT", root):
                with self.assertRaisesRegex(ValueError, "expected exactly 8 packable packages"):
                    module.packable_projects()

            rows = self.inventory_rows(root)
            rows[1]["package_id"] = rows[0]["package_id"]
            inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            with mock.patch.object(module, "INVENTORY_PATH", inventory), \
                    mock.patch.object(module, "REPO_ROOT", root):
                with self.assertRaisesRegex(ValueError, "duplicate packable package_id"):
                    module.packable_projects()

            rows = self.inventory_rows(root)
            rows[1]["project"] = rows[0]["project"]
            inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            with mock.patch.object(module, "INVENTORY_PATH", inventory), \
                    mock.patch.object(module, "REPO_ROOT", root):
                with self.assertRaisesRegex(ValueError, "duplicate packable project"):
                    module.packable_projects()

            rows = self.inventory_rows(root)
            missing_project = root / str(rows[0]["project"])
            missing_project.unlink()
            inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            with mock.patch.object(module, "INVENTORY_PATH", inventory), \
                    mock.patch.object(module, "REPO_ROOT", root):
                with self.assertRaisesRegex(ValueError, "does not identify an existing .csproj"):
                    module.packable_projects()

            rows = self.inventory_rows(root)
            outside = root.parent / "outside.csproj"
            outside.write_text("<Project />", encoding="utf-8")
            rows[0]["project"] = str(outside)
            inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
            with mock.patch.object(module, "INVENTORY_PATH", inventory), \
                    mock.patch.object(module, "REPO_ROOT", root):
                with self.assertRaisesRegex(ValueError, "escapes the repository root"):
                    module.packable_projects()

    def test_restore_precedes_output_cleanup_and_every_pack(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            output = pathlib.Path(directory)
            sentinel = output / "existing.nupkg"
            sentinel.write_bytes(b"replace after restore")
            argv = [str(SCRIPT), str(output), "0.0.0-ci-test"]
            observed_commands: list[list[str]] = []
            observed_kwargs: list[dict[str, object]] = []

            def observe_run(command: list[str], **kwargs: object) -> mock.Mock:
                if not observed_commands:
                    self.assertEqual(b"replace after restore", sentinel.read_bytes())
                else:
                    self.assertFalse(sentinel.exists())
                    package_id = pathlib.Path(command[2]).stem
                    for suffix in ("nupkg", "snupkg"):
                        (output / f"{package_id}.0.0.0-ci-test.{suffix}").touch()
                observed_commands.append(command)
                observed_kwargs.append(kwargs)
                return mock.Mock(returncode=0)

            with mock.patch.object(module.subprocess, "run", side_effect=observe_run), \
                    mock.patch.object(sys, "argv", argv):
                self.assertEqual(0, module.main())

            # The executed restore must be the same command the --plan contract advertises.
            self.assertEqual(module.restore_command("0.0.0-ci-test"), observed_commands[0])
            # check=True is what aborts a cold-cache restore failure before output cleanup;
            # cwd=REPO_ROOT is what makes the solution path and NuGet.config resolve.
            self.assertIs(True, observed_kwargs[0]["check"])
            self.assertEqual(module.REPO_ROOT, observed_kwargs[0]["cwd"])
            self.assertEqual(9, len(observed_commands))
            for command in observed_commands[1:]:
                self.assertEqual(["dotnet", "pack"], command[:2])
            self.assertFalse(sentinel.exists())

    def test_successful_pack_commands_must_produce_exact_root_package_and_symbol_inventory(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            output = pathlib.Path(directory)
            argv = [str(SCRIPT), str(output), "0.0.0-ci-test"]

            def incomplete_pack(command: list[str], **_: object) -> mock.Mock:
                if command[:2] == ["dotnet", "pack"]:
                    package_id = pathlib.Path(command[2]).stem
                    (output / f"{package_id}.0.0.0-ci-test.nupkg").touch()
                    symbol = output / f"{package_id}.0.0.0-ci-test.snupkg"
                    if package_id.endswith(".Cli"):
                        symbol = output / "nested" / symbol.name
                        symbol.parent.mkdir()
                    symbol.touch()
                return mock.Mock(returncode=0)

            with mock.patch.object(module.subprocess, "run", side_effect=incomplete_pack), \
                    mock.patch.object(sys, "argv", argv):
                with self.assertRaisesRegex(
                    ValueError,
                    r"inventory mismatch: missing=\['Hexalith.FrontComposer.Cli.0.0.0-ci-test.snupkg'\]; "
                    r"unexpected=\['nested/Hexalith.FrontComposer.Cli.0.0.0-ci-test.snupkg'\]",
                ):
                    module.main()

    def test_restore_failure_precedes_package_output_cleanup(self) -> None:
        module = self.load_packer()
        with tempfile.TemporaryDirectory() as directory:
            output = pathlib.Path(directory)
            sentinel = output / "existing.nupkg"
            sentinel.write_bytes(b"do not delete")
            argv = [str(SCRIPT), str(output), "0.0.0-ci-test"]

            with mock.patch.object(
                module.subprocess,
                "run",
                side_effect=subprocess.CalledProcessError(31, ["dotnet", "restore"]),
            ), mock.patch.object(sys, "argv", argv):
                with self.assertRaises(subprocess.CalledProcessError):
                    module.main()

            self.assertEqual(b"do not delete", sentinel.read_bytes())

    def test_relative_output_is_resolved_from_caller_for_cleanup_and_pack_commands(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            caller = pathlib.Path(directory)
            result = subprocess.run(
                [sys.executable, str(SCRIPT), "relative-output", "0.0.0-ci-test", "--plan"],
                cwd=caller,
                check=False,
                capture_output=True,
                text=True,
            )

            self.assertEqual(0, result.returncode, result.stderr)
            expected = str((caller / "relative-output").resolve())
            for command in json.loads(result.stdout)["commands"]:
                self.assertEqual(expected, command[command.index("--output") + 1])

    def test_dead_build_and_pack_entrypoint_is_removed(self) -> None:
        self.assertFalse(RETIRED_SCRIPT.exists())

    @staticmethod
    def load_packer():
        spec = importlib.util.spec_from_file_location("frontcomposer_live_packer", SCRIPT)
        if spec is None or spec.loader is None:
            raise AssertionError("could not load live packer")
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        return module

    @staticmethod
    def inventory_rows(root: pathlib.Path) -> list[dict[str, object]]:
        rows: list[dict[str, object]] = []
        for index in range(8):
            project = root / "src" / f"Package{index}" / f"Package{index}.csproj"
            project.parent.mkdir(parents=True, exist_ok=True)
            project.write_text("<Project />", encoding="utf-8")
            rows.append({
                "project": project.relative_to(root).as_posix(),
                "package_id": f"Package.{index}",
                "packable": True,
                "symbol_required": True,
            })
        return rows

    @staticmethod
    def ledger(
        *,
        current_release: str = "v4.3",
        suppressions: list[dict[str, str]] | None = None,
    ) -> dict[str, object]:
        return {
            "schemaVersion": "2.0",
            "currentRelease": current_release,
            "suppressions": suppressions or [],
        }

    @staticmethod
    def suppression(target: str, expiry: str) -> dict[str, str]:
        return {
            "package": "Hexalith.FrontComposer.Mcp",
            "tfm": "net10.0",
            "oldSignature": "T:Hexalith.FrontComposer.Mcp.Skills.SkillBenchmarkPrompt",
            "newState": "removed",
            "apiCompatDiagnosticId": "CP0001",
            "targetRelease": target,
            "reviewerRationale": "Reviewed compatibility fixture suppression.",
            "ownerStory": "fixture-story",
            "expiresAfter": expiry,
            "reason": "intentional-major-break",
        }

    @staticmethod
    def suppression_xml(suppression: dict[str, str]) -> str:
        package = suppression["package"]
        tfm = suppression["tfm"]
        return f"""<?xml version="1.0" encoding="utf-8"?>
<Suppressions>
  <Suppression>
    <DiagnosticId>{suppression["apiCompatDiagnosticId"]}</DiagnosticId>
    <Target>{suppression["oldSignature"]}</Target>
    <Left>lib/{tfm}/{package}.dll</Left>
    <Right>lib/{tfm}/{package}.dll</Right>
    <IsBaselineSuppression>true</IsBaselineSuppression>
  </Suppression>
</Suppressions>
"""

    @staticmethod
    def write_policy_fixture(
        root: pathlib.Path,
        payload: dict[str, object],
        *,
        baseline: str = FIXTURE_BASELINE,
        override_baseline: str | None = None,
        mcp_xml: str = "<Suppressions />\n",
    ) -> dict[str, object]:
        ledger = root / "compatibility-suppressions.json"
        ledger.write_text(json.dumps(payload), encoding="utf-8")
        shared = root / "Directory.Build.targets"
        contracts_ui = root / "Contracts.UI.csproj"

        def baseline_xml(value: str) -> str:
            return (
                "<Project><PropertyGroup><FrontComposerPackageValidationBaselineVersion>"
                f"{value}</FrontComposerPackageValidationBaselineVersion></PropertyGroup></Project>"
            )

        shared.write_text(baseline_xml(baseline), encoding="utf-8")
        contracts_ui.write_text(baseline_xml(override_baseline or baseline), encoding="utf-8")
        suppression_files: dict[str, pathlib.Path] = {}
        for package in (
            "Hexalith.FrontComposer.Contracts",
            "Hexalith.FrontComposer.Mcp",
            "Hexalith.FrontComposer.Shell",
        ):
            path = root / f"{package}.CompatibilitySuppressions.xml"
            path.write_text(
                mcp_xml if package.endswith(".Mcp") else "<Suppressions />\n",
                encoding="utf-8",
            )
            suppression_files[package] = path
        return {
            "suppressions_path": ledger,
            "baseline_paths": (shared,),
            "baseline_override_paths": (contracts_ui,),
            "suppression_files": suppression_files,
            # The fixture ledger plans a different release line than the checked-in one, so the
            # pack property the live packer applies is pinned to the fixture's own baseline.
            "published_baseline": baseline,
        }

    @staticmethod
    def write_repository_fixture(
        root: pathlib.Path,
        *,
        current_release: str,
        baseline: str,
        reviewed_suppression_packages: tuple[str, ...] = (),
        required_baseline_packages: tuple[str, ...] = (),
    ) -> None:
        """Write an inventory-shaped repository the policy can enumerate on its own."""
        rows = PackReleasePackagesTests.inventory_rows(root)
        for row in rows:
            if row["package_id"] in reviewed_suppression_packages:
                row["compatibility_suppressions"] = True
            if row["package_id"] in required_baseline_packages:
                row["baseline_override"] = True
        inventory = root / "eng" / "release-package-inventory.json"
        inventory.parent.mkdir(parents=True, exist_ok=True)
        inventory.write_text(json.dumps({"packages": rows}), encoding="utf-8")
        (root / "Directory.Build.targets").write_text(
            "<Project><PropertyGroup><FrontComposerPackageValidationBaselineVersion>"
            f"{baseline}</FrontComposerPackageValidationBaselineVersion></PropertyGroup></Project>",
            encoding="utf-8",
        )
        ledger = root / "docs" / "diagnostics" / "compatibility-suppressions.json"
        ledger.parent.mkdir(parents=True, exist_ok=True)
        ledger.write_text(
            json.dumps({
                "schemaVersion": "2.0",
                "currentRelease": current_release,
                "suppressions": [],
            }),
            encoding="utf-8",
        )


if __name__ == "__main__":
    unittest.main()
