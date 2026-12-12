#!/usr/bin/env python3
"""Focused GOV-1 manifest-v2 preparation and verification fixtures."""

from __future__ import annotations

import argparse
import concurrent.futures
import copy
import datetime as dt
import errno
import hashlib
import importlib.util
import json
import os
import pathlib
import subprocess
import tempfile
import threading
import unittest
import unittest.mock
import zipfile


REPOSITORY_ROOT = pathlib.Path(__file__).resolve().parents[2]


def _load_helper():
    spec = importlib.util.spec_from_file_location(
        "frontcomposer_release_evidence_v2_tests",
        REPOSITORY_ROOT / "eng" / "release_evidence.py",
    )
    assert spec is not None and spec.loader is not None
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


HELPER = _load_helper()
ROOT_IDENTITY = "github.com/hexalith/hexalith.frontcomposer"
CI_CALLER_BYTES = b"name: fixture CI\n"
CI_CALLER = {
    "repository": ROOT_IDENTITY,
    "workflow_path": ".github/workflows/ci.yml",
    "commit": "a" * 40,
    "blob_sha256": hashlib.sha256(CI_CALLER_BYTES).hexdigest(),
}
CI_REUSABLE = {
    "repository": "github.com/hexalith/hexalith.builds",
    "workflow_path": ".github/workflows/domain-ci.yml",
    "commit": "b" * 40,
    "blob_sha256": "2" * 64,
}
RELEASE_CALLER = {
    "repository": ROOT_IDENTITY,
    "workflow_path": ".github/workflows/release.yml",
    "commit": "c" * 40,
    "blob_sha256": "3" * 64,
}
RELEASE_REUSABLE = {
    "repository": "github.com/hexalith/hexalith.builds",
    "workflow_path": ".github/workflows/domain-release.yml",
    "commit": "d" * 40,
    "blob_sha256": "4" * 64,
}


def _evaluator(caller: dict[str, object], reusable: dict[str, object]) -> dict[str, object]:
    material: dict[str, object] = {
        "caller": caller,
        "reusable": reusable,
        "actions": [],
    }
    return {**material, "definition_digest": HELPER.canonical_sha256(material)}


CI_EVALUATOR = _evaluator(CI_CALLER, CI_REUSABLE)
RELEASE_EVALUATOR = _evaluator(RELEASE_CALLER, RELEASE_REUSABLE)


def _run(*args: str, cwd: pathlib.Path) -> subprocess.CompletedProcess[str]:
    return subprocess.run(
        [*args],
        cwd=cwd,
        check=False,
        text=True,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
    )


def _write_json(path: pathlib.Path, value: object) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, indent=2, sort_keys=True) + "\n", encoding="utf-8")


class ReleaseTimestampParsingTests(unittest.TestCase):
    now = dt.datetime(2026, 5, 19, 12, tzinfo=dt.timezone.utc)

    def test_calendar_and_week_dates_report_date_only_diagnostics(self) -> None:
        for value in (" 2026-05-19 ", "20260519", "2024-02-29", "20240229",
                      "2026-W21", "2026W21", "2026-W21-2", "2026W212",
                      "2020-W53-7", "2020W537"):
            with self.subTest(value=value):
                self.assertEqual(
                    (None, "approved_at must be a timezone-aware ISO-8601 datetime; date-only values are ambiguous"),
                    HELPER.parse_release_timestamp(value, "approved_at", now=self.now),
                )
                self.assertEqual(
                    (None, "expires_at must be a timezone-aware ISO-8601 datetime; date-only values are interpreted ambiguously across release-owner time zones"),
                    HELPER.parse_expiry(value),
                )

    def test_date_only_diagnostics_do_not_depend_on_python_311_date_parsing(self) -> None:
        class LegacyDate(dt.date):
            @classmethod
            def fromisoformat(cls, value: str) -> dt.date:
                if len(value) != 10 or value[4] != "-" or value[7] != "-":
                    raise ValueError("Python 3.10 supports only extended calendar dates")
                return super().fromisoformat(value)

        with unittest.mock.patch.object(HELPER.dt, "date", LegacyDate):
            for value in ("20260519", "2020-W53-7"):
                with self.subTest(value=value):
                    self.assertEqual(
                        (None, "approved_at must be a timezone-aware ISO-8601 datetime; date-only values are ambiguous"),
                        HELPER.parse_release_timestamp(value, "approved_at", now=self.now),
                    )
                    self.assertEqual(
                        (None, "expires_at must be a timezone-aware ISO-8601 datetime; date-only values are interpreted ambiguously across release-owner time zones"),
                        HELPER.parse_expiry(value),
                    )

    def test_invalid_calendar_and_week_dates_do_not_get_date_only_diagnostics(self) -> None:
        for value in ("2026-02-29", "20260229", "2026-W00-1", "2026W218", "2026-W212", "2026W21-2",
                      "2021-W53-1", "2021W531", "9999-W52-7",
                      "2026-05", "2026-139", "２０２６０５１９"):
            with self.subTest(value=value):
                self.assertEqual(
                    (None, f"approved_at must be a timezone-aware ISO-8601 datetime; actual={HELPER.sanitize(value)}"),
                    HELPER.parse_release_timestamp(value, "approved_at", now=self.now),
                )
                self.assertEqual(
                    (None, f"expires_at must be a timezone-aware ISO-8601 datetime; actual={HELPER.sanitize(value)}"),
                    HELPER.parse_expiry(value),
                )

    def test_real_datetimes_keep_utc_offset_and_future_tolerance_rules(self) -> None:
        tolerance = dt.timedelta(minutes=5)
        for value, expected in (
            ("2026-05-19T12:00:00Z", self.now),
            (" 2026-05-19T13:30:00+01:30 ", self.now),
            ("2026-05-19T08:05:00-04:00", self.now + tolerance),
        ):
            with self.subTest(value=value):
                self.assertEqual(
                    (expected, None), HELPER.parse_release_timestamp(value, "approved_at", now=self.now),
                )
                self.assertEqual((expected, None), HELPER.parse_expiry(value))

        self.assertEqual(
            (None, "approved_at must not be in the future"),
            HELPER.parse_release_timestamp("2026-05-19T12:05:00.000001Z", "approved_at", now=self.now),
        )
        self.assertEqual(
            (None, "approved_at must include a timezone offset or Z suffix"),
            HELPER.parse_release_timestamp("2026-05-19T12:00:00", "approved_at", now=self.now),
        )
        self.assertEqual(
            (None, "expires_at must include a timezone offset or Z suffix"),
            HELPER.parse_expiry("2026-05-19T12:00:00"),
        )

    def test_parse_expiry_preserves_fractional_seconds_across_timezones_and_rejects_leap_seconds(self) -> None:
        for value, expected in (
            (
                "2026-12-12T18:00:00.123456Z",
                dt.datetime(2026, 12, 12, 18, 0, 0, 123456, tzinfo=dt.timezone.utc),
            ),
            (
                "2026-12-12T18:00:00.5+00:00",
                dt.datetime(2026, 12, 12, 18, 0, 0, 500000, tzinfo=dt.timezone.utc),
            ),
            (
                "2026-12-12T20:00:00.250000+02:00",
                dt.datetime(2026, 12, 12, 18, 0, 0, 250000, tzinfo=dt.timezone.utc),
            ),
            (
                "2026-12-12T13:00:00.999999-05:00",
                dt.datetime(2026, 12, 12, 18, 0, 0, 999999, tzinfo=dt.timezone.utc),
            ),
        ):
            with self.subTest(value=value):
                self.assertEqual((expected, None), HELPER.parse_expiry(value))

        for leap_value in ("2026-12-31T23:59:60Z", "2026-12-31T23:59:60.500000+00:00"):
            with self.subTest(leap_value=leap_value):
                self.assertEqual(
                    (None, f"expires_at must be a timezone-aware ISO-8601 datetime; actual={HELPER.sanitize(leap_value)}"),
                    HELPER.parse_expiry(leap_value),
                )

        self.assertEqual(
            (None, "expires_at must include a timezone offset or Z suffix"),
            HELPER.parse_expiry("2026-12-12T18:00:00.123456"),
        )


class ReleaseEvidenceV2Tests(unittest.TestCase):
    def setUp(self) -> None:
        self._temporary = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self._temporary.name)
        self._git("init", "-q")
        self._git("config", "user.email", "manifest-v2@example.test")
        self._git("config", "user.name", "Manifest V2 Fixture")

        # Authorize the same caller bytes the candidate will actually commit.
        ci_workflow = self.root / HELPER.CI_WORKFLOW_PATH
        ci_workflow.parent.mkdir(parents=True, exist_ok=True)
        ci_workflow.write_bytes(CI_CALLER_BYTES)
        policy = {
            "schema": HELPER.POLICY_SCHEMA,
            "builds_identity": "github.com/hexalith/hexalith.builds",
            "trusted_identities": [
                {"identity": ROOT_IDENTITY, "local_path": "."},
                {"identity": "github.com/hexalith/hexalith.builds", "local_path": "references/Hexalith.Builds"},
            ],
            "semantic_profiles": {
                ROOT_IDENTITY: "fixture-profile",
                "github.com/hexalith/hexalith.builds": "fixture-profile",
            },
            "profiles": {"fixture-profile": {}},
            "module_build_registry": {
                ROOT_IDENTITY: {
                    "disposition": "evidence-only",
                    "solution": None,
                    "builds_contract_source": "none",
                    "restore_argv": None,
                    "build_argv": None,
                },
                "github.com/hexalith/hexalith.builds": {
                    "disposition": "evidence-only",
                    "solution": None,
                    "builds_contract_source": "none",
                    "restore_argv": None,
                    "build_argv": None,
                },
            },
            "resource_limits": {
                "max_edges": 4096,
                "max_ls_tree_bytes_per_owner_commit": 67108864,
                "max_gitmodules_blob_bytes": 1048576,
                "max_catalog_blob_bytes": 4194304,
                "max_contract_tree_files": 16384,
                "max_contract_tree_blob_bytes": 16777216,
                "max_contract_tree_total_bytes": 268435456,
                "max_workflow_closure_depth": 16,
                "max_workflow_closure_sources": 256,
                "max_workflow_source_blob_bytes": 1048576,
                "max_workflow_source_total_bytes": 16777216,
            },
            "evaluator_authorizations": {
                "ci": [HELPER._authorization_projection(CI_EVALUATOR, "ci")],
                "release": [HELPER._authorization_projection(RELEASE_EVALUATOR, "release")],
                "post_release": [],
            },
        }
        _write_json(self.root / HELPER.POLICY_PATH, policy)
        _write_json(self.root / "eng/release-package-inventory.json", {"packages": []})
        self._git("add", HELPER.POLICY_PATH, "eng/release-package-inventory.json", HELPER.CI_WORKFLOW_PATH)
        self._git("commit", "-q", "-m", "test: seed manifest v2 policy")
        self.base = self._git("rev-parse", "HEAD").stdout.strip()
        self.policy_sha256 = hashlib.sha256(
            self._git("show", f"{self.base}:{HELPER.POLICY_PATH}").stdout.encode("utf-8")
        ).hexdigest()
        for relative in HELPER.RELEASE_DEFINITION_FILES:
            path = self.root / relative
            if not path.exists():
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(f"fixture for {relative}\n", encoding="utf-8")
        self.builds_root = self.root / "references/Hexalith.Builds"
        builds_workflow = self.builds_root / ".github/workflows/domain-release.yml"
        builds_workflow.parent.mkdir(parents=True, exist_ok=True)
        builds_workflow.write_text("name: fixture domain release\n", encoding="utf-8")
        for command in (
            ("init", "-q"),
            ("config", "user.email", "manifest-v3-builds@example.test"),
            ("config", "user.name", "Manifest V3 Builds Fixture"),
            ("add", "."),
            ("commit", "-q", "-m", "test: seed Builds release workflow"),
        ):
            result = _run("git", *command, cwd=self.builds_root)
            self.assertEqual(0, result.returncode, result.stderr)
        self.builds_commit = _run("git", "rev-parse", "HEAD", cwd=self.builds_root).stdout.strip()
        (self.root / ".gitmodules").write_text(
            '[submodule "references/Hexalith.Builds"]\n'
            "\tpath = references/Hexalith.Builds\n"
            "\turl = https://github.com/Hexalith/Hexalith.Builds.git\n",
            encoding="utf-8",
        )
        self._git("add", ".")
        self._git("commit", "-q", "-m", "test: stage exact manifest candidate")
        self.commit = self._git("rev-parse", "HEAD").stdout.strip()

        engine = HELPER._load_dependency_graph_engine()
        loaded_policy = json.loads((self.root / HELPER.POLICY_PATH).read_text(encoding="utf-8"))
        self.graph = engine.collect_graph(self.root, ROOT_IDENTITY, self.commit, loaded_policy)
        self.policy_projection = {
            "schema": HELPER.POLICY_SCHEMA,
            "repository": ROOT_IDENTITY,
            "path": HELPER.POLICY_PATH,
            "commit": self.base,
            "sha256": self.policy_sha256,
        }
        self.ci_evaluator = copy.deepcopy(CI_EVALUATOR)
        self.ci_evaluator["caller"]["commit"] = self.commit
        self.ci_evaluator["definition_digest"] = HELPER.canonical_sha256(
            {key: self.ci_evaluator[key] for key in ("caller", "reusable", "actions")}
        )
        self.handoff = {
            "schema": HELPER.CI_HANDOFF_SCHEMA,
            "run": {
                "repository": ROOT_IDENTITY,
                "workflow_path": HELPER.CI_WORKFLOW_PATH,
                "run_id": 42,
                "run_attempt": 1,
                "event": "push",
                "branch": "main",
                "candidate": self.commit,
            },
            "revisions": {"base": self.base, "candidate": self.commit, "merge_base": None},
            "evaluator": self.ci_evaluator,
            "dependency_policy": self.policy_projection,
            "dependency_graph": self.graph,
        }

    def tearDown(self) -> None:
        self._temporary.cleanup()

    def _git(self, *args: str) -> subprocess.CompletedProcess[str]:
        result = _run("git", *args, cwd=self.root)
        self.assertEqual(0, result.returncode, result.stderr)
        return result

    def _advance_builds_catalog_gitlink(self) -> str:
        catalog = self.builds_root / "Props/Directory.Packages.props"
        catalog.parent.mkdir(parents=True, exist_ok=True)
        catalog.write_text("<Project><!-- fixture catalog-only advance --></Project>\n", encoding="utf-8")
        catalog_workflow = self.builds_root / ".github/workflows/domain-release.yml"
        catalog_workflow.write_text("name: fixture catalog release bytes\n", encoding="utf-8")
        self.assertEqual(0, _run("git", "add", ".", cwd=self.builds_root).returncode)
        self.assertEqual(
            0,
            _run("git", "commit", "-q", "-m", "test: catalog-only Builds commit", cwd=self.builds_root).returncode,
        )
        catalog_sha = _run("git", "rev-parse", "HEAD", cwd=self.builds_root).stdout.strip()
        self.assertNotEqual(self.builds_commit, catalog_sha)
        self._git("add", "references/Hexalith.Builds")
        self._git("commit", "-q", "-m", "test: advance Builds catalog gitlink")
        self.commit = self._git("rev-parse", "HEAD").stdout.strip()
        engine = HELPER._load_dependency_graph_engine()
        loaded_policy = json.loads((self.root / HELPER.POLICY_PATH).read_text(encoding="utf-8"))
        self.graph = engine.collect_graph(self.root, ROOT_IDENTITY, self.commit, loaded_policy)
        self.ci_evaluator["caller"]["commit"] = self.commit
        self.ci_evaluator["definition_digest"] = HELPER.canonical_sha256(
            {key: self.ci_evaluator[key] for key in ("caller", "reusable", "actions")}
        )
        self.handoff["run"]["candidate"] = self.commit
        self.handoff["revisions"]["candidate"] = self.commit
        self.handoff["evaluator"] = self.ci_evaluator
        self.handoff["dependency_graph"] = self.graph
        return catalog_sha

    def _create_builds_execution_checkout(self) -> tuple[str, bytes]:
        execution_root = self.root / ".hexalith/builds-execution"
        workflow = execution_root / ".github/workflows/domain-release.yml"
        workflow.parent.mkdir(parents=True, exist_ok=True)
        execution_bytes = b"name: fixture exact execution release bytes\n"
        workflow.write_bytes(execution_bytes)
        for command in (
            ("init", "-q"),
            ("config", "user.email", "manifest-v3-execution@example.test"),
            ("config", "user.name", "Manifest V3 Execution Fixture"),
            ("add", "."),
            ("commit", "-q", "-m", "test: seed exact Builds execution checkout"),
        ):
            result = _run("git", *command, cwd=execution_root)
            self.assertEqual(0, result.returncode, result.stderr)
        execution_sha = _run("git", "rev-parse", "HEAD", cwd=execution_root).stdout.strip()
        self.assertNotEqual(0, _run("git", "cat-file", "-e", execution_sha, cwd=self.builds_root).returncode)
        return execution_sha, execution_bytes
    def _prepare(self) -> tuple[pathlib.Path, pathlib.Path]:
        package_id = "Hexalith.FrontComposer.Contracts"
        version = "2.0.0"
        signed = self.root / f"nupkgs-signed/{package_id}.{version}.nupkg"
        symbol = self.root / f"nupkgs/{package_id}.{version}.snupkg"
        sbom = self.root / "release-evidence/sbom.json"
        for path, data in (
            (signed, b"signed package"),
            (symbol, b"symbol package"),
            (sbom, b"{}"),
        ):
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
        handoff = self.root / "release-evidence/dependency-release-handoff.json"
        _write_json(handoff, self.handoff)
        pre_manifest = self.root / "release-evidence/pre-manifest.json"
        handoff_hash = hashlib.sha256(handoff.read_bytes()).hexdigest()
        _write_json(
            pre_manifest,
            {
                "manifest_schema": HELPER.MANIFEST_SCHEMA,
                "commit_sha": self.commit,
                "tag": f"v{version}",
                "run_id": "42",
                "workflow_ref": "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/heads/main",
                "sbom_hash": hashlib.sha256(sbom.read_bytes()).hexdigest(),
                "benchmark_summary_hash": "f" * 64,
                "packages": [
                    {
                        "package_id": package_id,
                        "version": version,
                        "commit_sha": self.commit,
                        "artifact_path": str(signed.relative_to(self.root)),
                        "checksum": hashlib.sha256(signed.read_bytes()).hexdigest(),
                        "symbol_artifact": str(symbol.relative_to(self.root)),
                        "symbol_checksum": hashlib.sha256(symbol.read_bytes()).hexdigest(),
                        "sbom_component": package_id,
                        "signing_status": "verified",
                        "timestamp_status": "verified",
                        "attestation_status": "approved-unsupported",
                        "publish_status": "pending",
                    }
                ],
                "release_definition_fingerprints": HELPER.release_definition_fingerprints(self.root),
                "package_set_fingerprint": HELPER.package_set_fingerprint(self.root),
                "helper_version": HELPER.helper_version_record(),
                "dependency_graph": self.graph,
                "dependency_policy": self.policy_projection,
                "workflow_provenance": HELPER._workflow_provenance(
                    self.handoff,
                    handoff_hash,
                    RELEASE_EVALUATOR,
                ),
            },
        )
        sealed_manifest = self.root / "release-evidence/sealed-manifest.json"
        self._seal_fixture(pre_manifest, sealed_manifest)
        return pre_manifest, sealed_manifest

    def _seal_fixture(self, pre_manifest: pathlib.Path, sealed_manifest: pathlib.Path) -> None:
        seal = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "seal-manifest",
            "--manifest",
            str(pre_manifest),
            "--output",
            str(sealed_manifest),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, seal.returncode, seal.stdout + seal.stderr)

    def _assert_current_helper_record(self, payload: dict[str, object]) -> None:
        helper_bytes = (REPOSITORY_ROOT / "eng/release_evidence.py").read_bytes()
        self.assertEqual(
            {"version": HELPER.__version__, "content_sha256": hashlib.sha256(helper_bytes).hexdigest()},
            payload["helper_version"],
        )

    def test_prepare_seal_and_offline_live_verify_round_trip(self) -> None:
        _, sealed = self._prepare()
        payload = json.loads(sealed.read_text(encoding="utf-8"))
        self.assertEqual(HELPER.MANIFEST_SCHEMA, payload["manifest_schema"])
        self.assertEqual(self.graph, payload["dependency_graph"])
        self.assertEqual(self.policy_projection, payload["dependency_policy"])
        self._assert_current_helper_record(payload)
        handoff_hash = hashlib.sha256(
            (self.root / "release-evidence/dependency-release-handoff.json").read_bytes()
        ).hexdigest()
        self.assertEqual(handoff_hash, payload["workflow_provenance"]["ci"]["evidence_sha256"])

        for mode in (("--no-root",), ("--root", str(self.root), "--graph-root", str(self.root))):
            result = _run(
                "python3",
                str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                "verify-manifest",
                "--manifest",
                str(sealed),
                *mode,
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)

    def test_live_verify_reports_malformed_readiness_without_changing_manifest_result(self) -> None:
        _, sealed = self._prepare()
        readiness = self.root / "release-evidence/release-readiness.json"
        report = self.root / "verification-evidence/manifest-verification.json"
        verify = (
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "verify-manifest",
            "--manifest", str(sealed), "--root", str(self.root), "--graph-root", str(self.root),
            "--output", str(report),
        )
        cases = (
            (None, ""),
            ('{"classification":"ready","publish_authorized":true}', ""),
            ('{"classification":"ready","publish_authorized":false}', ""),
            ('{"classification":"blocked","publish_authorized":false}', ""),
            ('{"classification":[', "release readiness evidence is malformed\n"),
            ('{"classification":[],"publish_authorized":false}', "release readiness evidence is malformed\n"),
        )
        for payload, diagnostic in cases:
            with self.subTest(payload=payload):
                if payload is not None:
                    readiness.write_text(payload, encoding="utf-8")
                result = _run(*verify, cwd=REPOSITORY_ROOT)
                self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                self.assertEqual(diagnostic, result.stderr)
                self.assertEqual(
                    {"status": "valid", "diagnostics": []}, json.loads(report.read_text(encoding="utf-8")),
                )

    def test_live_verify_rejects_checksum_outside_release_asset_roots(self) -> None:
        _, sealed = self._prepare()
        checksums = self.root / "release-evidence/checksums.json"
        verify = ("python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "verify-manifest", "--manifest", str(sealed))
        live = (*verify, "--root", str(self.root), "--graph-root", str(self.root))
        _write_json(checksums, {"files": [{"path": "release-evidence/sbom.json", "sha256": "a" * 64}]})
        result = _run(*live, cwd=REPOSITORY_ROOT)
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)

        _write_json(checksums, {"files": [{"path": "docs/not-a-release-asset.json", "sha256": "a" * 64}]})
        result = _run(*live, cwd=REPOSITORY_ROOT)
        self.assertEqual(1, result.returncode, result.stdout + result.stderr)
        self.assertIn("checksum row 1 must use a normalized release asset path", result.stdout)

        offline = _run(*verify, "--no-root", cwd=REPOSITORY_ROOT)
        self.assertEqual(0, offline.returncode, offline.stdout + offline.stderr)

    def _assert_stale_helper_bytes_only_pass_offline(self, pre_manifest: pathlib.Path) -> None:
        payload = json.loads(pre_manifest.read_text(encoding="utf-8"))
        helper_path = REPOSITORY_ROOT / "eng/release_evidence.py"
        # Model different helper bytes under the same semantic version. Use the
        # real sealing command so the old content hash is the only live mismatch.
        previous_helper_bytes = helper_path.read_bytes() + b"\n# Earlier fixture source.\n"
        payload["helper_version"]["content_sha256"] = hashlib.sha256(previous_helper_bytes).hexdigest()
        unsealed = pre_manifest.with_name("stale-helper-pre-manifest.json")
        sealed = pre_manifest.with_name("stale-helper-sealed-manifest.json")
        verification = pre_manifest.with_name("stale-helper-verification.json")
        _write_json(unsealed, payload)
        self._seal_fixture(unsealed, sealed)

        verify = ("python3", str(helper_path), "verify-manifest", "--manifest", str(sealed), "--output", str(verification))
        offline = _run(*verify, "--no-root", cwd=REPOSITORY_ROOT)
        self.assertEqual(0, offline.returncode, offline.stdout + offline.stderr)
        self.assertEqual({"status": "valid", "diagnostics": []}, json.loads(verification.read_text(encoding="utf-8")))

        live = _run(*verify, "--root", str(self.root), "--graph-root", str(self.root), cwd=REPOSITORY_ROOT)
        self.assertEqual(1, live.returncode, live.stdout + live.stderr)
        report = json.loads(verification.read_text(encoding="utf-8"))
        self.assertEqual("invalid", report["status"])
        self.assertEqual(1, len(report["diagnostics"]))
        self.assertIn("release-definition drift: helper_version.content_sha256 drift", report["diagnostics"][0])

    def test_sealed_manifest_with_stale_helper_bytes_only_passes_offline_verification(self) -> None:
        pre_manifest, _ = self._prepare()
        self._assert_stale_helper_bytes_only_pass_offline(pre_manifest)

    def test_historical_v2_cannot_be_reinterpreted_as_unsigned_current_evidence(self) -> None:
        _, sealed = self._prepare()
        payload = json.loads(sealed.read_text(encoding="utf-8"))
        payload.pop("seal")
        row = payload["packages"][0]
        row["artifact_path"] = row["artifact_path"].replace("nupkgs-signed/", "nupkgs/")
        row.pop("signing_status")
        row.pop("timestamp_status")
        payload["seal"] = {
            "algorithm": "sha256",
            "hash": HELPER.canonical_sha256(payload),
            "sealed_at": "2026-08-04T00:00:00+00:00",
        }
        malformed = self.root / "release-evidence/malformed-legacy-v2.json"
        _write_json(malformed, payload)
        result = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest", str(malformed),
            "--no-root",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, result.returncode)
        self.assertIn("signing_status", result.stdout)

    def test_current_prepare_uses_unsigned_candidate_without_author_signing_input(self) -> None:
        catalog_sha = self._advance_builds_catalog_gitlink()
        execution_sha, execution_bytes = self._create_builds_execution_checkout()
        catalog_workflow_bytes = _run(
            "git",
            "show",
            f"{catalog_sha}:.github/workflows/domain-release.yml",
            cwd=self.builds_root,
        ).stdout.encode("utf-8")
        self.assertNotEqual(execution_bytes, catalog_workflow_bytes)
        package_id = "Hexalith.FrontComposer.Contracts"
        filename_version = "2.0.0"
        version = "2.0.0+build.7"
        package = self.root / f"nupkgs/{package_id}.{filename_version}.nupkg"
        symbol = self.root / f"nupkgs/{package_id}.{filename_version}.snupkg"
        sbom = self.root / "release-evidence/sbom.json"
        package.parent.mkdir(parents=True, exist_ok=True)

        def write_archive(path: pathlib.Path, archive_version: str) -> None:
            with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
                archive.writestr(
                    f"{package_id}.nuspec",
                    '<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">'
                    f"<metadata><id>{package_id}</id><version>{archive_version}</version></metadata></package>",
                )
                if path == package:
                    archive.writestr(f"lib/net10.0/{package_id}.dll", b"unsigned candidate")

        write_archive(package, version)
        write_archive(symbol, version)
        sbom.parent.mkdir(parents=True, exist_ok=True)
        sbom.write_bytes(b"{}")
        inventory = self.root / "release-evidence/package-inventory.json"
        checksums = self.root / "release-evidence/checksums.json"
        output = self.root / "release-evidence/current-pre-manifest.json"
        diagnostics = self.root / "release-evidence/current-diagnostics.json"
        _write_json(inventory, {"rows": [{
            "package_id": package_id,
            "packable": True,
            "symbol_required": True,
            "exception": "not-required",
        }]})
        _write_json(checksums, {"files": [
            {"path": str(package.relative_to(self.root)), "sha256": hashlib.sha256(package.read_bytes()).hexdigest()},
            {"path": str(symbol.relative_to(self.root)), "sha256": hashlib.sha256(symbol.read_bytes()).hexdigest()},
            {"path": str(sbom.relative_to(self.root)), "sha256": hashlib.sha256(sbom.read_bytes()).hexdigest()},
        ]})
        source_proof = self.root / "release-evidence/dependency-release-source.json"
        _write_json(source_proof, {
            "schema": HELPER._load_dependency_handoff_engine().SOURCE_PROOF_SCHEMA,
            "run": {
                "repository": ROOT_IDENTITY,
                "workflow_path": HELPER.CI_WORKFLOW_PATH,
                "run_id": 42,
                "run_attempt": 1,
                "event": "push",
                "branch": "main",
                "candidate": self.commit,
            },
            "revisions": {"base": self.base, "candidate": self.commit},
            "dependency_policy": self.policy_projection,
            "dependency_graph": self.graph,
        })

        prepare_command = (
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "prepare-manifest",
            "--inventory", str(inventory),
            "--checksums", str(checksums),
            "--output", str(output),
            "--diagnostics-output", str(diagnostics),
            "--version", version,
            "--root", str(self.root),
            "--graph-root", str(self.root),
            "--commit-sha", self.commit,
            "--source-proof", str(source_proof),
            "--builds-execution-sha", execution_sha,
            "--tag", f"v{version}",
            "--run-id", "42",
            "--workflow-ref", "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/heads/main",
            "--sbom-hash", hashlib.sha256(sbom.read_bytes()).hexdigest(),
            "--benchmark-summary-hash", "f" * 64,
        )
        result = _run(*prepare_command, cwd=REPOSITORY_ROOT)

        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        payload = json.loads(output.read_text(encoding="utf-8"))
        catalog_edges = [
            edge for edge in payload["dependency_graph"]["edges"]
            if edge["depth"] == 1 and edge["path"] == "references/Hexalith.Builds"
        ]
        self.assertEqual([catalog_sha], [edge["commit"] for edge in catalog_edges])
        release_provenance = payload["workflow_provenance"]["release"]
        self.assertEqual(execution_sha, release_provenance["builds_execution_sha"])
        self.assertEqual(execution_sha, release_provenance["reusable"]["commit"])
        self.assertEqual(hashlib.sha256(execution_bytes).hexdigest(), release_provenance["reusable"]["blob_sha256"])
        self.assertNotEqual(
            hashlib.sha256(catalog_workflow_bytes).hexdigest(),
            release_provenance["reusable"]["blob_sha256"],
        )
        self.assertNotEqual(catalog_sha, execution_sha)
        self.assertEqual(HELPER.CURRENT_MANIFEST_SCHEMA, payload["manifest_schema"])
        self._assert_current_helper_record(payload)
        self.assertEqual(version, payload["packages"][0]["version"])
        self.assertEqual(f"v{version}", payload["tag"])
        self.assertEqual(f"nupkgs/{package_id}.{filename_version}.nupkg", payload["packages"][0]["artifact_path"])
        self.assertEqual(f"nupkgs/{package_id}.{filename_version}.snupkg", payload["packages"][0]["symbol_artifact"])
        self.assertEqual(hashlib.sha256(symbol.read_bytes()).hexdigest(), payload["packages"][0]["symbol_checksum"])
        self.assertNotIn("signing_status", payload["packages"][0])
        self.assertNotIn("timestamp_status", payload["packages"][0])
        self.assertEqual(hashlib.sha256(package.read_bytes()).hexdigest(), payload["packages"][0]["checksum"])
        self.assertFalse(diagnostics.exists())

        bundle = self.root / "release-evidence/attestations/run/selected.json"
        bundle.parent.mkdir(parents=True)
        bundle.write_bytes(b'{"fixture":"attestation"}')
        relative_bundle = bundle.relative_to(self.root).as_posix()
        attested = _run(*prepare_command, "--attestation-status", "attested", "--attestation-bundle", relative_bundle,
                        cwd=REPOSITORY_ROOT)
        self.assertEqual(0, attested.returncode, attested.stdout + attested.stderr)
        attested_manifest = json.loads(output.read_text(encoding="utf-8"))
        self.assertEqual({"path": relative_bundle, "sha256": hashlib.sha256(bundle.read_bytes()).hexdigest()},
                         attested_manifest["attestation_bundle"])

        sealed = self.root / "release-evidence/current-sealed-manifest.json"
        seal = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "seal-manifest",
            "--manifest", str(output),
            "--output", str(sealed),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, seal.returncode, seal.stdout + seal.stderr)
        offline = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest", str(sealed),
            "--no-root",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, offline.returncode, offline.stdout + offline.stderr)
        live = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest", str(sealed),
            "--root", str(self.root),
            "--graph-root", str(self.root),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, live.returncode, live.stdout + live.stderr)
        self.assertNotIn("cannot resolve the candidate Builds gitlink", live.stdout + live.stderr)
        self._assert_attestation_scan_on_both_classification_routes(sealed, bundle)
        self._assert_stale_helper_bytes_only_pass_offline(output)

        for artifact in (package, symbol):
            with self.subTest(artifact=artifact.name):
                write_archive(artifact, filename_version + "+wrong.9")
                rows = json.loads(checksums.read_text(encoding="utf-8"))
                artifact_path = artifact.relative_to(self.root).as_posix()
                row = next(item for item in rows["files"] if item["path"] == artifact_path)
                row["sha256"] = hashlib.sha256(artifact.read_bytes()).hexdigest()
                _write_json(checksums, rows)
                rejected = _run(*prepare_command, cwd=REPOSITORY_ROOT)
                self.assertNotEqual(0, rejected.returncode, rejected.stdout + rejected.stderr)
                messages = diagnostics.read_text(encoding="utf-8")
                self.assertIn(f"{artifact_path}: nuspec id/version does not match the exact manifest version",
                              messages)
                write_archive(artifact, version)
                row["sha256"] = hashlib.sha256(artifact.read_bytes()).hexdigest()
                _write_json(checksums, rows)

    def _assert_attestation_scan_on_both_classification_routes(self, sealed: pathlib.Path, bundle: pathlib.Path) -> None:
        evidence_root = sealed.parent
        inventory = evidence_root / "package-inventory.json"
        _write_json(inventory, {**json.loads(inventory.read_text(encoding="utf-8")), "status": "valid"})
        _write_json(evidence_root / "release-verification.json", {"status": "valid"})
        results = evidence_root / "test-results.json"
        _write_json(results, {"status": "valid", "test_count": 1, "trx_present": True})
        source = self.root / "typed-evidence.json"
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        evidence = json.loads(fixtures.read_text(encoding="utf-8"))["base_evidence"]
        evidence["manifest"] = json.loads(sealed.read_text(encoding="utf-8"))
        _write_json(source, evidence)
        output = self.root / "decision.json"
        command = (
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "classify-release", "--require-publishable",
            "--root", str(self.root), "--evidence-root", str(evidence_root), "--output", str(output),
        )
        raw_inputs = (
            "--manifest", str(sealed), "--test-results", str(results), "--attestation-status", "attested",
            "--event-name", "workflow_dispatch", "--ref", "refs/heads/main", "--ref-protected", "true",
            "--run-attempt", "1", "--concurrent-same-version", "false", "--semantic-release-state", "matches",
            "--owner-approved", "true", "--approver", "fixture-owner", "--approval-mechanism", "fixture",
        )
        original = bundle.read_bytes()
        for state, content in (("present", original), ("unsafe", b'{"fixture":"/home/synthetic/evidence"}'), ("missing", None)):
            if content is None:
                bundle.unlink()
            else:
                bundle.write_bytes(content)
            for mode, inputs in (("raw", raw_inputs), ("typed", ("--evidence", str(source)))):
                with self.subTest(state=state, mode=mode):
                    classified = _run(*command, *inputs, cwd=REPOSITORY_ROOT)
                    good = state == "present"
                    self.assertEqual(0 if good else 1, classified.returncode, classified.stdout + classified.stderr)
                    decision = json.loads(output.read_text(encoding="utf-8"))
                    self.assertEqual(good, decision["publish_authorized"], decision)
                    blockers = decision["grouped_reasons"]["blocking"]
                    if state == "missing":
                        self.assertTrue(any("selected attestation bundle is missing" in item for item in blockers), blockers)
                    if state == "unsafe":
                        self.assertNotIn("/home/synthetic/evidence", classified.stderr + output.read_text(encoding="utf-8"))
                        self.assertTrue(any("redaction" in item and "unsafe" in item for item in blockers), blockers)
        bundle.write_bytes(original)

    def test_prepare_manifest_and_classify_release_cross_check_test_count(self) -> None:
        execution_sha, _ = self._create_builds_execution_checkout()
        package_id = "Hexalith.FrontComposer.Contracts"
        version = "3.0.0"
        package = self.root / f"nupkgs/{package_id}.{version}.nupkg"
        symbol = self.root / f"nupkgs/{package_id}.{version}.snupkg"
        sbom = self.root / "release-evidence/sbom/bom.json"
        package.parent.mkdir(parents=True, exist_ok=True)
        for artifact in (package, symbol):
            with zipfile.ZipFile(artifact, "w", compression=zipfile.ZIP_DEFLATED) as archive:
                archive.writestr(
                    f"{package_id}.nuspec",
                    '<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">'
                    f"<metadata><id>{package_id}</id><version>{version}</version></metadata></package>",
                )
        sbom.parent.mkdir(parents=True, exist_ok=True)
        sbom.write_bytes(b"{}")
        evidence_root = self.root / "release-evidence"
        inventory = evidence_root / "package-inventory.json"
        checksums = evidence_root / "checksums.json"
        output = evidence_root / "test-count-pre-manifest.json"
        diagnostics = evidence_root / "test-count-diagnostics.json"
        _write_json(inventory, {
            "status": "valid",
            "rows": [{
                "package_id": package_id,
                "packable": True,
                "symbol_required": True,
                "exception": "not-required",
            }],
        })
        _write_json(evidence_root / "release-verification.json", {"status": "valid"})
        _write_json(checksums, {"files": [
            {"path": str(package.relative_to(self.root)), "sha256": hashlib.sha256(package.read_bytes()).hexdigest()},
            {"path": str(symbol.relative_to(self.root)), "sha256": hashlib.sha256(symbol.read_bytes()).hexdigest()},
            {"path": str(sbom.relative_to(self.root)), "sha256": hashlib.sha256(sbom.read_bytes()).hexdigest()},
        ]})
        source_proof = evidence_root / "dependency-release-source.json"
        _write_json(source_proof, {
            "schema": HELPER._load_dependency_handoff_engine().SOURCE_PROOF_SCHEMA,
            "run": {
                "repository": ROOT_IDENTITY,
                "workflow_path": HELPER.CI_WORKFLOW_PATH,
                "run_id": 42,
                "run_attempt": 1,
                "event": "push",
                "branch": "main",
                "candidate": self.commit,
            },
            "revisions": {"base": self.base, "candidate": self.commit},
            "dependency_policy": self.policy_projection,
            "dependency_graph": self.graph,
        })
        bundle = evidence_root / "attestations/run/selected.json"
        bundle.parent.mkdir(parents=True, exist_ok=True)
        bundle.write_bytes(b'{"fixture":"attestation"}')
        results = evidence_root / "test-results.json"
        _write_json(results, {"status": "valid", "test_count": 12, "trx_present": True})

        prepare_base = (
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "prepare-manifest",
            "--inventory", str(inventory),
            "--checksums", str(checksums),
            "--output", str(output),
            "--diagnostics-output", str(diagnostics),
            "--version", version,
            "--root", str(self.root),
            "--graph-root", str(self.root),
            "--commit-sha", self.commit,
            "--source-proof", str(source_proof),
            "--builds-execution-sha", execution_sha,
            "--tag", f"v{version}",
            "--run-id", "42",
            "--workflow-ref", "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/heads/main",
            "--sbom-hash", hashlib.sha256(sbom.read_bytes()).hexdigest(),
            "--benchmark-summary-hash", "f" * 64,
            "--attestation-status", "attested",
            "--attestation-bundle", bundle.relative_to(self.root).as_posix(),
        )

        # Disagreement between --test-count and test_payload.test_count fails closed at prepare time.
        conflict = _run(*prepare_base, "--test-results", str(results), "--test-count", "9", cwd=REPOSITORY_ROOT)
        self.assertEqual(1, conflict.returncode, conflict.stdout + conflict.stderr)
        self.assertIn(
            "prepare-manifest --test-count (9) does not match test_payload.test_count (12)",
            diagnostics.read_text(encoding="utf-8"),
        )

        # Boolean test_payload.test_count fails closed at prepare time.
        bad_results = evidence_root / "bad-test-results.json"
        _write_json(bad_results, {"status": "valid", "test_count": True, "trx_present": True})
        boolean_prepare = _run(*prepare_base, "--test-results", str(bad_results), cwd=REPOSITORY_ROOT)
        self.assertEqual(1, boolean_prepare.returncode, boolean_prepare.stdout + boolean_prepare.stderr)
        self.assertIn("test_payload.test_count must not be boolean", diagnostics.read_text(encoding="utf-8"))
        bad_results.unlink()

        # Matching --test-results and --test-count binds test_count into the sealed manifest.
        diagnostics.unlink()
        prepared = _run(*prepare_base, "--test-results", str(results), "--test-count", "12", cwd=REPOSITORY_ROOT)
        self.assertEqual(0, prepared.returncode, prepared.stdout + prepared.stderr)
        self.assertEqual(12, json.loads(output.read_text(encoding="utf-8"))["test_count"])

        sealed = evidence_root / "test-count-sealed-manifest.json"
        self.assertEqual(0, _run(
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "seal-manifest",
            "--manifest", str(output), "--output", str(sealed),
            cwd=REPOSITORY_ROOT,
        ).returncode)
        self.assertEqual(0, _run(
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "verify-manifest",
            "--manifest", str(sealed), "--root", str(self.root), "--graph-root", str(self.root),
            cwd=REPOSITORY_ROOT,
        ).returncode)

        decision_file = self.root / "test-count-decision.json"
        classify_cmd = (
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "classify-release",
            "--require-publishable",
            "--root", str(self.root),
            "--evidence-root", str(evidence_root),
            "--manifest", str(sealed),
            "--test-results", str(results),
            "--output", str(decision_file),
            "--attestation-status", "attested",
            "--event-name", "workflow_dispatch",
            "--ref", "refs/heads/main",
            "--ref-protected", "true",
            "--run-attempt", "1",
            "--concurrent-same-version", "false",
            "--semantic-release-state", "matches",
            "--owner-approved", "true",
            "--approver", "fixture-owner",
            "--approval-mechanism", "fixture",
        )

        # Matching test_payload.test_count authorizes publication cleanly.
        matched = _run(*classify_cmd, cwd=REPOSITORY_ROOT)
        self.assertEqual(0, matched.returncode, matched.stdout + matched.stderr)
        matched_decision = json.loads(decision_file.read_text(encoding="utf-8"))
        self.assertEqual("ready", matched_decision["classification"], matched_decision)
        self.assertTrue(matched_decision["publish_authorized"], matched_decision)

        # Mismatched or boolean test_payload.test_count fails closed.
        for tampered_count, expected_fragment in (
            (7, "manifest.test_count (12) does not match test_payload.test_count (7)"),
            (True, "test_count must not be boolean; actual=True"),
            ("unknown", "test_count must be numeric; actual=unknown"),
        ):
            with self.subTest(tampered_count=tampered_count):
                _write_json(results, {"status": "valid", "test_count": tampered_count, "trx_present": True})
                rejected = _run(*classify_cmd, cwd=REPOSITORY_ROOT)
                self.assertEqual(1, rejected.returncode, rejected.stdout + rejected.stderr)
                decision = json.loads(decision_file.read_text(encoding="utf-8"))
                self.assertEqual("blocked", decision["classification"], decision)
                self.assertFalse(decision["publish_authorized"], decision)
                blockers = decision["grouped_reasons"]["blocking"]
                self.assertTrue(any(expected_fragment in item for item in blockers), blockers)

    def test_offline_accepts_structural_graph_but_live_rejects_exact_graph_drift(self) -> None:
        _, sealed = self._prepare()
        payload = json.loads(sealed.read_text(encoding="utf-8"))
        edge = {
            "owner_repository": ROOT_IDENTITY,
            "owner_commit": self.commit,
            "path": "references/Fake",
            "repository": "github.com/hexalith/fake",
            "commit": "9" * 40,
            "depth": 1,
        }
        graph = payload["dependency_graph"]
        graph["edges"] = [edge]
        graph["edge_count"] = 1
        graph["graph_digest"] = HELPER.canonical_sha256(
            {key: graph[key] for key in ("schema", "root", "edge_count", "edges")}
        )
        payload.pop("seal")
        unsealed = self.root / "release-evidence/drifted-pre-manifest.json"
        drifted = self.root / "release-evidence/drifted-sealed-manifest.json"
        _write_json(unsealed, payload)
        seal = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "seal-manifest",
            "--manifest",
            str(unsealed),
            "--output",
            str(drifted),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, seal.returncode, seal.stdout + seal.stderr)
        offline = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest",
            str(drifted),
            "--no-root",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, offline.returncode, offline.stdout + offline.stderr)
        live = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest",
            str(drifted),
            "--root",
            str(self.root),
            "--graph-root",
            str(self.root),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, live.returncode)
        self.assertIn("dependency-graph drift", live.stdout)

    def test_v3_source_provenance_binds_exact_ci_and_builds_identity(self) -> None:
        _, sealed = self._prepare()
        payload = json.loads(sealed.read_text(encoding="utf-8"))
        payload.pop("seal")
        builds_sha = "d" * 40
        ci = {
            "run": {
                "repository": ROOT_IDENTITY,
                "workflow_path": ".github/workflows/ci.yml",
                "run_id": 42,
                "run_attempt": 1,
                "event": "push",
                "branch": "main",
                "head_sha": self.commit,
            },
            "evidence_sha256": "e" * 64,
        }
        release = {
            "caller": {
                "repository": ROOT_IDENTITY,
                "workflow_path": ".github/workflows/release.yml",
                "commit": self.commit,
                "blob_sha256": "1" * 64,
            },
            "reusable": {
                "repository": "github.com/hexalith/hexalith.builds",
                "workflow_path": ".github/workflows/domain-release.yml",
                "commit": builds_sha,
                "blob_sha256": "2" * 64,
            },
            "builds_execution_sha": builds_sha,
        }
        payload["manifest_schema"] = HELPER.CURRENT_MANIFEST_SCHEMA
        for package in payload["packages"]:
            package["artifact_path"] = package["artifact_path"].replace("nupkgs-signed/", "nupkgs/")
            package.pop("signing_status")
            package.pop("timestamp_status")
        payload["workflow_provenance"] = {
            "ci": ci,
            "release": release,
            "definition_digest": HELPER.canonical_sha256({"ci": ci, "release": release}),
        }
        self.assertEqual([], HELPER._manifest_v2_diagnostics(payload, require_seal=False))
        nested = copy.deepcopy(payload)
        nested["packages"][0]["artifact_path"] = nested["packages"][0]["artifact_path"].replace(
            "nupkgs/", "nupkgs/nested/",
        )
        nested_diagnostics = HELPER.manifest_diagnostics(nested, enforce_v2=True)
        self.assertTrue(any("normalized nupkgs/*.nupkg" in item for item in nested_diagnostics), nested_diagnostics)
        drifted = copy.deepcopy(payload)
        drifted["workflow_provenance"]["release"]["builds_execution_sha"] = "f" * 40
        diagnostics = HELPER._manifest_v2_diagnostics(drifted, require_seal=False)
        self.assertTrue(any("Builds identity mismatch" in item for item in diagnostics), diagnostics)

    def test_source_provenance_accepts_catalog_gitlink_distinct_from_execution_sha(self) -> None:
        catalog_sha = self._advance_builds_catalog_gitlink()
        proof = {"run": self.handoff["run"]}
        provenance = HELPER._source_workflow_provenance(proof, "e" * 64, self.root, self.builds_commit)
        execution_bytes = _run(
            "git",
            "show",
            f"{self.builds_commit}:.github/workflows/domain-release.yml",
            cwd=self.builds_root,
        ).stdout.encode("utf-8")
        catalog_bytes = _run(
            "git",
            "show",
            f"{catalog_sha}:.github/workflows/domain-release.yml",
            cwd=self.builds_root,
        ).stdout.encode("utf-8")
        self.assertNotEqual(catalog_sha, self.builds_commit)
        self.assertNotEqual(execution_bytes, catalog_bytes)
        self.assertEqual(self.builds_commit, provenance["release"]["builds_execution_sha"])
        self.assertEqual(self.builds_commit, provenance["release"]["reusable"]["commit"])
        self.assertEqual(
            hashlib.sha256(execution_bytes).hexdigest(),
            provenance["release"]["reusable"]["blob_sha256"],
        )

    def test_current_provenance_projects_authenticated_handoff_into_v3_shape(self) -> None:
        caller_bytes = self._git("show", f"{self.commit}:.github/workflows/release.yml").stdout.encode("utf-8")
        reusable_bytes = _run(
            "git",
            "show",
            f"{self.builds_commit}:.github/workflows/domain-release.yml",
            cwd=self.builds_root,
        ).stdout.encode("utf-8")
        evaluator = _evaluator(
            {
                "repository": ROOT_IDENTITY,
                "workflow_path": ".github/workflows/release.yml",
                "commit": self.commit,
                "blob_sha256": hashlib.sha256(caller_bytes).hexdigest(),
            },
            {
                "repository": "github.com/hexalith/hexalith.builds",
                "workflow_path": ".github/workflows/domain-release.yml",
                "commit": self.builds_commit,
                "blob_sha256": hashlib.sha256(reusable_bytes).hexdigest(),
            },
        )

        provenance = HELPER._current_workflow_provenance(
            self.handoff,
            "e" * 64,
            evaluator,
            self.root,
            self.builds_commit,
        )

        diagnostics: list[str] = []
        HELPER._validate_source_workflow_provenance(provenance, diagnostics)
        self.assertEqual([], diagnostics)
        self.assertEqual(
            {"run", "evidence_sha256"},
            set(provenance["ci"]),
        )
        self.assertEqual(
            {"caller", "reusable", "builds_execution_sha"},
            set(provenance["release"]),
        )
        evidence = self.root / "release-evidence/dependency-release-source.json"
        _write_json(evidence, self.handoff)
        manifest = {
            "manifest_schema": HELPER.CURRENT_MANIFEST_SCHEMA,
            "commit_sha": self.commit,
            "dependency_graph": self.graph,
            "dependency_policy": self.policy_projection,
            "workflow_provenance": HELPER._current_workflow_provenance(
                self.handoff,
                hashlib.sha256(evidence.read_bytes()).hexdigest(),
                evaluator,
                self.root,
                self.builds_commit,
            ),
        }
        self.assertEqual([], HELPER._live_manifest_v2_diagnostics(manifest, self.root))

        mismatched = copy.deepcopy(evaluator)
        mismatched["caller"]["blob_sha256"] = "f" * 64
        with self.assertRaisesRegex(ValueError, "caller differs"):
            HELPER._current_workflow_provenance(
                self.handoff,
                "e" * 64,
                mismatched,
                self.root,
                self.builds_commit,
            )

    def _prepare_handoff_cli_fixture(self) -> dict[str, object]:
        caller_bytes = self._git("show", f"{self.commit}:.github/workflows/release.yml").stdout.encode("utf-8")
        reusable_bytes = _run(
            "git",
            "show",
            f"{self.builds_commit}:.github/workflows/domain-release.yml",
            cwd=self.builds_root,
        ).stdout.encode("utf-8")
        policy_path = self.root / HELPER.POLICY_PATH
        policy = json.loads(policy_path.read_text(encoding="utf-8"))
        release_evaluator_seed = _evaluator(
            {
                "repository": ROOT_IDENTITY,
                "workflow_path": ".github/workflows/release.yml",
                "commit": self.commit,
                "blob_sha256": hashlib.sha256(caller_bytes).hexdigest(),
            },
            {
                "repository": "github.com/hexalith/hexalith.builds",
                "workflow_path": ".github/workflows/domain-release.yml",
                "commit": self.builds_commit,
                "blob_sha256": hashlib.sha256(reusable_bytes).hexdigest(),
            },
        )
        policy["evaluator_authorizations"]["release"] = [
            HELPER._authorization_projection(release_evaluator_seed, "release"),
        ]
        _write_json(policy_path, policy)
        self._git("add", HELPER.POLICY_PATH)
        self._git("commit", "-q", "-m", "test: authorize exact release evaluator in base policy")
        base_commit = self._git("rev-parse", "HEAD").stdout.strip()
        policy_sha256 = hashlib.sha256(
            self._git("show", f"{base_commit}:{HELPER.POLICY_PATH}").stdout.encode("utf-8")
        ).hexdigest()
        (self.root / "candidate-marker.txt").write_text("handoff cli candidate\n", encoding="utf-8")
        self._git("add", "candidate-marker.txt")
        self._git("commit", "-q", "-m", "test: advance candidate after base policy")
        candidate_commit = self._git("rev-parse", "HEAD").stdout.strip()

        engine = HELPER._load_dependency_graph_engine()
        graph = engine.collect_graph(self.root, ROOT_IDENTITY, candidate_commit, policy, event_base=base_commit)
        policy_projection = {
            "schema": HELPER.POLICY_SCHEMA,
            "repository": ROOT_IDENTITY,
            "path": HELPER.POLICY_PATH,
            "commit": base_commit,
            "sha256": policy_sha256,
        }
        ci_evaluator = copy.deepcopy(CI_EVALUATOR)
        ci_evaluator["caller"]["commit"] = candidate_commit
        ci_evaluator["definition_digest"] = HELPER.canonical_sha256(
            {key: ci_evaluator[key] for key in ("caller", "reusable", "actions")}
        )
        release_evaluator = _evaluator(
            {
                "repository": ROOT_IDENTITY,
                "workflow_path": ".github/workflows/release.yml",
                "commit": candidate_commit,
                "blob_sha256": hashlib.sha256(caller_bytes).hexdigest(),
            },
            {
                "repository": "github.com/hexalith/hexalith.builds",
                "workflow_path": ".github/workflows/domain-release.yml",
                "commit": self.builds_commit,
                "blob_sha256": hashlib.sha256(reusable_bytes).hexdigest(),
            },
        )
        handoff_payload = {
            "schema": HELPER.CI_HANDOFF_SCHEMA,
            "run": {
                "repository": ROOT_IDENTITY,
                "workflow_path": HELPER.CI_WORKFLOW_PATH,
                "run_id": 42,
                "run_attempt": 1,
                "event": "push",
                "branch": "main",
                "candidate": candidate_commit,
            },
            "revisions": {"base": base_commit, "candidate": candidate_commit, "merge_base": None},
            "evaluator": ci_evaluator,
            "dependency_policy": policy_projection,
            "dependency_graph": graph,
        }
        source_proof_payload = {
            "schema": HELPER._load_dependency_handoff_engine().SOURCE_PROOF_SCHEMA,
            "run": dict(handoff_payload["run"]),
            "revisions": {"base": base_commit, "candidate": candidate_commit},
            "dependency_policy": policy_projection,
            "dependency_graph": graph,
        }
        package_id = "Hexalith.FrontComposer.Contracts"
        version = "2.0.0"
        package = self.root / f"nupkgs/{package_id}.{version}.nupkg"
        symbol = self.root / f"nupkgs/{package_id}.{version}.snupkg"
        sbom = self.root / "release-evidence/sbom.json"
        for path, data in (
            (package, b"unsigned package bytes"),
            (symbol, b"symbol package bytes"),
            (sbom, b"{}"),
        ):
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
        inventory = self.root / "release-evidence/package-inventory.json"
        checksums = self.root / "release-evidence/checksums.json"
        handoff_path = self.root / "release-evidence/input-ci-handoff.json"
        evaluator_path = self.root / "release-evidence/input-release-evaluator.json"
        source_proof_path = self.root / "release-evidence/input-source-proof.json"
        output = self.root / "release-evidence/handoff-pre-manifest.json"
        diagnostics = self.root / "release-evidence/handoff-diagnostics.json"
        _write_json(inventory, {"rows": [{
            "package_id": package_id,
            "packable": True,
            "symbol_required": True,
            "exception": "not-required",
        }]})
        _write_json(checksums, {"files": [
            {"path": str(package.relative_to(self.root)), "sha256": hashlib.sha256(package.read_bytes()).hexdigest()},
            {"path": str(symbol.relative_to(self.root)), "sha256": hashlib.sha256(symbol.read_bytes()).hexdigest()},
            {"path": str(sbom.relative_to(self.root)), "sha256": hashlib.sha256(sbom.read_bytes()).hexdigest()},
        ]})
        _write_json(handoff_path, handoff_payload)
        _write_json(evaluator_path, release_evaluator)
        _write_json(source_proof_path, source_proof_payload)
        base_cmd = (
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "prepare-manifest",
            "--inventory", str(inventory),
            "--checksums", str(checksums),
            "--output", str(output),
            "--diagnostics-output", str(diagnostics),
            "--version", version,
            "--root", str(self.root),
            "--graph-root", str(self.root),
            "--commit-sha", candidate_commit,
            "--tag", f"v{version}",
            "--run-id", "42",
            "--workflow-ref", "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/heads/main",
            "--sbom-hash", hashlib.sha256(sbom.read_bytes()).hexdigest(),
            "--benchmark-summary-hash", "f" * 64,
        )
        return {
            "base_commit": base_commit,
            "base_cmd": base_cmd,
            "candidate_commit": candidate_commit,
            "diagnostics": diagnostics,
            "evaluator_path": evaluator_path,
            "handoff_path": handoff_path,
            "handoff_payload": handoff_payload,
            "output": output,
            "policy": policy,
            "policy_projection": policy_projection,
            "release_evaluator": release_evaluator,
            "source_proof_path": source_proof_path,
        }

    def test_prepare_manifest_ci_handoff_translates_to_v3_and_seals_cleanly(self) -> None:
        fixture = self._prepare_handoff_cli_fixture()
        handoff_path = fixture["handoff_path"]
        evaluator_path = fixture["evaluator_path"]
        output = fixture["output"]
        diagnostics = fixture["diagnostics"]

        result = _run(
            *fixture["base_cmd"],
            "--ci-handoff", str(handoff_path),
            "--release-evaluator", str(evaluator_path),
            "--builds-execution-sha", self.builds_commit,
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertFalse(diagnostics.exists())
        manifest = json.loads(output.read_text(encoding="utf-8"))
        self.assertEqual(HELPER.CURRENT_MANIFEST_SCHEMA, manifest["manifest_schema"])
        self.assertEqual({"run", "evidence_sha256"}, set(manifest["workflow_provenance"]["ci"]))
        self.assertEqual(
            {"caller", "reusable", "builds_execution_sha"},
            set(manifest["workflow_provenance"]["release"]),
        )
        self.assertEqual(
            hashlib.sha256(handoff_path.read_bytes()).hexdigest(),
            manifest["workflow_provenance"]["ci"]["evidence_sha256"],
        )

        sealed = self.root / "release-evidence/handoff-sealed-manifest.json"
        seal = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "seal-manifest",
            "--manifest", str(output),
            "--output", str(sealed),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, seal.returncode, seal.stdout + seal.stderr)
        offline = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest", str(sealed),
            "--no-root",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, offline.returncode, offline.stdout + offline.stderr)

        staged = self.root / "release-evidence/dependency-release-source.json"
        staged.write_bytes(handoff_path.read_bytes())
        live = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest", str(sealed),
            "--root", str(self.root),
            "--graph-root", str(self.root),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, live.returncode, live.stdout + live.stderr)

    def test_prepare_manifest_ci_handoff_fails_closed_without_emitting_v2_provenance(self) -> None:
        fixture = self._prepare_handoff_cli_fixture()
        handoff_path = fixture["handoff_path"]
        evaluator_path = fixture["evaluator_path"]
        source_proof_path = fixture["source_proof_path"]
        output = fixture["output"]
        diagnostics = fixture["diagnostics"]
        sealed = self.root / "release-evidence/rejected-sealed-manifest.json"

        cases = (
            (
                "legacy_handoff_without_builds_execution_sha",
                ("--ci-handoff", str(handoff_path), "--release-evaluator", str(evaluator_path)),
                "builds-execution-sha is required with authenticated CI handoff evidence",
            ),
            (
                "handoff_without_release_evaluator",
                ("--ci-handoff", str(handoff_path), "--builds-execution-sha", self.builds_commit),
                "active-policy-authorized Release evaluator evidence is required",
            ),
            (
                "source_proof_combined_with_ci_handoff",
                (
                    "--source-proof", str(source_proof_path),
                    "--ci-handoff", str(handoff_path),
                    "--builds-execution-sha", self.builds_commit,
                ),
                "--source-proof cannot be combined with --ci-handoff or --release-evaluator",
            ),
            (
                "source_proof_combined_with_release_evaluator",
                (
                    "--source-proof", str(source_proof_path),
                    "--release-evaluator", str(evaluator_path),
                    "--builds-execution-sha", self.builds_commit,
                ),
                "--source-proof cannot be combined with --ci-handoff or --release-evaluator",
            ),
            (
                "source_proof_combined_with_both_handoff_flags",
                (
                    "--source-proof", str(source_proof_path),
                    "--ci-handoff", str(handoff_path),
                    "--release-evaluator", str(evaluator_path),
                    "--builds-execution-sha", self.builds_commit,
                ),
                "--source-proof cannot be combined with --ci-handoff or --release-evaluator",
            ),
        )
        for name, extra_args, expected_diagnostic in cases:
            with self.subTest(case=name):
                diagnostics.unlink(missing_ok=True)
                sealed.unlink(missing_ok=True)
                result = _run(*fixture["base_cmd"], *extra_args, cwd=REPOSITORY_ROOT)
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                diag_payload = json.loads(diagnostics.read_text(encoding="utf-8"))
                self.assertTrue(
                    any(expected_diagnostic in item for item in diag_payload["diagnostics"]),
                    diag_payload,
                )
                manifest = json.loads(output.read_text(encoding="utf-8"))
                self.assertEqual(HELPER.CURRENT_MANIFEST_SCHEMA, manifest["manifest_schema"])
                self.assertIsNone(manifest["workflow_provenance"])
                seal = _run(
                    "python3",
                    str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                    "seal-manifest",
                    "--manifest", str(output),
                    "--output", str(sealed),
                    cwd=REPOSITORY_ROOT,
                )
                self.assertEqual(1, seal.returncode, seal.stdout + seal.stderr)
                self.assertFalse(sealed.exists())

        # Modify committed .github/workflows/ci.yml on a new candidate commit while keeping
        # the prior CI evaluator authorized in the active policy and referenced in the handoff.
        (self.root / HELPER.CI_WORKFLOW_PATH).write_bytes(b"name: modified candidate CI\n")
        self._git("add", HELPER.CI_WORKFLOW_PATH)
        self._git("commit", "-q", "-m", "test: drift committed CI caller workflow")
        drifted_commit = self._git("rev-parse", "HEAD").stdout.strip()
        engine = HELPER._load_dependency_graph_engine()
        drifted_graph = engine.collect_graph(
            self.root, ROOT_IDENTITY, drifted_commit, fixture["policy"], event_base=fixture["base_commit"],
        )
        drifted_handoff = copy.deepcopy(fixture["handoff_payload"])
        drifted_handoff["run"]["candidate"] = drifted_commit
        drifted_handoff["revisions"]["candidate"] = drifted_commit
        drifted_handoff["dependency_graph"] = drifted_graph
        drifted_handoff["evaluator"]["caller"]["commit"] = drifted_commit
        drifted_handoff["evaluator"]["definition_digest"] = HELPER.canonical_sha256(
            {key: drifted_handoff["evaluator"][key] for key in ("caller", "reusable", "actions")}
        )
        drifted_evaluator = copy.deepcopy(fixture["release_evaluator"])
        drifted_evaluator["caller"]["commit"] = drifted_commit
        drifted_evaluator["definition_digest"] = HELPER.canonical_sha256(
            {key: drifted_evaluator[key] for key in ("caller", "reusable", "actions")}
        )
        _write_json(handoff_path, drifted_handoff)
        _write_json(evaluator_path, drifted_evaluator)
        drifted_cmd = list(fixture["base_cmd"])
        commit_idx = drifted_cmd.index("--commit-sha")
        drifted_cmd[commit_idx + 1] = drifted_commit

        diagnostics.unlink(missing_ok=True)
        sealed.unlink(missing_ok=True)
        drifted_result = _run(
            *drifted_cmd,
            "--ci-handoff", str(handoff_path),
            "--release-evaluator", str(evaluator_path),
            "--builds-execution-sha", self.builds_commit,
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, drifted_result.returncode, drifted_result.stdout + drifted_result.stderr)
        diag_payload = json.loads(diagnostics.read_text(encoding="utf-8"))
        self.assertTrue(
            any("CI handoff evaluator caller hash differs from committed candidate workflow" in item
                for item in diag_payload["diagnostics"]),
            diag_payload,
        )
        manifest = json.loads(output.read_text(encoding="utf-8"))
        self.assertIsNone(manifest["workflow_provenance"])
        seal = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "seal-manifest",
            "--manifest", str(output),
            "--output", str(sealed),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, seal.returncode, seal.stdout + seal.stderr)
        self.assertFalse(sealed.exists())

    def test_source_provenance_rejects_unresolvable_execution_commit(self) -> None:
        proof = {"run": self.handoff["run"]}
        with self.assertRaisesRegex(ValueError, "cannot resolve exact Builds execution commit"):
            HELPER._source_workflow_provenance(proof, "e" * 64, self.root, "f" * 40)

    def _local_publisher_fixture(self) -> tuple[dict, dict, str]:
        caller_path = ".github/workflows/release.yml"
        publisher_path = ".github/workflows/release-publish.yml"
        (self.root / caller_path).write_bytes(
            b"jobs:\n  publish:\n    uses: ./.github/workflows/release-publish.yml\n",
        )
        (self.root / publisher_path).write_bytes(b"name: local publisher\n")
        self._git("add", caller_path, publisher_path)
        self._git("commit", "-q", "-m", "test: introduce local publisher")
        publisher_commit = self._git("rev-parse", "HEAD").stdout.strip()
        (self.root / "later-source.txt").write_text("unchanged publisher\n", encoding="utf-8")
        self._git("add", "later-source.txt")
        self._git("commit", "-q", "-m", "test: advance caller")
        (self.root / "later-provenance.txt").write_text("still unchanged publisher\n", encoding="utf-8")
        self._git("add", "later-provenance.txt")
        self._git("commit", "-q", "-m", "test: advance publisher fixture again")
        candidate = self._git("rev-parse", "HEAD").stdout.strip()
        caller_blob = hashlib.sha256(
            self._git("show", f"{candidate}:{caller_path}").stdout.encode("utf-8")
        ).hexdigest()
        publisher_blob = hashlib.sha256(
            self._git("show", f"{publisher_commit}:{publisher_path}").stdout.encode("utf-8")
        ).hexdigest()
        evaluator = _evaluator(
            {
                "repository": ROOT_IDENTITY,
                "workflow_path": caller_path,
                "commit": candidate,
                "blob_sha256": caller_blob,
            },
            {
                "repository": ROOT_IDENTITY,
                "workflow_path": publisher_path,
                "commit": publisher_commit,
                "blob_sha256": publisher_blob,
            },
        )
        handoff = copy.deepcopy(self.handoff)
        handoff["run"]["candidate"] = candidate
        handoff["revisions"]["candidate"] = candidate
        policy = json.loads((self.root / HELPER.POLICY_PATH).read_text(encoding="utf-8"))
        graph = HELPER._load_dependency_graph_engine().collect_graph(
            self.root, ROOT_IDENTITY, candidate, policy,
        )
        handoff["dependency_graph"] = graph
        handoff["evaluator"]["caller"]["commit"] = candidate
        handoff["evaluator"]["definition_digest"] = HELPER.canonical_sha256(
            {key: handoff["evaluator"][key] for key in ("caller", "reusable", "actions")}
        )
        evidence = self.root / "release-evidence/dependency-release-source.json"
        _write_json(evidence, handoff)
        evidence_sha256 = hashlib.sha256(evidence.read_bytes()).hexdigest()
        return handoff, evaluator, evidence_sha256

    def test_current_provenance_accepts_unchanged_local_publisher_from_ancestor(self) -> None:
        handoff, evaluator, evidence_sha256 = self._local_publisher_fixture()
        candidate = evaluator["caller"]["commit"]
        self.assertNotEqual(candidate, evaluator["reusable"]["commit"])
        self.assertNotEqual(self._git("rev-parse", f"{candidate}^").stdout.strip(), evaluator["reusable"]["commit"])
        provenance = HELPER._current_workflow_provenance(
            handoff, evidence_sha256, evaluator, self.root, self.builds_commit,
        )
        self.assertEqual(candidate, provenance["release"]["reusable"]["commit"])
        diagnostics: list[str] = []
        HELPER._validate_source_workflow_provenance(provenance, diagnostics)
        self.assertEqual([], diagnostics)
        manifest = {
            "manifest_schema": HELPER.CURRENT_MANIFEST_SCHEMA,
            "commit_sha": candidate,
            "dependency_graph": handoff["dependency_graph"],
            "dependency_policy": self.policy_projection,
            "workflow_provenance": provenance,
        }
        self.assertEqual([], HELPER._live_manifest_v2_diagnostics(manifest, self.root))

        mismatched = copy.deepcopy(evaluator)
        mismatched["reusable"]["blob_sha256"] = "f" * 64
        with self.assertRaisesRegex(ValueError, "reusable differs"):
            HELPER._current_workflow_provenance(
                handoff, evidence_sha256, mismatched, self.root, self.builds_commit,
            )

    def test_current_provenance_rejects_unchanged_local_publisher_from_nonancestor(self) -> None:
        handoff, evaluator, evidence_sha256 = self._local_publisher_fixture()
        publisher = evaluator["reusable"]
        ancestor = publisher["commit"]
        candidate = evaluator["caller"]["commit"]
        path = publisher["workflow_path"]
        # A sibling reachable by a scratch ref has the same tree as the accepted ancestor
        # but is not on the candidate's history. No workflow bytes or other coordinates change.
        sibling = self._git("commit-tree", f"{ancestor}^{{tree}}", "-p", f"{ancestor}^",
                            "-m", "test: synthesize sibling publisher history").stdout.strip()
        scratch_ref = "refs/test-fixtures/dw-2015/sibling-publisher"
        self._git("update-ref", scratch_ref, sibling)
        self.assertEqual(sibling, self._git("rev-parse", f"{scratch_ref}^{{commit}}").stdout.strip())
        self._git("merge-base", "--is-ancestor", ancestor, candidate)
        nonancestor = _run("git", "merge-base", "--is-ancestor", sibling, candidate, cwd=self.root)
        self.assertEqual(1, nonancestor.returncode, nonancestor.stderr)
        original_blob = self._git("rev-parse", f"{ancestor}:{path}").stdout.strip()
        for revision in (candidate, sibling):
            self.assertEqual(
                original_blob,
                self._git("rev-parse", f"{revision}:{path}").stdout.strip(),
            )

        accepted = HELPER._current_workflow_provenance(handoff, evidence_sha256, evaluator, self.root, self.builds_commit)
        self.assertEqual(candidate, accepted["release"]["reusable"]["commit"])
        pinned_to_sibling = _evaluator(evaluator["caller"], {**publisher, "commit": sibling})
        with self.assertRaisesRegex(ValueError, "^Release evaluator reusable differs from the exact publisher source$"):
            HELPER._current_workflow_provenance(
                handoff, evidence_sha256, pinned_to_sibling, self.root, self.builds_commit,
            )

    def test_source_provenance_rejects_missing_builds_gitlink(self) -> None:
        proof = {"run": {**self.handoff["run"], "candidate": self.base}}
        with self.assertRaisesRegex(ValueError, "cannot resolve the candidate Builds gitlink"):
            HELPER._source_workflow_provenance(proof, "e" * 64, self.root, self.builds_commit)

    def test_sealed_but_unapproved_release_evaluator_fails_preparation(self) -> None:
        unauthorized = copy.deepcopy(RELEASE_EVALUATOR)
        unauthorized["caller"]["blob_sha256"] = "8" * 64
        material = {key: unauthorized[key] for key in ("caller", "reusable", "actions")}
        unauthorized["definition_digest"] = HELPER.canonical_sha256(material)
        release_evaluator = self.root / "release-evidence/unauthorized-release-evaluator.json"
        _write_json(release_evaluator, unauthorized)
        handoff = self.root / "release-evidence/dependency-release-handoff.json"
        _write_json(handoff, self.handoff)

        diagnostics: list[str] = []
        _, parsed = HELPER._read_bounded_strict_json(release_evaluator, "Release evaluator", max_bytes=HELPER.MAX_HANDOFF_BYTES)
        evaluator = HELPER._validate_evaluator(parsed, diagnostics, "Release evaluator")
        self.assertEqual([], diagnostics)
        policy = json.loads((self.root / HELPER.POLICY_PATH).read_text(encoding="utf-8"))
        self.assertIsNotNone(evaluator)
        failures = HELPER._evaluator_authorization_diagnostics(policy, evaluator, "release")
        self.assertEqual(1, len(failures))
        self.assertIn("exactly one active-policy authorization", failures[0])

    def test_v2_fallback_digest_is_invalidated_by_graph_policy_or_workflow_drift(self) -> None:
        _, sealed = self._prepare()
        manifest = json.loads(sealed.read_text(encoding="utf-8"))
        evidence = self.root / "release-evidence/attestation-unavailable.md"
        evidence.write_text("approved fixture evidence\n", encoding="utf-8")
        fingerprints = HELPER.fallback_invalidation_fingerprints(self.root)
        package_set = manifest["package_set_fingerprint"]
        graph_digest = manifest["dependency_graph"]["graph_digest"]
        policy_sha256 = manifest["dependency_policy"]["sha256"]
        workflow_digest = manifest["workflow_provenance"]["definition_digest"]
        approved_digest = HELPER.canonical_sha256(
            {
                "definition": fingerprints,
                "package_set": package_set,
                "dependency_graph": graph_digest,
                "dependency_policy": policy_sha256,
                "workflow_definition": workflow_digest,
            }
        )
        now = dt.datetime.now(dt.timezone.utc)
        fallback = {
            "affected_artifact": "release package set",
            "approved_at": (now - dt.timedelta(minutes=1)).isoformat(),
            "approver": "release-owner",
            "evidence": evidence.name,
            "expires_at": (now + dt.timedelta(days=1)).isoformat(),
            "reason": "fixture",
            "release_note_impact": "fixture",
            "reopen_event": "fixture",
            "scope": "fixture",
            "approved_against_fingerprints_sha256": approved_digest,
        }
        complete, diagnostic = HELPER.fallback_complete(
            fallback,
            fingerprints,
            evidence_root=evidence.parent,
            package_set=package_set,
            dependency_graph_digest=graph_digest,
            dependency_policy_sha256=policy_sha256,
            workflow_definition_digest=workflow_digest,
        )
        self.assertTrue(complete, diagnostic)
        for changed in ("dependency_graph_digest", "dependency_policy_sha256", "workflow_definition_digest"):
            values = {
                "dependency_graph_digest": graph_digest,
                "dependency_policy_sha256": policy_sha256,
                "workflow_definition_digest": workflow_digest,
            }
            values[changed] = "0" * 64
            complete, diagnostic = HELPER.fallback_complete(
                fallback,
                fingerprints,
                evidence_root=evidence.parent,
                package_set=package_set,
                **values,
            )
            self.assertFalse(complete, changed)
            self.assertIn("drifted release definition", diagnostic or "")

    def test_production_cli_never_refreshes_owner_fallback_approval(self) -> None:
        _, sealed = self._prepare()
        manifest = json.loads(sealed.read_text(encoding="utf-8"))
        manifest.pop("seal")
        manifest.pop("attestation_bundle", None)
        for row in manifest["packages"]:
            row["attestation_status"] = "approved-unsupported"
        manifest["seal"] = {
            "algorithm": "sha256", "hash": HELPER.canonical_sha256(manifest),
            "sealed_at": "2026-08-04T00:00:00+00:00",
        }
        evidence = json.loads((REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json").read_text())["base_evidence"]
        evidence["manifest"] = manifest
        now = dt.datetime.now(dt.timezone.utc)
        fingerprints = HELPER.fallback_invalidation_fingerprints(self.root)
        digest_inputs = {
            "package_set": manifest["package_set_fingerprint"],
            "dependency_graph_digest": manifest["dependency_graph"]["graph_digest"],
            "dependency_policy_sha256": manifest["dependency_policy"]["sha256"],
            "workflow_definition_digest": manifest["workflow_provenance"]["definition_digest"],
        }
        owner_digest = HELPER.fallback_v2_digest(fingerprints, **digest_inputs)
        evidence["attestation"] = {
            "status": "approved-unsupported",
            "fallback": {
                "affected_artifact": "release package set", "approver": "release-owner",
                "approved_at": (now - dt.timedelta(minutes=1)).strftime("%Y-%m-%dT%H:%M:%SZ"),
                "expires_at": (now + dt.timedelta(hours=1)).strftime("%Y-%m-%dT%H:%M:%SZ"),
                "reason": "fixture", "evidence": "attestation-unavailable.md",
                "scope": "fixture", "release_note_impact": "fixture", "reopen_event": "fixture",
                "approved_against_fingerprints_sha256": owner_digest,
            },
        }
        (self.root / "release-evidence/attestation-unavailable.md").write_text("fixture approval evidence\n")
        source = self.root / "release-evidence/classification-input.json"
        output = self.root / "release-evidence/classification-output.json"
        command = (
            "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "classify-release",
            "--evidence", str(source), "--root", str(self.root),
            "--evidence-root", str(source.parent), "--output", str(output), "--require-publishable",
        )
        _write_json(source, evidence)
        positive = _run(*command, cwd=REPOSITORY_ROOT)
        self.assertEqual(0, positive.returncode, positive.stdout + positive.stderr)
        decision = json.loads(output.read_text())
        self.assertTrue(decision["publish_authorized"])
        self.assertEqual(owner_digest, decision["fallback_record"]["approved_against_fingerprints_sha256"])
        fallback_gate = next(row for row in decision["approval_matrix"] if row["action"] == "attestation-fallback")
        self.assertCountEqual(fallback_gate["evidence_fields"], decision["fallback_record"].keys())
        skew_note = "fallback approved_at is ahead of the release clock and was accepted within the five-minute tolerance"
        self.assertNotIn(skew_note, positive.stderr)

        with self.subTest(case="approved fallback dry-run opt-in"):
            evidence_dir = source.parent
            staged_manifest = evidence_dir / "staged-dry-run-manifest.json"
            _write_json(staged_manifest, manifest)
            _write_json(evidence_dir / "package-inventory.json", {"status": "valid"})
            verify = _run(
                "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "verify-manifest",
                "--root", str(self.root), "--graph-root", str(self.root), "--manifest", str(staged_manifest),
                "--output", str(evidence_dir / "release-verification.json"), cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(0, verify.returncode, verify.stdout + verify.stderr)
            results = evidence_dir / "test-results.json"
            _write_json(results, {"status": "valid", "test_count": 1, "trx_present": True})
            dry_run_command = (
                "python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), "classify-release",
                "--manifest", str(staged_manifest), "--test-results", str(results),
                "--root", str(self.root), "--evidence-root", str(evidence_dir), "--output", str(output),
                "--event-name", "workflow_dispatch", "--ref", "refs/heads/main", "--ref-protected", "true",
                "--run-attempt", "1", "--dry-run", "true", "--require-publishable",
                "--concurrent-same-version", "false", "--semantic-release-state", "matches",
                "--owner-approved", "true", "--approver", "release-owner", "--approval-mechanism", "fixture",
                "--attestation-status", "approved-unsupported",
                *(argument for name, value in evidence["attestation"]["fallback"].items()
                  for argument in (f"--fallback-{name.replace('_', '-')}", value)),
            )

            opted_in = _run(*dry_run_command, "--dry-run-clean-exit", cwd=REPOSITORY_ROOT)
            self.assertEqual(0, opted_in.returncode, opted_in.stdout + opted_in.stderr)
            dry_run_decision = json.loads(output.read_text())
            self.assertEqual("fallback-approved", dry_run_decision["classification"])
            self.assertEqual("dry-run-carve-out:fallback-approved", dry_run_decision["helper_state"])
            self.assertIs(dry_run_decision["publish_authorized"], False)
            self.assertEqual([], dry_run_decision["grouped_reasons"]["blocking"])
            self.assertEqual(owner_digest, dry_run_decision["fallback_record"]["approved_against_fingerprints_sha256"])
            self.assertIn("would-be-publishable", opted_in.stderr)

            opted_out = _run(*dry_run_command, cwd=REPOSITORY_ROOT)
            self.assertEqual(1, opted_out.returncode, opted_out.stdout + opted_out.stderr)
            self.assertNotIn("would-be-publishable", opted_out.stderr)
            self.assertEqual(dry_run_decision, json.loads(output.read_text()))
            self.assertEqual(manifest, json.loads(staged_manifest.read_text()))

        for minutes, accepted in ((4, True), (10, False)):
            with self.subTest(future_skew_minutes=minutes):
                changed = copy.deepcopy(evidence)
                changed["attestation"]["fallback"]["approved_at"] = (
                    dt.datetime.now(dt.timezone.utc) + dt.timedelta(minutes=minutes)
                ).isoformat()
                _write_json(source, changed)
                skewed = _run(*command, cwd=REPOSITORY_ROOT)
                self.assertEqual(0 if accepted else 1, skewed.returncode, skewed.stdout + skewed.stderr)
                self.assertEqual(positive.stdout, skewed.stdout)
                skewed_decision = json.loads(output.read_text())
                self.assertIs(accepted, skewed_decision["publish_authorized"])
                if accepted:
                    self.assertEqual([skew_note], skewed.stderr.splitlines())
                    self.assertIn(skew_note, skewed_decision["grouped_reasons"]["fallback"])
                else:
                    self.assertNotIn(skew_note, skewed.stderr)
                    self.assertIn("approved_at must not be in the future", skewed.stderr)
                    self.assertNotIn(skew_note, skewed_decision["grouped_reasons"]["fallback"])
        for field in (
            "dependency_graph", "dependency_policy", "workflow_provenance",
            "approval-missing", "approval-overlong", "approval-expiry-utc-range", "approval-before-helper-upgrade",
        ):
            with self.subTest(field=field):
                changed = copy.deepcopy(evidence)
                if field == "approval-missing":
                    changed["attestation"]["fallback"].pop("approved_against_fingerprints_sha256")
                    expected_diagnostic = "fallback missing required field"
                elif field == "approval-overlong":
                    changed["attestation"]["fallback"]["expires_at"] = (now + dt.timedelta(days=366)).isoformat()
                    expected_diagnostic = "expires_at must be no more than 365 days after approved_at"
                elif field == "approval-expiry-utc-range":
                    changed["attestation"]["fallback"]["expires_at"] = "0001-01-01T00:00:00+01:00"
                    expected_diagnostic = "expires_at is out of range when converted to UTC"
                elif field == "approval-before-helper-upgrade":
                    previous_fingerprints = {**fingerprints, "helper_version": hashlib.sha256(b"4.3.3").hexdigest()}
                    changed["attestation"]["fallback"]["approved_against_fingerprints_sha256"] = (
                        HELPER.fallback_v2_digest(previous_fingerprints, **digest_inputs)
                    )
                    expected_diagnostic = "drifted release definition"
                else:
                    key = {"dependency_graph": "graph_digest", "dependency_policy": "sha256", "workflow_provenance": "definition_digest"}[field]
                    changed["manifest"][field][key] = "9" * 64
                    expected_diagnostic = "drifted release definition"
                _write_json(source, changed)
                negative = _run(*command, cwd=REPOSITORY_ROOT)
                self.assertEqual(1, negative.returncode, negative.stdout + negative.stderr)
                decision = json.loads(output.read_text())
                self.assertFalse(decision["publish_authorized"])
                self.assertIn(expected_diagnostic, "\n".join(decision["grouped_reasons"]["blocking"]))
                self.assertEqual(changed, json.loads(source.read_text()))

    def test_duplicate_unknown_and_legacy_evidence_fail_closed(self) -> None:
        _, sealed = self._prepare()
        payload = json.loads(sealed.read_text(encoding="utf-8"))
        payload["unknown"] = True
        unknown = self.root / "release-evidence/unknown.json"
        _write_json(unknown, payload)
        unknown_result = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest",
            str(unknown),
            "--no-root",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, unknown_result.returncode)
        self.assertIn("unknown v2 member", unknown_result.stdout)

        duplicate = self.root / "release-evidence/duplicate.json"
        duplicate.write_text('{"manifest_schema":"hexalith.release-evidence.v2","manifest_schema":"hexalith.release-evidence.v2"}', encoding="utf-8")
        duplicate_result = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest",
            str(duplicate),
            "--no-root",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, duplicate_result.returncode)
        self.assertIn("duplicate JSON member", duplicate_result.stdout)

        legacy = self.root / "release-evidence/legacy.json"
        _write_json(legacy, {"commit_sha": "legacy"})
        audit = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "verify-manifest",
            "--manifest",
            str(legacy),
            "--no-root",
            "--audit-legacy",
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(0, audit.returncode)
        self.assertIn("audit-only", audit.stdout)
        reseal = _run(
            "python3",
            str(REPOSITORY_ROOT / "eng/release_evidence.py"),
            "seal-manifest",
            "--manifest",
            str(legacy),
            "--output",
            str(self.root / "release-evidence/legacy-sealed.json"),
            cwd=REPOSITORY_ROOT,
        )
        self.assertEqual(1, reseal.returncode)
        self.assertIn("cannot be sealed", reseal.stdout)


class ManifestArtifactPathTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = pathlib.Path(temporary.name).resolve()

    def test_invalid_artifact_paths_are_not_probed_or_resolved(self) -> None:
        for schema, directory in ((HELPER.CURRENT_MANIFEST_SCHEMA, "nupkgs"), (HELPER.MANIFEST_SCHEMA, "nupkgs-signed")):
            for path in (
                f"{directory}/nested/package.nupkg",
                "unexpected/package.nupkg",
                f"{directory}/package.txt",
                f"{directory}/package\t.nupkg",
                f"{directory}/paquet-é.nupkg",
            ):
                with (
                    self.subTest(schema=schema, path=path),
                    unittest.mock.patch.object(pathlib.Path, "is_symlink") as is_symlink,
                    unittest.mock.patch.object(HELPER, "_is_reparse_point") as is_reparse_point,
                    unittest.mock.patch.object(HELPER, "normalize_under_root", wraps=HELPER.normalize_under_root) as resolve,
                ):
                    diagnostics = HELPER.manifest_diagnostics(
                        {"manifest_schema": schema, "packages": [{"package_id": "Fixture", "artifact_path": path}]},
                        self.root,
                        enforce_v2=False,
                    )

                    self.assertIn(f"Fixture: manifest artifact must be a normalized {directory}/*.nupkg path", diagnostics)
                    is_symlink.assert_not_called()
                    is_reparse_point.assert_not_called()
                    resolve.assert_not_called()

    def test_rejects_artifact_directory_and_leaf_links_before_resolution(self) -> None:
        directory = self.root / "nupkgs"
        leaf = directory / "package.nupkg"
        for linked_path in (directory, leaf):
            for link_probe in ("symlink", "reparse"):
                with (
                    self.subTest(path=linked_path, probe=link_probe),
                    unittest.mock.patch.object(
                        pathlib.Path, "is_symlink", autospec=True,
                        side_effect=lambda path: link_probe == "symlink" and path == linked_path,
                    ) as symlink,
                    unittest.mock.patch.object(
                        HELPER, "_is_reparse_point",
                        side_effect=lambda path: link_probe == "reparse" and path == linked_path,
                    ) as reparse,
                    unittest.mock.patch.object(HELPER, "normalize_under_root") as resolve,
                ):
                    diagnostics = HELPER.manifest_diagnostics(
                        {
                            "manifest_schema": HELPER.CURRENT_MANIFEST_SCHEMA,
                            "packages": [{
                                "package_id": "Fixture",
                                "artifact_path": "nupkgs/package.nupkg",
                                "symbol_artifact": "nupkgs/package.snupkg",
                                "symbol_checksum": "0" * 64,
                            }],
                        },
                        self.root,
                        enforce_v2=False,
                    )

                    self.assertIn("Fixture: sealed artifact must not be a symlink or NTFS junction", diagnostics)
                    expected = [unittest.mock.call(directory)]
                    if linked_path == leaf:
                        expected.append(unittest.mock.call(leaf))
                    self.assertEqual(expected, symlink.call_args_list)
                    self.assertEqual(expected if link_probe == "reparse" else expected[:-1], reparse.call_args_list)
                    resolve.assert_not_called()

    def test_real_artifact_directory_and_leaf_symlinks_are_rejected_even_inside_root(self) -> None:
        for directory_is_linked in (True, False):
            with self.subTest(directory_is_linked=directory_is_linked), tempfile.TemporaryDirectory(dir=self.root) as temporary:
                root = pathlib.Path(temporary)
                real_directory = root / "targets"
                real_directory.mkdir()
                target = real_directory / "package.nupkg"
                target.write_bytes(b"fixture artifact")
                directory = root / "nupkgs"
                try:
                    if directory_is_linked:
                        directory.symlink_to(real_directory, target_is_directory=True)
                    else:
                        directory.mkdir()
                        (directory / target.name).symlink_to(target)
                except (NotImplementedError, OSError) as exc:
                    self.skipTest(f"cannot create fixture symlink on this system: {exc}")

                diagnostics = HELPER.manifest_diagnostics(
                    {
                        "manifest_schema": HELPER.CURRENT_MANIFEST_SCHEMA,
                        "packages": [{
                            "package_id": "Fixture",
                            "artifact_path": "nupkgs/package.nupkg",
                            "checksum": HELPER.sha256_file(target),
                        }],
                    },
                    root,
                    enforce_v2=False,
                )

                self.assertIn("Fixture: sealed artifact must not be a symlink or NTFS junction", diagnostics)

    def test_invalid_artifact_does_not_skip_symbol_verification(self) -> None:
        symbol = self.root / "nupkgs" / "package.snupkg"
        symbol.parent.mkdir()
        symbol.write_bytes(b"fixture symbols")
        manifest = {
            "manifest_schema": HELPER.CURRENT_MANIFEST_SCHEMA,
            "packages": [{
                "package_id": "Fixture",
                "artifact_path": "nupkgs/nested/package.nupkg",
                "symbol_artifact": "nupkgs/package.snupkg",
                "symbol_checksum": "0" * 64,
            }],
        }

        with unittest.mock.patch.object(HELPER, "normalize_under_root", wraps=HELPER.normalize_under_root) as resolve:
            diagnostics = HELPER.manifest_diagnostics(manifest, self.root, enforce_v2=False)

        self.assertIn("Fixture: manifest artifact must be a normalized nupkgs/*.nupkg path", diagnostics)
        self.assertIn("Fixture: sealed symbol checksum does not match on-disk symbol package", diagnostics)
        resolve.assert_called_once_with(self.root, "nupkgs/package.snupkg")

    def test_normalized_paths_preserve_artifact_and_symbol_checksum_validation(self) -> None:
        for schema, directory in ((HELPER.CURRENT_MANIFEST_SCHEMA, "nupkgs"), (HELPER.MANIFEST_SCHEMA, "nupkgs-signed")):
            artifact = self.root / directory / "package.nupkg"
            symbol = self.root / directory / "package.snupkg"
            artifact.parent.mkdir()
            artifact.write_bytes(b"fixture artifact")
            symbol.write_bytes(b"fixture symbols")
            for separator in ("/", "\\"):
                with self.subTest(schema=schema, separator=separator):
                    row = {
                        "package_id": "Fixture",
                        "artifact_path": separator.join((directory, artifact.name)),
                        "checksum": HELPER.sha256_file(artifact),
                        "symbol_artifact": separator.join((directory, symbol.name)),
                        "symbol_checksum": HELPER.sha256_file(symbol),
                        "attestation_status": "approved-unsupported",
                        "signing_status": "verified",
                        "timestamp_status": "verified",
                    }
                    manifest = {"manifest_schema": schema, "packages": [row]}

                    valid = HELPER.manifest_diagnostics(manifest, self.root, enforce_v2=False)
                    self.assertFalse(any("artifact" in diagnostic or "symbol" in diagnostic for diagnostic in valid), valid)

                    row["checksum"] = "0" * 64
                    row["symbol_checksum"] = "1" * 64
                    invalid = HELPER.manifest_diagnostics(manifest, self.root, enforce_v2=False)
                    self.assertIn("Fixture: sealed artifact checksum does not match on-disk artifact", invalid)
                    self.assertIn("Fixture: sealed symbol checksum does not match on-disk symbol package", invalid)

    def test_artifact_disappearing_before_size_probe_is_a_package_diagnostic(self) -> None:
        directory = self.root / "nupkgs"
        directory.mkdir()
        artifact = directory / "first.nupkg"
        artifact.write_bytes(b"fixture artifact")
        real_stat = pathlib.Path.stat
        real_is_file = pathlib.Path.is_file
        checked_artifact_type = False

        def is_file(path: pathlib.Path, **kwargs: object) -> bool:
            nonlocal checked_artifact_type
            result = real_is_file(path, **kwargs)
            if path == artifact:
                checked_artifact_type = True
            return result

        def stat(path: pathlib.Path, **kwargs: object) -> os.stat_result:
            if path == artifact and checked_artifact_type:
                raise FileNotFoundError("fixture filesystem details")
            return real_stat(path, **kwargs)

        with (
            unittest.mock.patch.object(pathlib.Path, "is_file", autospec=True, side_effect=is_file),
            unittest.mock.patch.object(pathlib.Path, "stat", autospec=True, side_effect=stat),
        ):
            diagnostics = HELPER.manifest_diagnostics(
                {"manifest_schema": HELPER.CURRENT_MANIFEST_SCHEMA, "packages": [{
                    "package_id": "First", "artifact_path": "nupkgs/first.nupkg",
                }]},
                self.root,
                enforce_v2=False,
            )

        self.assertIn("First: could not read sealed artifact from disk", diagnostics)
        self.assertNotIn("fixture filesystem details", "\n".join(diagnostics))

    def test_hash_read_errors_preserve_other_diagnostics_and_later_rows(self) -> None:
        real_sha256 = HELPER.sha256_file
        for schema, directory in ((HELPER.CURRENT_MANIFEST_SCHEMA, "nupkgs"), (HELPER.MANIFEST_SCHEMA, "nupkgs-signed")):
            artifact = self.root / directory / "first.nupkg"
            symbol = self.root / directory / "first.snupkg"
            later = self.root / directory / "later.nupkg"
            artifact.parent.mkdir()
            for path in (artifact, symbol, later):
                path.write_bytes(b"fixture bytes")
            manifest = {
                "manifest_schema": schema,
                "packages": [{
                    "package_id": "First",
                    "artifact_path": f"{directory}/{artifact.name}",
                    "checksum": "0" * 64,
                    "symbol_artifact": f"{directory}/{symbol.name}",
                    "symbol_checksum": "0" * 64,
                }, {
                    "package_id": "Later",
                    "artifact_path": f"{directory}/{later.name}",
                    "checksum": "0" * 64,
                }],
            }

            for unreadable_path, diagnostic, other_diagnostic in (
                (artifact, "could not read sealed artifact from disk",
                 "sealed symbol checksum does not match on-disk symbol package"),
                (symbol, "could not read sealed symbol package from disk",
                 "sealed artifact checksum does not match on-disk artifact"),
            ):
                def hash_file(path: pathlib.Path) -> str:
                    if path == unreadable_path:
                        raise PermissionError("fixture filesystem details")
                    return real_sha256(path)

                with (
                    self.subTest(schema=schema, path=unreadable_path.name),
                    unittest.mock.patch.object(HELPER, "sha256_file", side_effect=hash_file),
                ):
                    diagnostics = HELPER.manifest_diagnostics(manifest, self.root, enforce_v2=False)

                    self.assertIn(f"First: {diagnostic}", diagnostics)
                    self.assertIn(f"First: {other_diagnostic}", diagnostics)
                    self.assertIn("Later: sealed artifact checksum does not match on-disk artifact", diagnostics)
                    self.assertNotIn("fixture filesystem details", "\n".join(diagnostics))


class ReleaseEvidenceCliInputTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = pathlib.Path(temporary.name)
        self.manifest = self.root / "manifest.json"
        self.history = self.root / "history.json"
        self.output = self.root / "output.json"

    def run_cli(self, *args: str) -> subprocess.CompletedProcess[str]:
        return _run("python3", str(REPOSITORY_ROOT / "eng/release_evidence.py"), *args, cwd=self.root)

    def run_budget_append(self, *args: str) -> subprocess.CompletedProcess[str]:
        return self.run_cli(
            "release-budget", "--evidence", str(self.history), "--append-current",
            "--started-at", "2026-11-23T10:00:00Z", "--ended-at", "2026-11-23T10:01:00Z",
            "--output", str(self.output), *args,
        )

    def test_local_retry_has_local_context_and_remains_blocked(self) -> None:
        for event, ref, other_args, context in (
            ("local", "local", (), "local-candidate"),
            ("workflow_dispatch", "refs/heads/main", (), "rerun-review"),
            ("workflow_dispatch", "refs/heads/main", ("--dry-run", "true"), "rerun-review"),
            ("local", "local", ("--partial-publish-state", "partial"), "rerun-review"),
            ("pull_request", "refs/pull/1/merge", ("--from-fork", "true"), "fork-pr"),
        ):
            with self.subTest(event=event, other_args=other_args):
                result = self.run_cli(
                    "classify-release", "--root", str(self.root), "--output", str(self.output),
                    "--event-name", event, "--ref", ref, "--run-attempt", "2", *other_args,
                    "--require-publishable",
                )
                self.assertEqual(1, result.returncode, result.stderr)
                decision = json.loads(self.output.read_text(encoding="utf-8"))
                self.assertEqual(context, decision["context_class"])
                self.assertFalse(decision["publish_authorized"])
                self.assertEqual(
                    context == "local-candidate",
                    any("run_attempt greater than 1 requires a hosted release event" in reason
                        for reason in decision["grouped_reasons"]["blocking"]),
                )

    def test_degraded_concurrency_probe_rewrites_a_copy_of_the_classified_decision(self) -> None:
        generic = "same-version concurrent or stale release attempt requires owner review"
        degraded = (
            "concurrency-probe-degraded: same-version probe failed (see checks.diagnostics) "
            "and cannot rule out concurrent release run"
        )
        evidence = self.root / "evidence.json"
        guard = self.root / "concurrency-guard.json"
        decision = {
            "classification": "blocked",
            "publish_authorized": False,
            "grouped_reasons": {"blocking": ["earlier blocker", generic, "later blocker"], "fallback": ["fallback note"]},
        }
        original = copy.deepcopy(decision)
        args = argparse.Namespace(
            evidence=str(evidence), evidence_root=None, concurrency_guard=str(guard),
            root=str(self.root), output=str(self.output), require_publishable=True,
        )
        for diagnostics, expected in (([], generic), (["probe unavailable"], degraded)):
            with self.subTest(diagnostics=diagnostics):
                original_checks = {
                    "concurrent_same_version": not diagnostics,
                    "helper_state": "success",
                    "diagnostics": ["existing check"],
                }
                _write_json(evidence, {"checks": original_checks})
                _write_json(guard, {"probe_diagnostics": diagnostics})
                with (
                    unittest.mock.patch.object(HELPER, "classify_release_payload", return_value=decision) as classify,
                    unittest.mock.patch.object(HELPER, "write_json", wraps=HELPER.write_json) as write,
                    unittest.mock.patch.object(HELPER, "print", create=True) as emit,
                ):
                    self.assertEqual(1, HELPER.classify_release(args))

                self.assertEqual(original, decision)
                checks = classify.call_args.args[0]["checks"]
                self.assertIs(True, checks["concurrent_same_version"])
                expected_reasons = ["earlier blocker", expected, "later blocker"]
                written = write.call_args.args[1]
                persisted = json.loads(self.output.read_text(encoding="utf-8"))
                self.assertEqual({**original, "grouped_reasons": {
                    **original["grouped_reasons"], "blocking": expected_reasons,
                }}, persisted)
                emit.assert_called_once_with("; ".join(expected_reasons), file=HELPER.sys.stderr)
                if diagnostics:
                    self.assertEqual("partial", checks["helper_state"])
                    self.assertEqual(["existing check", "concurrency-probe: probe unavailable"], checks["diagnostics"])
                    self.assertIsNot(written, decision)
                    self.assertIsNot(written["grouped_reasons"], decision["grouped_reasons"])
                    self.assertIsNot(written["grouped_reasons"]["blocking"], decision["grouped_reasons"]["blocking"])
                else:
                    self.assertEqual(original_checks, checks)
                    self.assertIs(written, decision)

    def test_fixture_overlay_distinguishes_clear_delete_and_inherit(self) -> None:
        base = {
            "clear": {"inherited": True},
            "delete": "inherited",
            "inherit": {"nested": [1]},
            "items": [{"keep": 1, "delete": 2}, 10, 20],
            "list_to_clear": [1],
        }
        override = {
            "clear": {},
            "delete": {"$delete": True},
            "inherit": None,
            "items": [{"delete": {"$delete": True}}],
            "list_to_clear": [],
            "not_boolean_marker": {"$delete": 1},
            "not_exact_marker": {"$delete": True, "reason": "ordinary object"},
        }
        self.assertEqual(base, HELPER.deep_merge(base, {}))
        self.assertEqual(base, HELPER.deep_merge(base, None))
        result = HELPER.deep_merge(base, override)
        self.assertEqual({
            "clear": {},
            "inherit": {"nested": [1]},
            "items": [{"keep": 1}, 10, 20],
            "list_to_clear": [],
            "not_boolean_marker": {"$delete": 1},
            "not_exact_marker": {"$delete": True, "reason": "ordinary object"},
        }, result)
        result["inherit"]["nested"].append(2)
        self.assertEqual({"nested": [1]}, base["inherit"])
        self.assertEqual({"keep": 1, "delete": 2}, base["items"][0])
        self.assertEqual([1, {"$delete": True}, 3], HELPER.deep_merge(
            [1, 2], [None, {"$delete": True}, 3],
        ))

    def test_attested_without_bundle_omits_the_member_and_blocks_only_for_that(self) -> None:
        fixtures = HELPER.read_json(REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json")
        case = next(row for row in fixtures["cases"] if row["name"] == "attested-without-bundle")
        base = fixtures["base_evidence"]
        bundle = base["manifest"]["attestation_bundle"]
        self.assertIsInstance(bundle, dict)
        self.assertTrue(bundle.get("path"))
        self.assertTrue(bundle.get("sha256"))
        evidence = HELPER.deep_merge(base, case["override"])
        self.assertNotIn("attestation_bundle", evidence["manifest"].keys())

        # Static fixture manifests deliberately skip live release-definition drift checks.
        decision = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
        self.assertEqual("blocked", decision["classification"])
        self.assertIs(decision["publish_authorized"], False)
        self.assertEqual(
            ["attested release missing manifest.attestation_bundle evidence"],
            decision["grouped_reasons"]["blocking"],
        )

    def test_non_bundle_fallback_fixtures_block_only_for_the_named_reason(self) -> None:
        fixtures = HELPER.read_json(REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json")
        cases = {case["name"]: case.get("override", {}) for case in fixtures["cases"]}
        ordinary_now = dt.datetime(2026, 12, 3, 12, tzinfo=dt.timezone.utc)
        # 2024 was a leap year: December 31 is exactly 365 days after January 1.
        age_boundary = dt.datetime(2024, 12, 31, tzinfo=dt.timezone.utc)
        digest_drift = "fallback approved against drifted release definition or package set"
        for name, now, blocker in (
            ("stale-fallback-approval", ordinary_now, "fallback expired on 2026-01-01T00:00:00+00:00"),
            ("fallback-approved-against-drifted-definition", ordinary_now, digest_drift),
            (
                "fallback-malformed-digest",
                ordinary_now,
                "fallback approved_against_fingerprints_sha256 must be a 64-char hex sha256; actual=not-a-hex-sha256",
            ),
            ("fallback-zero-digest-mismatch", ordinary_now, digest_drift),
            (
                "fallback-approved-at-equals-expires-at",
                ordinary_now,
                "approved_at (2026-01-01T00:00:00+00:00) must be before expires_at (2026-01-01T00:00:00+00:00)",
            ),
            (
                "fallback-approved-at-365-day-boundary",
                age_boundary,
                "approved_at is 365+ days old (2024-01-01T00:00:00+00:00); re-approve the fallback",
            ),
        ):
            with self.subTest(case=name):
                evidence = HELPER.deep_merge(fixtures["base_evidence"], cases[name])
                self.assertNotIn("attestation_bundle", evidence["manifest"].keys())
                with unittest.mock.patch.object(HELPER.dt, "datetime", wraps=dt.datetime) as clock:
                    clock.now.return_value = now
                    decision = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
                self.assertEqual("blocked", decision["classification"])
                self.assertIs(decision["publish_authorized"], False)
                self.assertEqual([blocker], decision["grouped_reasons"]["blocking"])

    def test_intentional_fallback_bundle_violations_keep_their_shapes_and_blockers(self) -> None:
        fixtures = HELPER.read_json(REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json")
        cases = {case["name"]: case.get("override", {}) for case in fixtures["cases"]}
        now = dt.datetime(2026, 12, 3, 12, tzinfo=dt.timezone.utc)
        bundle_path = "attestations/attestation-bundle.json"
        inverse_blocker = "approved-unsupported fallback must not carry attestation_bundle evidence"
        for name, bundle, blockers in (
            (
                "fallback-with-bundle-dict-no-sha256",
                {"path": bundle_path},
                [
                    "manifest: attestation_bundle missing member(s): sha256",
                    "manifest: attestation_bundle.sha256 must be a lowercase 64-hex SHA-256",
                    inverse_blocker,
                ],
            ),
            (
                "fallback-with-bundle-truthy-non-dict",
                bundle_path,
                [
                    "manifest: attestation_bundle must be an object",
                    f"{inverse_blocker} (non-dict value)",
                ],
            ),
        ):
            with self.subTest(case=name):
                evidence = HELPER.deep_merge(fixtures["base_evidence"], cases[name])
                self.assertEqual(bundle, evidence["manifest"]["attestation_bundle"])
                with unittest.mock.patch.object(HELPER.dt, "datetime", wraps=dt.datetime) as clock:
                    clock.now.return_value = now
                    decision = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
                self.assertEqual("blocked", decision["classification"])
                self.assertIs(decision["publish_authorized"], False)
                self.assertEqual(blockers, decision["grouped_reasons"]["blocking"])

    def test_classify_fixtures_exposes_deleted_and_empty_object_diagnostics(self) -> None:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        result = self.run_cli("classify-fixtures", "--fixtures", str(fixtures), "--output", str(self.output))
        self.assertEqual(0, result.returncode, result.stderr)
        report = json.loads(self.output.read_text(encoding="utf-8"))
        self.assertEqual("valid", report["status"], report["diagnostics"])
        decisions = {row["name"]: row for row in report["results"]}
        for name, blocker in (
            ("missing-test-count", "release tests must record at least one executed test"),
            ("empty-approval-object", "explicit release-owner approval is required before side effects"),
        ):
            with self.subTest(name=name):
                decision = decisions[name]
                self.assertEqual("blocked", decision["classification"])
                self.assertIs(decision["publish_authorized"], False)
                self.assertEqual([blocker], decision["grouped_reasons"]["blocking"])

    def test_dry_run_carve_out_keeps_real_blockers(self) -> None:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        base = json.loads(fixtures.read_text(encoding="utf-8"))["base_evidence"]
        local_blocker = "candidate evidence from local-candidate cannot authorize publishing"

        # Prove the fixture can actually take the carve-out before isolating
        # each reason to reject it. Incomplete evidence would block every case.
        healthy = HELPER.classify_release_payload(
            HELPER.deep_merge(base, {"context": {"dry_run": True}}),
            self.root,
            verify_drift=False,
        )
        self.assertEqual("local-candidate", healthy["context_class"])
        self.assertEqual("ready", healthy["classification"])
        self.assertIs(healthy["publish_authorized"], False)
        self.assertEqual([], healthy["grouped_reasons"]["blocking"])
        self.assertEqual([local_blocker], healthy["carve_out_advisory"])

        cases = (
            (
                "non-dry local first attempt",
                {"context": {"dry_run": False, "event_name": "local", "ref": "local",
                             "ref_protected": False}},
                "local-candidate",
                [local_blocker],
            ),
            (
                "hosted dry-run retry",
                {"context": {"dry_run": True, "run_attempt": 2}},
                "rerun-review",
                ["candidate evidence from rerun-review cannot authorize publishing"],
            ),
            (
                "non-dry local retry",
                {"context": {"dry_run": False, "event_name": "local", "ref": "local",
                             "ref_protected": False, "run_attempt": 2}},
                "local-candidate",
                ["context: run_attempt greater than 1 requires a hosted release event", local_blocker],
            ),
            (
                "dry-run with zero executed tests",
                {"context": {"dry_run": True}, "checks": {"test_count": 0}},
                "local-candidate",
                [local_blocker, "release tests must record at least one executed test"],
            ),
        )
        for name, override, context_class, blockers in cases:
            with self.subTest(case=name):
                decision = HELPER.classify_release_payload(
                    HELPER.deep_merge(base, override), self.root, verify_drift=False,
                )
                self.assertEqual(context_class, decision["context_class"])
                self.assertEqual("blocked", decision["classification"])
                self.assertIs(decision["publish_authorized"], False)
                self.assertEqual([], decision["carve_out_advisory"])
                self.assertCountEqual(blockers, decision["grouped_reasons"]["blocking"])

    def test_release_context_distinguishes_invalid_and_validated_dry_run_flags(self) -> None:
        for dry_run_context, expected, diagnostics in (
            ({}, None, ("dry_run must be true or false; actual=<missing>",)),
            ({"dry_run": None}, None, ("dry_run must be true or false; actual=<missing>",)),
            ({"dry_run": "not-a-bool"}, None, ("dry_run must be true or false; actual=not-a-bool",)),
            ({"dry_run": False}, False, ()),
            ({"dry_run": True}, True, ()),
        ):
            with self.subTest(dry_run_context=dry_run_context):
                context = HELPER.classify_context({
                    "ref_protected": False, "from_fork": False, **dry_run_context,
                })
                self.assertIs(context.dry_run, expected)
                self.assertEqual(diagnostics, context.diagnostics)

    def test_invalid_cli_dry_run_flag_still_returns_transport_error(self) -> None:
        result = self.run_cli(
            "classify-release", "--root", str(self.root), "--output", str(self.output),
            "--dry-run", "not-a-bool", "--require-publishable", "--dry-run-clean-exit",
        )
        self.assertEqual(2, result.returncode, result.stdout + result.stderr)
        self.assertIn("classify-release: invalid --dry-run", result.stderr)
        self.assertNotIn("would-be-publishable", result.stderr)
        decision = json.loads(self.output.read_text(encoding="utf-8"))
        self.assertEqual("blocked", decision["classification"])
        self.assertIs(decision["publish_authorized"], False)

    def test_dry_run_uses_single_validated_flag_and_preserves_blocker_order(self) -> None:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        base = json.loads(fixtures.read_text(encoding="utf-8"))["base_evidence"]
        candidate_blocker = "candidate evidence from local-candidate cannot authorize publishing"
        cases = (
            ({}, "&lt;missing&gt;"),
            ({"dry_run": None}, "&lt;missing&gt;"),
            ({"dry_run": "not-a-bool"}, "not-a-bool"),
        )
        for dry_run_context, actual in cases:
            with self.subTest(dry_run_context=dry_run_context):
                evidence = copy.deepcopy(base)
                evidence["context"].pop("dry_run")
                evidence["context"].update({"event_name": "local", "ref": "local", **dry_run_context})
                evidence["checks"].update({"diagnostics": ["reported check blocker"], "test_count": 0})
                with unittest.mock.patch.object(HELPER, "parse_strict_bool", wraps=HELPER.parse_strict_bool) as parse:
                    decision = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
                parsed_dry_run = [call for call in parse.call_args_list if call.kwargs.get("field") == "dry_run"]
                self.assertEqual(1, len(parsed_dry_run))
                self.assertEqual("local-candidate", decision["context_class"])
                self.assertEqual("blocked", decision["classification"])
                self.assertIs(decision["publish_authorized"], False)
                self.assertEqual([], decision["carve_out_advisory"])
                self.assertEqual([
                    f"context: dry_run must be true or false; actual={actual}",
                    "evidence: reported check blocker",
                    candidate_blocker,
                    "release tests must record at least one executed test",
                ], decision["grouped_reasons"]["blocking"])

    def test_dry_run_clean_exit_requires_the_carve_out_state_and_no_other_blockers(self) -> None:
        evidence = self.root / "evidence.json"
        _write_json(evidence, {})
        args = argparse.Namespace(
            evidence=str(evidence), evidence_root=None, concurrency_guard=None,
            root=str(self.root), output=str(self.output), require_publishable=True, dry_run_clean_exit=True,
        )
        for classification, context_class, helper_state, blockers, exit_code in (
            ("ready", "local-candidate", "dry-run-carve-out:ready", [], 0),
            ("fallback-approved", "local-candidate", "dry-run-carve-out:fallback-approved", [], 0),
            ("ready", "local-candidate", None, [], 1),
            ("ready", "local-candidate", "dry-run-carve-out:fallback-approved", [], 1),
            ("ready", "pr-same-repo", "dry-run-carve-out:ready", [], 1),
            ("ready", "local-candidate", "dry-run-carve-out:ready", ["release TRX evidence is required"], 1),
        ):
            with self.subTest(classification=classification, context_class=context_class, helper_state=helper_state, blockers=blockers):
                decision = {
                    "classification": classification,
                    "context_class": context_class,
                    "helper_state": helper_state,
                    "publish_authorized": False,
                    "grouped_reasons": {"blocking": blockers, "fallback": []},
                }
                with unittest.mock.patch.object(HELPER, "classify_release_payload", return_value=decision):
                    self.assertEqual(exit_code, HELPER.classify_release(args))
                self.assertEqual(decision, json.loads(self.output.read_text(encoding="utf-8")))

    def test_classify_release_blocks_malformed_test_result_status(self) -> None:
        results = self.root / "test-results.json"
        command = (
            "classify-release", "--root", str(self.root), "--test-results", str(results),
            "--test-status", "passed", "--output", str(self.output),
        )
        for status, actual in ((None, "null"), (" ", "blank string"), ([], "list")):
            with self.subTest(status=status):
                _write_json(results, {"status": status, "test_count": 1, "trx_present": True})
                result = self.run_cli(*command)
                self.assertEqual(0, result.returncode, result.stderr)
                decision = json.loads(self.output.read_text(encoding="utf-8"))
                self.assertFalse(decision["publish_authorized"])
                blockers = decision["grouped_reasons"]["blocking"]
                self.assertIn(f"evidence: test results status must be a nonblank string; actual={actual}", blockers)

        for supplied in ({}, {"status": "valid"}, {"status": "invalid"}):
            with self.subTest(supplied=supplied):
                _write_json(results, {**supplied, "test_count": 1, "trx_present": True})
                result = self.run_cli(*command)
                self.assertEqual(0, result.returncode, result.stderr)
                blockers = json.loads(self.output.read_text(encoding="utf-8"))["grouped_reasons"]["blocking"]
                self.assertFalse(any("test results status" in blocker for blocker in blockers))
                self.assertEqual(
                    supplied.get("status") == "invalid",
                    any("test_status must be passed" in blocker for blocker in blockers),
                )

    def test_classify_release_explains_missing_and_malformed_attestation_status(self) -> None:
        evidence = json.loads(
            (REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json").read_text(encoding="utf-8"),
        )["base_evidence"]
        source = self.root / "evidence.json"
        for attestation, actual in (
            ({}, "missing"),
            ({"status": None}, "null"),
            ({"status": " "}, "blank string"),
            ({"status": []}, "list"),
            ({"status": "unsupported"}, "unsupported"),
        ):
            with self.subTest(attestation=attestation):
                _write_json(source, {**evidence, "attestation": attestation})
                result = self.run_cli(
                    "classify-release", "--root", str(self.root), "--evidence", str(source),
                    "--output", str(self.output),
                )
                self.assertEqual(0, result.returncode, result.stderr)
                decision = json.loads(self.output.read_text(encoding="utf-8"))
                self.assertFalse(decision["publish_authorized"])
                self.assertIn(
                    f"attestation status must be attested or approved-unsupported; actual={actual}",
                    decision["grouped_reasons"]["blocking"],
                )

    def test_classify_release_exposes_fallback_evidence_fields_in_approval_matrix(self) -> None:
        result = self.run_cli(
            "classify-release", "--root", str(self.root), "--output", str(self.output),
        )
        self.assertEqual(0, result.returncode, result.stderr)
        decision = json.loads(self.output.read_text(encoding="utf-8"))
        self.assertEqual("frontcomposer.release-readiness.v1", decision["decision_contract"])
        self.assertFalse(decision["publish_authorized"])
        self.assertIsNone(decision["fallback_record"])

        matrix = decision["approval_matrix"]
        self.assertEqual([
            "nuget-publish", "exact-source-tag-push", "github-release-create", "attestation-upload",
            "attestation-fallback", "partial-publish-recovery", "rerun-after-failed-or-partial-release",
        ], [row["action"] for row in matrix])
        self.assertEqual(["attestation-fallback"], [row["action"] for row in matrix if "evidence_fields" in row])

        gate = next(row for row in matrix if row["action"] == "attestation-fallback")
        self.assertEqual(
            "attestation-unavailable.md plus sealed fallback_record (affected_artifact, approved_at, "
            "approver, evidence, expires_at, reason, release_note_impact, reopen_event, scope, "
            "live approved_against_fingerprints_sha256)",
            gate["evidence"],
        )
        self.assertEqual([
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
        ], gate["evidence_fields"])

    def test_classification_returns_independent_approval_evidence_fields(self) -> None:
        first = HELPER.classify_release_payload({}, self.root, verify_drift=False)
        gate = next(row for row in first["approval_matrix"] if row["action"] == "attestation-fallback")
        original_fields = gate["evidence_fields"].copy()
        gate["evidence_fields"].clear()

        later = HELPER.classify_release_payload({}, self.root, verify_drift=False)
        later_gate = next(row for row in later["approval_matrix"] if row["action"] == "attestation-fallback")
        self.assertEqual(original_fields, later_gate["evidence_fields"])

    def test_fallback_accepts_nested_file_named_like_evidence_root(self) -> None:
        evidence_root = self.root / "release-evidence"
        nested = evidence_root / evidence_root.name / "approval.md"
        nested.parent.mkdir(parents=True)
        nested.write_text("fixture approval evidence\n", encoding="utf-8")
        fallback = self.fallback_record(evidence=nested.relative_to(evidence_root).as_posix())
        self.assertEqual((True, None), HELPER.fallback_complete(fallback, evidence_root=evidence_root))
        nested.unlink()
        complete, diagnostic = HELPER.fallback_complete(fallback, evidence_root=evidence_root)
        self.assertFalse(complete)
        self.assertIn("duplicates evidence-root prefix", diagnostic)
        fallback["evidence"] = "../approval.md"
        complete, diagnostic = HELPER.fallback_complete(fallback, evidence_root=evidence_root)
        self.assertFalse(complete)
        self.assertIn("escapes approved root", diagnostic)

    def test_fallback_requires_text_in_all_required_fields(self) -> None:
        fallback = self.fallback_record()
        self.assertEqual((True, None), HELPER.fallback_complete(fallback))
        for field in fallback:
            with self.subTest(field=field, state="missing"):
                incomplete = {key: value for key, value in fallback.items() if key != field}
                self.assertEqual(
                    (False, f"fallback missing required field(s): {field}"),
                    HELPER.fallback_complete(incomplete),
                )
            for value in (42, False, ["approval"]):
                with self.subTest(field=field, value=value):
                    complete, diagnostic = HELPER.fallback_complete({**fallback, field: value})
                    self.assertFalse(complete)
                    self.assertEqual(f"fallback required field(s) must be strings: {field}", diagnostic)
        for value in (None, "", " \t "):
            with self.subTest(value=value):
                self.assertEqual(
                    (False, "fallback missing required field(s): reason"),
                    HELPER.fallback_complete({**fallback, "reason": value}),
                )

    def test_fallback_expiry_is_bounded_by_approval_instant_in_utc(self) -> None:
        approved = dt.datetime.now(dt.timezone.utc) - dt.timedelta(days=1)
        fallback = self.fallback_record()
        fallback["approved_at"] = approved.astimezone(dt.timezone(dt.timedelta(hours=14))).isoformat()
        limit = approved + dt.timedelta(days=365)
        for delta, expected in (
            (dt.timedelta(microseconds=-1), (True, None)),
            (dt.timedelta(), (True, None)),
            (dt.timedelta(microseconds=1), (False, "expires_at must be no more than 365 days after approved_at")),
        ):
            with self.subTest(delta=delta):
                fallback["expires_at"] = (limit + delta).astimezone(dt.timezone(dt.timedelta(hours=-11))).isoformat()
                self.assertEqual(expected, HELPER.fallback_complete(fallback))

        fallback["expires_at"] = "9999-12-31T23:59:59Z"
        self.assertEqual((False, "expires_at must be no more than 365 days after approved_at"), HELPER.fallback_complete(fallback))

    def test_fallback_timestamps_outside_utc_range_return_a_validation_diagnostic(self) -> None:
        fallback = self.fallback_record()
        for field in ("approved_at", "expires_at"):
            for timestamp in ("0001-01-01T00:00:00+01:00", "9999-12-31T23:59:59-01:00"):
                with self.subTest(field=field, timestamp=timestamp):
                    self.assertEqual(
                        (False, f"{field} is out of range when converted to UTC"),
                        HELPER.fallback_complete({**fallback, field: timestamp}),
                    )

    def test_date_only_fallback_timestamp_blocks_publish_authorization(self) -> None:
        fixtures = json.loads(
            (REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json").read_text(encoding="utf-8"),
        )
        approved = next(case["override"] for case in fixtures["cases"] if case["name"] == "approved-fallback")
        now = dt.datetime(2026, 5, 19, 12, tzinfo=dt.timezone.utc)
        evidence = HELPER.deep_merge(fixtures["base_evidence"], approved)
        fallback = evidence["attestation"]["fallback"]
        fallback["approved_at"] = now.isoformat()
        fallback["expires_at"] = (now + dt.timedelta(days=1)).isoformat()

        with unittest.mock.patch.object(HELPER.dt, "datetime", wraps=dt.datetime) as clock:
            clock.now.return_value = now
            baseline = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
            self.assertIs(True, baseline["publish_authorized"])

            for field in ("approved_at", "expires_at"):
                with self.subTest(field=field):
                    date_only_evidence = copy.deepcopy(evidence)
                    date_only_evidence["attestation"]["fallback"][field] = "20260519"
                    decision = HELPER.classify_release_payload(date_only_evidence, self.root, verify_drift=False)
                    self.assertEqual("blocked", decision["classification"])
                    self.assertIs(False, decision["publish_authorized"])
                    self.assertTrue(any(
                        reason.startswith(f"{field} ") and "date-only values" in reason
                        for reason in decision["grouped_reasons"]["blocking"]
                    ), decision["grouped_reasons"]["blocking"])

    def test_future_fallback_approval_skew_is_audited_without_changing_readiness(self) -> None:
        fixtures = json.loads(
            (REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json").read_text(encoding="utf-8"),
        )
        cases = {case["name"]: case.get("override", {}) for case in fixtures["cases"]}
        now = dt.datetime(2026, 12, 3, 12, tzinfo=dt.timezone.utc)
        tick = dt.timedelta(microseconds=1)
        tolerance = dt.timedelta(minutes=5)
        offset = dt.timezone(dt.timedelta(hours=3))
        advisory = "fallback approved_at is ahead of the release clock and was accepted within the five-minute tolerance"

        with unittest.mock.patch.object(HELPER.dt, "datetime", wraps=dt.datetime) as clock:
            clock.now.return_value = now
            for case, authorized in (
                ("approved-fallback", True),
                ("dry-run-from-dispatch-fallback-approved", False),
            ):
                evidence = HELPER.deep_merge(fixtures["base_evidence"], cases[case])
                fallback = evidence["attestation"]["fallback"]
                fallback["approved_at"] = now.isoformat()
                normal = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
                self.assertEqual("fallback-approved", normal["classification"])
                self.assertIs(authorized, normal["publish_authorized"])
                self.assertEqual([], normal["grouped_reasons"]["blocking"])
                self.assertNotIn(advisory, normal["grouped_reasons"]["fallback"])

                for skew, accepted, audited in (
                    (-tick, True, False),
                    (dt.timedelta(0), True, False),
                    (tick, True, True),
                    (tolerance, True, True),
                    (tolerance + tick, False, False),
                ):
                    with self.subTest(case=case, skew=skew):
                        fallback["approved_at"] = (now + skew).astimezone(offset).isoformat()
                        clock.reset_mock()
                        decision = HELPER.classify_release_payload(evidence, self.root, verify_drift=False)
                        clock.now.assert_called_once_with(dt.timezone.utc)
                        if accepted:
                            for field in ("classification", "publish_authorized", "next_owner_action",
                                          "helper_state", "carve_out_advisory", "decision_contract"):
                                self.assertEqual(normal[field], decision[field], field)
                            self.assertEqual([], decision["grouped_reasons"]["blocking"])
                            self.assertEqual(
                                normal["grouped_reasons"]["fallback"] + ([advisory] if audited else []),
                                decision["grouped_reasons"]["fallback"],
                            )
                        else:
                            self.assertEqual("blocked", decision["classification"])
                            self.assertIs(False, decision["publish_authorized"])
                            self.assertEqual([], decision["grouped_reasons"]["fallback"])
                            self.assertIn("approved_at must not be in the future", decision["grouped_reasons"]["blocking"])

    def test_future_approval_advisory_is_absent_when_fallback_validation_fails(self) -> None:
        now = dt.datetime(2026, 12, 3, 12, tzinfo=dt.timezone.utc)
        fallback = self.fallback_record()
        fallback["approved_at"] = (now + dt.timedelta(minutes=1)).isoformat()
        fallback["expires_at"] = (now + dt.timedelta(days=1)).isoformat()
        with unittest.mock.patch.object(HELPER.dt, "datetime", wraps=dt.datetime) as clock:
            clock.now.return_value = now
            self.assertEqual(
                (False, "fallback approved against drifted release definition or package set"),
                HELPER.fallback_complete(fallback, {"helper_version": "2" * 64}),
            )
            clock.now.assert_called_once_with(dt.timezone.utc)

    def test_fallback_expiry_preserves_order_expiration_and_stale_approval_diagnostics(self) -> None:
        now = dt.datetime(2026, 12, 3, 12, tzinfo=dt.timezone.utc)
        fallback = self.fallback_record()
        earlier = now - dt.timedelta(days=1)
        oldest = now - dt.timedelta(days=365)
        drift_margin = HELPER._FALLBACK_EXPIRY_CLOCK_DRIFT_MARGIN
        next_safe_instant = now + drift_margin + dt.timedelta(microseconds=1)
        with unittest.mock.patch.object(HELPER.dt, "datetime", wraps=dt.datetime) as clock:
            clock.now.return_value = now
            for approved_at, expiry, diagnostic in (
                (earlier, earlier, "must be before expires_at"),
                (earlier, now, "fallback expired on"),
                (earlier, now + drift_margin, "within sub-second clock-drift margin"),
                (oldest, next_safe_instant, "approved_at is 365+ days old"),
            ):
                with self.subTest(approved_at=approved_at, expiry=expiry):
                    complete, reason = HELPER.fallback_complete({
                        **fallback, "approved_at": approved_at.isoformat(), "expires_at": expiry.isoformat(),
                    })
                    self.assertFalse(complete)
                    self.assertIn(diagnostic, reason)

            self.assertEqual((True, None), HELPER.fallback_complete({
                **fallback,
                "approved_at": (oldest + drift_margin + dt.timedelta(microseconds=1)).isoformat(),
                "expires_at": next_safe_instant.isoformat(),
            }))

    def test_fallback_expiry_subsecond_clock_drift_boundary_fails_closed(self) -> None:
        now = dt.datetime(2026, 12, 12, 17, 59, 59, 500_000, tzinfo=dt.timezone.utc)
        approved_at = (now - dt.timedelta(hours=1)).isoformat()
        fallback = self.fallback_record()
        fallback["approved_at"] = approved_at

        # Exact expiry and past expiry report the direct expiration diagnostic.
        for delta in (dt.timedelta(microseconds=-1), dt.timedelta(0)):
            expiry = now + delta
            with self.subTest(case="expired", delta=delta):
                complete, reason = HELPER.fallback_complete(
                    {**fallback, "expires_at": expiry.isoformat()},
                    now=now,
                )
                self.assertFalse(complete)
                self.assertEqual(f"fallback expired on {expiry.isoformat()}", reason)

        # Every instant within (0, 1s] of runner UTC fails closed with the drift-margin diagnostic.
        for delta in (
            dt.timedelta(microseconds=1),
            dt.timedelta(milliseconds=500),
            dt.timedelta(microseconds=999_999),
            dt.timedelta(seconds=1),
        ):
            expiry = now + delta
            with self.subTest(case="within-drift-margin", delta=delta):
                complete, reason = HELPER.fallback_complete(
                    {**fallback, "expires_at": expiry.isoformat()},
                    now=now,
                )
                self.assertFalse(complete)
                self.assertEqual(
                    f"fallback expired on {expiry.isoformat()} (within sub-second clock-drift margin of {now.isoformat()})",
                    reason,
                )

        # Instants strictly beyond the 1-second margin succeed.
        for delta in (
            dt.timedelta(seconds=1, microseconds=1),
            dt.timedelta(seconds=2),
        ):
            expiry = now + delta
            with self.subTest(case="outside-drift-margin", delta=delta):
                self.assertEqual(
                    (True, None),
                    HELPER.fallback_complete({**fallback, "expires_at": expiry.isoformat()}, now=now),
                )

        # Fractional-second ISO-8601 values with Z and non-UTC offsets convert accurately to UTC.
        for offset in (
            dt.timezone.utc,
            dt.timezone(dt.timedelta(hours=2)),
            dt.timezone(dt.timedelta(hours=-5)),
        ):
            at_margin = (now + dt.timedelta(seconds=1)).astimezone(offset)
            at_margin_text = at_margin.isoformat().replace("+00:00", "Z") if offset == dt.timezone.utc else at_margin.isoformat()
            past_margin = (now + dt.timedelta(seconds=1, microseconds=1)).astimezone(offset)
            past_margin_text = past_margin.isoformat().replace("+00:00", "Z") if offset == dt.timezone.utc else past_margin.isoformat()
            with self.subTest(offset=offset):
                complete, reason = HELPER.fallback_complete(
                    {**fallback, "expires_at": at_margin_text},
                    now=now,
                )
                self.assertFalse(complete)
                self.assertIn("within sub-second clock-drift margin", reason or "")
                self.assertEqual(
                    (True, None),
                    HELPER.fallback_complete({**fallback, "expires_at": past_margin_text}, now=now),
                )

        # Non-UTC injected `now` normalizes to UTC for both comparison and diagnostics.
        now_plus_two = now.astimezone(dt.timezone(dt.timedelta(hours=2)))
        complete, reason = HELPER.fallback_complete(
            {**fallback, "expires_at": "2026-12-12T18:00:00Z"},
            now=now_plus_two,
        )
        self.assertFalse(complete)
        self.assertEqual(
            f"fallback expired on 2026-12-12T18:00:00+00:00 (within sub-second clock-drift margin of {now.isoformat()})",
            reason,
        )

        # CR-12-4-Def102: approved_at == expires_at still fires BEFORE expiry / drift-margin checks.
        complete, reason = HELPER.fallback_complete(
            {**fallback, "approved_at": "2026-12-12T18:00:00Z", "expires_at": "2026-12-12T18:00:00Z"},
            now=now,
        )
        self.assertFalse(complete)
        self.assertEqual(
            "approved_at (2026-12-12T18:00:00+00:00) must be before expires_at (2026-12-12T18:00:00+00:00)",
            reason,
        )

        # Ahead-of-clock approval within 5-min tolerance still fails closed inside expiry drift margin without advisory.
        complete, reason = HELPER.fallback_complete(
            {
                **fallback,
                "approved_at": (now + dt.timedelta(milliseconds=200)).isoformat(),
                "expires_at": (now + dt.timedelta(milliseconds=500)).isoformat(),
            },
            now=now,
        )
        self.assertFalse(complete)
        self.assertIn("within sub-second clock-drift margin", reason or "")

        # Upper datetime boundary does not raise OverflowError when checking the drift margin.
        near_max_now = dt.datetime(9999, 12, 31, 23, 59, 59, 500_000, tzinfo=dt.timezone.utc)
        complete, reason = HELPER.fallback_complete(
            {
                **fallback,
                "approved_at": (near_max_now - dt.timedelta(hours=1)).isoformat(),
                "expires_at": "9999-12-31T23:59:59.999999Z",
            },
            now=near_max_now,
        )
        self.assertFalse(complete)
        self.assertIn("within sub-second clock-drift margin", reason or "")

        # Naive or null-offset `now` is rejected explicitly.
        with self.assertRaisesRegex(ValueError, "now must be timezone-aware"):
            HELPER.fallback_complete(fallback, now=dt.datetime(2026, 12, 12, 18, 0, 0))

        class NullOffsetTz(dt.tzinfo):
            def utcoffset(self, dt_value: dt.datetime | None) -> dt.timedelta | None:
                return None

            def dst(self, dt_value: dt.datetime | None) -> dt.timedelta | None:
                return None

            def tzname(self, dt_value: dt.datetime | None) -> str | None:
                return None

        with self.assertRaisesRegex(ValueError, "now must be timezone-aware"):
            HELPER.fallback_complete(fallback, now=dt.datetime(2026, 12, 12, 18, 0, 0, tzinfo=NullOffsetTz()))

    def test_classify_release_payload_blocks_fallback_within_subsecond_drift_margin(self) -> None:
        fixtures = HELPER.read_json(REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json")
        approved = next(case["override"] for case in fixtures["cases"] if case["name"] == "approved-fallback")
        evidence = HELPER.deep_merge(fixtures["base_evidence"], approved)
        expiry = dt.datetime(2026, 12, 31, 23, 59, 59, tzinfo=dt.timezone.utc)
        evidence["attestation"]["fallback"]["approved_at"] = (expiry - dt.timedelta(days=1)).isoformat()
        evidence["attestation"]["fallback"]["expires_at"] = "2026-12-31T23:59:59Z"

        blocked = HELPER.classify_release_payload(
            evidence,
            self.root,
            verify_drift=False,
            now=expiry - dt.timedelta(milliseconds=500),
        )
        self.assertEqual("blocked", blocked["classification"])
        self.assertIs(False, blocked["publish_authorized"])
        self.assertEqual([], blocked["grouped_reasons"]["fallback"])
        self.assertEqual(
            [
                "fallback expired on 2026-12-31T23:59:59+00:00 "
                "(within sub-second clock-drift margin of 2026-12-31T23:59:58.500000+00:00)"
            ],
            blocked["grouped_reasons"]["blocking"],
        )

        accepted = HELPER.classify_release_payload(
            evidence,
            self.root,
            verify_drift=False,
            now=expiry - dt.timedelta(seconds=1, microseconds=1),
        )
        self.assertEqual("fallback-approved", accepted["classification"])
        self.assertIs(True, accepted["publish_authorized"])
        self.assertEqual([], accepted["grouped_reasons"]["blocking"])

        with self.assertRaisesRegex(ValueError, "now must be timezone-aware"):
            HELPER.classify_release_payload(
                evidence,
                self.root,
                verify_drift=False,
                now=dt.datetime(2026, 12, 31, 23, 59, 58),
            )

    @staticmethod
    def fallback_record(*, evidence: str = "approval.md") -> dict[str, str]:
        now = dt.datetime.now(dt.timezone.utc)
        return {
            "affected_artifact": "release package set",
            "approved_at": (now - dt.timedelta(minutes=1)).isoformat(),
            "approver": "release-owner",
            "evidence": evidence,
            "expires_at": (now + dt.timedelta(days=1)).isoformat(),
            "reason": "fixture",
            "release_note_impact": "fixture",
            "reopen_event": "fixture",
            "scope": "fixture",
            "approved_against_fingerprints_sha256": "1" * 64,
        }

    def test_incident_output_directory_gets_a_diagnostic_without_creating_files(self) -> None:
        _write_json(self.manifest, {})
        self.output.mkdir()
        existing = self.output / "existing.json"
        _write_json(existing, {"incident": "keep"})
        for classification in ("none", "partial-publish-incident"):
            with self.subTest(classification=classification):
                result = self.run_cli(
                    "partial-publish-incident", "--manifest", str(self.manifest),
                    "--output", str(self.output), "--phase", "none", "--classification", classification,
                )
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertIn("--output must name a file", result.stderr)
                self.assertEqual({"incident": "keep"}, json.loads(existing.read_text(encoding="utf-8")))
                self.assertCountEqual([self.manifest, self.output], self.root.iterdir())
                self.assertEqual([existing], list(self.output.iterdir()))
        missing = self.root / "missing-directory"
        result = self.run_cli(
            "partial-publish-incident", "--manifest", str(self.manifest),
            "--output", f"{missing}{os.sep}", "--phase", "none",
        )
        self.assertEqual(1, result.returncode, result.stderr)
        self.assertIn("--output must name a file", result.stderr)
        self.assertFalse(missing.exists())

    def test_checksums_reject_absolute_patterns_and_preserve_relative_patterns(self) -> None:
        for name in ("b.txt", "a.txt"):
            (self.root / name).write_bytes(name.encode("ascii"))
        args = ("checksums", "--root", str(self.root), "--output", str(self.output), "--pattern", "*.txt")
        result = self.run_cli(*args)
        self.assertEqual(0, result.returncode, result.stderr)
        original = self.output.read_bytes()
        self.assertEqual(
            [{"path": name, "sha256": hashlib.sha256(name.encode("ascii")).hexdigest()}
             for name in ("a.txt", "b.txt")],
            json.loads(original)["files"],
        )
        for bad_pattern in (str(self.root / "*.txt"), r"C:\drop\*.txt", r"\\server\share\*.txt"):
            with self.subTest(pattern=bad_pattern):
                result = self.run_cli(*args, "--pattern", bad_pattern)
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertIn("--pattern must be a relative glob", result.stderr)
                self.assertEqual(original, self.output.read_bytes())

    def test_release_budget_refuses_malformed_manifest_fields(self) -> None:
        _write_json(self.output, {"prior": "summary"})
        original = self.output.read_bytes()
        for manifest, diagnostic in (
            ([], "manifest must be an object"),
            ({"tag": 123}, "manifest tag must be a string"),
            ({"tag": None}, "manifest tag must be a string"),
            ({"packages": {}}, "manifest packages must be a list"),
            ({"packages": None}, "manifest packages must be a list"),
        ):
            with self.subTest(manifest=manifest):
                _write_json(self.manifest, manifest)
                result = self.run_budget_append("--manifest", str(self.manifest), "--tag", "v2.0.0")
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertIn(diagnostic, result.stderr)
                self.assertEqual(original, self.output.read_bytes())

    def test_release_budget_rejects_a_blank_effective_tag(self) -> None:
        for manifest, args in (({}, ()), ({"tag": " "}, ("--manifest", str(self.manifest)))):
            with self.subTest(manifest=manifest):
                _write_json(self.manifest, manifest)
                result = self.run_budget_append(*args, "--tag", " \t ")
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertIn("--tag or a manifest tag must be nonblank", result.stderr)
                self.assertFalse(self.output.exists())

    def test_release_budget_preserves_manifest_precedence_and_cli_fallbacks(self) -> None:
        for manifest, tag, count in (
            ({"tag": "v3.0.0", "packages": []}, "v3.0.0", 0),
            ({"tag": " ", "packages": [{}]}, "v2.0.0", 1),
            ({"packages": [{}, {}]}, "v2.0.0", 2),
            ({}, "v2.0.0", 3),
        ):
            with self.subTest(manifest=manifest):
                _write_json(self.manifest, manifest)
                result = self.run_budget_append(
                    "--manifest", str(self.manifest), "--tag", "v2.0.0", "--package-count", "3",
                )
                self.assertEqual(0, result.returncode, result.stderr)
                release, = json.loads(self.output.read_text(encoding="utf-8"))["releases"]
                self.assertEqual((tag, count), (release["tag"], release["package_count"]))

    def test_explicit_missing_budget_manifest_uses_cli_fallback_and_reports_it(self) -> None:
        self.history.write_text("[]", encoding="utf-8")
        for manifest_args, expected_path in (
            ((), None),
            (("--manifest", self.manifest.name), self.manifest.name),
            (("--manifest", f"{self.history.name}/manifest.json"), f"{self.history.name}/manifest.json"),
            (("--manifest", ""), "(empty path)"),
        ):
            with self.subTest(manifest_args=manifest_args):
                result = self.run_budget_append("--tag", "v2.0.0", "--package-count", "3", *manifest_args)
                self.assertEqual(0, result.returncode, result.stderr)
                release, = json.loads(self.output.read_text(encoding="utf-8"))["releases"]
                self.assertEqual(("v2.0.0", 3), (release["tag"], release["package_count"]))
                if expected_path is None:
                    self.assertEqual("", result.stderr)
                else:
                    self.assertIn(f"--manifest is missing: {expected_path}. Using CLI tag and package count.", result.stderr)

    def test_malformed_budget_manifest_reports_a_skip_and_preserves_the_summary(self) -> None:
        _write_json(self.output, {"prior": "summary"})
        original = self.output.read_bytes()
        malformed = b'{"tag":'
        self.manifest.write_bytes(malformed)
        diagnostics = self.root / "release-budget-skipped.json"
        with self.subTest("opt-in marker"):
            result = self.run_budget_append("--manifest", self.manifest.name, "--diagnostics-output", str(diagnostics))
            self.assertEqual(1, result.returncode, result.stderr)
            reason = "release budget --manifest could not be read as JSON: manifest.json"
            self.assertEqual(reason, result.stderr.strip())
            payload = json.loads(diagnostics.read_text(encoding="utf-8"))
            self.assertEqual("frontcomposer.release-budget-skipped.v1", payload["decision_contract"])
            self.assertEqual("budget-unavailable", payload["classification"])
            self.assertEqual(reason, payload["reason"])
            self.assertEqual(dt.timedelta(0), dt.datetime.fromisoformat(payload["skipped_at"]).utcoffset())
        with self.subTest("same path as summary"):
            result = self.run_budget_append("--manifest", self.manifest.name, "--diagnostics-output", self.output.name)
            self.assertEqual(1, result.returncode, result.stderr)
            self.assertIn("--diagnostics-output must name a separate file", result.stderr)
        with self.subTest("marker write failure"):
            result = self.run_budget_append("--manifest", self.manifest.name, "--diagnostics-output", str(self.root))
            self.assertEqual(1, result.returncode, result.stderr)
            self.assertIn(f"{reason}. Could not write --diagnostics-output", result.stderr)
        self.assertEqual(original, self.output.read_bytes())
        self.assertEqual(malformed, self.manifest.read_bytes())

        prior_skip = diagnostics.read_bytes()
        _write_json(self.manifest, {"tag": "v2.0.0"})
        result = self.run_budget_append("--manifest", self.manifest.name, "--diagnostics-output", str(diagnostics))
        self.assertEqual(0, result.returncode, result.stderr)
        release, = json.loads(self.output.read_text(encoding="utf-8"))["releases"]
        self.assertEqual("v2.0.0", release["tag"])
        self.assertEqual(prior_skip, diagnostics.read_bytes())

    def test_partial_publish_placeholders_are_idempotent_and_preserve_existing_evidence(self) -> None:
        args = (
            "partial-publish-incident", "--manifest", str(self.manifest), "--output", str(self.output),
            "--phase", "none", "--classification", "none",
        )
        _write_json(self.manifest, {})
        first = self.run_cli(*args)
        self.assertEqual(0, first.returncode, first.stderr)
        placeholder = self.output.read_bytes()
        self.manifest.write_text("{", encoding="utf-8")
        second = self.run_cli(*args)
        self.assertEqual(0, second.returncode, second.stderr)
        self.assertEqual(placeholder, self.output.read_bytes())

        for existing in (
            b"{}", b"{", b'{"classification":"partial-publish-incident","failed_phase":"package-push"}',
            b'{"classification":"none","failed_phase":"none","decision_contract":"frontcomposer.partial-publish-placeholder.v1"}',
        ):
            with self.subTest(existing=existing):
                self.output.write_bytes(existing)
                result = self.run_cli(*args)
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertIn("refuses to overwrite", result.stderr)
                self.assertEqual(existing, self.output.read_bytes())

    @unittest.skipUnless(hasattr(os, "mkfifo"), "requires named pipes")
    def test_placeholder_refuses_a_named_pipe_without_reading_it(self) -> None:
        _write_json(self.manifest, {})
        os.mkfifo(self.output)
        placeholder = argparse.Namespace(
            classification="none", phase="none", output=str(self.output), manifest=str(self.manifest),
            run_attempt="1", run_id="42", tag="v2.0.0",
        )
        with unittest.mock.patch.object(HELPER, "read_json", return_value={}) as read:
            with self.assertRaisesRegex(SystemExit, "refuses to overwrite a non-regular file"):
                HELPER.partial_publish_incident(placeholder)
            read.assert_called_once_with(str(self.manifest))
        self.assertTrue(self.output.is_fifo())

    def test_real_incident_takes_precedence_over_a_staged_placeholder(self) -> None:
        _write_json(self.manifest, {})
        placeholder = argparse.Namespace(
            classification="none", phase="none", output=str(self.output), manifest=str(self.manifest),
            run_attempt="1", run_id="42", tag="v2.0.0",
        )
        incident = argparse.Namespace(**vars(placeholder))
        incident.classification = "partial-publish-incident"
        incident.phase = "package-push"
        link = os.link

        def record_incident_then_link(source, destination):
            self.assertEqual(0, HELPER.partial_publish_incident(incident))
            return link(source, destination)

        with unittest.mock.patch.object(HELPER.os, "link", side_effect=record_incident_then_link):
            with self.assertRaisesRegex(SystemExit, "refuses to overwrite"):
                HELPER.partial_publish_incident(placeholder)

        report = json.loads(self.output.read_text(encoding="utf-8"))
        self.assertEqual(("partial-publish-incident", "package-push", "42"),
                         (report["classification"], report["failed_phase"], report["run_id"]))
        self.assertCountEqual((self.manifest, self.output), self.root.iterdir())

    def test_partial_publish_incident_tolerates_missing_malformed_and_bad_seal_manifests(self) -> None:
        cases = (
            ("missing", None, "manifest unreadable:"),
            ("malformed-json", "{broken", "manifest unreadable:"),
            ("non-object-json", "[]", "manifest is not an object"),
            ("null-seal", json.dumps({"seal": None}), "manifest seal is not an object"),
            ("scalar-seal", json.dumps({"seal": "corrupted"}), "manifest seal is not an object"),
            ("list-seal", json.dumps({"seal": ["bad"]}), "manifest seal is not an object"),
        )
        for label, content, expected_diagnostic in cases:
            with self.subTest(label=label):
                self.manifest.unlink(missing_ok=True)
                self.output.unlink(missing_ok=True)
                if content is not None:
                    self.manifest.write_text(content, encoding="utf-8")
                result = self.run_cli(
                    "partial-publish-incident",
                    "--manifest", str(self.manifest),
                    "--output", str(self.output),
                    "--phase", "post-seal-verification",
                    "--tag", "v1.2.3",
                )
                self.assertEqual(0, result.returncode, result.stderr)
                payload = json.loads(self.output.read_text(encoding="utf-8"))
                self.assertEqual("frontcomposer.partial-publish-incident.v1", payload["decision_contract"])
                self.assertEqual("partial-publish-incident", payload["classification"])
                self.assertEqual("post-seal-verification", payload["failed_phase"])
                self.assertEqual("v1.2.3", payload["tag"])
                self.assertEqual({}, payload["manifest_seal"])
                self.assertTrue(
                    any(expected_diagnostic in item for item in payload.get("diagnostics", [])),
                    payload,
                )

    def test_invalid_artifact_root_is_the_only_diagnostic(self) -> None:
        manifest = {"packages": [{"version": []}]}
        _write_json(self.manifest, manifest)
        diagnostic = "--root must be an existing directory"
        overlong = self.root / ("a" * 512)
        for root in (str(self.root / "missing"), str(self.manifest), str(overlong), ""):
            with self.subTest(root=root):
                args = ("verify-manifest", "--manifest", str(self.manifest), "--root", root)
                result = self.run_cli(*args, "--output", str(self.output))
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertEqual("", result.stderr)
                self.assertEqual(
                    {"status": "invalid", "diagnostics": [diagnostic]},
                    json.loads(self.output.read_text(encoding="utf-8")),
                )
                result = self.run_cli(*args, "--audit-legacy")
                self.assertEqual(1, result.returncode, result.stderr)
                self.assertEqual(diagnostic, result.stdout.strip())
        self.assertEqual([diagnostic], HELPER.manifest_diagnostics(manifest, self.root / "missing"))
        self.assertEqual([diagnostic], HELPER.manifest_diagnostics(manifest, overlong))

    def test_live_and_offline_manifest_options_are_mutually_exclusive(self) -> None:
        result = self.run_cli(
            "verify-manifest", "--manifest", str(self.manifest), "--root", str(self.root), "--no-root",
        )
        self.assertEqual(2, result.returncode, result.stdout + result.stderr)
        self.assertIn("argument --no-root: not allowed with argument --root", result.stderr)

    def test_release_budget_names_invalid_timestamp_arguments(self) -> None:
        valid = "2026-11-23T10:00:00Z"
        for start, end, option in (
            ("invalid", valid, "--started-at"),
            ("", valid, "--started-at"),
            ("2026-11-23", valid, "--started-at"),
            (valid, "", "--ended-at"),
            (valid, "2026-11-23T14:00:00+01:60", "--ended-at"),
        ):
            with self.subTest(option=option):
                result = self.run_cli(
                    "release-budget", "--evidence", str(self.history), "--append-current",
                    "--started-at", start, "--ended-at", end, "--output", str(self.output),
                )
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                self.assertIn(f"{option} must be an ISO 8601 timestamp", result.stderr)
                self.assertFalse(self.output.exists())

    def test_release_budget_rejects_reversed_and_mixed_timezone_ranges(self) -> None:
        for end, diagnostic in (
            ("2026-11-23T10:00:00+02:00", "--ended-at must be at or after --started-at"),
            ("2026-11-23T10:00:00", "must both include a UTC offset or both omit it"),
        ):
            with self.subTest(end=end):
                result = self.run_cli(
                    "release-budget", "--evidence", str(self.history), "--append-current",
                    "--started-at", "2026-11-23T10:00:00Z", "--ended-at", end,
                    "--output", str(self.output),
                )
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                self.assertIn(diagnostic, result.stderr)
                self.assertFalse(self.output.exists())

    def test_release_budget_identifies_invalid_historical_package_counts(self) -> None:
        _write_json(self.output, {"prior": "summary"})
        for count in ("unknown", None, True, 2.5, -1):
            with self.subTest(count=count):
                _write_json(self.history, {"releases": [{}, {"package_count": count}]})
                result = self.run_cli(
                    "release-budget", "--evidence", str(self.history), "--output", str(self.output),
                )
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                self.assertIn("release row 2 package_count must be a non-negative integer", result.stderr)
                self.assertEqual({"prior": "summary"}, json.loads(self.output.read_text(encoding="utf-8")))

    def test_release_budget_identifies_negative_current_package_count(self) -> None:
        result = self.run_cli(
            "release-budget", "--evidence", str(self.history), "--append-current",
            "--started-at", "2026-11-23T10:00:00Z", "--ended-at", "2026-11-23T10:00:00Z",
            "--package-count", "-1", "--output", str(self.output),
        )
        self.assertEqual(1, result.returncode, result.stdout + result.stderr)
        self.assertIn("--package-count must be a non-negative integer", result.stderr)
        self.assertFalse(self.output.exists())

    def test_release_budget_preserves_valid_legacy_counts_and_durations(self) -> None:
        _write_json(self.history, {"releases": [{"package_count": "8"}, {}, {"package_count": 7.0}]})
        for start, end, minutes in (
            ("2026-11-23T10:00:00Z", "2026-11-23T12:00:00+02:00", 0),
            ("2026-11-23T10:00:00Z", "2026-11-23T12:02:00+02:00", 2),
            ("2026-11-23T10:00:00", "2026-11-23T10:03:00", 3),
        ):
            with self.subTest(start=start, end=end):
                result = self.run_cli(
                    "release-budget", "--evidence", str(self.history), "--append-current",
                    "--started-at", start, "--ended-at", end, "--package-count", "2", "--output", str(self.output),
                )
                self.assertEqual(0, result.returncode, result.stderr)
                payload = json.loads(self.output.read_text(encoding="utf-8"))
                self.assertEqual("record-only", payload["action"])
                self.assertEqual([8, 0, 7, 2], [release["package_count"] for release in payload["releases"]])
                self.assertEqual(minutes, payload["releases"][-1]["billable_minutes"])


class ReleaseEvidenceJsonOutputTests(unittest.TestCase):
    @unittest.skipUnless(os.name == "posix", "requires POSIX file permissions")
    def test_report_writes_respect_the_caller_umask(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            output = pathlib.Path(temporary) / "report.json"
            prior_mask = os.umask(0o127)
            try:
                HELPER.write_json(output, {"report": "written"})
            finally:
                os.umask(prior_mask)
            self.assertEqual(0o640, output.stat().st_mode & 0o777)

    def test_concurrent_writes_stage_independently(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            output = root / ".report.json"
            payloads = ({"release": "first"}, {"release": "second"})
            both_staged = threading.Barrier(2, timeout=10)
            real_replace = HELPER.os.replace

            def replace_after_both_writes(source, destination):
                both_staged.wait()
                real_replace(source, destination)

            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=replace_after_both_writes):
                with concurrent.futures.ThreadPoolExecutor(max_workers=2) as executor:
                    writes = [executor.submit(HELPER.write_json, output, payload) for payload in payloads]
                    for write in writes:
                        write.result()

            self.assertIn(json.loads(output.read_text(encoding="utf-8")), payloads)
            self.assertEqual([output], list(root.iterdir()))

    def test_failed_replace_preserves_report_and_cleans_staging(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            output = root / "report.json"
            _write_json(output, {"prior": "report"})
            original = output.read_bytes()
            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=PermissionError("blocked")):
                with self.assertRaises(PermissionError):
                    HELPER.write_json(output, {"new": "report"})

            self.assertEqual(original, output.read_bytes())
            self.assertEqual([output], list(root.iterdir()))

    @staticmethod
    def _make_winerror_oserror(winerror: int, message: str, *, base: type[OSError] = OSError) -> OSError:
        class SimulatedWinError(base):  # type: ignore[valid-type, misc]
            pass

        exc = SimulatedWinError(message)
        exc.winerror = winerror
        return exc

    def test_write_json_first_attempt_success_skips_sleep_and_leaves_no_staging_file(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            output = root / "report.json"
            sleeps: list[float] = []
            with unittest.mock.patch.object(HELPER.time, "sleep", side_effect=sleeps.append):
                HELPER.write_json(output, {"status": "ok", "count": 1})

            self.assertEqual([], sleeps)
            self.assertEqual({"count": 1, "status": "ok"}, json.loads(output.read_text(encoding="utf-8")))
            self.assertEqual([output], list(root.iterdir()))

    def test_write_json_retries_transient_permission_error_and_recovers(self) -> None:
        cases = (
            ("attempt-2", 1, [0.05]),
            ("attempt-3", 2, [0.05, 0.1]),
            ("final-attempt", HELPER._REPLACE_MAX_ATTEMPTS - 1, [0.05, 0.1, 0.2, 0.4]),
        )
        for label, transient_failures, expected_sleeps in cases:
            with self.subTest(case=label):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    output = root / "report.json"
                    _write_json(output, {"prior": "value"})
                    real_replace = HELPER.os.replace
                    attempts = 0
                    sleeps: list[float] = []

                    def flaky_replace(source, destination):
                        nonlocal attempts
                        attempts += 1
                        if attempts <= transient_failures:
                            raise PermissionError(errno.EACCES, "antivirus scan hold")
                        real_replace(source, destination)

                    with (
                        unittest.mock.patch.object(HELPER.os, "replace", side_effect=flaky_replace),
                        unittest.mock.patch.object(HELPER.time, "sleep", side_effect=sleeps.append),
                    ):
                        HELPER.write_json(output, {"recovered": label})

                    self.assertEqual(transient_failures + 1, attempts)
                    self.assertEqual(expected_sleeps, sleeps)
                    self.assertEqual({"recovered": label}, json.loads(output.read_text(encoding="utf-8")))
                    self.assertEqual([output], list(root.iterdir()))

    def test_write_json_retries_windows_sharing_and_lock_violations(self) -> None:
        for winerror in (5, 32, 33):
            with self.subTest(winerror=winerror):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    output = root / "report.json"
                    real_replace = HELPER.os.replace
                    attempts = 0
                    sleeps: list[float] = []

                    def flaky_replace(source, destination):
                        nonlocal attempts
                        attempts += 1
                        if attempts <= 2:
                            raise self._make_winerror_oserror(winerror, f"transient winerror {winerror}")
                        real_replace(source, destination)

                    with (
                        unittest.mock.patch.object(HELPER.os, "replace", side_effect=flaky_replace),
                        unittest.mock.patch.object(HELPER.time, "sleep", side_effect=sleeps.append),
                    ):
                        HELPER.write_json(output, {"winerror": winerror})

                    self.assertEqual(3, attempts)
                    self.assertEqual([0.05, 0.1], sleeps)
                    self.assertEqual({"winerror": winerror}, json.loads(output.read_text(encoding="utf-8")))
                    self.assertEqual([output], list(root.iterdir()))

    def test_write_json_exhausted_retries_reraises_last_error_and_preserves_existing_file(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            output = root / "report.json"
            _write_json(output, {"prior": "immutable"})
            original = output.read_bytes()
            errors = [
                PermissionError(errno.EACCES, f"locked attempt {index}")
                for index in range(1, HELPER._REPLACE_MAX_ATTEMPTS + 1)
            ]
            sleeps: list[float] = []

            with (
                unittest.mock.patch.object(HELPER.os, "replace", side_effect=errors) as mock_replace,
                unittest.mock.patch.object(HELPER.time, "sleep", side_effect=sleeps.append),
            ):
                with self.assertRaises(PermissionError) as caught:
                    HELPER.write_json(output, {"new": "should-not-land"})

            self.assertIs(errors[-1], caught.exception)
            self.assertEqual(HELPER._REPLACE_MAX_ATTEMPTS, mock_replace.call_count)
            self.assertEqual([0.05, 0.1, 0.2, 0.4], sleeps)
            self.assertEqual(original, output.read_bytes())
            self.assertEqual([output], list(root.iterdir()))

    def test_write_json_non_transient_os_errors_fail_immediately_without_retry(self) -> None:
        cases = (
            ("ENOSPC", OSError(errno.ENOSPC, "no space left on device")),
            ("EXDEV", OSError(errno.EXDEV, "invalid cross-device link")),
            ("EINVAL", OSError(errno.EINVAL, "invalid argument")),
            ("IsADirectoryError", IsADirectoryError(errno.EISDIR, "is a directory")),
            ("FileNotFoundError", FileNotFoundError(errno.ENOENT, "missing path")),
            ("NotADirectoryError", NotADirectoryError(errno.ENOTDIR, "not a directory")),
            ("FileExistsError", FileExistsError(errno.EEXIST, "already exists")),
            ("winerror-17-EXDEV", self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE")),
            ("winerror-112-ENOSPC", self._make_winerror_oserror(112, "ERROR_DISK_FULL")),
            (
                "winerror-19-write-protect",
                self._make_winerror_oserror(19, "ERROR_WRITE_PROTECT", base=PermissionError),
            ),
        )
        for label, exc in cases:
            with self.subTest(error=label):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    output = root / "report.json"
                    _write_json(output, {"prior": label})
                    original = output.read_bytes()
                    sleeps: list[float] = []

                    with (
                        unittest.mock.patch.object(HELPER.os, "replace", side_effect=exc) as mock_replace,
                        unittest.mock.patch.object(HELPER.time, "sleep", side_effect=sleeps.append),
                    ):
                        with self.assertRaises(type(exc)) as caught:
                            HELPER.write_json(output, {"new": "must-not-write"})

                    self.assertIs(exc, caught.exception)
                    self.assertEqual(1, mock_replace.call_count)
                    self.assertEqual([], sleeps)
                    self.assertEqual(original, output.read_bytes())
                    self.assertEqual([output], list(root.iterdir()))

    def test_write_json_replace_existing_false_preserves_file_without_replace_or_retry(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            output = root / "report.json"
            _write_json(output, {"prior": "keep"})
            original = output.read_bytes()
            sleeps: list[float] = []

            with (
                unittest.mock.patch.object(HELPER.os, "replace") as mock_replace,
                unittest.mock.patch.object(HELPER.time, "sleep", side_effect=sleeps.append),
            ):
                with self.assertRaises(FileExistsError):
                    HELPER.write_json(output, {"new": "reject"}, replace_existing=False)

            mock_replace.assert_not_called()
            self.assertEqual([], sleeps)
            self.assertEqual(original, output.read_bytes())
            self.assertEqual([output], list(root.iterdir()))

            fresh = root / "fresh.json"
            HELPER.write_json(fresh, {"created": True}, replace_existing=False)
            self.assertEqual({"created": True}, json.loads(fresh.read_text(encoding="utf-8")))
            self.assertEqual(sorted([output, fresh]), sorted(root.iterdir()))

    def test_replace_file_with_retry_validates_parameters_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            source = root / "src.tmp"
            destination = root / "dst.json"
            source.write_text("{}\n", encoding="utf-8")

            invalid_calls = (
                {"max_attempts": 0},
                {"max_attempts": -2},
                {"max_attempts": True},
                {"max_attempts": False},
                {"max_attempts": 1.5},
                {"max_attempts": "5"},
                {"base_delay_seconds": -0.01},
                {"base_delay_seconds": float("nan")},
                {"base_delay_seconds": float("inf")},
                {"base_delay_seconds": float("-inf")},
                {"base_delay_seconds": True},
                {"base_delay_seconds": "0.05"},
                {"sleep": 123},
                {"allow_cross_device_fallback": 1},
                {"allow_cross_device_fallback": "yes"},
                {"allow_cross_device_fallback": None},
            )
            for kwargs in invalid_calls:
                with self.subTest(kwargs=kwargs):
                    with unittest.mock.patch.object(HELPER.os, "replace") as mock_replace:
                        with self.assertRaises(ValueError):
                            HELPER._replace_file_with_retry(source, destination, **kwargs)
                    mock_replace.assert_not_called()

            # Valid boundary: max_attempts=1 fails immediately on transient error without sleeping.
            sleeps: list[float] = []
            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=PermissionError("locked")) as mock_replace:
                with self.assertRaises(PermissionError):
                    HELPER._replace_file_with_retry(
                        source,
                        destination,
                        max_attempts=1,
                        base_delay_seconds=0,
                        sleep=sleeps.append,
                    )
            self.assertEqual(1, mock_replace.call_count)
            self.assertEqual([], sleeps)

            # Valid boundary: zero delay still retries bounded times via injected sleep.
            real_replace = HELPER.os.replace
            calls = 0

            def fail_once(src, dst):
                nonlocal calls
                calls += 1
                if calls == 1:
                    raise PermissionError("brief lock")
                real_replace(src, dst)

            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=fail_once):
                HELPER._replace_file_with_retry(
                    source,
                    destination,
                    max_attempts=2,
                    base_delay_seconds=0,
                    sleep=sleeps.append,
                )
            self.assertEqual(2, calls)
            self.assertEqual([0.0], sleeps)
            self.assertTrue(destination.is_file())
            self.assertFalse(source.exists())

            # Large base_delay_seconds stays finite across doubling instead of overflowing to inf.
            huge_sleeps: list[float] = []
            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=PermissionError("locked")):
                with self.assertRaises(PermissionError):
                    HELPER._replace_file_with_retry(
                        destination,
                        source,
                        max_attempts=3,
                        base_delay_seconds=1e308,
                        sleep=huge_sleeps.append,
                    )
            self.assertEqual([1e308, 1e308], huge_sleeps)

    def test_is_transient_replace_error_classification(self) -> None:
        class BareEaccesError(OSError):
            pass

        eacces_custom = BareEaccesError("sharing lock")
        eacces_custom.errno = errno.EACCES

        bool_winerror = OSError("bool winerror")
        bool_winerror.winerror = True  # type: ignore[attr-defined]

        self.assertTrue(HELPER._is_transient_replace_error(PermissionError("blocked")))
        self.assertTrue(HELPER._is_transient_replace_error(PermissionError(errno.EACCES, "denied")))
        self.assertTrue(HELPER._is_transient_replace_error(eacces_custom))
        self.assertTrue(HELPER._is_transient_replace_error(self._make_winerror_oserror(5, "ERROR_ACCESS_DENIED")))
        self.assertTrue(HELPER._is_transient_replace_error(self._make_winerror_oserror(32, "ERROR_SHARING_VIOLATION")))
        self.assertTrue(HELPER._is_transient_replace_error(self._make_winerror_oserror(33, "ERROR_LOCK_VIOLATION")))

        self.assertFalse(HELPER._is_transient_replace_error(OSError("generic io failure")))
        self.assertFalse(HELPER._is_transient_replace_error(bool_winerror))
        self.assertFalse(HELPER._is_transient_replace_error(OSError(errno.EXDEV, "cross-device")))
        self.assertFalse(HELPER._is_transient_replace_error(OSError(errno.ENOSPC, "disk full")))
        self.assertFalse(HELPER._is_transient_replace_error(OSError(errno.EINVAL, "invalid")))
        self.assertFalse(HELPER._is_transient_replace_error(PermissionError(errno.EXDEV, "misconstructed")))
        self.assertFalse(HELPER._is_transient_replace_error(FileNotFoundError("missing")))
        self.assertFalse(HELPER._is_transient_replace_error(IsADirectoryError("dir")))
        self.assertFalse(HELPER._is_transient_replace_error(NotADirectoryError("not dir")))
        self.assertFalse(HELPER._is_transient_replace_error(FileExistsError("exists")))
        self.assertFalse(HELPER._is_transient_replace_error(self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE")))
        self.assertFalse(
            HELPER._is_transient_replace_error(
                self._make_winerror_oserror(19, "ERROR_WRITE_PROTECT", base=PermissionError)
            )
        )

    def test_is_cross_device_replace_error_classification(self) -> None:
        bool_winerror_true = OSError("bool winerror true")
        bool_winerror_true.winerror = True  # type: ignore[attr-defined]
        bool_winerror_false = OSError("bool winerror false")
        bool_winerror_false.winerror = False  # type: ignore[attr-defined]

        disk_full_with_exdev_errno = self._make_winerror_oserror(112, "ERROR_DISK_FULL")
        disk_full_with_exdev_errno.errno = errno.EXDEV

        positives = (
            ("EXDEV", OSError(errno.EXDEV, "invalid cross-device link")),
            ("PermissionError-EXDEV", PermissionError(errno.EXDEV, "misconstructed")),
            ("winerror-17", self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE")),
            (
                "PermissionError-winerror-17",
                self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE", base=PermissionError),
            ),
        )
        for label, exc in positives:
            with self.subTest(positive=label):
                self.assertTrue(HELPER._is_cross_device_replace_error(exc))
                self.assertFalse(HELPER._is_transient_replace_error(exc))

        negatives = (
            ("PermissionError-EACCES", PermissionError(errno.EACCES, "denied")),
            ("ENOSPC", OSError(errno.ENOSPC, "disk full")),
            ("generic", OSError("generic io failure")),
            ("winerror-5", self._make_winerror_oserror(5, "ERROR_ACCESS_DENIED")),
            ("winerror-32", self._make_winerror_oserror(32, "ERROR_SHARING_VIOLATION")),
            ("winerror-33", self._make_winerror_oserror(33, "ERROR_LOCK_VIOLATION")),
            ("winerror-112", self._make_winerror_oserror(112, "ERROR_DISK_FULL")),
            ("winerror-112-with-exdev-errno", disk_full_with_exdev_errno),
            ("bool-winerror-true", bool_winerror_true),
            ("bool-winerror-false", bool_winerror_false),
            ("FileNotFoundError", FileNotFoundError("missing")),
            ("IsADirectoryError", IsADirectoryError("dir")),
            ("FileExistsError", FileExistsError("exists")),
        )
        for label, exc in negatives:
            with self.subTest(negative=label):
                self.assertFalse(HELPER._is_cross_device_replace_error(exc))

    def test_replace_file_with_retry_recovers_cross_volume_exdev_and_winerror_17(self) -> None:
        cases = (
            ("EXDEV", OSError(errno.EXDEV, "invalid cross-device link")),
            ("winerror-17", self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE")),
        )
        # Multi-chunk UTF-8 payload (> 128 KiB) to exercise chunked binary copyfileobj integrity.
        payload_bytes = (
            json.dumps({"marker": "cross-volume-ok", "blob": "é" * 80000}, indent=2, sort_keys=True) + "\n"
        ).encode("utf-8")

        for label, cross_device_exc in cases:
            with self.subTest(error=label):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    src_dir = root / "vol-a"
                    dst_dir = root / "vol-b"
                    src_dir.mkdir()
                    dst_dir.mkdir()
                    source = src_dir / "staged.tmp"
                    destination = dst_dir / "report.json"
                    source.write_bytes(payload_bytes)
                    _write_json(destination, {"prior": "old"})

                    real_replace = HELPER.os.replace
                    real_fsync = HELPER.os.fsync
                    replace_calls: list[tuple[pathlib.Path, pathlib.Path]] = []
                    fsync_calls = 0
                    sleeps: list[float] = []

                    def simulated_cross_volume_replace(src, dst):
                        src_path = pathlib.Path(src)
                        dst_path = pathlib.Path(dst)
                        replace_calls.append((src_path, dst_path))
                        if src_path.parent.resolve() != dst_path.parent.resolve():
                            raise cross_device_exc
                        real_replace(src_path, dst_path)

                    def spy_fsync(fd: int) -> None:
                        nonlocal fsync_calls
                        fsync_calls += 1
                        real_fsync(fd)

                    with (
                        unittest.mock.patch.object(
                            HELPER.os, "replace", side_effect=simulated_cross_volume_replace
                        ),
                        unittest.mock.patch.object(HELPER.os, "fsync", side_effect=spy_fsync),
                    ):
                        HELPER._replace_file_with_retry(source, destination, sleep=sleeps.append)

                    self.assertEqual(2, len(replace_calls))
                    self.assertEqual(source, replace_calls[0][0])
                    self.assertEqual(dst_dir.resolve(), replace_calls[1][0].parent)
                    self.assertEqual(destination, replace_calls[1][1])
                    self.assertEqual(1, fsync_calls)
                    self.assertEqual([], sleeps)
                    self.assertEqual(payload_bytes, destination.read_bytes())
                    self.assertEqual([], list(src_dir.iterdir()))
                    self.assertEqual([destination], list(dst_dir.iterdir()))

    def test_replace_file_with_retry_cross_volume_restage_retries_transient_destination_error(self) -> None:
        cases = (
            ("EXDEV", OSError(errno.EXDEV, "invalid cross-device link")),
            ("winerror-17", self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE")),
        )
        for label, cross_device_exc in cases:
            with self.subTest(error=label):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    src_dir = root / "vol-a"
                    dst_dir = root / "vol-b"
                    src_dir.mkdir()
                    dst_dir.mkdir()
                    source = src_dir / "staged.tmp"
                    destination = dst_dir / "report.json"
                    expected = b'{"recovered": "after-cross-volume-and-lock"}\n'
                    source.write_bytes(expected)
                    _write_json(destination, {"prior": "old"})

                    real_replace = HELPER.os.replace
                    dest_attempts = 0
                    sleeps: list[float] = []

                    def cross_volume_then_transient(src, dst):
                        nonlocal dest_attempts
                        src_path = pathlib.Path(src)
                        dst_path = pathlib.Path(dst)
                        if src_path.parent.resolve() != dst_path.parent.resolve():
                            raise cross_device_exc
                        dest_attempts += 1
                        if dest_attempts == 1:
                            raise PermissionError(errno.EACCES, "antivirus scan hold")
                        if dest_attempts == 2:
                            raise self._make_winerror_oserror(32, "ERROR_SHARING_VIOLATION")
                        real_replace(src_path, dst_path)

                    with unittest.mock.patch.object(
                        HELPER.os, "replace", side_effect=cross_volume_then_transient
                    ):
                        HELPER._replace_file_with_retry(source, destination, sleep=sleeps.append)

                    self.assertEqual(3, dest_attempts)
                    self.assertEqual([0.05, 0.1], sleeps)
                    self.assertEqual(expected, destination.read_bytes())
                    self.assertEqual([], list(src_dir.iterdir()))
                    self.assertEqual([destination], list(dst_dir.iterdir()))

    def test_replace_file_with_retry_unresolvable_exdev_fails_closed_without_recursion_or_corruption(
        self,
    ) -> None:
        cases = (
            ("EXDEV", OSError(errno.EXDEV, "invalid cross-device link")),
            ("winerror-17", self._make_winerror_oserror(17, "ERROR_NOT_SAME_DEVICE")),
        )
        for label, cross_device_exc in cases:
            with self.subTest(case=f"same-parent-{label}"):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    source = root / "staged.tmp"
                    destination = root / "report.json"
                    source.write_bytes(b'{"new": true}\n')
                    _write_json(destination, {"prior": "immutable"})
                    original = destination.read_bytes()
                    sleeps: list[float] = []

                    with unittest.mock.patch.object(
                        HELPER.os, "replace", side_effect=cross_device_exc
                    ) as mock_replace:
                        with self.assertRaises(type(cross_device_exc)) as caught:
                            HELPER._replace_file_with_retry(source, destination, sleep=sleeps.append)

                    self.assertIs(cross_device_exc, caught.exception)
                    self.assertEqual(1, mock_replace.call_count)
                    self.assertEqual([], sleeps)
                    self.assertEqual(original, destination.read_bytes())
                    self.assertEqual(sorted([source, destination]), sorted(root.iterdir()))

            with self.subTest(case=f"bind-mount-still-exdev-after-restage-{label}"):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    src_dir = root / "vol-a"
                    dst_dir = root / "vol-b"
                    src_dir.mkdir()
                    dst_dir.mkdir()
                    source = src_dir / "staged.tmp"
                    destination = dst_dir / "report.json"
                    source.write_bytes(b'{"new": true}\n')
                    _write_json(destination, {"prior": "immutable"})
                    original = destination.read_bytes()
                    sleeps: list[float] = []

                    with unittest.mock.patch.object(
                        HELPER.os, "replace", side_effect=cross_device_exc
                    ) as mock_replace:
                        with self.assertRaises(type(cross_device_exc)) as caught:
                            HELPER._replace_file_with_retry(source, destination, sleep=sleeps.append)

                    self.assertIs(cross_device_exc, caught.exception)
                    self.assertEqual(2, mock_replace.call_count)
                    self.assertEqual([], sleeps)
                    self.assertEqual(original, destination.read_bytes())
                    self.assertEqual([source], list(src_dir.iterdir()))
                    self.assertEqual([destination], list(dst_dir.iterdir()))

            with self.subTest(case=f"fallback-disabled-{label}"):
                with tempfile.TemporaryDirectory() as temporary:
                    root = pathlib.Path(temporary)
                    src_dir = root / "vol-a"
                    dst_dir = root / "vol-b"
                    src_dir.mkdir()
                    dst_dir.mkdir()
                    source = src_dir / "staged.tmp"
                    destination = dst_dir / "report.json"
                    source.write_bytes(b'{"new": true}\n')
                    _write_json(destination, {"prior": "immutable"})
                    original = destination.read_bytes()
                    sleeps: list[float] = []

                    with unittest.mock.patch.object(
                        HELPER.os, "replace", side_effect=cross_device_exc
                    ) as mock_replace:
                        with self.assertRaises(type(cross_device_exc)) as caught:
                            HELPER._replace_file_with_retry(
                                source,
                                destination,
                                sleep=sleeps.append,
                                allow_cross_device_fallback=False,
                            )

                    self.assertIs(cross_device_exc, caught.exception)
                    self.assertEqual(1, mock_replace.call_count)
                    self.assertEqual([], sleeps)
                    self.assertEqual(original, destination.read_bytes())
                    self.assertEqual([source], list(src_dir.iterdir()))
                    self.assertEqual([destination], list(dst_dir.iterdir()))

        with self.subTest(case="copy-enospc-cleans-restaged-temp-file"):
            with tempfile.TemporaryDirectory() as temporary:
                root = pathlib.Path(temporary)
                src_dir = root / "vol-a"
                dst_dir = root / "vol-b"
                src_dir.mkdir()
                dst_dir.mkdir()
                source = src_dir / "staged.tmp"
                destination = dst_dir / "report.json"
                source.write_bytes(b'{"new": true}\n')
                _write_json(destination, {"prior": "immutable"})
                original = destination.read_bytes()
                sleeps: list[float] = []
                enospc = OSError(errno.ENOSPC, "no space left on destination volume")

                with (
                    unittest.mock.patch.object(
                        HELPER.os, "replace", side_effect=OSError(errno.EXDEV, "cross-device")
                    ),
                    unittest.mock.patch.object(HELPER.shutil, "copyfileobj", side_effect=enospc),
                ):
                    with self.assertRaises(OSError) as caught:
                        HELPER._replace_file_with_retry(source, destination, sleep=sleeps.append)

                self.assertIs(enospc, caught.exception)
                self.assertEqual([], sleeps)
                self.assertEqual(original, destination.read_bytes())
                self.assertEqual([source], list(src_dir.iterdir()))
                self.assertEqual([destination], list(dst_dir.iterdir()))

    @unittest.skipUnless(hasattr(os, "symlink"), "requires symlink support")
    def test_cross_volume_restage_and_write_json_symlink_safety(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            outside_dir = root / "outside"
            src_dir = root / "vol-a"
            dst_dir = root / "vol-b"
            outside_dir.mkdir()
            src_dir.mkdir()
            dst_dir.mkdir()

            protected = outside_dir / "protected.json"
            protected_bytes = b'{"secret": "must-not-change"}\n'
            protected.write_bytes(protected_bytes)

            # 1. Cross-volume restage replaces a symlink at destination without modifying its target.
            dst_symlink = dst_dir / "report.json"
            try:
                dst_symlink.symlink_to(protected)
            except OSError as exc:
                self.skipTest(f"symlink creation unavailable: {exc}")

            source = src_dir / "staged.tmp"
            replacement_bytes = b'{"replaced": true}\n'
            source.write_bytes(replacement_bytes)
            real_replace = HELPER.os.replace
            sleeps: list[float] = []

            def cross_volume_replace(src, dst):
                src_path = pathlib.Path(src)
                dst_path = pathlib.Path(dst)
                if src_path.parent.resolve() != dst_path.parent.resolve():
                    raise OSError(errno.EXDEV, "cross-device")
                real_replace(src_path, dst_path)

            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=cross_volume_replace):
                HELPER._replace_file_with_retry(source, dst_symlink, sleep=sleeps.append)

            self.assertEqual([], sleeps)
            self.assertEqual(protected_bytes, protected.read_bytes())
            self.assertFalse(dst_symlink.is_symlink())
            self.assertEqual(replacement_bytes, dst_symlink.read_bytes())
            self.assertEqual([], list(src_dir.iterdir()))
            self.assertEqual([dst_symlink], list(dst_dir.iterdir()))
            self.assertEqual([protected], list(outside_dir.iterdir()))

            # 2. Cross-volume restage refuses to dereference a symlink source.
            src_symlink = src_dir / "link.tmp"
            src_symlink.symlink_to(protected)
            exdev = OSError(errno.EXDEV, "cross-device")
            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=exdev) as mock_replace:
                with self.assertRaises(OSError) as caught:
                    HELPER._replace_file_with_retry(src_symlink, dst_symlink, sleep=sleeps.append)
            self.assertIs(exdev, caught.exception)
            self.assertEqual(1, mock_replace.call_count)
            self.assertEqual(replacement_bytes, dst_symlink.read_bytes())
            self.assertEqual([dst_symlink], list(dst_dir.iterdir()))
            src_symlink.unlink()

            # 3. write_json through a symlinked parent stages on the resolved parent directory
            #    while keeping the exact target path (for both replace_existing=True and False).
            real_target_dir = root / "real-target"
            real_target_dir.mkdir()
            linked_parent = root / "linked-parent"
            linked_parent.symlink_to(real_target_dir, target_is_directory=True)
            linked_output = linked_parent / "report.json"

            seen_replace: list[tuple[pathlib.Path, pathlib.Path]] = []

            def spy_replace(src, dst):
                seen_replace.append((pathlib.Path(src), pathlib.Path(dst)))
                real_replace(src, dst)

            with unittest.mock.patch.object(HELPER.os, "replace", side_effect=spy_replace):
                HELPER.write_json(linked_output, {"via": "symlink-parent"})

            self.assertEqual(1, len(seen_replace))
            self.assertEqual(real_target_dir.resolve(), seen_replace[0][0].parent)
            self.assertEqual(linked_output, seen_replace[0][1])
            self.assertEqual(
                {"via": "symlink-parent"},
                json.loads((real_target_dir / "report.json").read_text(encoding="utf-8")),
            )
            self.assertEqual([real_target_dir / "report.json"], list(real_target_dir.iterdir()))

            # replace_existing=False refuses to overwrite existing file through symlinked parent.
            prior_bytes = (real_target_dir / "report.json").read_bytes()
            with self.assertRaises(FileExistsError):
                HELPER.write_json(linked_output, {"via": "should-fail"}, replace_existing=False)
            self.assertEqual(prior_bytes, (real_target_dir / "report.json").read_bytes())
            self.assertEqual([real_target_dir / "report.json"], list(real_target_dir.iterdir()))

            # replace_existing=False stages on resolved parent for os.link on fresh file.
            linked_fresh = linked_parent / "fresh.json"
            real_link = HELPER.os.link
            seen_link: list[tuple[pathlib.Path, pathlib.Path]] = []

            def spy_link(src, dst):
                seen_link.append((pathlib.Path(src), pathlib.Path(dst)))
                real_link(src, dst)

            with unittest.mock.patch.object(HELPER.os, "link", side_effect=spy_link):
                HELPER.write_json(linked_fresh, {"created": "via-link"}, replace_existing=False)

            self.assertEqual(1, len(seen_link))
            self.assertEqual(real_target_dir.resolve(), seen_link[0][0].parent)
            self.assertEqual(linked_fresh, seen_link[0][1])
            self.assertEqual(
                {"created": "via-link"},
                json.loads((real_target_dir / "fresh.json").read_text(encoding="utf-8")),
            )
            self.assertEqual(
                sorted([real_target_dir / "report.json", real_target_dir / "fresh.json"]),
                sorted(real_target_dir.iterdir()),
            )

            # replace_existing=False refuses to follow or overwrite a symlink at destination
            # (both live and dangling symlinks).
            target_symlink = linked_parent / "existing-link.json"
            (real_target_dir / "existing-link.json").symlink_to(protected)
            with self.assertRaises(FileExistsError):
                HELPER.write_json(target_symlink, {"via": "symlink-reject"}, replace_existing=False)
            self.assertEqual(protected_bytes, protected.read_bytes())
            self.assertTrue((real_target_dir / "existing-link.json").is_symlink())

            dangling_symlink = linked_parent / "dangling-link.json"
            (real_target_dir / "dangling-link.json").symlink_to(outside_dir / "does-not-exist.json")
            with self.assertRaises(FileExistsError):
                HELPER.write_json(dangling_symlink, {"via": "dangling-reject"}, replace_existing=False)
            self.assertTrue((real_target_dir / "dangling-link.json").is_symlink())
            self.assertFalse((outside_dir / "does-not-exist.json").exists())

            # replace_existing=True replaces a symlink at destination without modifying its target.
            HELPER.write_json(target_symlink, {"via": "replace-symlink"})
            self.assertEqual(protected_bytes, protected.read_bytes())
            self.assertFalse((real_target_dir / "existing-link.json").is_symlink())
            self.assertEqual(
                {"via": "replace-symlink"},
                json.loads((real_target_dir / "existing-link.json").read_text(encoding="utf-8")),
            )
            self.assertEqual(
                sorted([
                    real_target_dir / "dangling-link.json",
                    real_target_dir / "existing-link.json",
                    real_target_dir / "fresh.json",
                    real_target_dir / "report.json",
                ]),
                sorted(real_target_dir.iterdir()),
            )


class BuildsExecutionInventoryExclusionTests(unittest.TestCase):
    """Release prepare-candidate checks Builds out under `.hexalith/builds-execution`."""

    def test_hexalith_builds_checkout_packable_tools_are_not_unexpected(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            project = (
                root
                / ".hexalith"
                / "builds-execution"
                / "src"
                / "libraries"
                / "Hexalith.Builds.Evidence.Cli"
                / "Hexalith.Builds.Evidence.Cli.csproj"
            )
            project.parent.mkdir(parents=True)
            project.write_text(
                "<Project Sdk=\"Microsoft.NET.Sdk\">\n"
                "  <PropertyGroup>\n"
                "    <IsPackable>true</IsPackable>\n"
                "    <PackageId>Hexalith.Builds.Evidence.Cli</PackageId>\n"
                "  </PropertyGroup>\n"
                "</Project>\n",
                encoding="utf-8",
            )
            unexpected = HELPER.discover_unexpected_packable_outside_src(root)
            self.assertEqual([], unexpected)

    def test_inventory_ignores_properties_nested_inside_msbuild_control_flow(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            project = root / "extras" / "Rogue.csproj"
            project.parent.mkdir()
            project.write_text(
                """<Project Sdk="Microsoft.NET.Sdk">
  <Choose>
    <When Condition="'$(Configuration)' == 'Debug'">
      <PropertyGroup><IsPackable>false</IsPackable><PackageId>Debug.Id</PackageId></PropertyGroup>
    </When>
    <Otherwise>
      <PropertyGroup><IsPackable>false</IsPackable><PackageId>Other.Id</PackageId></PropertyGroup>
    </Otherwise>
  </Choose>
  <Target Name="Override">
    <PropertyGroup><IsPackable>false</IsPackable><PackageId>Target.Id</PackageId></PropertyGroup>
  </Target>
  <PropertyGroup Condition="'$(Configuration)' == 'Debug'">
    <IsPackable>false</IsPackable><PackageId>Conditional.Group.Id</PackageId>
  </PropertyGroup>
  <PropertyGroup>
    <IsPackable Condition="'$(Configuration)' == 'Debug'">false</IsPackable>
    <PackageId Condition="'$(Configuration)' == 'Debug'">Conditional.Property.Id</PackageId>
    <PackageId>Release.Id</PackageId>
  </PropertyGroup>
</Project>""",
                encoding="utf-8",
            )
            self.assertEqual([project.resolve()], HELPER.discover_unexpected_packable_outside_src(root))
            self.assertEqual("Release.Id", HELPER.package_id(project))

    def test_sibling_packable_outside_src_still_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            project = root / "extras" / "Rogue.csproj"
            project.parent.mkdir(parents=True)
            project.write_text(
                "<Project Sdk=\"Microsoft.NET.Sdk\">\n"
                "  <PropertyGroup>\n"
                "    <IsPackable>true</IsPackable>\n"
                "    <PackageId>Rogue</PackageId>\n"
                "  </PropertyGroup>\n"
                "</Project>\n",
                encoding="utf-8",
            )
            unexpected = HELPER.discover_unexpected_packable_outside_src(root)
            self.assertEqual([project.resolve()], [path.resolve() for path in unexpected])

    def test_inventory_checks_packability_of_engineering_projects(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            checkout_tool = pathlib.Path("eng/analyzer-identifier-inventory/AnalyzerIdentifierInventory.csproj")
            tool = root / checkout_tool
            tool.parent.mkdir(parents=True)
            tool.write_bytes((REPOSITORY_ROOT / checkout_tool).read_bytes())
            expected = root / "eng/release-package-inventory.json"
            _write_json(expected, {"packages": []})
            output = root / "inventory.json"
            args = argparse.Namespace(root=root, expected=expected, output=output)

            self.assertEqual(0, HELPER.inventory(args))
            report = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual("valid", report["status"])
            self.assertEqual([], report["diagnostics"])
            self.assertEqual([], report["rows"])

            (root / "eng/Explicit.csproj").write_text(
                '<Project Sdk="Microsoft.NET.Sdk">'
                '<PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>', encoding="utf-8",
            )
            (root / "eng/experimental").mkdir()
            (root / "eng/experimental/Default.csproj").write_text(
                '<Project Sdk="Microsoft.NET.Sdk" />', encoding="utf-8",
            )

            self.assertEqual(1, HELPER.inventory(args))
            report = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual("invalid", report["status"])
            self.assertEqual([], report["rows"])
            diagnostic = ": packable project outside src/ is not allowed by AC4 inventory contract"
            self.assertEqual([
                "eng/Explicit.csproj" + diagnostic,
                "eng/experimental/Default.csproj" + diagnostic,
            ], report["diagnostics"])


class BoundedEvidencePathsTests(unittest.TestCase):
    def test_checksum_guard_preserves_supported_paths_and_rejects_noncanonical_spelling(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary).resolve()
            sidecar = root / "release-evidence/checksums.json"
            self.assertEqual([], HELPER._release_checksum_path_diagnostics(root, legacy_signed=True))
            allowed = [
                "nupkgs/Fixture.Package.1.0.0.nupkg",
                "nupkgs/Fixture.Package.1.0.0.snupkg",
                "release-evidence/sbom.json",
                "release-evidence/test-results.json",
                "release-evidence/package-inventory.json",
                "release-evidence/dependency-release-source.json",
                "release-evidence/consumer-validation.json",
                "release-evidence/benchmark-summary.json",
                "release-evidence/attestation-unavailable.md",
                "release-evidence/sbom/Fixture.Project/net11.0/bom.json",
            ]
            _write_json(sidecar, {"files": [{"path": path, "sha256": "a" * 64} for path in allowed]})
            self.assertEqual([], HELPER._release_checksum_path_diagnostics(root, legacy_signed=False))
            _write_json(sidecar, {"files": [{"path": "nupkgs-signed/Fixture.nupkg", "sha256": "a" * 64}]})
            self.assertEqual([], HELPER._release_checksum_path_diagnostics(root, legacy_signed=True))
            self.assertEqual(
                ["checksum row 1 must use a normalized release asset path"],
                HELPER._release_checksum_path_diagnostics(root, legacy_signed=False),
            )
            for path in ("", 23, "nupkgs//Fixture.nupkg", "release-evidence/./sbom.json", "release-evidence/not-an-asset.bin"):
                with self.subTest(path=path):
                    _write_json(sidecar, {"files": [{"path": path, "sha256": "a" * 64}]})
                    self.assertEqual(
                        ["checksum row 1 must use a normalized release asset path"],
                        HELPER._release_checksum_path_diagnostics(root, legacy_signed=False),
                    )

    def test_checksum_guard_rejects_redirects_at_each_path_component(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary).resolve()
            sidecar = root / "release-evidence/checksums.json"
            relative = "release-evidence/sbom/Fixture/bom.json"
            _write_json(sidecar, {"files": [{"path": relative, "sha256": "a" * 64}]})
            _write_json(root / relative, {})
            for target in (sidecar, sidecar.parent, root / "release-evidence/sbom/Fixture", root / relative):
                with (
                    self.subTest(target=target),
                    unittest.mock.patch.object(HELPER, "_is_reparse_point", side_effect=lambda path: path == target),
                ):
                    diagnostics = HELPER._release_checksum_path_diagnostics(root, legacy_signed=False)
                    self.assertEqual(1, len(diagnostics))
                    self.assertIn("link", diagnostics[0])

    def test_checksum_guard_reports_invalid_json_without_echoing_input(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary).resolve()
            sidecar = root / "release-evidence/checksums.json"
            sidecar.parent.mkdir()
            sidecar.write_text('{"files": [], "files": ["not evidence"]}', encoding="utf-8")
            self.assertEqual(
                ["release checksum evidence could not be read as bounded UTF-8 JSON with confined paths"],
                HELPER._release_checksum_path_diagnostics(root, legacy_signed=False),
            )

    @staticmethod
    def _release_check_inputs(root: pathlib.Path, selected_path: str) -> tuple[argparse.Namespace, dict]:
        evidence = root / "release-evidence"
        evidence.mkdir(exist_ok=True)
        for filename in ("package-inventory.json", "release-verification.json"):
            (evidence / filename).write_text('{"status":"valid"}', encoding="utf-8")
        manifest = {"attestation_bundle": {"path": selected_path, "sha256": "a" * 64}}
        return argparse.Namespace(
            evidence_root=str(evidence),
            root=str(root),
            test_status="valid",
            inventory_status="missing",
            paths_status="missing",
            redaction_status="missing",
            helper_state="missing",
            raw_evidence="",
            sbom_status="missing",
            checksums_status="missing",
            release_definition_drift=False,
            post_seal_artifact_mutation=False,
            test_count=1,
            trx_present=True,
            concurrent_same_version=False,
            dry_run_side_effect_attempt=False,
            recursive_submodule_command=False,
            semantic_release_state="ready",
        ), manifest

    def test_scanner_reads_only_the_documented_root_relative_evidence(self) -> None:
        files = {
            "release-readiness.json": "root readiness",
            "attestation-unavailable.md": "root fallback note",
            "sbom.json": "top-level SBOM",
            "attestations/bundle.json": "direct attestation",
            "sbom/bom.json": "direct SBOM",
            "sbom/project/framework/bom.json": "nested SBOM",
            "attestations/tooling/bundle.json": None,
            "attestations/tooling/deeper/bundle.json": None,
            "attestations/bundle.json.backup": None,
            "attestations/bundle.JSON": None,
            "sbom.json.backup": None,
            "SBOM.JSON": None,
            "sbom/project/bom.txt": None,
            "other/attestations/bundle.json": None,
            "other/sbom.json": None,
            "other/sbom/bom.json": None,
            "other/release-readiness.json": None,
            "other/attestation-unavailable.md": None,
        }
        with tempfile.TemporaryDirectory() as tmp:
            evidence_root = pathlib.Path(tmp)
            for relative_path, text in files.items():
                file = evidence_root / relative_path
                file.parent.mkdir(parents=True, exist_ok=True)
                file.write_text(text if text is not None else relative_path, encoding="utf-8")

            scanned, diagnostics = HELPER.read_bounded_evidence(evidence_root)

        self.assertEqual([], diagnostics)
        self.assertCountEqual([text for text in files.values() if text is not None], scanned.splitlines())


    def test_nested_attestation_selection_compares_exact_windows_path_parts(self) -> None:
        selected = pathlib.PureWindowsPath("attestations/nested/Selected.json")
        differently_cased = pathlib.PureWindowsPath("attestations/nested/selected.json")
        self.assertEqual(selected, differently_cased)
        self.assertTrue(HELPER._is_user_facing_evidence_file(selected, selected))
        self.assertFalse(HELPER._is_user_facing_evidence_file(differently_cased, selected))

    def test_release_checks_still_scan_the_exact_selected_nested_attestation(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            evidence = root / "release-evidence"
            bundles = evidence / "attestations" / "nested"
            bundles.mkdir(parents=True)
            bundle = bundles / "selected.json"
            bundle.write_text("explicitly selected attestation", encoding="utf-8")
            (bundles / "tool-output.json").write_text("unrelated tooling output", encoding="utf-8")
            args, manifest = self._release_check_inputs(root, bundle.relative_to(root).as_posix())
            with unittest.mock.patch.object(HELPER, "contains_dangerous_evidence", return_value=False) as redaction:
                checks, _ = HELPER.derive_release_checks(args, manifest, {})

        self.assertEqual("success", checks["helper_state"])
        redaction.assert_called_once()
        readiness_text = '{"status":"valid"}'
        self.assertCountEqual([readiness_text, readiness_text, "explicitly selected attestation"],
                              redaction.call_args.args[0].splitlines())

    def test_preparation_and_classification_reject_an_out_of_layout_bundle(self) -> None:
        for selected in ("release-evidence/other/bundle.json", "release-evidence/attestations/bundle.txt",
                         "release-evidence-but-not/attestations/bundle.json"):
            with self.subTest(selected=selected), tempfile.TemporaryDirectory() as tmp:
                root = pathlib.Path(tmp)
                bundle = root / selected
                bundle.parent.mkdir(parents=True)
                bundle.write_text('{"fixture":"attestation"}', encoding="utf-8")
                with self.assertRaisesRegex(ValueError, "under release-evidence/attestations"):
                    HELPER._prepare_attestation_bundle(root, selected)

                args, manifest = self._release_check_inputs(root, selected)
                checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

                self.assertEqual("partial", checks["helper_state"])
                self.assertTrue(any("selected attestation bundle must have a valid digest" in item for item in diagnostics), diagnostics)

    def test_release_checks_fail_if_the_selected_bundle_is_missing(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            args, manifest = self._release_check_inputs(pathlib.Path(tmp), "release-evidence/attestations/nested/missing.json")
            with self.assertRaisesRegex(ValueError, "bundle evidence is missing"):
                HELPER._prepare_attestation_bundle(pathlib.Path(tmp), manifest["attestation_bundle"]["path"])

            checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

            self.assertEqual("partial", checks["helper_state"])
            self.assertIn("selected attestation bundle is missing, empty, or could not be read by the redaction scan", diagnostics)

    def test_release_checks_fail_if_the_selected_bundle_cannot_be_read(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            selected = "release-evidence/attestations/nested/unreadable.json"
            bundle = root / selected
            bundle.parent.mkdir(parents=True)
            bundle.write_text('{"fixture":"attestation"}', encoding="utf-8")
            args, manifest = self._release_check_inputs(root, selected)
            original_read = pathlib.Path.read_text

            def read_text(path: pathlib.Path, *args, **kwargs):
                if path == bundle:
                    raise PermissionError("fixture access denied")
                return original_read(path, *args, **kwargs)

            with unittest.mock.patch.object(pathlib.Path, "read_text", autospec=True, side_effect=read_text):
                checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

            self.assertEqual("partial", checks["helper_state"])
            self.assertIn("selected attestation bundle is missing, empty, or could not be read by the redaction scan", diagnostics)
            self.assertTrue(any("unreadable.json: unable to read evidence file" in item for item in diagnostics), diagnostics)

    def test_preparation_and_classification_reject_linked_bundles(self) -> None:
        for linked_directory in (False, True):
            with self.subTest(linked_directory=linked_directory), tempfile.TemporaryDirectory() as tmp:
                root = pathlib.Path(tmp)
                selected = "release-evidence/attestations/linked/bundle.json"
                args, manifest = self._release_check_inputs(root, selected)
                real = root / "release-evidence/attestations/real/bundle.json"
                real.parent.mkdir(parents=True)
                real.write_text('{"fixture":"attestation"}', encoding="utf-8")
                link = root / selected
                try:
                    if linked_directory:
                        link.parent.symlink_to(real.parent, target_is_directory=True)
                    else:
                        link.parent.mkdir()
                        link.symlink_to(real)
                except (NotImplementedError, OSError) as exc:
                    self.skipTest(f"cannot create fixture symlink on this system: {exc}")
                with self.assertRaisesRegex(ValueError, "must not use a symlink or junction"):
                    HELPER._prepare_attestation_bundle(root, selected)

                checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

                self.assertEqual("partial", checks["helper_state"])
                self.assertIn("selected attestation bundle is missing, empty, or could not be read by the redaction scan", diagnostics)
                self.assertTrue(any("skipped symlinked or junction evidence" in item for item in diagnostics), diagnostics)

    def test_release_checks_reject_a_linked_evidence_root(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            selected = "actual-evidence/attestations/bundle.json"
            args, manifest = self._release_check_inputs(root, selected)
            evidence = pathlib.Path(args.evidence_root)
            actual = evidence.rename(root / "actual-evidence")
            bundle = root / selected
            bundle.parent.mkdir()
            bundle.write_text('{"fixture":"attestation"}', encoding="utf-8")
            try:
                evidence.symlink_to(actual, target_is_directory=True)
            except (NotImplementedError, OSError) as exc:
                self.skipTest(f"cannot create fixture symlink on this system: {exc}")
            with self.assertRaisesRegex(ValueError, "must not use a symlink or junction"):
                HELPER._prepare_attestation_bundle(root, "release-evidence/attestations/bundle.json")

            with unittest.mock.patch.object(HELPER, "evidence_status_file") as evidence_status:
                checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

            self.assertEqual("partial", checks["helper_state"])
            self.assertIn("skipped symlinked or junction evidence root", diagnostics)
            evidence_status.assert_not_called()

    def test_selected_bundle_cannot_use_an_alternative_evidence_root(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            selected = "other-evidence/attestations/bundle.json"
            args, manifest = self._release_check_inputs(root, selected)
            evidence = pathlib.Path(args.evidence_root).rename(root / "other-evidence")
            args.evidence_root = str(evidence)
            bundle = root / selected
            bundle.parent.mkdir()
            bundle.write_text('{"fixture":"attestation"}', encoding="utf-8")

            checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

            self.assertEqual("partial", checks["helper_state"])
            self.assertIn("selected attestation bundle requires --evidence-root to be the release-evidence directory under --root", diagnostics)

    def test_preparation_does_not_normalize_noncanonical_components_or_choose_casing_aliases(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            bundle = root / "release-evidence/attestations/Nested/Selected.json"
            bundle.parent.mkdir(parents=True)
            bundle.write_bytes(b'{"fixture":"attestation"}')
            for rejected in ("./release-evidence/attestations/Nested/Selected.json",
                             "release-evidence/attestations//Nested/Selected.json",
                             "release-evidence/attestations/Nested/./Selected.json",
                             "release-evidence/attestations/nested/Selected.json",
                             "release-evidence/attestations/Nested/selected.json"):
                with self.subTest(path=rejected), self.assertRaisesRegex(ValueError, "normalized|exact spelling"):
                    HELPER._prepare_attestation_bundle(root, rejected)
            self.assertEqual(bundle.relative_to(root).as_posix(),
                             HELPER._prepare_attestation_bundle(root, bundle.relative_to(root).as_posix())["path"])

    def test_release_checks_reject_a_selection_without_an_evidence_root(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            args, manifest = self._release_check_inputs(pathlib.Path(tmp), "release-evidence/attestations/bundle.json")
            args.evidence_root = ""
            args.helper_state = "success"

            checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

            self.assertEqual("partial", checks["helper_state"])
            self.assertIn("selected attestation bundle cannot be scanned without --evidence-root", diagnostics)

    def test_a_bundle_over_the_redaction_cap_is_not_prepared_or_scanned(self) -> None:
        with tempfile.TemporaryDirectory() as tmp, unittest.mock.patch.object(HELPER, "_EVIDENCE_MAX_BYTES", 128):
            root = pathlib.Path(tmp)
            selected = "release-evidence/attestations/bundle.json"
            args, manifest = self._release_check_inputs(root, selected)
            bundle = root / selected
            bundle.parent.mkdir()
            bundle.write_bytes(b" " * 129)
            with self.assertRaisesRegex(ValueError, "evidence exceeds the redaction scan's 128-byte limit"):
                HELPER._prepare_attestation_bundle(root, selected)

            checks, diagnostics = HELPER.derive_release_checks(args, manifest, {})

            self.assertEqual("partial", checks["helper_state"])
            self.assertTrue(any("skipped oversized evidence file" in item for item in diagnostics), diagnostics)


class TestCountCrossCheckTests(unittest.TestCase):
    """DW-1536 (CR-12-4-Def77): defense-in-depth cross-checking of manifest/test_payload/checks test_count."""

    @staticmethod
    def _base_evidence_with_manifest_test_count(
        manifest_test_count: object,
        *,
        checks_test_count: object = 42,
    ) -> dict[str, object]:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        evidence = copy.deepcopy(json.loads(fixtures.read_text(encoding="utf-8"))["base_evidence"])
        evidence["checks"]["test_count"] = checks_test_count
        manifest = evidence["manifest"]
        manifest["test_count"] = manifest_test_count
        canonical = json.dumps(
            {k: v for k, v in manifest.items() if k != "seal"},
            sort_keys=True,
            separators=(",", ":"),
        )
        manifest["seal"] = {
            **manifest.get("seal", {}),
            "algorithm": "sha256",
            "hash": HELPER.sha256_text(canonical),
        }
        return evidence

    @staticmethod
    def _derive_args(root: pathlib.Path, *, test_count: object = 0) -> argparse.Namespace:
        return argparse.Namespace(
            evidence_root="",
            root=str(root),
            test_status="valid",
            inventory_status="valid",
            paths_status="normalized",
            redaction_status="passed",
            helper_state="success",
            raw_evidence="",
            sbom_status="present",
            checksums_status="valid",
            release_definition_drift=False,
            post_seal_artifact_mutation=False,
            test_count=test_count,
            trx_present=True,
            concurrent_same_version=False,
            dry_run_side_effect_attempt=False,
            recursive_submodule_command=False,
            semantic_release_state="matches",
        )

    def test_derive_release_checks_blocks_manifest_vs_test_payload_mismatch(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            args = self._derive_args(root, test_count=0)
            manifest = {"test_count": 42}

            checks, diagnostics = HELPER.derive_release_checks(
                args,
                manifest,
                {"status": "valid", "test_count": 17, "trx_present": True},
            )
            self.assertEqual(17, checks["test_count"])
            self.assertIn(
                "manifest.test_count (42) does not match test_payload.test_count (17)",
                diagnostics,
            )

            matching_checks, matching_diagnostics = HELPER.derive_release_checks(
                args,
                manifest,
                {"status": "valid", "test_count": 42, "trx_present": True},
            )
            self.assertEqual(42, matching_checks["test_count"])
            self.assertFalse(
                any("test_count" in item for item in matching_diagnostics),
                matching_diagnostics,
            )

    def test_derive_release_checks_blocks_malformed_and_boolean_test_counts(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            args = self._derive_args(root, test_count=0)

            for bad_value, expected in (
                (True, "test_count must not be boolean; actual=True"),
                (False, "test_count must not be boolean; actual=False"),
                ("unknown", "test_count must be numeric; actual=unknown"),
                (1.5, "test_count must be an integer; actual=1.5"),
                (None, "test_count must be numeric; actual=null"),
                ([], "test_count must be numeric; actual=[]"),
            ):
                with self.subTest(source="test_payload", bad_value=bad_value):
                    checks, diagnostics = HELPER.derive_release_checks(
                        args,
                        {"test_count": 42},
                        {"status": "valid", "test_count": bad_value, "trx_present": True},
                    )
                    self.assertEqual(0, checks["test_count"])
                    self.assertIn(expected, diagnostics)

            for bad_value, expected in (
                (True, "manifest.test_count must not be boolean; actual=True"),
                (False, "manifest.test_count must not be boolean; actual=False"),
                ("bad", "manifest.test_count must be numeric; actual=bad"),
                (2.5, "manifest.test_count must be an integer; actual=2.5"),
                (None, "manifest.test_count must be numeric; actual=null"),
                (0, "manifest.test_count must be positive; actual=0"),
                (-3, "manifest.test_count must be positive; actual=-3"),
            ):
                with self.subTest(source="manifest", bad_value=bad_value):
                    _, diagnostics = HELPER.derive_release_checks(
                        args,
                        {"test_count": bad_value},
                        {"status": "valid", "test_count": 42, "trx_present": True},
                    )
                    self.assertIn(expected, diagnostics)

    def test_derive_release_checks_cross_checks_explicit_cli_test_count(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            payload = {"status": "valid", "test_count": 42, "trx_present": True}

            _, mismatch_diags = HELPER.derive_release_checks(
                self._derive_args(root, test_count=10),
                {},
                payload,
            )
            self.assertIn(
                "test_count mismatch between --test-count (10) and test_payload.test_count (42)",
                mismatch_diags,
            )

            for cli_count in (0, 42):
                with self.subTest(cli_count=cli_count):
                    checks, diags = HELPER.derive_release_checks(
                        self._derive_args(root, test_count=cli_count),
                        {},
                        payload,
                    )
                    self.assertEqual(42, checks["test_count"])
                    self.assertFalse(any("test_count" in item for item in diags), diags)

    def test_classify_release_payload_enforces_manifest_vs_checks_test_count(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            matching = self._base_evidence_with_manifest_test_count(42, checks_test_count=42)
            ready = HELPER.classify_release_payload(matching, root, verify_drift=False)
            self.assertEqual("ready", ready["classification"], ready)
            self.assertTrue(ready["publish_authorized"], ready)
            self.assertEqual([], ready["grouped_reasons"]["blocking"])

            mismatched = self._base_evidence_with_manifest_test_count(99, checks_test_count=42)
            blocked = HELPER.classify_release_payload(mismatched, root, verify_drift=False)
            self.assertEqual("blocked", blocked["classification"], blocked)
            self.assertFalse(blocked["publish_authorized"], blocked)
            self.assertIn(
                "manifest: manifest.test_count (99) does not match checks.test_count (42)",
                blocked["grouped_reasons"]["blocking"],
            )

            for bad_value, expected in (
                (True, "manifest: manifest.test_count must not be boolean; actual=True"),
                ("unknown", "manifest: manifest.test_count must be numeric; actual=unknown"),
                (3.5, "manifest: manifest.test_count must be an integer; actual=3.5"),
                (0, "manifest: manifest.test_count must be positive; actual=0"),
            ):
                with self.subTest(bad_value=bad_value):
                    malformed = self._base_evidence_with_manifest_test_count(bad_value, checks_test_count=42)
                    decision = HELPER.classify_release_payload(malformed, root, verify_drift=False)
                    self.assertEqual("blocked", decision["classification"], decision)
                    self.assertFalse(decision["publish_authorized"], decision)
                    self.assertIn(expected, decision["grouped_reasons"]["blocking"])

    def test_classify_release_cli_evidence_cross_checks_supplied_test_results(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            evidence_file = root / "evidence.json"
            results_file = root / "test-results.json"
            output_file = root / "decision.json"
            _write_json(evidence_file, self._base_evidence_with_manifest_test_count(42, checks_test_count=42))

            for payload, expected_fragment in (
                ({"status": "valid", "test_count": 7, "trx_present": True}, "does not match test_payload.test_count (7)"),
                ({"status": "valid", "test_count": True, "trx_present": True}, "test_payload.test_count must not be boolean"),
                (["not", "an", "object"], "test-results payload must be a JSON object"),
            ):
                with self.subTest(payload=payload):
                    _write_json(results_file, payload)
                    result = _run(
                        "python3",
                        str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                        "classify-release",
                        "--root", str(root),
                        "--evidence", str(evidence_file),
                        "--test-results", str(results_file),
                        "--output", str(output_file),
                        cwd=REPOSITORY_ROOT,
                    )
                    self.assertEqual(0, result.returncode, result.stderr)
                    decision = json.loads(output_file.read_text(encoding="utf-8"))
                    self.assertEqual("blocked", decision["classification"], decision)
                    self.assertFalse(decision["publish_authorized"], decision)
                    blockers = decision["grouped_reasons"]["blocking"]
                    self.assertTrue(
                        any(expected_fragment in item for item in blockers),
                        blockers,
                    )


class PartialPublishRecoveryResumeTests(unittest.TestCase):
    """DW-1477: partial -> recovered -> ready publish-resume with explicit re-affirmed approval."""

    @staticmethod
    def _base_evidence() -> dict:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        return copy.deepcopy(json.loads(fixtures.read_text(encoding="utf-8"))["base_evidence"])

    @staticmethod
    def _approved_fallback_case() -> dict:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        payload = json.loads(fixtures.read_text(encoding="utf-8"))
        base = payload["base_evidence"]
        fallback_case = next(c for c in payload["cases"] if c["name"] == "approved-fallback")
        return HELPER.deep_merge(base, fallback_case["override"])

    def test_classify_context_partial_publish_state_transitions(self) -> None:
        trusted_ctx = {
            "dry_run": False,
            "event_name": "workflow_dispatch",
            "from_fork": False,
            "partial_publish_state": "recovered",
            "ref": "refs/heads/main",
            "ref_protected": True,
            "run_attempt": 1,
        }

        unreaffirmed = HELPER.classify_context(trusted_ctx)
        self.assertEqual("rerun-review", unreaffirmed.context_class)
        self.assertFalse(unreaffirmed.recovery_resume)
        self.assertTrue(unreaffirmed.awaiting_recovery_reaffirmation)

        non_bool_truthy = HELPER.classify_context(trusted_ctx, approval_reaffirmed="true")  # type: ignore[arg-type]
        self.assertEqual("rerun-review", non_bool_truthy.context_class)
        self.assertFalse(non_bool_truthy.recovery_resume)
        self.assertTrue(non_bool_truthy.awaiting_recovery_reaffirmation)

        resumed = HELPER.classify_context(trusted_ctx, approval_reaffirmed=True)
        self.assertEqual("trusted-main-or-release", resumed.context_class)
        self.assertTrue(resumed.recovery_resume)
        self.assertFalse(resumed.awaiting_recovery_reaffirmation)

        for blocked_state in ("partial", "full"):
            with self.subTest(partial_publish_state=blocked_state):
                ctx = HELPER.classify_context(
                    {**trusted_ctx, "partial_publish_state": blocked_state},
                    approval_reaffirmed=True,
                )
                self.assertEqual("rerun-review", ctx.context_class)
                self.assertFalse(ctx.recovery_resume)
                self.assertFalse(ctx.awaiting_recovery_reaffirmation)

        rerun_attempt = HELPER.classify_context(
            {**trusted_ctx, "run_attempt": 2},
            approval_reaffirmed=True,
        )
        self.assertEqual("rerun-review", rerun_attempt.context_class)
        self.assertFalse(rerun_attempt.recovery_resume)
        self.assertFalse(rerun_attempt.awaiting_recovery_reaffirmation)

        for label, overrides, expected_class in (
            ("fork-pr", {"from_fork": True}, "fork-pr"),
            ("pull-request", {"event_name": "pull_request", "ref": "refs/pull/1/merge", "ref_protected": False}, "pr-same-repo"),
            ("local", {"event_name": "local", "ref": "local", "ref_protected": False}, "local-candidate"),
            ("dry-run", {"dry_run": True}, "local-candidate"),
            ("unprotected-branch", {"ref": "refs/heads/feature", "ref_protected": False}, "local-candidate"),
        ):
            with self.subTest(untrusted=label):
                ctx = HELPER.classify_context({**trusted_ctx, **overrides}, approval_reaffirmed=True)
                self.assertEqual(expected_class, ctx.context_class)
                self.assertFalse(ctx.recovery_resume)

    def test_recovered_without_valid_reaffirmed_approval_fails_closed(self) -> None:
        base = self._base_evidence()
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            cases = (
                ("omitted-reaffirmed", {}),
                ("false-reaffirmed", {"reaffirmed": False}),
                ("string-true-reaffirmed", {"reaffirmed": "true"}),
                ("int-one-reaffirmed", {"reaffirmed": 1}),
                ("approved-false-with-reaffirmed-true", {"approved": False, "reaffirmed": True}),
                ("string-approved-with-reaffirmed-true", {"approved": "true", "reaffirmed": True}),
                ("missing-approver-with-reaffirmed-true", {"approver": "", "reaffirmed": True}),
                ("whitespace-approver-with-reaffirmed-true", {"approver": "   ", "reaffirmed": True}),
            )
            for label, approval_override in cases:
                with self.subTest(case=label):
                    evidence = HELPER.deep_merge(
                        base,
                        {
                            "approval": approval_override,
                            "context": {"partial_publish_state": "recovered"},
                        },
                    )
                    decision = HELPER.classify_release_payload(evidence, root, verify_drift=False)
                    self.assertEqual("rerun-review", decision["context_class"], decision)
                    self.assertEqual("blocked", decision["classification"], decision)
                    self.assertIs(decision["publish_authorized"], False)
                    self.assertIn(
                        "recovered partial publish requires re-affirmed release-owner approval before publish resume",
                        decision["grouped_reasons"]["blocking"],
                    )
                    self.assertIn("re-affirmed", decision["next_owner_action"])
                    if label in ("string-true-reaffirmed", "int-one-reaffirmed"):
                        self.assertIs(decision["approval"]["reaffirmed"], False)
                        self.assertTrue(
                            any("approval.reaffirmed must be a JSON boolean" in b for b in decision["grouped_reasons"]["blocking"]),
                            decision["grouped_reasons"]["blocking"],
                        )

    def test_partial_to_recovered_to_ready_transition_succeeds_with_reaffirmed_approval(self) -> None:
        base = self._base_evidence()
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)

            # 1. partial -> rerun-review / blocked
            partial_decision = HELPER.classify_release_payload(
                HELPER.deep_merge(base, {"context": {"partial_publish_state": "partial"}}),
                root,
                verify_drift=False,
            )
            self.assertEqual("rerun-review", partial_decision["context_class"])
            self.assertEqual("blocked", partial_decision["classification"])
            self.assertIs(partial_decision["publish_authorized"], False)

            # 2. recovered without re-affirmation -> rerun-review / blocked
            recovered_unreaffirmed = HELPER.classify_release_payload(
                HELPER.deep_merge(base, {"context": {"partial_publish_state": "recovered"}}),
                root,
                verify_drift=False,
            )
            self.assertEqual("rerun-review", recovered_unreaffirmed["context_class"])
            self.assertEqual("blocked", recovered_unreaffirmed["classification"])
            self.assertIs(recovered_unreaffirmed["publish_authorized"], False)

            # 3. recovered with explicit re-affirmed approval -> trusted-main-or-release / ready
            resumed = HELPER.classify_release_payload(
                HELPER.deep_merge(
                    base,
                    {
                        "approval": {"reaffirmed": True},
                        "context": {"partial_publish_state": "recovered"},
                    },
                ),
                root,
                verify_drift=False,
            )
            self.assertEqual("trusted-main-or-release", resumed["context_class"], resumed)
            self.assertEqual("ready", resumed["classification"], resumed)
            self.assertIs(resumed["publish_authorized"], True)
            self.assertIs(resumed["approval"]["reaffirmed"], True)
            self.assertEqual([], resumed["grouped_reasons"]["blocking"])
            self.assertIn("publish-resume", resumed["next_owner_action"])
            self.assertIn("re-affirmed", resumed["next_owner_action"])

            # 4. recovered + re-affirmed + approved-unsupported fallback -> fallback-approved
            fallback_evidence = HELPER.deep_merge(
                self._approved_fallback_case(),
                {
                    "approval": {"reaffirmed": True},
                    "context": {"partial_publish_state": "recovered"},
                },
            )
            fallback_resumed = HELPER.classify_release_payload(fallback_evidence, root, verify_drift=False)
            self.assertEqual("trusted-main-or-release", fallback_resumed["context_class"], fallback_resumed)
            self.assertEqual("fallback-approved", fallback_resumed["classification"], fallback_resumed)
            self.assertIs(fallback_resumed["publish_authorized"], True)
            self.assertIn("approved fallback", fallback_resumed["next_owner_action"])
            self.assertIn("publish-resume", fallback_resumed["next_owner_action"])

    def test_recovered_with_reaffirmed_approval_cannot_bypass_release_gates(self) -> None:
        base = self._base_evidence()
        fallback_base = self._approved_fallback_case()
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            gate_failures = (
                ("zero-tests", base, {"checks": {"test_count": 0}}, "trusted-main-or-release"),
                ("missing-trx", base, {"checks": {"trx_present": False}}, "trusted-main-or-release"),
                ("definition-drift", base, {"checks": {"release_definition_drift": True}}, "trusted-main-or-release"),
                ("post-seal-mutation", base, {"checks": {"post_seal_artifact_mutation": True}}, "trusted-main-or-release"),
                ("concurrent-same-version", base, {"checks": {"concurrent_same_version": True}}, "trusted-main-or-release"),
                ("redaction-failed", base, {"checks": {"redaction_status": "failed"}}, "trusted-main-or-release"),
                ("bad-manifest-seal", base, {"manifest": {"seal": {"hash": "0" * 64}}}, "trusted-main-or-release"),
                ("expired-fallback", fallback_base, {"attestation": {"fallback": {"expires_at": "2026-05-20T00:00:00Z"}}}, "trusted-main-or-release"),
                ("drifted-fallback-digest", fallback_base, {"attestation": {"fallback": {"approved_against_fingerprints_sha256": "1" * 64}}}, "trusted-main-or-release"),
                ("rerun-attempt-2", base, {"context": {"run_attempt": 2}}, "rerun-review"),
                ("dry-run-cannot-authorize", base, {"context": {"dry_run": True}}, "local-candidate"),
            )
            for label, seed, failure_override, expected_context in gate_failures:
                with self.subTest(gate=label):
                    evidence = HELPER.deep_merge(
                        seed,
                        HELPER.deep_merge(
                            {
                                "approval": {"reaffirmed": True},
                                "context": {"partial_publish_state": "recovered"},
                            },
                            failure_override,
                        ),
                    )
                    decision = HELPER.classify_release_payload(evidence, root, verify_drift=False)
                    self.assertEqual(expected_context, decision["context_class"], decision)
                    self.assertIs(decision["publish_authorized"], False, decision)
                    if label != "dry-run-cannot-authorize":
                        self.assertEqual("blocked", decision["classification"], decision)
                        self.assertTrue(decision["grouped_reasons"]["blocking"], decision)
                        self.assertNotIn("may proceed", decision["next_owner_action"])

    def test_partial_and_full_states_fail_closed_even_with_reaffirmed_approval(self) -> None:
        base = self._base_evidence()
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            for state in ("partial", "full"):
                with self.subTest(partial_publish_state=state):
                    evidence = HELPER.deep_merge(
                        base,
                        {
                            "approval": {"reaffirmed": True},
                            "context": {"partial_publish_state": state},
                        },
                    )
                    decision = HELPER.classify_release_payload(evidence, root, verify_drift=False)
                    self.assertEqual("rerun-review", decision["context_class"], decision)
                    self.assertEqual("blocked", decision["classification"], decision)
                    self.assertIs(decision["publish_authorized"], False)
                    self.assertIn("create a fresh dispatch or new tag", decision["next_owner_action"])

    def test_classify_release_cli_supports_recovered_resume_and_rejects_invalid_flag(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            work_root = pathlib.Path(tmp)
            stage = _run(
                "python3",
                str(REPOSITORY_ROOT / "tests/ci-governance/stage_release_state.py"),
                "evidence",
                str(REPOSITORY_ROOT),
                str(work_root),
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(0, stage.returncode, stage.stderr)
            staged = json.loads((work_root / "evidence.json").read_text(encoding="utf-8"))
            evidence_dir = work_root / "release-evidence"
            manifest_path = evidence_dir / "sealed-manifest.json"
            _write_json(manifest_path, staged["manifest"])
            _write_json(evidence_dir / "package-inventory.json", {"status": "valid"})
            _write_json(evidence_dir / "release-verification.json", {"status": "valid"})
            test_results_path = evidence_dir / "test-results.json"
            _write_json(test_results_path, {"status": "valid", "test_count": 42, "trx_present": True})
            output = work_root / "readiness.json"
            common_cli = [
                "python3",
                str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                "classify-release",
                "--root", str(work_root),
                "--evidence-root", str(work_root / "release-evidence"),
                "--manifest", str(manifest_path),
                "--test-results", str(test_results_path),
                "--output", str(output),
                "--event-name", "workflow_dispatch",
                "--ref", "refs/heads/main",
                "--ref-protected", "true",
                "--dry-run", "false",
                "--concurrent-same-version", "false",
                "--semantic-release-state", "matches",
                "--owner-approved", "true",
                "--approver", "release-owner",
                "--approval-mechanism", "workflow_dispatch exact-source gate plus protected production environment approval",
                "--attestation-status", staged["attestation"]["status"],
                "--require-publishable",
            ]
            if staged["attestation"]["status"] == "approved-unsupported":
                fb = staged["attestation"]["fallback"]
                common_cli.extend([
                    "--fallback-approver", fb["approver"],
                    "--fallback-approved-at", fb["approved_at"],
                    "--fallback-expires-at", fb["expires_at"],
                    "--fallback-approved-against-fingerprints-sha256", fb["approved_against_fingerprints_sha256"],
                    "--fallback-evidence", fb["evidence"],
                    "--fallback-scope", fb["scope"],
                ])

            # Without --approval-reaffirmed: fails closed (exit 1, rerun-review)
            blocked_run = _run(*common_cli, "--partial-publish-state", "recovered", cwd=REPOSITORY_ROOT)
            self.assertEqual(1, blocked_run.returncode, blocked_run.stderr)
            blocked_decision = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual("rerun-review", blocked_decision["context_class"])
            self.assertEqual("blocked", blocked_decision["classification"])
            self.assertIs(blocked_decision["publish_authorized"], False)
            self.assertIs(blocked_decision["approval"]["reaffirmed"], False)

            # With --approval-reaffirmed true: exits 0 and authorizes publish-resume
            resumed_run = _run(
                *common_cli,
                "--partial-publish-state", "recovered",
                "--approval-reaffirmed", "true",
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(0, resumed_run.returncode, resumed_run.stderr)
            resumed_decision = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual("trusted-main-or-release", resumed_decision["context_class"])
            self.assertIn(resumed_decision["classification"], {"ready", "fallback-approved"})
            self.assertIs(resumed_decision["publish_authorized"], True)
            self.assertIs(resumed_decision["approval"]["reaffirmed"], True)
            self.assertIn("publish-resume", resumed_decision["next_owner_action"])
            self.assertEqual(HELPER.__version__, resumed_decision["helper_version"]["version"])

            # Via RELEASE_APPROVAL_REAFFIRMED=true environment variable
            env_with_reaffirm = {**os.environ, "RELEASE_APPROVAL_REAFFIRMED": "true"}
            env_run = subprocess.run(
                [*common_cli, "--partial-publish-state", "recovered"],
                cwd=REPOSITORY_ROOT,
                env=env_with_reaffirm,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(0, env_run.returncode, env_run.stderr)
            env_decision = json.loads(output.read_text(encoding="utf-8"))
            self.assertIs(env_decision["publish_authorized"], True)
            self.assertIs(env_decision["approval"]["reaffirmed"], True)

            # Partial state with --approval-reaffirmed true: still blocked (exit 1)
            partial_run = _run(
                *common_cli,
                "--partial-publish-state", "partial",
                "--approval-reaffirmed", "true",
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(1, partial_run.returncode, partial_run.stderr)
            partial_decision = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual("rerun-review", partial_decision["context_class"])
            self.assertIs(partial_decision["publish_authorized"], False)

            # Invalid CLI boolean for --approval-reaffirmed: exit 2 and fail closed
            invalid_flag = _run(
                *common_cli,
                "--partial-publish-state", "recovered",
                "--approval-reaffirmed", "yes",
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(2, invalid_flag.returncode, invalid_flag.stderr)
            self.assertIn("invalid --approval-reaffirmed", invalid_flag.stderr)
            invalid_decision = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual("blocked", invalid_decision["classification"])
            self.assertIs(invalid_decision["publish_authorized"], False)

    def test_incident_recovered_guidance_matrix_contract_and_fixtures(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            manifest = root / "manifest.json"
            incident_out = root / "incident.json"
            fixtures_out = root / "fixtures.json"
            _write_json(manifest, {"seal": {"algorithm": "sha256", "hash": "a" * 64}})

            recovered_incident = _run(
                "python3",
                str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                "partial-publish-incident",
                "--manifest", str(manifest),
                "--output", str(incident_out),
                "--phase", "package-push",
                "--classification", "recovered",
                "--tag", "v1.2.3",
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(0, recovered_incident.returncode, recovered_incident.stderr)
            incident_payload = json.loads(incident_out.read_text(encoding="utf-8"))
            self.assertEqual("recovered", incident_payload["classification"])
            self.assertIn("re-affirm", incident_payload["next_owner_action"])
            self.assertIn("resume publishing", incident_payload["next_owner_action"])

            recovery_row = next(
                row for row in HELPER.APPROVAL_MATRIX if row["action"] == "partial-publish-recovery"
            )
            self.assertIn("approval.reaffirmed", recovery_row["mechanism_inputs"])

            fixtures_run = _run(
                "python3",
                str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                "classify-fixtures",
                "--root", str(REPOSITORY_ROOT),
                "--fixtures", str(REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"),
                "--output", str(fixtures_out),
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(0, fixtures_run.returncode, fixtures_run.stderr)
            fixtures_report = json.loads(fixtures_out.read_text(encoding="utf-8"))
            self.assertEqual("valid", fixtures_report["status"], fixtures_report["diagnostics"])
            by_name = {item["name"]: item for item in fixtures_report["results"]}
            self.assertEqual("ready", by_name["partial-publish-state-recovered-reaffirmed"]["classification"])
            self.assertIs(by_name["partial-publish-state-recovered-reaffirmed"]["publish_authorized"], True)
            self.assertEqual("rerun-review", by_name["partial-publish-state-recovered"]["context_class"])
            self.assertIs(by_name["partial-publish-state-recovered"]["publish_authorized"], False)


class ContextClassSanitizationTests(unittest.TestCase):
    """Regression coverage for DW-1545 (context_class sanitization in blocking messages)."""

    @staticmethod
    def _assert_no_control_or_escape_chars(text: str) -> None:
        forbidden = [
            ch for ch in text
            if ord(ch) < 32
            or 127 <= ord(ch) <= 159
            or ch in {"\u2028", "\u2029", "\u202e"}
        ]
        if forbidden:
            raise AssertionError(f"unexpected control/escape chars {forbidden!r} in {text!r}")

    def test_sanitize_context_class_preserves_known_and_clean_slugs(self) -> None:
        for value in (
            "trusted-main-or-release",
            "local-candidate",
            "pr-same-repo",
            "fork-pr",
            "rerun-review",
            "dry-run",
            "release_candidate.v1",
        ):
            with self.subTest(value=value):
                self.assertEqual(value, HELPER.sanitize_context_class(value))

        for value in ("local-candidate", "pr-same-repo", "fork-pr", "rerun-review", "dry-run"):
            with self.subTest(blocker=value):
                self.assertEqual(
                    f"candidate evidence from {value} cannot authorize publishing",
                    HELPER.format_candidate_blocker(value),
                )

    def test_sanitize_context_class_neutralizes_control_ansi_unicode_injection_and_length(self) -> None:
        cases = (
            ("fork-pr\n::error::pwned", "fork-pr-error-pwned"),
            ("local-candidate\r\ninjected", "local-candidate-injected"),
            ("rerun\treview\x0b\x0c", "rerun-review"),
            ("fork\x00pr\x07\x08\x7f", "forkpr"),
            ("\x1b[31mfork-pr\x1b[0m", "fork-pr"),
            ("\x1b]0;spoofed title\x07rerun-review", "rerun-review"),
            ("fork-pr\u2028line2\u2029line3", "fork-pr-line2-line3"),
            ("fork-pr\u0085nel\u009bcsi", "fork-pr-nelcsi"),
            ("fork-pr\u202ereversed", "fork-prreversed"),
            ("<script>alert(1)</script>", "script-alert-1-script"),
            ("foo|bar;baz", "foo-bar-baz"),
            ("Bearer\nsupersecretvalue123", "Bearer-REDACTED"),
            ("ghp_1234567890abcdef", "REDACTED_TOKEN"),
            ("trusted-main-or-release\n", "unknown"),
            ("\x1b[31mtrusted-main-or-release\x1b[0m", "unknown"),
            ("trusted-main\x00-or-release", "unknown"),
            ("", "unknown"),
            ("   \r\n\t\x00\x1b[31m\x1b[0m\u2028\u2029", "unknown"),
            ("---...___", "unknown"),
            (None, "unknown"),
            (42, "unknown"),
            (["fork-pr"], "unknown"),
        )
        for raw, expected in cases:
            with self.subTest(raw=raw):
                sanitized = HELPER.sanitize_context_class(raw)
                self.assertEqual(expected, sanitized)
                self._assert_no_control_or_escape_chars(sanitized)
                blocker = HELPER.format_candidate_blocker(raw)
                self.assertEqual(
                    f"candidate evidence from {expected} cannot authorize publishing",
                    blocker,
                )
                self._assert_no_control_or_escape_chars(blocker)

        oversized = "a" * 500
        bounded = HELPER.sanitize_context_class(oversized)
        self.assertEqual("a" * HELPER.MAX_CONTEXT_CLASS_LEN, bounded)
        self.assertLessEqual(len(bounded), HELPER.MAX_CONTEXT_CLASS_LEN)

        boundary_sep = ("x" * (HELPER.MAX_CONTEXT_CLASS_LEN - 1)) + "-" + ("y" * 20)
        bounded_sep = HELPER.sanitize_context_class(boundary_sep)
        self.assertEqual("x" * (HELPER.MAX_CONTEXT_CLASS_LEN - 1), bounded_sep)
        self.assertFalse(bounded_sep.endswith("-"))

    def test_classify_release_payload_sanitizes_untrusted_context_class_end_to_end(self) -> None:
        fixtures = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        base = json.loads(fixtures.read_text(encoding="utf-8"))["base_evidence"]

        adversarial_contexts = (
            ("fork-pr\r\n::error::forged", "fork-pr-error-forged"),
            ("\x1b[31mcustom\x1b[0m\u2028ctx\u2029\x00", "custom-ctx"),
            ("   \t\r\n\x00", "unknown"),
            ("trusted-main-or-release\r\n", "unknown"),
            ("z" * 200, "z" * HELPER.MAX_CONTEXT_CLASS_LEN),
        )
        for raw_context_class, expected_safe in adversarial_contexts:
            with self.subTest(raw_context_class=raw_context_class):
                fake_ctx = HELPER._ReleaseContext(raw_context_class, False, ())
                with unittest.mock.patch.object(HELPER, "classify_context", return_value=fake_ctx):
                    decision = HELPER.classify_release_payload(
                        copy.deepcopy(base),
                        REPOSITORY_ROOT,
                        verify_drift=False,
                    )
                self.assertEqual("blocked", decision["classification"])
                self.assertIs(decision["publish_authorized"], False)
                self.assertIs(decision["candidate_evidence_used"], True)
                self.assertEqual(expected_safe, decision["context_class"])
                expected_blocker = f"candidate evidence from {expected_safe} cannot authorize publishing"
                self.assertIn(expected_blocker, decision["grouped_reasons"]["blocking"])
                for reason in decision["grouped_reasons"]["blocking"]:
                    self._assert_no_control_or_escape_chars(reason)
                self._assert_no_control_or_escape_chars(decision["context_class"])

    def test_external_json_evidence_and_fixtures_sanitize_control_and_escape_chars(self) -> None:
        fixtures_src = REPOSITORY_ROOT / "tests/ci-governance/fixtures/release-readiness-cases.json"
        fixtures_data = json.loads(fixtures_src.read_text(encoding="utf-8"))
        base = fixtures_data["base_evidence"]

        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = pathlib.Path(tmp)
            evidence_path = tmp_path / "untrusted-evidence.json"
            readiness_out = tmp_path / "readiness.json"
            malicious_evidence = HELPER.deep_merge(
                base,
                {
                    "context": {"dry_run": False, "from_fork": True},
                    "checks": {
                        "diagnostics": [
                            "diag\r\n::error::forged\x1b[31mred\x1b[0m\x00\u2028sep\u2029\u0085",
                        ],
                    },
                },
            )
            _write_json(evidence_path, malicious_evidence)

            run = _run(
                "python3",
                str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                "classify-release",
                "--root", str(REPOSITORY_ROOT),
                "--evidence", str(evidence_path),
                "--output", str(readiness_out),
                "--require-publishable",
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(1, run.returncode, run.stdout + run.stderr)
            decision = json.loads(readiness_out.read_text(encoding="utf-8"))
            self.assertEqual("fork-pr", decision["context_class"])
            self.assertIn(
                "candidate evidence from fork-pr cannot authorize publishing",
                decision["grouped_reasons"]["blocking"],
            )
            for reason in decision["grouped_reasons"]["blocking"]:
                self._assert_no_control_or_escape_chars(reason)
            self._assert_no_control_or_escape_chars(run.stderr.rstrip("\r\n"))

            fixture_path = tmp_path / "untrusted-fixtures.json"
            fixture_out = tmp_path / "fixtures-out.json"
            _write_json(
                fixture_path,
                {
                    "base_evidence": base,
                    "cases": [
                        {
                            "name": "bad-case\r\n\x1b[31mred\x1b[0m\u2028",
                            "override": {"context": {"from_fork": True}},
                            "expected_context_class": "trusted-main-or-release\r\n\x1b[31m::error::fake\x1b[0m\u2029\x00",
                        },
                    ],
                },
            )
            fixture_run = _run(
                "python3",
                str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                "classify-fixtures",
                "--root", str(REPOSITORY_ROOT),
                "--fixtures", str(fixture_path),
                "--output", str(fixture_out),
                cwd=REPOSITORY_ROOT,
            )
            self.assertEqual(1, fixture_run.returncode, fixture_run.stdout + fixture_run.stderr)
            fixture_report = json.loads(fixture_out.read_text(encoding="utf-8"))
            self.assertEqual("invalid", fixture_report["status"])
            self.assertTrue(fixture_report["diagnostics"])
            for diag in fixture_report["diagnostics"]:
                self._assert_no_control_or_escape_chars(diag)


class SbomEvidenceCapTests(unittest.TestCase):
    """DW-1561 (CR-12-4-D26): CycloneDX SBOM evidence caps and top-level sbom.json coverage."""

    # Measured 2026-12-12 via `dotnet CycloneDX Hexalith.FrontComposer.slnx -o <tmp> -fn sbom.json -j -dpr`
    # (CycloneDX 5.5.0, spec 1.6, 51/51 solution projects, 349 packages, 315 components).
    MEASURED_SBOM_BYTES = 436_443

    @staticmethod
    def _build_cyclonedx_sbom(target_bytes: int) -> str:
        components = [
            {
                "type": "library",
                "bom-ref": "pkg:nuget/Microsoft.AspNetCore.Authentication.JwtBearer@11.0.0",
                "name": "Microsoft.AspNetCore.Authentication.JwtBearer",
                "version": "11.0.0",
                "description": (
                    "ASP.NET Core middleware that enables an application to receive an "
                    "OpenID Connect bearer token."
                ),
                "purl": "pkg:nuget/Microsoft.AspNetCore.Authentication.JwtBearer@11.0.0",
            }
        ]
        dependencies = [
            {
                "ref": "pkg:nuget/Microsoft.AspNetCore.Authentication.JwtBearer@11.0.0",
                "dependsOn": [],
            }
        ]
        index = 0
        payload = json.dumps(
            {
                "bomFormat": "CycloneDX",
                "specVersion": "1.6",
                "version": 1,
                "components": components,
                "dependencies": dependencies,
            },
            indent=2,
        )
        while len(payload.encode("utf-8")) < target_bytes:
            remaining = target_bytes - len(payload.encode("utf-8"))
            # Each synthetic component + dependency entry serializes to ~620 bytes;
            # use a conservative divisor so the payload lands just above target_bytes.
            batch = max(1, remaining // 700)
            for _ in range(batch):
                ref = f"pkg:nuget/Fixture.Component.{index:04d}@1.0.0"
                components.append({
                    "type": "library",
                    "bom-ref": ref,
                    "name": f"Fixture.Component.{index:04d}",
                    "version": "1.0.0",
                    "description": f"Synthetic CycloneDX component {index:04d} for SBOM cap verification.",
                    "hashes": [{"alg": "SHA-512", "content": f"{index:0128x}"}],
                    "purl": ref,
                })
                dependencies.append({"ref": ref, "dependsOn": []})
                index += 1
            payload = json.dumps(
                {
                    "bomFormat": "CycloneDX",
                    "specVersion": "1.6",
                    "version": 1,
                    "components": components,
                    "dependencies": dependencies,
                },
                indent=2,
            )
        return payload

    def test_sbom_caps_provide_at_least_4x_margin_over_measured_cyclonedx_output(self) -> None:
        self.assertIn("sbom.json", HELPER.USER_FACING_EVIDENCE_FILES)
        self.assertGreaterEqual(HELPER._EVIDENCE_MAX_BYTES, 4 * self.MEASURED_SBOM_BYTES)
        self.assertGreaterEqual(HELPER.EVIDENCE_AGGREGATE_BYTES, 4 * HELPER._EVIDENCE_MAX_BYTES)
        self.assertEqual(2 * 1024 * 1024, HELPER._EVIDENCE_MAX_BYTES)
        self.assertEqual(16 * 1024 * 1024, HELPER.EVIDENCE_AGGREGATE_BYTES)

    def test_measured_shape_and_4x_margin_sbom_scan_cleanly_at_top_level_and_nested_paths(self) -> None:
        measured_sbom = self._build_cyclonedx_sbom(self.MEASURED_SBOM_BYTES)
        four_x_sbom = self._build_cyclonedx_sbom(4 * self.MEASURED_SBOM_BYTES)
        self.assertGreaterEqual(len(measured_sbom.encode("utf-8")), self.MEASURED_SBOM_BYTES)
        self.assertGreaterEqual(len(four_x_sbom.encode("utf-8")), 4 * self.MEASURED_SBOM_BYTES)
        self.assertLessEqual(len(four_x_sbom.encode("utf-8")), HELPER._EVIDENCE_MAX_BYTES)

        for rel_path, content in (
            ("sbom.json", measured_sbom),
            ("sbom/bom.json", measured_sbom),
            ("sbom.json", four_x_sbom),
        ):
            with self.subTest(rel_path=rel_path, size=len(content.encode("utf-8"))), tempfile.TemporaryDirectory() as tmp:
                evidence_root = pathlib.Path(tmp)
                target = evidence_root / rel_path
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_text(content, encoding="utf-8")

                scanned, diagnostics = HELPER.read_bounded_evidence(evidence_root)

                self.assertEqual([], diagnostics)
                self.assertIn("Microsoft.AspNetCore.Authentication.JwtBearer", scanned)
                self.assertFalse(HELPER.contains_dangerous_evidence(scanned))

    def test_oversized_sbom_and_aggregate_cap_still_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            evidence_root = pathlib.Path(tmp)
            sbom = evidence_root / "sbom.json"
            sbom.write_bytes(b" " * (HELPER._EVIDENCE_MAX_BYTES + 1))

            scanned, diagnostics = HELPER.read_bounded_evidence(evidence_root)

            self.assertEqual("", scanned)
            self.assertEqual(1, len(diagnostics))
            self.assertIn("sbom.json: skipped oversized evidence file", diagnostics[0])
            self.assertIn(f"max {HELPER._EVIDENCE_MAX_BYTES}", diagnostics[0])

        with (
            tempfile.TemporaryDirectory() as tmp,
            unittest.mock.patch.object(HELPER, "_EVIDENCE_MAX_BYTES", 256),
            unittest.mock.patch.object(HELPER, "EVIDENCE_AGGREGATE_BYTES", 400),
        ):
            evidence_root = pathlib.Path(tmp)
            (evidence_root / "sbom.json").write_text('{"a":"' + ("x" * 200) + '"}', encoding="utf-8")
            (evidence_root / "release-readiness.json").write_text('{"b":"' + ("y" * 200) + '"}', encoding="utf-8")

            _, diagnostics = HELPER.read_bounded_evidence(evidence_root)

            self.assertTrue(
                any("evidence aggregate cap reached" in item for item in diagnostics),
                diagnostics,
            )

    def test_top_level_sbom_enforces_redaction_and_preserves_bearer_secret_detection(self) -> None:
        measured_sbom = self._build_cyclonedx_sbom(self.MEASURED_SBOM_BYTES)
        self.assertEqual(
            "OpenID Connect bearer token.",
            HELPER.sanitize("OpenID Connect bearer token."),
        )
        self.assertEqual(
            "Authorization: Bearer [REDACTED]",
            HELPER.sanitize("Authorization: Bearer ghp_secretTokenValue123456"),
        )
        self.assertTrue(HELPER.contains_dangerous_evidence("Authorization: Bearer ghp_secretTokenValue123456"))
        self.assertFalse(HELPER.contains_dangerous_evidence("OpenID Connect bearer token."))

        def make_args(root: pathlib.Path) -> argparse.Namespace:
            evidence = root / "release-evidence"
            evidence.mkdir(exist_ok=True)
            for filename in ("package-inventory.json", "release-verification.json"):
                (evidence / filename).write_text('{"status":"valid"}', encoding="utf-8")
            return argparse.Namespace(
                evidence_root=str(evidence),
                root=str(root),
                test_status="valid",
                inventory_status="missing",
                paths_status="missing",
                redaction_status="missing",
                helper_state="missing",
                raw_evidence="",
                sbom_status="missing",
                checksums_status="missing",
                release_definition_drift=False,
                post_seal_artifact_mutation=False,
                test_count=1,
                trx_present=True,
                concurrent_same_version=False,
                dry_run_side_effect_attempt=False,
                recursive_submodule_command=False,
                semantic_release_state="ready",
            )

        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            args = make_args(root)
            (root / "release-evidence" / "sbom.json").write_text(measured_sbom, encoding="utf-8")
            checks, diagnostics = HELPER.derive_release_checks(args, {}, {})
            self.assertEqual("passed", checks["redaction_status"], diagnostics)
            self.assertEqual("success", checks["helper_state"], diagnostics)

        for secret in (
            '{"bomFormat":"CycloneDX","description":"Authorization: Bearer ghp_secretTokenValue123456"}',
            '{"bomFormat":"CycloneDX","description":"built from /home/runner/work/secret"}',
        ):
            with self.subTest(secret=secret), tempfile.TemporaryDirectory() as tmp:
                root = pathlib.Path(tmp)
                args = make_args(root)
                (root / "release-evidence" / "sbom.json").write_text(secret, encoding="utf-8")
                checks, _ = HELPER.derive_release_checks(args, {}, {})
                self.assertEqual("unsafe", checks["redaction_status"])

    def test_prepare_manifest_resolves_top_level_sbom_checksum_fallback(self) -> None:
        for sbom_rel, expected_hash in (
            ("release-evidence/sbom.json", "b" * 64),
            ("release-evidence/sbom/bom.json", "c" * 64),
            (None, "pending-sbom-hash"),
        ):
            with self.subTest(sbom_rel=sbom_rel), tempfile.TemporaryDirectory() as tmp:
                root = pathlib.Path(tmp)
                inventory = root / "release-evidence/package-inventory.json"
                checksums = root / "release-evidence/checksums.json"
                output = root / "release-evidence/pre-manifest.json"
                diagnostics = root / "release-evidence/manifest-diagnostics.json"
                _write_json(inventory, {"rows": []})
                rows = [{"path": sbom_rel, "sha256": expected_hash}] if sbom_rel is not None else []
                _write_json(checksums, {"files": rows})

                result = _run(
                    "python3",
                    str(REPOSITORY_ROOT / "eng/release_evidence.py"),
                    "prepare-manifest",
                    "--inventory", str(inventory),
                    "--checksums", str(checksums),
                    "--output", str(output),
                    "--diagnostics-output", str(diagnostics),
                    "--version", "1.0.0",
                    "--root", str(root),
                    "--commit-sha", "a" * 40,
                    "--tag", "v1.0.0",
                    "--run-id", "1",
                    "--workflow-ref", "Hexalith/Hexalith.FrontComposer/.github/workflows/release.yml@refs/heads/main",
                    "--benchmark-summary-hash", "f" * 64,
                    cwd=REPOSITORY_ROOT,
                )

                self.assertTrue(output.is_file(), result.stdout + result.stderr)
                self.assertEqual(expected_hash, json.loads(output.read_text(encoding="utf-8"))["sbom_hash"])
                diag_text = diagnostics.read_text(encoding="utf-8") if diagnostics.exists() else ""
                if sbom_rel is not None:
                    self.assertNotIn("sbom checksum evidence is required", diag_text)
                else:
                    self.assertIn("sbom checksum evidence is required", diag_text)


class ReleaseDefinitionAllowlistDriftGuardTests(unittest.TestCase):
    """DW-1461: fail-closed completeness and hygiene guard for RELEASE_DEFINITION_FILES."""

    @staticmethod
    def _seed_synthetic_repo(
        root: pathlib.Path,
        *,
        release_yml: str | None = None,
        release_publish_yml: str | None = None,
        releaserc: dict[str, object] | None = None,
        prepublish_py: str | None = None,
        plan_mjs: str | None = None,
        release_evidence_py: str | None = None,
    ) -> tuple[tuple[str, ...], list[str]]:
        files = {
            ".github/workflows/release.yml": release_yml or (
                "name: Release\n"
                "jobs:\n"
                "  prepare:\n"
                "    steps:\n"
                "      - run: |\n"
                "          node eng/semantic-release-plan.mjs\n"
                "          python3 eng/release_prepublish.py prepare --version 1.0.0\n"
                "  release:\n"
                "    uses: ./.github/workflows/release-publish.yml\n"
            ),
            ".github/workflows/release-publish.yml": release_publish_yml or (
                "name: Publish\n"
                "jobs:\n"
                "  publish:\n"
                "    steps:\n"
                "      - run: npx semantic-release\n"
            ),
            ".releaserc.json": json.dumps(
                releaserc or {
                    "plugins": [
                        [
                            "@semantic-release/exec",
                            {
                                "prepareCmd": "python3 eng/release_prepublish.py verify-prepared",
                            },
                        ],
                    ],
                },
                indent=2,
            ) + "\n",
            "eng/release_prepublish.py": prepublish_py or (
                '"""Minimal synthetic prepublish orchestrator."""\n'
                "import pathlib\n"
                "HELPER = 'eng/release_evidence.py'\n"
            ),
            "eng/semantic-release-plan.mjs": plan_mjs or (
                'import { join } from "node:path";\n'
                "export const plan = join('a', 'b');\n"
            ),
            "eng/release_evidence.py": release_evidence_py or (
                '"""Minimal synthetic release evidence helper."""\n'
                '__version__ = "1.0.0"\n'
            ),
        }
        for rel, content in files.items():
            target = root / rel
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text(content, encoding="utf-8")

        entry_points = (
            ".github/workflows/release.yml",
            ".github/workflows/release-publish.yml",
            ".releaserc.json",
        )
        allowlist = [
            ".github/workflows/release.yml",
            ".github/workflows/release-publish.yml",
            ".releaserc.json",
            "eng/release_prepublish.py",
            "eng/semantic-release-plan.mjs",
        ]
        return entry_points, allowlist

    def test_live_release_definition_allowlist_is_complete_normalized_tracked_and_unique(self) -> None:
        report = HELPER.audit_release_definition_files(
            REPOSITORY_ROOT,
            definition_files=HELPER.RELEASE_DEFINITION_FILES,
            fallback_files=HELPER.FALLBACK_INVALIDATION_FILES,
            entry_points=HELPER.RELEASE_DEFINITION_ENTRYPOINTS,
            exclusions=HELPER.RELEASE_DEFINITION_EXCLUSIONS,
            verify_git_tracked=True,
        )
        self.assertTrue(report["ok"], report["diagnostics"])
        self.assertEqual([], report["missing_from_allowlist"])
        self.assertEqual([], report["diagnostics"])

        # Key transitive release-critical files must be explicitly protected.
        for expected in (
            ".github/workflows/ci.yml",
            ".github/workflows/quality.yml",
            ".github/workflows/release.yml",
            ".github/workflows/release-publish.yml",
            ".github/workflows/release-evidence.yml",
            ".config/dotnet-tools.json",
            ".gitmodules",
            ".releaserc.json",
            "global.json",
            "Hexalith.FrontComposer.slnx",
            "nuget.config",
            "eng/llm_benchmark.py",
            "eng/release_compatibility.py",
            "eng/release_contract.py",
            "eng/release_disposition.py",
            "eng/release_prepublish.py",
            "eng/verify-candidate-packages.cs",
            "eng/workflow_source_closure.py",
            "scripts/pack-release-packages.py",
            "scripts/validate-nuget-packages.py",
            "scripts/validate-consumer-package-references.py",
            "docs/diagnostics/compatibility-suppressions.json",
            "docs/skills/frontcomposer/benchmark-prompts/v1/prompt-set.json",
            "tools/release-packages.json",
            "Directory.Build.props",
            "Directory.Build.targets",
            "Directory.Packages.props",
            "references/Hexalith.Builds/Props/Directory.Packages.props",
            "deps.nuget.props",
        ):
            self.assertIn(expected, HELPER.RELEASE_DEFINITION_FILES)

        # Self-version-sealed helper is explicitly accounted for outside both allowlists.
        self.assertIn("eng/release_evidence.py", HELPER.RELEASE_DEFINITION_EXCLUSIONS)
        self.assertNotIn("eng/release_evidence.py", HELPER.RELEASE_DEFINITION_FILES)
        self.assertNotIn("eng/release_evidence.py", HELPER.FALLBACK_INVALIDATION_FILES)

        # Fallback invalidation stays in exact parity with release definitions minus package catalogs.
        self.assertIn(".github/workflows/release-publish.yml", HELPER.FALLBACK_INVALIDATION_FILES)
        self.assertEqual(
            set(HELPER.RELEASE_DEFINITION_FILES) - set(HELPER.FALLBACK_EXCLUDED_PACKAGE_CATALOG_FILES),
            set(HELPER.FALLBACK_INVALIDATION_FILES),
        )
        self.assertEqual(len(HELPER.RELEASE_DEFINITION_FILES), len(set(HELPER.RELEASE_DEFINITION_FILES)))
        self.assertEqual(len(HELPER.FALLBACK_INVALIDATION_FILES), len(set(HELPER.FALLBACK_INVALIDATION_FILES)))

        # Exclusions must remain narrow exact paths with rationales (never wildcards).
        for excluded_path, rationale in HELPER.RELEASE_DEFINITION_EXCLUSIONS.items():
            self.assertFalse(any(ch in excluded_path for ch in "*?["), excluded_path)
            self.assertTrue(rationale.strip(), excluded_path)

    def test_drift_guard_fails_closed_when_synthetic_workflow_or_releaserc_adds_unlisted_file(self) -> None:
        base_exclusions = {"eng/release_evidence.py": "Self-version-sealed helper."}
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            entry_points, allowlist = self._seed_synthetic_repo(root)
            baseline = HELPER.audit_release_definition_files(
                root,
                definition_files=allowlist,
                fallback_files=allowlist,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertTrue(baseline["ok"], baseline["diagnostics"])

        cases = (
            (
                "workflow-new-helper",
                {"eng/new_helper.py": "print('helper')\n"},
                {
                    "release_yml": (
                        "name: Release\n"
                        "jobs:\n"
                        "  prepare:\n"
                        "    steps:\n"
                        "      - run: |\n"
                        "          node eng/semantic-release-plan.mjs\n"
                        "          python3 eng/release_prepublish.py prepare --version 1.0.0\n"
                        "          python3 eng/new_helper.py --check\n"
                        "  release:\n"
                        "    uses: ./.github/workflows/release-publish.yml\n"
                    ),
                },
                "eng/new_helper.py",
            ),
            (
                "workflow-new-manifest",
                {"tools/new_manifest.json": '{"items": []}\n'},
                {
                    "release_yml": (
                        "name: Release\n"
                        "jobs:\n"
                        "  prepare:\n"
                        "    steps:\n"
                        "      - run: |\n"
                        "          node eng/semantic-release-plan.mjs\n"
                        "          python3 eng/release_prepublish.py --manifest tools/new_manifest.json\n"
                        "  release:\n"
                        "    uses: ./.github/workflows/release-publish.yml\n"
                    ),
                },
                "tools/new_manifest.json",
            ),
            (
                "releaserc-new-script",
                {"scripts/new_publisher.py": "print('publish')\n"},
                {
                    "releaserc": {
                        "plugins": [
                            [
                                "@semantic-release/exec",
                                {
                                    "prepareCmd": "python3 eng/release_prepublish.py verify-prepared",
                                    "publishCmd": "python3 scripts/new_publisher.py",
                                },
                            ],
                        ],
                    },
                },
                "scripts/new_publisher.py",
            ),
        )
        for label, extra_files, seed_kwargs, expected_missing in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as tmp:
                root = pathlib.Path(tmp)
                entry_points, allowlist = self._seed_synthetic_repo(root, **seed_kwargs)
                for rel, content in extra_files.items():
                    target = root / rel
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_text(content, encoding="utf-8")

                report = HELPER.audit_release_definition_files(
                    root,
                    definition_files=allowlist,
                    fallback_files=allowlist,
                    entry_points=entry_points,
                    exclusions=base_exclusions,
                    verify_git_tracked=False,
                )
                self.assertFalse(report["ok"])
                self.assertIn(expected_missing, report["missing_from_allowlist"])
                self.assertTrue(
                    any(expected_missing in item for item in report["diagnostics"]),
                    report["diagnostics"],
                )

    def test_drift_guard_fails_closed_when_synthetic_script_adds_unlisted_import_or_path_join(self) -> None:
        base_exclusions = {"eng/release_evidence.py": "Self-version-sealed helper."}
        cases = (
            (
                "direct-local-import",
                {"eng/new_dep.py": "VALUE = 1\n"},
                {"prepublish_py": "import new_dep\nHELPER = 'eng/release_evidence.py'\n"},
                {"eng/new_dep.py"},
            ),
            (
                "relative-ast-imports",
                {"eng/rel_dep.py": "A = 1\n", "eng/sub_dep.py": "def run(): pass\n"},
                {
                    "prepublish_py": (
                        "from . import rel_dep\n"
                        "from .sub_dep import run\n"
                        "HELPER = 'eng/release_evidence.py'\n"
                    ),
                },
                {"eng/rel_dep.py", "eng/sub_dep.py"},
            ),
            (
                "dynamic-importlib-import",
                {"eng/dyn_dep.py": "DYN = True\n", "eng/rel_dyn.py": "REL = True\n"},
                {
                    "prepublish_py": (
                        "import importlib\n"
                        "mod = importlib.import_module('dyn_dep')\n"
                        "rel = importlib.import_module('.rel_dyn', package='eng')\n"
                        "HELPER = 'eng/release_evidence.py'\n"
                    ),
                },
                {"eng/dyn_dep.py", "eng/rel_dyn.py"},
            ),
            (
                "pathlib-and-os-path-join",
                {
                    "tools/new_manifest.json": "{}\n",
                    "eng/joined_helper.py": "X = 1\n",
                },
                {
                    "prepublish_py": (
                        "import os\n"
                        "import pathlib\n"
                        "REPO_ROOT = pathlib.Path(__file__).resolve().parents[1]\n"
                        "TOOLS_DIR = pathlib.Path('tools')\n"
                        "MANIFEST = TOOLS_DIR / 'new_manifest.json'\n"
                        "JOINED = os.path.join(REPO_ROOT, 'eng', 'joined_helper.py')\n"
                        "HELPER = 'eng/release_evidence.py'\n"
                    ),
                },
                {"tools/new_manifest.json", "eng/joined_helper.py"},
            ),
            (
                "release-evidence-self-helper-adds-local-import",
                {"eng/unlisted_helper_dep.py": "OK = True\n"},
                {
                    "release_evidence_py": (
                        "import unlisted_helper_dep\n"
                        '__version__ = "1.0.0"\n'
                    ),
                },
                {"eng/unlisted_helper_dep.py"},
            ),
            (
                "mjs-local-relative-import",
                {"eng/new_js_dep.mjs": "export const value = 1;\n"},
                {
                    "plan_mjs": (
                        'import { value } from "./new_js_dep.mjs";\n'
                        "export const out = value;\n"
                    ),
                },
                {"eng/new_js_dep.mjs"},
            ),
        )
        for label, extra_files, seed_kwargs, expected_missing in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as tmp:
                root = pathlib.Path(tmp)
                entry_points, allowlist = self._seed_synthetic_repo(root, **seed_kwargs)
                for rel, content in extra_files.items():
                    target = root / rel
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_text(content, encoding="utf-8")

                report = HELPER.audit_release_definition_files(
                    root,
                    definition_files=allowlist,
                    fallback_files=allowlist,
                    entry_points=entry_points,
                    exclusions=base_exclusions,
                    verify_git_tracked=False,
                )
                self.assertFalse(report["ok"], label)
                self.assertTrue(
                    expected_missing.issubset(set(report["missing_from_allowlist"])),
                    (label, report["missing_from_allowlist"]),
                )

    def test_drift_guard_ignores_comments_and_docstrings_without_false_positives(self) -> None:
        base_exclusions = {"eng/release_evidence.py": "Self-version-sealed helper."}
        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            entry_points, allowlist = self._seed_synthetic_repo(
                root,
                release_yml=(
                    "name: Release\n"
                    "# python3 eng/commented_workflow_helper.py\n"
                    "jobs:\n"
                    "  prepare:\n"
                    "    steps:\n"
                    "      - name: Verify owner's config # python3 eng/commented_after_apostrophe.py\n"
                    "        run: |\n"
                    "          # python3 eng/commented_shell_helper.py\n"
                    "          node eng/semantic-release-plan.mjs # tools/commented_manifest.json\n"
                    "          python3 eng/release_prepublish.py prepare --version 1.0.0\n"
                    "  release:\n"
                    "    uses: ./.github/workflows/release-publish.yml\n"
                ),
                prepublish_py=(
                    '"""Example invocation: python3 eng/docstring_only.py"""\n'
                    "# import commented_py_dep\n"
                    "def run():\n"
                    '    """Also mentions tools/commented_manifest.json in a docstring."""\n'
                    "    return 'eng/release_evidence.py'\n"
                ),
                plan_mjs=(
                    '// import { x } from "./commented_js_dep.mjs";\n'
                    '/* import { y } from "./block_comment_js_dep.mjs"; */\n'
                    'import { join } from "node:path";\n'
                    "export const plan = join('a', 'b');\n"
                ),
            )
            for decoy in (
                "eng/commented_workflow_helper.py",
                "eng/commented_after_apostrophe.py",
                "eng/commented_shell_helper.py",
                "eng/docstring_only.py",
                "eng/commented_py_dep.py",
                "tools/commented_manifest.json",
                "eng/commented_js_dep.mjs",
                "eng/block_comment_js_dep.mjs",
            ):
                target = root / decoy
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_text("# decoy\n", encoding="utf-8")

            report = HELPER.audit_release_definition_files(
                root,
                definition_files=allowlist,
                fallback_files=allowlist,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertTrue(report["ok"], report["diagnostics"])
            self.assertEqual([], report["missing_from_allowlist"])

    def test_drift_guard_fails_closed_on_hygiene_tracking_wildcard_and_fallback_violations(self) -> None:
        base_exclusions = {"eng/release_evidence.py": "Self-version-sealed helper."}

        with tempfile.TemporaryDirectory() as tmp:
            root = pathlib.Path(tmp)
            entry_points, allowlist = self._seed_synthetic_repo(root)

            # 1. Missing entry on disk.
            missing_report = HELPER.audit_release_definition_files(
                root,
                definition_files=[*allowlist, "eng/nonexistent_file.py"],
                fallback_files=None,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertFalse(missing_report["ok"])
            self.assertTrue(
                any("missing on disk: eng/nonexistent_file.py" in d for d in missing_report["diagnostics"]),
                missing_report["diagnostics"],
            )

            # 2. Duplicate entry.
            dup_report = HELPER.audit_release_definition_files(
                root,
                definition_files=[*allowlist, "eng/release_prepublish.py"],
                fallback_files=None,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertFalse(dup_report["ok"])
            self.assertTrue(
                any("duplicate RELEASE_DEFINITION_FILES entry: eng/release_prepublish.py" in d for d in dup_report["diagnostics"]),
                dup_report["diagnostics"],
            )

            # 3. Non-normalized / Windows backslash path.
            for bad_path in ("eng\\release_prepublish.py", "./eng/release_prepublish.py"):
                with self.subTest(bad_path=bad_path):
                    bad_report = HELPER.audit_release_definition_files(
                        root,
                        definition_files=[*allowlist, bad_path],
                        fallback_files=None,
                        entry_points=entry_points,
                        exclusions=base_exclusions,
                        verify_git_tracked=False,
                    )
                    self.assertFalse(bad_report["ok"])
                    self.assertTrue(
                        any("not a normalized forward-slash relative path" in d for d in bad_report["diagnostics"]),
                        bad_report["diagnostics"],
                    )

            # 4. Symlink entry.
            link = root / "eng/link_file.py"
            link.symlink_to(root / "eng/release_prepublish.py")
            symlink_report = HELPER.audit_release_definition_files(
                root,
                definition_files=[*allowlist, "eng/link_file.py"],
                fallback_files=None,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertFalse(symlink_report["ok"])
            self.assertTrue(
                any("not a symlink: eng/link_file.py" in d for d in symlink_report["diagnostics"]),
                symlink_report["diagnostics"],
            )
            link.unlink()

            # 5. Self-version-sealed helper added back into RELEASE_DEFINITION_FILES.
            self_report = HELPER.audit_release_definition_files(
                root,
                definition_files=[*allowlist, "eng/release_evidence.py"],
                fallback_files=None,
                entry_points=entry_points,
                exclusions={},
                verify_git_tracked=False,
            )
            self.assertFalse(self_report["ok"])
            self.assertTrue(
                any("self-version-sealed via helper_version" in d for d in self_report["diagnostics"]),
                self_report["diagnostics"],
            )

            # 6. Wildcard exclusion rejected.
            wildcard_report = HELPER.audit_release_definition_files(
                root,
                definition_files=allowlist,
                fallback_files=None,
                entry_points=entry_points,
                exclusions={**base_exclusions, "eng/*.py": "too broad"},
                verify_git_tracked=False,
            )
            self.assertFalse(wildcard_report["ok"])
            self.assertTrue(
                any("must not use wildcards" in d for d in wildcard_report["diagnostics"]),
                wildcard_report["diagnostics"],
            )

            # 7. Fallback invalidation parity drift (omitted workflow or included package catalog).
            omitted_fallback = [p for p in allowlist if p != ".github/workflows/release-publish.yml"]
            fallback_missing_report = HELPER.audit_release_definition_files(
                root,
                definition_files=allowlist,
                fallback_files=omitted_fallback,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertFalse(fallback_missing_report["ok"])
            self.assertTrue(
                any("FALLBACK_INVALIDATION_FILES is missing" in d for d in fallback_missing_report["diagnostics"]),
                fallback_missing_report["diagnostics"],
            )

            (root / "Directory.Packages.props").write_text("<Project />\n", encoding="utf-8")
            fallback_catalog_report = HELPER.audit_release_definition_files(
                root,
                definition_files=[*allowlist, "Directory.Packages.props"],
                fallback_files=[*allowlist, "Directory.Packages.props"],
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=False,
            )
            self.assertFalse(fallback_catalog_report["ok"])
            self.assertTrue(
                any("FALLBACK_INVALIDATION_FILES contains excluded" in d for d in fallback_catalog_report["diagnostics"]),
                fallback_catalog_report["diagnostics"],
            )

            # 8. Untracked file rejected when verify_git_tracked=True.
            for cmd in (
                ("git", "init", "-q"),
                ("git", "config", "user.email", "drift-guard@example.test"),
                ("git", "config", "user.name", "Drift Guard"),
                ("git", "add", *allowlist, "eng/release_evidence.py"),
                ("git", "commit", "-q", "-m", "test: seed tracked release files"),
            ):
                res = _run(*cmd, cwd=root)
                self.assertEqual(0, res.returncode, res.stderr)

            (root / "eng/untracked_extra.py").write_text("X = 1\n", encoding="utf-8")
            tracked_ok = HELPER.audit_release_definition_files(
                root,
                definition_files=allowlist,
                fallback_files=allowlist,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=True,
            )
            self.assertTrue(tracked_ok["ok"], tracked_ok["diagnostics"])

            untracked_fail = HELPER.audit_release_definition_files(
                root,
                definition_files=[*allowlist, "eng/untracked_extra.py"],
                fallback_files=None,
                entry_points=entry_points,
                exclusions=base_exclusions,
                verify_git_tracked=True,
            )
            self.assertFalse(untracked_fail["ok"])
            self.assertTrue(
                any("untracked" in d and "eng/untracked_extra.py" in d for d in untracked_fail["diagnostics"]),
                untracked_fail["diagnostics"],
            )


if __name__ == "__main__":
    unittest.main()
