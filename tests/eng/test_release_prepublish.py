#!/usr/bin/env python3
"""Runtime contracts for unsigned release-candidate transfer and NuGet pushes."""

from __future__ import annotations

import hashlib
import json
import pathlib
import shutil
import subprocess
import sys
import tempfile
import types
import unittest
import zipfile
from contextlib import ExitStack
from unittest import mock

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "eng"))

import release_contract  # noqa: E402
import release_prepublish as prepublish  # noqa: E402
from llm_benchmark import PROMPT_COUNT, PROMPT_SET  # noqa: E402


class ReleasePrepublishTests(unittest.TestCase):
    version = "2.0.0"

    def setUp(self) -> None:
        self._temporary = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self._temporary.name)
        self._original_root = prepublish.REPO_ROOT
        prepublish.REPO_ROOT = self.root
        for package_id, _ in release_contract.EXPECTED_PACKAGES:
            package = self.root / "nupkgs" / f"{package_id}.{self.version}.nupkg"
            package.parent.mkdir(parents=True, exist_ok=True)
            with zipfile.ZipFile(package, "w", compression=zipfile.ZIP_DEFLATED) as archive:
                archive.writestr(f"{package_id}.nuspec", b"<package />")
                archive.writestr(f"lib/net10.0/{package_id}.dll", package_id.encode("utf-8"))
            (package.parent / f"{package_id}.{self.version}.snupkg").write_bytes(b"symbols")
        evidence = self.root / "release-evidence/release-readiness.json"
        evidence.parent.mkdir(parents=True, exist_ok=True)
        evidence.write_text('{"classification":"ready"}\n', encoding="utf-8")

    def tearDown(self) -> None:
        prepublish.REPO_ROOT = self._original_root
        self._temporary.cleanup()

    def test_bundle_descriptor_round_trip_authenticates_unsigned_packages_symbols_and_evidence(self) -> None:
        environment = {
            "GITHUB_SHA": "a" * 40,
            "GITHUB_RUN_ID": "42",
            "GITHUB_RUN_ATTEMPT": "3",
        }
        with mock.patch.dict(prepublish.os.environ, environment, clear=False):
            result = prepublish.cmd_bundle(types.SimpleNamespace(version=self.version))
            descriptor = prepublish._validate_candidate_descriptor(self.root, self.version)

        self.assertEqual(0, result)
        paths = {row["path"] for row in descriptor["files"]}
        self.assertEqual(8, len([path for path in paths if path.endswith(".nupkg")]))
        self.assertEqual(8, len([path for path in paths if path.endswith(".snupkg")]))
        self.assertIn("release-evidence/release-readiness.json", paths)
        self.assertFalse(any(path.startswith("nupkgs-signed/") for path in paths))

        restored = self.root.parent / f"{self.root.name}-restored"
        try:
            shutil.copytree(self.root, restored)
            with mock.patch.dict(prepublish.os.environ, environment, clear=False):
                prepublish._validate_candidate_descriptor(restored, self.version)
        finally:
            shutil.rmtree(restored, ignore_errors=True)

    def test_bundle_rejects_signed_or_nested_candidate_before_transfer(self) -> None:
        package_id = release_contract.EXPECTED_PACKAGES[0][0]
        package = self.root / "nupkgs" / f"{package_id}.{self.version}.nupkg"
        with zipfile.ZipFile(package, "a", compression=zipfile.ZIP_DEFLATED) as archive:
            archive.writestr(release_contract.NUGET_SIGNATURE_MEMBER, b"author signature")
        with mock.patch.dict(prepublish.os.environ, {
            "GITHUB_SHA": "a" * 40,
            "GITHUB_RUN_ID": "42",
            "GITHUB_RUN_ATTEMPT": "3",
        }, clear=False):
            with self.assertRaises(prepublish.PhaseFailure):
                prepublish.cmd_bundle(types.SimpleNamespace(version=self.version))

        with zipfile.ZipFile(package, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            archive.writestr(f"{package_id}.nuspec", b"<package />")
        nested = self.root / "nupkgs/nested/Injected.2.0.0.nupkg"
        nested.parent.mkdir(parents=True)
        shutil.copyfile(package, nested)
        with self.assertRaises(prepublish.PhaseFailure):
            prepublish._validate_unsigned_candidates(self.root, "bundle")

    def test_record_incident_writes_typed_fallback_and_summary_when_writer_fails(self) -> None:
        evidence = self.root / "release-evidence"
        incident = evidence / "partial-publish-incident.json"
        placeholder = '{"classification":"none","failed_phase":"none"}'
        cases = (
            ("non-zero-exit", subprocess.CompletedProcess([], 1), "incident writer failed for package-push with exit 1"),
            ("os-error", OSError("python3 unavailable"), "incident writer failed for package-push (OSError)"),
            ("stale-placeholder-on-exit-0", subprocess.CompletedProcess([], 0), "missing expected partial-publish-incident fields"),
        )
        for label, side_effect, expected_diagnostic in cases:
            with self.subTest(case=label):
                incident.write_text(placeholder, encoding="utf-8")
                summary = self.root / f"step-summary-{label}.md"
                env = {
                    "GITHUB_RUN_ID": "99",
                    "GITHUB_RUN_ATTEMPT": "2",
                    "GITHUB_REF_NAME": f"v{self.version}",
                    "GITHUB_STEP_SUMMARY": str(summary),
                }
                patch_kwargs = (
                    {"side_effect": side_effect}
                    if isinstance(side_effect, Exception)
                    else {"return_value": side_effect}
                )
                with (
                    mock.patch.dict(prepublish.os.environ, env, clear=True),
                    mock.patch.object(prepublish.subprocess, "run", **patch_kwargs),
                    mock.patch.object(prepublish, "log") as log,
                ):
                    prepublish._record_incident("package-push")

                recorded = json.loads(incident.read_text(encoding="utf-8"))
                self.assertEqual("frontcomposer.partial-publish-incident.v1", recorded["decision_contract"])
                self.assertEqual("partial-publish-incident", recorded["classification"])
                self.assertEqual("package-push", recorded["failed_phase"])
                self.assertEqual({}, recorded["manifest_seal"])
                self.assertEqual("99", recorded["run_id"])
                self.assertEqual(2, recorded["run_attempt"])
                self.assertEqual(f"v{self.version}", recorded["tag"])
                self.assertTrue(recorded["timestamp_utc"])
                self.assertIn("reconcile", recorded["next_owner_action"])
                self.assertTrue(any(expected_diagnostic in item for item in recorded["diagnostics"]))
                self.assertEqual([], list(evidence.glob("*.tmp")))

                logged = [
                    message.removeprefix("incident record: ")
                    for call in log.call_args_list
                    for phase, message in [call.args]
                    if phase == "publish" and message.startswith("incident record: ")
                ]
                self.assertEqual(1, len(logged))
                logged_record = json.loads(logged[0])
                self.assertEqual(recorded, logged_record)

                summary_text = summary.read_text(encoding="utf-8")
                self.assertIn("### Partial-Publish Incident Recorded", summary_text)
                self.assertIn("`package-push`", summary_text)
                self.assertIn("`99`", summary_text)
                self.assertIn("```json", summary_text)
                self.assertIn('"decision_contract": "frontcomposer.partial-publish-incident.v1"', summary_text)

    def test_record_incident_handles_missing_and_corrupt_sealed_manifest_end_to_end(self) -> None:
        tools = self.root / "eng"
        tools.mkdir(exist_ok=True)
        shutil.copyfile(ROOT / "eng/release_evidence.py", tools / "release_evidence.py")
        evidence = self.root / "release-evidence"
        manifest = evidence / "sealed-manifest.json"
        incident = evidence / "partial-publish-incident.json"
        for label, contents in (("missing", None), ("corrupt", "{not valid json")):
            with self.subTest(manifest=label):
                manifest.unlink(missing_ok=True)
                incident.unlink(missing_ok=True)
                if contents is not None:
                    manifest.write_text(contents, encoding="utf-8")
                summary = self.root / f"manifest-{label}-summary.md"
                with (
                    mock.patch.dict(prepublish.os.environ, {
                        "GITHUB_RUN_ID": "77",
                        "GITHUB_RUN_ATTEMPT": "1",
                        "GITHUB_REF_NAME": f"v{self.version}",
                        "GITHUB_STEP_SUMMARY": str(summary),
                    }, clear=False),
                    mock.patch.object(prepublish, "log") as log,
                ):
                    prepublish._record_incident("post-seal-verification")

                recorded = json.loads(incident.read_text(encoding="utf-8"))
                self.assertEqual("frontcomposer.partial-publish-incident.v1", recorded["decision_contract"])
                self.assertEqual("partial-publish-incident", recorded["classification"])
                self.assertEqual("post-seal-verification", recorded["failed_phase"])
                self.assertEqual({}, recorded["manifest_seal"])
                self.assertTrue(any("manifest unreadable" in item for item in recorded.get("diagnostics", [])))
                logged = [
                    message.removeprefix("incident record: ")
                    for call in log.call_args_list
                    for phase, message in [call.args]
                    if phase == "publish" and message.startswith("incident record: ")
                ]
                self.assertEqual(1, len(logged))
                self.assertEqual({}, json.loads(logged[0])["manifest_seal"])
                summary_text = summary.read_text(encoding="utf-8")
                self.assertIn("### Partial-Publish Incident Recorded", summary_text)
                self.assertIn("`<unverified>`", summary_text)

    def test_record_incident_sanitizes_secrets_tokens_paths_and_bounds_step_summary(self) -> None:
        evidence = self.root / "release-evidence"
        incident = evidence / "partial-publish-incident.json"
        summary = self.root / "sanitized-summary.md"
        summary.write_text("Prior summary content\n", encoding="utf-8")
        nuget_secret = "oy2fixturesecretvalue1234567890abcdef"
        gh_secret = "ghp_fixturetoken1234567890abcdef"
        bearer_token = "Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9"
        dirty_record = {
            "classification": "partial-publish-incident",
            "decision_contract": "frontcomposer.partial-publish-incident.v1",
            "failed_phase": "package-push",
            "manifest_seal": {
                "algorithm": "sha256",
                "hash": "a" * 64,
                "untrusted_secret": nuget_secret,
                "nested": {"leak": "/home/runner/work/secret"},
            },
            "next_owner_action": "reconcile release",
            "run_attempt": 4,
            "run_id": "::error::42\n# Injected Heading",
            "tag": f"v{self.version}",
            "diagnostics": [
                f"failed with {nuget_secret} and {gh_secret} and {bearer_token}",
                "local path /home/runner/work/repo/file.nupkg and C:\\Users\\dev\\secret.key",
                "https://user:supersecretpass@registry.example.com/pkg ```\n# break",
                "x" * 2000,
            ],
        }
        incident.write_text(json.dumps(dirty_record), encoding="utf-8")
        with (
            mock.patch.dict(prepublish.os.environ, {
                "NUGET_API_KEY": nuget_secret,
                "GITHUB_TOKEN": gh_secret,
                "GITHUB_STEP_SUMMARY": str(summary),
            }, clear=True),
            mock.patch.object(prepublish.subprocess, "run", return_value=subprocess.CompletedProcess([], 0)),
            mock.patch.object(prepublish, "log") as log,
        ):
            prepublish._record_incident("package-push")

        logged = [
            message.removeprefix("incident record: ")
            for call in log.call_args_list
            for phase, message in [call.args]
            if phase == "publish" and message.startswith("incident record: ")
        ]
        self.assertEqual(1, len(logged))
        summary_text = summary.read_text(encoding="utf-8")
        self.assertTrue(summary_text.startswith("Prior summary content\n\n### Partial-Publish Incident Recorded"))
        appended = summary_text.removeprefix("Prior summary content\n\n")
        self.assertLessEqual(len(appended), prepublish._INCIDENT_SUMMARY_MAX_CHARS)

        for channel_name, channel_text in (("job-log", logged[0]), ("step-summary", appended)):
            with self.subTest(channel=channel_name):
                for forbidden in (
                    nuget_secret,
                    gh_secret,
                    "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9",
                    "supersecretpass",
                    "/home/runner/work",
                    "C:\\Users\\dev",
                    "untrusted_secret",
                    "\n# Injected Heading",
                    "\n# break",
                ):
                    self.assertNotIn(forbidden, channel_text)
        logged_record = json.loads(logged[0])
        self.assertEqual({"algorithm": "sha256", "hash": "a" * 64}, logged_record["manifest_seal"])
        self.assertTrue(logged_record["run_id"].startswith("\\::error::"))
        self.assertEqual(2, appended.count("```"))

    def test_record_incident_never_raises_when_disk_or_summary_writes_fail(self) -> None:
        summary_dir = self.root / "summary-as-directory"
        summary_dir.mkdir()
        with (
            mock.patch.dict(prepublish.os.environ, {
                "GITHUB_RUN_ID": "55",
                "GITHUB_RUN_ATTEMPT": "bad",
                "GITHUB_STEP_SUMMARY": str(summary_dir),
            }, clear=True),
            mock.patch.object(prepublish.subprocess, "run", return_value=subprocess.CompletedProcess([], 1)),
            mock.patch.object(prepublish, "_atomic_write_json", side_effect=PermissionError("read-only")),
            mock.patch.object(prepublish, "log") as log,
        ):
            prepublish._record_incident("symbol-push")

        logged = [
            message.removeprefix("incident record: ")
            for call in log.call_args_list
            for phase, message in [call.args]
            if phase == "publish" and message.startswith("incident record: ")
        ]
        self.assertEqual(1, len(logged))
        parsed = json.loads(logged[0])
        self.assertEqual("symbol-push", parsed["failed_phase"])
        self.assertEqual(1, parsed["run_attempt"])
        self.assertEqual({}, parsed["manifest_seal"])

    def test_publish_work_root_suppresses_external_step_summary_but_allows_scoped_summary(self) -> None:
        args = self._publish_args()
        args.work_root = str(self.root)
        external_summary = pathlib.Path(tempfile.mkdtemp()) / "ci-summary.md"
        self.addCleanup(lambda: shutil.rmtree(external_summary.parent, ignore_errors=True))
        scoped_summary = self.root / "scoped-summary.md"

        for label, summary_path, expect_written in (
            ("external", external_summary, False),
            ("scoped", scoped_summary, True),
        ):
            with self.subTest(summary=label):
                summary_path.unlink(missing_ok=True)
                with (
                    mock.patch.dict(prepublish.os.environ, {
                        "NUGET_API_KEY": "fixture-secret-key",
                        "GITHUB_STEP_SUMMARY": str(summary_path),
                    }, clear=True),
                    mock.patch.object(prepublish, "run", return_value=subprocess.CompletedProcess([], 1)),
                    mock.patch.object(prepublish.subprocess, "run", return_value=subprocess.CompletedProcess([], 1)),
                    mock.patch.object(prepublish, "log"),
                    self.assertRaisesRegex(prepublish.PhaseFailure, "sealed manifest failed re-verification"),
                ):
                    prepublish.cmd_publish(args)
                self.assertEqual(expect_written, summary_path.is_file())

    def test_verify_prepared_persists_incident_when_restored_manifest_verification_fails(self) -> None:
        tools = self.root / "eng"
        tools.mkdir()
        shutil.copyfile(ROOT / "eng/release_evidence.py", tools / "release_evidence.py")
        evidence = self.root / "release-evidence"
        seal = {
            "algorithm": "sha256",
            "hash": "0" * 64,
            "sealed_at": "unvalidated-timestamp",
            "untrusted": {"note": "unvalidated-seal-content"},
        }
        (evidence / "sealed-manifest.json").write_text(json.dumps({"seal": seal}), encoding="utf-8")
        (evidence / "release-readiness.json").write_text(
            '{"classification":"ready","publish_authorized":true}', encoding="utf-8",
        )
        incident = evidence / "partial-publish-incident.json"
        incident.write_text('{"classification":"none","failed_phase":"none"}', encoding="utf-8")
        summary = self.root / "verify-prepared-summary.md"
        with mock.patch.dict(prepublish.os.environ, {
            "GITHUB_SHA": "a" * 40,
            "GITHUB_RUN_ID": "42",
            "GITHUB_RUN_ATTEMPT": "3",
            "GITHUB_REF_NAME": f"v{self.version}",
            "GITHUB_STEP_SUMMARY": str(summary),
        }, clear=False), mock.patch.object(prepublish, "log") as log:
            args = types.SimpleNamespace(version=self.version)
            self.assertEqual(0, prepublish.cmd_bundle(args))
            with self.assertRaisesRegex(prepublish.PhaseFailure, "restored sealed manifest failed live verification"):
                prepublish.cmd_verify_prepared(args)

        verification = json.loads((evidence / "release-verification.json").read_text(encoding="utf-8"))
        self.assertIn("manifest seal hash does not match manifest contents", verification["diagnostics"])
        recorded = json.loads(incident.read_text(encoding="utf-8"))
        self.assertEqual("partial-publish-incident", recorded["classification"])
        self.assertEqual("post-seal-verification", recorded["failed_phase"])
        self.assertEqual("frontcomposer.partial-publish-incident.v1", recorded["decision_contract"])
        self.assertEqual(seal, recorded["manifest_seal"])
        self.assertEqual("42", recorded["run_id"])
        self.assertEqual(3, recorded["run_attempt"])
        self.assertEqual(f"v{self.version}", recorded["tag"])
        logged = [
            message.removeprefix("incident record: ")
            for call in log.call_args_list
            for phase, message in [call.args]
            if phase == "publish" and message.startswith("incident record: ")
        ]
        self.assertEqual(1, len(logged))
        self.assertNotIn("unvalidated", logged[0])
        logged_record = json.loads(logged[0])
        self.assertEqual({"algorithm": "sha256", "hash": seal["hash"]}, logged_record["manifest_seal"])
        for field in ("classification", "failed_phase", "run_id", "run_attempt", "tag", "next_owner_action"):
            self.assertEqual(recorded[field], logged_record[field], field)
        summary_text = summary.read_text(encoding="utf-8")
        self.assertIn("### Partial-Publish Incident Recorded", summary_text)
        self.assertNotIn("unvalidated", summary_text)
        self.assertIn(seal["hash"], summary_text)

    def test_package_push_suppresses_automatic_symbols_but_symbol_push_does_not(self) -> None:
        package = pathlib.Path("nupkgs/Package.2.0.0.nupkg")
        symbols = pathlib.Path("nupkgs/Package.2.0.0.snupkg")
        package_command = prepublish._nuget_push_command("package-push", package)
        symbol_command = prepublish._nuget_push_command("symbol-push", symbols)
        self.assertIn("--no-symbols", package_command)
        self.assertNotIn("--no-symbols", symbol_command)

    def test_publish_refuses_missing_key_before_verification_or_push(self) -> None:
        with (
            mock.patch.dict(prepublish.os.environ, {"NUGET_SYMBOL_API_KEY": "fixture-symbol-only"}, clear=True),
            mock.patch.object(prepublish, "run") as verify,
            mock.patch.object(prepublish.subprocess, "run") as push,
            self.assertRaisesRegex(prepublish.PhaseFailure, "NUGET_API_KEY is not available"),
        ):
            prepublish.cmd_publish(types.SimpleNamespace(version=self.version))

        verify.assert_not_called()
        push.assert_not_called()

    def test_publish_passes_temporary_key_to_nuget_only_in_environment(self) -> None:
        args = self._publish_args()
        key = "fixture-only-empty-of-real-credentials"
        with (
            mock.patch.dict(prepublish.os.environ, {
                "NUGET_API_KEY": key, "NUGET_SYMBOL_API_KEY": "unexpected-inherited-symbol-key",
            }, clear=True),
            mock.patch.object(prepublish, "run", return_value=subprocess.CompletedProcess([], 0)) as verify,
            mock.patch.object(prepublish.subprocess, "run", return_value=subprocess.CompletedProcess([], 0)) as push,
        ):
            self.assertEqual(prepublish.cmd_publish(args), 0)

        self.assertEqual("publish-verify", verify.call_args.args[0])
        self.assertEqual(2, push.call_count)
        for call, extension in zip(push.call_args_list, (".nupkg", ".snupkg"), strict=True):
            with self.subTest(extension=extension):
                command = call.args[0]
                self.assertEqual(["dotnet", "nuget", "push"], command[:3])
                self.assertTrue(command[3].endswith(extension))
                self.assertNotIn(key, " ".join(command))
                self.assertNotIn("--api-key", command)
                self.assertNotIn("--symbol-api-key", command)
                self.assertEqual(key, call.kwargs["env"]["NUGET_API_KEY"])
                self.assertEqual(key, call.kwargs["env"]["NUGET_SYMBOL_API_KEY"])
                self.assertEqual(extension == ".nupkg", "--no-symbols" in command)

    def test_publish_redacts_even_a_key_crossing_the_failure_tail_boundary(self) -> None:
        args = self._publish_args()
        key = "fixture-secret-credential-tail"
        with (
            mock.patch.dict(prepublish.os.environ, {"NUGET_API_KEY": key}, clear=True),
            mock.patch.object(prepublish, "run", return_value=subprocess.CompletedProcess([], 0)),
            mock.patch.object(prepublish.subprocess, "run", return_value=subprocess.CompletedProcess(
                [], 1, stdout="HTTP 403", stderr=key + ("x" * 370),
            )),
            mock.patch.object(prepublish, "_record_incident") as incident,
            mock.patch.object(prepublish, "log") as log,
            self.assertRaisesRegex(prepublish.PhaseFailure, "push failed during package-push"),
        ):
            prepublish.cmd_publish(args)

        incident.assert_called_once_with("package-push", self.root)
        messages = " ".join(call.args[1] for call in log.call_args_list)
        self.assertNotIn(key[-12:], messages)
        self.assertIn("HTTP 403", messages)

    def _publish_args(self) -> types.SimpleNamespace:
        package_id = release_contract.EXPECTED_PACKAGES[0][0]
        package = pathlib.Path("nupkgs") / f"{package_id}.{self.version}.nupkg"
        symbols = package.with_suffix(".snupkg")
        (self.root / "release-evidence/release-readiness.json").write_text(
            '{"classification":"ready","publish_authorized":true}', encoding="utf-8",
        )
        (self.root / "release-evidence/sealed-manifest.json").write_text(json.dumps({"packages": [{
            "package_id": package_id, "version": self.version, "artifact_path": package.as_posix(),
            "checksum": prepublish.sha256_file(package, self.root), "symbol_artifact": symbols.as_posix(),
            "symbol_checksum": prepublish.sha256_file(symbols, self.root),
        }]}), encoding="utf-8")
        return types.SimpleNamespace(version=self.version)

    def test_phase_build_seals_identical_version_and_validation_properties(self) -> None:
        version = "4.2.0-review.compat"
        with mock.patch.object(prepublish, "run") as run:
            prepublish.phase_build(version)

        self.assertEqual(3, run.call_count)
        for call in run.call_args_list:
            command = call.args[1]
            self.assertIn(f"-p:Version={version}", command)
            self.assertIn(f"-p:PackageVersion={version}", command)
            self.assertIn("-p:ContinuousIntegrationBuild=true", command)
            self.assertIn("-p:EnableFrontComposerPackageValidation=true", command)
            # Bound to the policy constant the release-compatibility rule validates against
            # the planned release line, not to a literal this test would have to restate.
            self.assertIn(
                "-p:FrontComposerPackageValidationBaselineVersion="
                f"{prepublish.PUBLISHED_BASELINE_VERSION}",
                command,
            )
            self.assertIn("-p:FrontComposerPackageValidationSkipBaseline=false", command)

    def test_prepare_rejects_stale_policy_before_build_or_package_cleanup(self) -> None:
        sentinel = self.root / "nupkgs" / "existing-output.nupkg"
        sentinel.write_bytes(b"preserve")
        with mock.patch.object(
            prepublish,
            "validate_release_policy",
            side_effect=prepublish.ReleaseCompatibilityError("stale currentRelease"),
        ), mock.patch.object(prepublish, "run") as run:
            with self.assertRaises(prepublish.PhaseFailure):
                prepublish.cmd_prepare(types.SimpleNamespace(
                    version="4.2.0-review.compat",
                    non_publishing=True,
                ))

        run.assert_not_called()
        self.assertEqual(b"preserve", sentinel.read_bytes())

    def test_prepare_wraps_invalid_candidate_semver_before_build_or_cleanup(self) -> None:
        sentinel = self.root / "nupkgs" / "existing-output.nupkg"
        sentinel.write_bytes(b"preserve")
        with mock.patch.object(prepublish, "run") as run:
            with self.assertRaisesRegex(prepublish.PhaseFailure, "strict SemVer"):
                prepublish.cmd_prepare(types.SimpleNamespace(
                    version="4.2",
                    non_publishing=True,
                ))

        run.assert_not_called()
        self.assertEqual(b"preserve", sentinel.read_bytes())

    def test_publish_capable_commands_reject_build_metadata_before_work(self) -> None:
        version = self.version + "+build.7"
        sentinel = self.root / "release-evidence/release-readiness.json"
        with (
            mock.patch.object(prepublish, "phase_release_policy") as policy,
            mock.patch.object(prepublish, "run") as run,
        ):
            with self.assertRaisesRegex(prepublish.PhaseFailure, "AD-19 publication forbids"):
                prepublish.cmd_prepare(types.SimpleNamespace(version=version, non_publishing=False))
            with self.assertRaisesRegex(prepublish.PhaseFailure, "AD-19 publication forbids"):
                prepublish.cmd_publish(types.SimpleNamespace(version=version))
        policy.assert_not_called()
        run.assert_not_called()
        self.assertTrue(sentinel.is_file())

    def test_pack_and_symbol_phases_use_actual_filenames_but_verify_full_version(self) -> None:
        version = self.version + "+build.7"
        inventory = [
            {"package_id": package_id, "symbol_required": True}
            for package_id, _ in release_contract.EXPECTED_PACKAGES
        ]
        with (
            mock.patch.object(prepublish, "packable_rows", return_value=inventory),
            mock.patch.object(prepublish, "run", return_value=subprocess.CompletedProcess([], 0)) as run,
        ):
            prepublish.phase_pack(version)
            prepublish.phase_sbom_and_symbols(version)
        self.assertEqual(["pack-once", "package-version", "sbom", "sbom"], [
            call.args[0] for call in run.call_args_list
        ])
        self.assertEqual(version, run.call_args_list[0].args[1][3])
        self.assertEqual(version, run.call_args_list[1].args[1][-1])

    def test_ci_handoff_bytes_are_staged_for_v3_live_verification(self) -> None:
        handoff = self.root / "artifacts/release-source/dependency-release-handoff.json"
        source_proof = self.root / "artifacts/release-source/dependency-release-source.json"
        handoff.parent.mkdir(parents=True, exist_ok=True)
        handoff.write_bytes(b'{"schema":"hexalith.dependency-release-handoff.v1"}\n')
        source_proof.write_bytes(b'{"schema":"legacy-source-proof"}\n')

        with mock.patch.dict(
            prepublish.os.environ,
            {
                "DEPENDENCY_RELEASE_HANDOFF": str(handoff.relative_to(self.root)),
                "DEPENDENCY_RELEASE_SOURCE_PROOF": str(source_proof.relative_to(self.root)),
            },
            clear=False,
        ):
            prepublish._stage_dependency_source_evidence()

        staged = self.root / "release-evidence/dependency-release-source.json"
        self.assertEqual(handoff.read_bytes(), staged.read_bytes())

    def test_prepare_checksums_the_exact_fallback_explanation_selected_for_publication(self) -> None:
        asset_config = json.loads((ROOT / ".releaserc.json").read_text(encoding="utf-8"))
        assets = next(options["assets"] for plugin, options in asset_config["plugins"]
                      if plugin == "@semantic-release/github")
        path = "release-evidence/attestation-unavailable.md"
        self.assertEqual(1, assets.count(path))
        generated_digests = []

        def run_phase(phase: str, cmd: list[str], **_kwargs) -> subprocess.CompletedProcess:
            if phase == "checksums":
                result = subprocess.run(
                    [sys.executable, str(ROOT / cmd[1]), *cmd[2:]],
                    cwd=self.root, capture_output=True, text=True, check=True,
                )
                generated_digests.append(json.loads((self.root / "release-evidence/checksums.json").read_text())["files"])
                return result
            if phase == "classify" and cmd[2] == "fallback-digest":
                pathlib.Path(cmd[cmd.index("--output") + 1]).write_text(
                    json.dumps({"digest_sha256": "a" * 64}), encoding="utf-8",
                )
            return subprocess.CompletedProcess(cmd, 0)

        for non_publishing, status, expected in (
            (False, "approved-unsupported", b"This document is not approval."),
            (True, "approved-unsupported", b"publish_authorized=false"),
            (False, "attested", None),
        ):
            with self.subTest(non_publishing=non_publishing, status=status), ExitStack() as stack:
                stack.enter_context(mock.patch.dict(prepublish.os.environ, {
                    "RELEASE_ATTESTATION_STATUS": status,
                    "RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256": "b" * 64,
                    "GITHUB_SHA": "a" * 40,
                    "GITHUB_RUN_ID": "42",
                    "GITHUB_RUN_ATTEMPT": "3",
                }, clear=True))
                for phase in ("release_policy", "build", "pack", "inventory", "tests",
                              "consumer_validation", "sbom_and_symbols", "benchmark", "manifest"):
                    stack.enter_context(mock.patch.object(prepublish, f"phase_{phase}"))
                stack.enter_context(mock.patch.object(prepublish, "run", side_effect=run_phase))
                result = prepublish.cmd_prepare(types.SimpleNamespace(
                    version=self.version, non_publishing=non_publishing,
                ))
                self.assertEqual(0, result)
                self.assertEqual(0, prepublish.cmd_bundle(types.SimpleNamespace(version=self.version)))
                descriptor = prepublish._validate_candidate_descriptor(self.root, self.version)
                bound = {row["path"]: row["sha256"] for row in descriptor["files"]}
                index = "release-evidence/checksums.json"
                self.assertEqual(hashlib.sha256((self.root / index).read_bytes()).hexdigest(), bound[index])
                recorded = [row for row in generated_digests[-1] if row["path"] == path]
                note = self.root / path
                if expected is None:
                    self.assertFalse(note.exists())
                    self.assertEqual([], recorded)
                    self.assertNotIn(path, bound)
                else:
                    published_bytes = note.read_bytes()
                    self.assertIn(expected, published_bytes)
                    digest = hashlib.sha256(published_bytes).hexdigest()
                    # Reconciliation compares the downloaded asset with this exact inventory row.
                    self.assertEqual([{"path": path, "sha256": digest}], recorded)
                    self.assertEqual(digest, bound[path])
                    note.write_bytes(b"changed after bundling")
                    with self.assertRaisesRegex(prepublish.PhaseFailure, "prepared-candidate byte mismatch"):
                        prepublish._validate_candidate_descriptor(self.root, self.version)

    def test_restored_fallback_explanation_must_have_one_matching_checksum(self) -> None:
        path = "release-evidence/attestation-unavailable.md"
        note = self.root / path
        contents = b"Attestation unavailable; release owner approval is separate.\n"
        row = {"path": path, "sha256": hashlib.sha256(contents).hexdigest()}
        readiness = note.parent / "release-readiness.json"
        readiness.write_text('{"classification":"fallback-approved","publish_authorized":true}', encoding="utf-8")
        args = types.SimpleNamespace(version=self.version)
        cases = (
            ("exact bytes", contents, [row], True),
            ("missing note", None, [row], False),
            ("changed note", b"tampered", [row], False),
            ("missing checksum", contents, [], False),
            ("duplicate checksum", contents, [row, row], False),
        )
        with (
            mock.patch.object(prepublish, "_validate_candidate_descriptor"),
            mock.patch.object(prepublish, "run", return_value=subprocess.CompletedProcess([], 0)),
            mock.patch.object(prepublish, "_record_incident") as incident,
        ):
            for label, payload, rows, accepted in cases:
                with self.subTest(label=label):
                    incident.reset_mock()
                    note.unlink(missing_ok=True)
                    if payload is not None:
                        note.write_bytes(payload)
                    (note.parent / "checksums.json").write_text(json.dumps({"files": rows}), encoding="utf-8")
                    if accepted:
                        self.assertEqual(0, prepublish.cmd_verify_prepared(args))
                        incident.assert_not_called()
                    else:
                        with self.assertRaisesRegex(prepublish.PhaseFailure, "fallback explanation"):
                            prepublish.cmd_verify_prepared(args)
                        incident.assert_called_once_with("post-seal-verification", self.root)

    def test_publish_refuses_fallback_when_the_explanation_asset_is_missing(self) -> None:
        (self.root / "release-evidence/release-readiness.json").write_text(
            '{"classification":"fallback-approved","publish_authorized":true}', encoding="utf-8",
        )
        (self.root / "release-evidence/checksums.json").write_text('{"files":[]}', encoding="utf-8")
        with (
            mock.patch.dict(prepublish.os.environ, {"NUGET_API_KEY": "fixture-push-key"}),
            mock.patch.object(prepublish, "run", return_value=subprocess.CompletedProcess([], 0)),
            mock.patch.object(prepublish, "_record_incident") as incident,
            mock.patch.object(prepublish.subprocess, "run") as push,
        ):
            with self.assertRaisesRegex(prepublish.PhaseFailure, "fallback explanation"):
                prepublish.cmd_publish(types.SimpleNamespace(version=self.version))
            incident.assert_called_once_with("post-seal-verification", self.root)
            push.assert_not_called()

    def test_production_classification_forwards_the_exact_owner_fallback_digest(self) -> None:
        approved = "a" * 64
        with mock.patch.dict(prepublish.os.environ, {
            "RELEASE_ATTESTATION_STATUS": "approved-unsupported",
            "RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256": approved,
        }, clear=True), mock.patch.object(prepublish, "run") as run:
            prepublish.phase_classify(False)
        command = run.call_args.args[1]
        option = command.index("--fallback-approved-against-fingerprints-sha256")
        self.assertEqual(approved, command[option + 1])

    def test_production_classification_rejects_absent_or_malformed_fallback_digest(self) -> None:
        for approved in ("", "A" * 64, "a" * 63, "a" * 64 + "\n"):
            with self.subTest(approved=approved), mock.patch.dict(prepublish.os.environ, {
                "RELEASE_ATTESTATION_STATUS": "approved-unsupported",
                "RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256": approved,
            }, clear=True), mock.patch.object(prepublish, "run") as run:
                with self.assertRaisesRegex(prepublish.PhaseFailure, "owner-recorded fallback digest"):
                    prepublish.phase_classify(False)
                run.assert_not_called()

    def test_attested_classification_requires_no_fallback_digest(self) -> None:
        with mock.patch.dict(prepublish.os.environ, {"RELEASE_ATTESTATION_STATUS": "attested"}, clear=True), \
                mock.patch.object(prepublish, "run") as run:
            prepublish.phase_classify(False)
        self.assertNotIn("--fallback-approved-against-fingerprints-sha256", run.call_args.args[1])

    def test_phase_pack_rechecks_policy_in_live_packer_before_output_mutation(self) -> None:
        sentinel = self.root / "nupkgs" / "existing-output.nupkg"
        sentinel.write_bytes(b"preserve")
        with mock.patch.object(prepublish, "run") as run, \
                mock.patch.object(prepublish, "packable_rows", return_value=[]), \
                mock.patch.object(prepublish, "_validate_unsigned_candidates"):
            prepublish.phase_pack("4.2.0-review.compat")

        self.assertEqual(2, run.call_count)
        pack_command = run.call_args_list[0].args[1]
        verifier_command = run.call_args_list[1].args[1]
        self.assertEqual("scripts/pack-release-packages.py", pack_command[1])
        self.assertIn("--release-policy", pack_command)
        self.assertEqual(["dotnet", "run", "--file"], verifier_command[:3])
        self.assertIn("eng/verify-candidate-packages.cs", verifier_command)
        self.assertIn("4.2.0-review.compat", verifier_command)
        self.assertEqual(b"preserve", sentinel.read_bytes())

    def test_phase_pack_stops_before_candidate_sealing_when_version_verifier_fails(self) -> None:
        verifier_failure = prepublish.PhaseFailure("package-version", "metadata mismatch")
        with mock.patch.object(prepublish, "run", side_effect=[None, verifier_failure]) as run, \
                mock.patch.object(prepublish, "packable_rows", return_value=[]), \
                mock.patch.object(prepublish, "_validate_unsigned_candidates") as unsigned:
            with self.assertRaisesRegex(prepublish.PhaseFailure, "metadata mismatch"):
                prepublish.phase_pack("4.2.0-review.compat")

        self.assertEqual(2, run.call_count)
        unsigned.assert_not_called()

    def test_verify_prepared_and_publish_are_sealed_readiness_only(self) -> None:
        source = (ROOT / "eng" / "release_prepublish.py").read_text(encoding="utf-8")
        verify_start = source.index("def cmd_verify_prepared")
        publish_start = source.index("def cmd_publish")
        main_start = source.index("\ndef main")
        verify_section = source[verify_start:publish_start]
        publish_section = source[publish_start:main_start]
        self.assertIn("Sealed-readiness-only", verify_section)
        self.assertIn("Sealed-readiness-only", publish_section)
        # Executable invocations must not re-classify; comments may name the banned command.
        self.assertNotIn('"classify-release"', verify_section)
        self.assertNotIn("'classify-release'", verify_section)
        self.assertNotIn('"classify-release"', publish_section)
        self.assertNotIn("'classify-release'", publish_section)
        self.assertIn("release-readiness.json", verify_section)
        self.assertIn("release-readiness.json", publish_section)
        docstring = source.split('"""', 2)[1]
        self.assertIn("prepare`` + ``bundle", docstring)
        self.assertIn("verifyReleaseCmd", docstring)
        self.assertIn("sealed-readiness-only", docstring)
        self.assertNotIn("nupkgs-signed", docstring)

    def test_unsigned_candidate_validation_remains_on_prepare_bundle_restore(self) -> None:
        source = (ROOT / "eng" / "release_prepublish.py").read_text(encoding="utf-8")
        self.assertIn('_validate_unsigned_candidates(REPO_ROOT, "pack-once")', source)
        self.assertIn('_validate_unsigned_candidates(REPO_ROOT, "bundle")', source)
        self.assertIn('_validate_unsigned_candidates(base, "restore")', source)
        bundle_start = source.index("def cmd_bundle")
        descriptor_start = source.index("def _validate_candidate_descriptor")
        restore_start = source.index("def cmd_restore")
        verify_start = source.index("def cmd_verify_prepared")
        self.assertIn('_validate_unsigned_candidates(REPO_ROOT, "bundle")', source[bundle_start:descriptor_start])
        self.assertIn('_validate_unsigned_candidates(base, "restore")', source[descriptor_start:restore_start])
        self.assertIn("_validate_candidate_descriptor", source[restore_start:verify_start])


class ReleaseBenchmarkPhaseTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = pathlib.Path(temporary.name)
        self.summary = self.root / "release-evidence/benchmark-summary.json"
        self.budget = self.root / "artifacts/benchmark/budget.json"
        self.prompt_set = json.loads((ROOT / PROMPT_SET).read_text(encoding="utf-8"))
        prompt_set = self.root / PROMPT_SET
        prompt_set.parent.mkdir(parents=True)
        prompt_set.write_text(json.dumps(self.prompt_set), encoding="utf-8")

    def run_phase(self, *, mode: str) -> None:
        run = subprocess.run
        provider_results = self.root / "provider-results.json"
        if mode == "pass":
            provider_results.write_text(json.dumps({"results": [
                {"prompt_id": row["id"], "status": "valid", "compile_succeeded": True, "validator_succeeded": True}
                for row in self.prompt_set["prompts"]
            ]}), encoding="utf-8")

        def run_command(argv, **kwargs):
            self.assertEqual(self.root, kwargs["cwd"])
            self.assertEqual(["python3", "eng/llm_benchmark.py"], argv[:2])
            output = self.root / argv[argv.index("--output") + 1]
            command = [sys.executable, str(ROOT / argv[1]), *argv[2:]]
            if argv[2] == "budget-status":
                self.assertNotEqual(self.budget, output)
                self.assertFalse(output.exists())
                if mode == "pass":
                    output.write_text('{"status":"available","api_spend_allowed":true}', encoding="utf-8")
                    return subprocess.CompletedProcess(argv, 0)
                if mode == "missing-budget":
                    return subprocess.CompletedProcess(argv, 2)
                if mode == "contradictory-budget":
                    output.write_text('{"status":"budget-unknown","api_spend_allowed":true}', encoding="utf-8")
                    return subprocess.CompletedProcess(argv, 2)
            if argv[2] == "run-benchmark":
                self.assertNotIn(mode, ("missing-budget", "contradictory-budget"))
                self.assertNotEqual(self.summary, output)
                self.assertFalse(output.exists())
                if mode == "pass":
                    command.extend(["--provider-results", str(provider_results)])
                elif mode == "missing":
                    return subprocess.CompletedProcess(argv, 2)
                elif mode == "malformed":
                    output.write_text('{"status":"invalid","classification":', encoding="utf-8")
                    return subprocess.CompletedProcess(argv, 2)
                elif mode == "incomplete":
                    output.write_text('{"status":"invalid","classification":"budget-blocked"}', encoding="utf-8")
                    return subprocess.CompletedProcess(argv, 2)
                elif mode == "wrong-status":
                    output.write_text('{"status":"valid","classification":"pass"}', encoding="utf-8")
                    return subprocess.CompletedProcess(argv, 2)
                elif mode == "interrupted":
                    # The child can be killed just after emitting a complete document.
                    result = run(command, **kwargs, timeout=15)
                    self.assertEqual(2, result.returncode)
                    return subprocess.CompletedProcess(argv, -15)
                elif mode in ("wrong-corpus", "wrong-prompts"):
                    result = run(command, **kwargs, timeout=15)
                    self.assertEqual(2, result.returncode)
                    payload = json.loads(output.read_text(encoding="utf-8"))
                    if mode == "wrong-corpus":
                        payload["corpus_hash"] = "0" * 64
                    else:
                        for index, row in enumerate(payload["results"]):
                            prompt_id = f"substituted-{index:02}"
                            row["prompt_id"] = payload["prompt_ids"][index] = prompt_id
                    output.write_text(json.dumps(payload), encoding="utf-8")
                    return result
            return run(command, **kwargs, timeout=15)

        with (
            mock.patch.object(prepublish, "REPO_ROOT", self.root),
            mock.patch.object(prepublish.subprocess, "run", side_effect=run_command),
        ):
            prepublish.phase_benchmark()

    def test_complete_real_producer_evidence_is_published_for_pass_and_budget_blocked(self) -> None:
        for mode, status, classification in (
            ("pass", "valid", "pass"),
            ("blocked", "invalid", "budget-blocked"),
        ):
            with self.subTest(mode=mode):
                self.run_phase(mode=mode)
                payload = json.loads(self.summary.read_text(encoding="utf-8"))
                self.assertEqual((status, classification), (payload["status"], payload["classification"]))
                self.assertEqual(PROMPT_COUNT, len(payload["results"]))
                self.assertEqual([self.summary], list(self.summary.parent.iterdir()))
                self.assertCountEqual(("budget.json", "prompt-set.json"), (p.name for p in self.budget.parent.iterdir()))

    def test_crashed_or_incomplete_runs_never_publish_their_summary(self) -> None:
        for mode, error in (
            ("missing", "was not produced"),
            ("malformed", "is not readable JSON"),
            ("incomplete", "does not cover the complete prompt run"),
            ("wrong-status", "status does not match the benchmark exit"),
            ("interrupted", "unexpected run-benchmark exit -15"),
            ("wrong-corpus", "does not match the validated prompt set"),
            ("wrong-prompts", "does not match the validated prompt set"),
        ):
            with self.subTest(mode=mode):
                with self.assertRaisesRegex(prepublish.PhaseFailure, error) as caught:
                    self.run_phase(mode=mode)
                self.assertEqual("benchmark", caught.exception.phase)
                self.assertEqual([], list(self.summary.parent.iterdir()))

    def test_previous_complete_output_does_not_satisfy_a_failed_current_run(self) -> None:
        self.run_phase(mode="blocked")
        previous = self.summary.read_bytes()
        with self.assertRaisesRegex(prepublish.PhaseFailure, "was not produced"):
            self.run_phase(mode="missing")
        self.assertEqual(previous, self.summary.read_bytes())
        self.assertEqual([self.summary], list(self.summary.parent.iterdir()))

    def test_budget_evidence_must_be_fresh_and_agree_with_the_exit(self) -> None:
        self.run_phase(mode="blocked")
        previous = self.budget.read_bytes()
        self.summary.unlink()
        for mode, error in (
            ("missing-budget", r"budget\.json was not produced"),
            ("contradictory-budget", r"budget\.json status does not match"),
        ):
            with self.subTest(mode=mode):
                with self.assertRaisesRegex(prepublish.PhaseFailure, error) as caught:
                    self.run_phase(mode=mode)
                self.assertEqual("benchmark", caught.exception.phase)
                self.assertEqual(previous, self.budget.read_bytes())
                self.assertEqual([], list(self.summary.parent.iterdir()))


class ReleaseTestPhaseTests(unittest.TestCase):
    projects = (
        "Cli", "Contracts", "Contracts.UI", "Mcp", "Shell", "SourceTools", "Testing",
    )
    exclusions = (
        "GovernanceBuild", "Performance", "e2e-palette", "NightlyProperty", "Quarantined",
    )
    stale_release_variables = (
        "DEPENDENCY_RELEASE_SOURCE_PROOF", "DEPENDENCY_RELEASE_HANDOFF",
        "RELEASE_EVALUATOR", "HEXALITH_BUILDS_EXECUTION_SHA",
        "RELEASE_ATTESTATION_FALLBACK_APPROVER", "RELEASE_ATTESTATION_FALLBACK_APPROVED_AT",
        "RELEASE_ATTESTATION_FALLBACK_EXPIRES_AT",
    )

    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = pathlib.Path(temporary.name)
        (self.root / "eng").mkdir()
        shutil.copyfile(ROOT / "eng/release_evidence.py", self.root / "eng/release_evidence.py")
        self.stale_report = self.root / "TestResults" / "old-run.trx"
        self.stale_report.parent.mkdir()
        self.stale_report.write_text(self.trx(total=999), encoding="utf-8")
        self.evidence = self.root / "release-evidence" / "test-results.json"
        self.calls: list[str] = []

    @staticmethod
    def trx(total: int, failed: int = 0) -> str:
        # The namespace and counters match the xUnit TRX writer's aggregate shape.
        return (
            '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">'
            f'<ResultSummary><Counters total="{total}" executed="{total}" '
            f'failed="{failed}" /></ResultSummary></TestRun>'
        )

    def run_phase(self, *, sdk_failure: str | None = None, failing_trx: str | None = None) -> None:
        original_run = subprocess.run

        def run_command(argv, **kwargs):
            self.assertEqual(self.root, kwargs["cwd"])
            if argv == ["dotnet", "tool", "restore"]:
                self.assertFalse(self.stale_report.exists())
                self.calls.append("restore")
                return subprocess.CompletedProcess(argv, 17 if sdk_failure == "restore" else 0)

            env = kwargs["env"]
            self.assertEqual("true", env["DiffEngine_Disabled"])
            self.assertEqual("approved-unsupported", env["RELEASE_ATTESTATION_STATUS"])
            self.assertTrue(all(env[key] == "" for key in self.stale_release_variables))

            if argv[:3] == ["python3", "eng/release_evidence.py", "test-results"]:
                self.calls.append("aggregate")
                return original_run([sys.executable, *argv[1:]], **kwargs, timeout=15)

            self.assertEqual(["dotnet", "test"], argv[:2])
            project = pathlib.Path(argv[2]).stem
            suite = project.removeprefix("Hexalith.FrontComposer.").removesuffix(".Tests")
            self.assertIn(suite, self.projects)
            self.calls.append(suite)
            directory = f"TestResults/{project}"
            filename = f"{project}.trx"
            self.assertEqual([
                "dotnet", "test", f"tests/{project}/{project}.csproj",
                "--configuration", "Release", "--no-build",
                *(arg for category in self.exclusions
                  for arg in ("--filter-not-trait", f"Category={category}")),
                "--results-directory", str(pathlib.Path(directory)),
                "--report-xunit-trx", "--report-xunit-trx-filename", filename,
            ], argv)
            if sdk_failure == suite:
                return subprocess.CompletedProcess(argv, 17)
            report = self.root / directory / filename
            report.parent.mkdir(parents=True)
            report.write_text(self.trx(total=2, failed=int(suite == failing_trx)), encoding="utf-8")
            return subprocess.CompletedProcess(argv, 0)

        inherited_release_environment = dict.fromkeys(self.stale_release_variables, "stale")
        inherited_release_environment["RELEASE_ATTESTATION_STATUS"] = "attested"
        inherited_release_environment["DiffEngine_Disabled"] = "false"
        with (
            mock.patch.object(prepublish, "REPO_ROOT", self.root),
            mock.patch.dict(prepublish.os.environ, inherited_release_environment),
            mock.patch.object(prepublish.subprocess, "run", side_effect=run_command),
        ):
            prepublish.phase_tests()

    def test_release_test_phase_cleans_and_aggregates_all_project_trx_reports(self) -> None:
        self.run_phase()

        self.assertEqual(["restore", *self.projects, "aggregate"], self.calls)
        report = json.loads(self.evidence.read_text(encoding="utf-8"))
        self.assertEqual("valid", report["status"])
        self.assertEqual(14, report["test_count"])
        self.assertEqual(14, report["total_count"])
        self.assertEqual([], report["diagnostics"])
        self.assertCountEqual(
            [
                f"Hexalith.FrontComposer.{suite}.Tests/Hexalith.FrontComposer.{suite}.Tests.trx"
                for suite in self.projects
            ],
            report["trx_files"],
        )

    def test_release_test_phase_stops_after_tool_restore_failure(self) -> None:
        with self.assertRaisesRegex(prepublish.PhaseFailure, "dotnet exited 17") as error:
            self.run_phase(sdk_failure="restore")

        self.assertEqual("tests", error.exception.phase)
        self.assertEqual(["restore"], self.calls)
        self.assertFalse(self.evidence.exists())

    def test_release_test_phase_stops_before_later_projects_and_summary_on_test_failure(self) -> None:
        with self.assertRaisesRegex(prepublish.PhaseFailure, "dotnet exited 17") as error:
            self.run_phase(sdk_failure="Contracts")

        self.assertEqual("tests", error.exception.phase)
        self.assertEqual(["restore", "Cli", "Contracts"], self.calls)
        self.assertFalse(self.evidence.exists())

    def test_release_test_phase_rejects_failed_trx_counters_even_when_sdk_exits_zero(self) -> None:
        with self.assertRaisesRegex(prepublish.PhaseFailure, "python3 exited 1") as error:
            self.run_phase(failing_trx="Contracts")

        self.assertEqual("tests", error.exception.phase)
        self.assertEqual(["restore", *self.projects, "aggregate"], self.calls)
        report = json.loads(self.evidence.read_text(encoding="utf-8"))
        self.assertEqual("invalid", report["status"])
        self.assertEqual(1, report["failed_count"])
        self.assertIn("Hexalith.FrontComposer.Contracts.Tests.trx", report["diagnostics"][0])


class CandidatePackageVersionVerifierTests(unittest.TestCase):
    version = "4.2.0-review.fixture+build.7"

    def test_verifier_inspects_all_packages_and_multitarget_assembly_copies_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            project = root / "fixture" / "Fixture.csproj"
            project.parent.mkdir(parents=True)
            project.write_text(
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>"
                "<TargetFramework>net11.0</TargetFramework>"
                "<AssemblyName>Fixture</AssemblyName>"
                "</PropertyGroup></Project>",
                encoding="utf-8",
            )
            (project.parent / "Fixture.cs").write_text(
                "public sealed class Fixture\n{\n#if STALE\n    public void Changed() { }\n#endif\n}\n",
                encoding="utf-8",
            )
            assembly = self.build_assembly(project, root / "assembly")

            packages = root / "nupkgs"
            packages.mkdir()
            for package_id, _ in release_contract.EXPECTED_PACKAGES:
                self.write_candidate(packages, package_id, assembly, self.version)

            command = [
                "dotnet", "run", "--file", str(ROOT / "eng/verify-candidate-packages.cs"), "--",
                str(packages), str(ROOT / "eng/release-package-inventory.json"), self.version,
            ]
            verified = subprocess.run(
                command,
                cwd=ROOT,
                check=False,
                capture_output=True,
                text=True,
            )
            self.assertEqual(0, verified.returncode, verified.stdout + verified.stderr)
            self.assertIn("8 candidate packages and 10 primary assembly copies", verified.stdout)

            package_id = "Hexalith.FrontComposer.Contracts"
            paths = self.primary_assembly_paths(package_id)
            for property_override, diagnostic in (
                ("AssemblyVersion=4.2.0.1", "assembly version"),
                ("FileVersion=4.2.0.1", "file version"),
                ("InformationalVersion=4.2.0-wrong", "informational version"),
                (f"InformationalVersion={self.version}.not-a-git-revision", "informational version"),
            ):
                with self.subTest(property=property_override):
                    wrong_assembly = self.build_assembly(project, root / diagnostic, property_override)
                    self.write_candidate(packages, package_id, assembly, assembly_overrides={paths[-1]: wrong_assembly})
                    self.assert_rejected(command, f"{paths[-1]}: {diagnostic}")

            filename_version = self.version.partition("+")[0]
            for scenario, overrides, diagnostic in (
                ("normalized nuspec loses metadata", {"nuspec_version": filename_version}, "nuspec id/version"),
                ("normalized symbol nuspec loses metadata", {"symbol_version": filename_version},
                 "symbol package: nuspec id/version"),
                ("wrong nuspec", {"nuspec_version": "4.2.0-wrong"}, "nuspec id/version"),
                ("missing target", {"assembly_paths": paths[:1]}, "primary assembly paths"),
                ("extra target", {"assembly_paths": [*paths, f"lib/net10.0/{package_id}.dll"]},
                 "primary assembly paths"),
                ("wrong symbol version", {"symbol_version": "4.2.0-wrong"}, "symbol package: nuspec id/version"),
                ("wrong symbol type", {"symbol_types": ("DotnetTool",)}, "nuspec must declare exactly one SymbolsPackage"),
                ("duplicate symbol types", {"symbol_types": ("SymbolsPackage", "DotnetTool")},
                 "nuspec must declare exactly one SymbolsPackage"),
                ("missing symbol target", {"symbol_paths": [str(pathlib.PurePosixPath(paths[0]).with_suffix(".pdb"))]},
                 "symbol package PDB paths"),
                ("missing symbol control part", {"omit_symbol_relationships": True}, "missing required ZIP control parts"),
                ("unexpected symbol payload", {"extra_symbol_entry": "src/Fixture.cs"},
                 "unexpected symbol package entry src/Fixture.cs"),
                ("non-portable symbol", {"symbol_bytes": b"not a pdb"}, "invalid portable PDB"),
            ):
                with self.subTest(scenario=scenario):
                    self.write_candidate(packages, package_id, assembly, **overrides)
                    self.assert_rejected(command, diagnostic)

            stale = self.build_assembly(project, root / "stale", "DefineConstants=STALE")
            self.write_candidate(packages, package_id, assembly, symbol_bytes=stale.with_suffix(".pdb").read_bytes())
            self.assert_rejected(command, "does not match its assembly")

            pdb = assembly.with_suffix(".pdb").read_bytes()
            self.assertIn(b"Fixture.cs", pdb)
            self.write_candidate(packages, package_id, assembly, symbol_bytes=pdb.replace(b"Fixture.cs", b"Corrupt.cs"))
            self.assert_rejected(command, "does not match its assembly")
            self.write_candidate(packages, package_id, assembly)

            extra_archive = packages / "Unexpected.snupkg"
            extra_archive.touch()
            self.assert_rejected(command, "expected exactly 8 root-level symbol packages")
            extra_archive.unlink()

            analyzer_id = "Hexalith.FrontComposer.SourceTools"
            analyzer_symbol = pathlib.PurePosixPath(self.primary_assembly_paths(analyzer_id)[0]).with_suffix(".pdb")
            self.write_candidate(packages, analyzer_id, assembly, symbol_paths=[str(analyzer_symbol)])
            self.assert_rejected(command, "symbol package PDB paths")

    def assert_rejected(self, command: list[str], diagnostic: str) -> None:
        result = subprocess.run(command, cwd=ROOT, check=False, capture_output=True, text=True)
        self.assertNotEqual(0, result.returncode, result.stdout)
        self.assertIn(diagnostic, result.stderr)

    def build_assembly(self, project: pathlib.Path, output: pathlib.Path, *properties: str) -> pathlib.Path:
        build = subprocess.run(
            [
                "dotnet", "build", str(project), "--configuration", "Release", "--output", str(output),
                f"-p:Version={self.version}", f"-p:PackageVersion={self.version}",
                "-p:SourceRevisionId=0123456789abcdef0123456789abcdef01234567",
                "-p:ContinuousIntegrationBuild=true", "--nologo", *(f"-p:{value}" for value in properties),
            ],
            cwd=ROOT,
            check=False,
            capture_output=True,
            text=True,
        )
        self.assertEqual(0, build.returncode, build.stdout + build.stderr)
        return output / "Fixture.dll"

    @staticmethod
    def primary_assembly_paths(package_id: str) -> list[str]:
        if package_id == "Hexalith.FrontComposer.Cli":
            return [f"tools/net11.0/any/{package_id}.dll"]
        if package_id == "Hexalith.FrontComposer.SourceTools":
            return [f"analyzers/dotnet/cs/{package_id}.dll"]
        paths = [f"lib/net11.0/{package_id}.dll"]
        if package_id in {"Hexalith.FrontComposer.Contracts", "Hexalith.FrontComposer.Schema"}:
            paths.append(f"lib/netstandard2.0/{package_id}.dll")
        return paths

    def write_candidate(
        self,
        package_directory: pathlib.Path,
        package_id: str,
        assembly: pathlib.Path,
        nuspec_version: str | None = None,
        *,
        assembly_paths: list[str] | None = None,
        assembly_overrides: dict[str, pathlib.Path] | None = None,
        symbol_version: str | None = None,
        symbol_types: tuple[str, ...] = ("SymbolsPackage",),
        symbol_paths: list[str] | None = None,
        symbol_bytes: bytes | None = None,
        extra_symbol_entry: str | None = None,
        omit_symbol_relationships: bool = False,
    ) -> None:
        primary_paths = self.primary_assembly_paths(package_id)
        assembly_overrides = assembly_overrides or {}
        filename_version = self.version.partition("+")[0]
        package = package_directory / f"{package_id}.{filename_version}.nupkg"

        def nuspec(version: str, extra: str = "") -> str:
            return (
                '<package xmlns="http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd"><metadata>'
                f"<id>{package_id}</id><version>{version}</version>{extra}</metadata></package>"
            )

        with zipfile.ZipFile(package, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            archive.writestr(f"{package_id}.nuspec", nuspec(nuspec_version or self.version))
            for assembly_path in primary_paths if assembly_paths is None else assembly_paths:
                archive.write(assembly_overrides.get(assembly_path, assembly), assembly_path)
            if package_id == "Hexalith.FrontComposer.SourceTools":
                archive.write(assembly, "analyzers/dotnet/cs/Hexalith.FrontComposer.Contracts.dll")

        if symbol_paths is None:
            symbol_paths = [str(pathlib.PurePosixPath(path).with_suffix(".pdb")) for path in primary_paths]
            if package_id == "Hexalith.FrontComposer.SourceTools":
                symbol_paths.append("analyzers/dotnet/cs/Hexalith.FrontComposer.Contracts.pdb")
        with zipfile.ZipFile(package.with_suffix(".snupkg"), "w", compression=zipfile.ZIP_DEFLATED) as archive:
            package_types = "".join(f'<packageTypes><packageType name="{name}" /></packageTypes>' for name in symbol_types)
            archive.writestr(f"{package_id}.nuspec", nuspec(symbol_version or self.version, package_types))
            archive.writestr(
                "[Content_Types].xml", '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types" />'
            )
            if not omit_symbol_relationships:
                archive.writestr(
                    "_rels/.rels", '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships" />'
                )
            for symbol_path in symbol_paths:
                assembly_path = str(pathlib.PurePosixPath(symbol_path).with_suffix(".dll"))
                pdb = assembly_overrides.get(assembly_path, assembly).with_suffix(".pdb")
                archive.writestr(symbol_path, pdb.read_bytes() if symbol_bytes is None else symbol_bytes)
            if extra_symbol_entry is not None:
                archive.writestr(extra_symbol_entry, b"unexpected")


if __name__ == "__main__":
    unittest.main()
