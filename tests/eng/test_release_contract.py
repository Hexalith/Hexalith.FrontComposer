#!/usr/bin/env python3
"""Negative contracts for the manual exact-source production release boundary."""

from __future__ import annotations

import contextlib
import copy
import hashlib
import io
import json
import os
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
import unittest.mock
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "eng"))

import release_contract as rc  # noqa: E402
from release_compatibility import CANDIDATE_VERSION  # noqa: E402

PLANNER = ROOT / "eng" / "semantic-release-plan.mjs"
WORKFLOW = ROOT / ".github" / "workflows" / "release.yml"
EVIDENCE_WORKFLOW = ROOT / ".github" / "workflows" / "release-evidence.yml"


class ReleaseContractTests(unittest.TestCase):
    sha = "a" * 40

    def _ref(self) -> dict:
        return {"ref": "refs/heads/main", "object": {"type": "commit", "sha": self.sha}}

    def _runs(self) -> dict:
        return {
            "total_count": 1,
            "workflow_runs": [{
                "id": 101,
                "run_attempt": 2,
                "event": "push",
                "head_branch": "main",
                "head_sha": self.sha,
                "status": "completed",
                "conclusion": "success",
                "path": ".github/workflows/ci.yml",
            }],
        }

    def test_selects_one_successful_exact_source_push_ci(self) -> None:
        self.assertEqual(rc.select_exact_ci_run(self.sha, self._ref(), self._runs()), {"run_id": 101, "run_attempt": 2})

    def _quality_runs(self) -> dict:
        result = self._runs()
        result["workflow_runs"][0].update({"id": 202, "path": ".github/workflows/quality.yml"})
        return result

    def test_unsuccessful_runs_do_not_make_one_success_ambiguous(self) -> None:
        for workflow in (".github/workflows/ci.yml", ".github/workflows/quality.yml"):
            with self.subTest(workflow=workflow):
                runs = self._runs()
                runs["workflow_runs"][0]["path"] = workflow
                for offset, conclusion in enumerate(("failure", "cancelled"), start=1):
                    failed = {**runs["workflow_runs"][0], "id": 101 + offset, "conclusion": conclusion}
                    runs["workflow_runs"].append(failed)
                runs["total_count"] = len(runs["workflow_runs"])
                self.assertEqual(
                    {"run_id": 101, "run_attempt": 2},
                    rc.select_exact_ci_run(self.sha, self._ref(), runs, workflow_path=workflow),
                )

    def test_release_requires_and_records_exact_quality_success(self) -> None:
        selected = rc.select_release_prerequisites(self.sha, self._ref(), self._runs(), self._quality_runs())
        self.assertEqual({
            "repository": "github.com/hexalith/hexalith.frontcomposer",
            "workflow_path": ".github/workflows/quality.yml",
            "run_id": 202, "run_attempt": 2, "event": "push", "branch": "main",
            "head_sha": self.sha, "conclusion": "success",
        }, selected["quality_run"])
        for key, value in (
            ("conclusion", "failure"), ("status", "in_progress"), ("event", "pull_request"),
            ("head_branch", "feature"), ("head_sha", "b" * 40), ("path", ".github/workflows/ci.yml"),
        ):
            with self.subTest(key=key):
                quality = self._quality_runs()
                quality["workflow_runs"][0][key] = value
                with self.assertRaises(rc.ContractError):
                    rc.select_release_prerequisites(self.sha, self._ref(), self._runs(), quality)

    def test_quality_duplicate_success_pagination_and_malformed_data_fail(self) -> None:
        variants = []
        duplicate = self._quality_runs()
        duplicate["workflow_runs"].append({**duplicate["workflow_runs"][0], "id": 203})
        duplicate["total_count"] = 2
        variants.append(duplicate)
        paginated = self._quality_runs()
        paginated["total_count"] = 2
        variants.extend((paginated, {"total_count": True, "workflow_runs": []}))
        for key in ("id", "run_attempt"):
            for value in (True, 0, 9007199254740992):
                quality = self._quality_runs()
                quality["workflow_runs"][0][key] = value
                variants.append(quality)
        for value in (None, [], "future-state"):
            quality = self._quality_runs()
            quality["workflow_runs"][0]["conclusion"] = value
            variants.append(quality)
        for quality in variants:
            with self.subTest(quality=quality):
                with self.assertRaises(rc.ContractError):
                    rc.select_release_prerequisites(self.sha, self._ref(), self._runs(), quality)

    def test_select_ci_cli_requires_quality_and_never_writes_failed_selection(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            files = {"main-ref": self._ref(), "runs": self._runs(), "quality-runs": self._quality_runs()}
            for name, payload in files.items():
                (work / f"{name}.json").write_text(json.dumps(payload), encoding="utf-8")
            output = work / "selection.json"
            command = [sys.executable, str(ROOT / "eng/release_contract.py"), "select-ci", "--dispatch-sha", self.sha]
            for name in files:
                command.extend([f"--{name}", str(work / f"{name}.json")])
            command.extend(["--output", str(output)])
            passed = subprocess.run(command, capture_output=True, text=True, check=False)
            self.assertEqual(0, passed.returncode, passed.stderr)
            self.assertEqual(202, json.loads(output.read_text())["quality_run"]["run_id"])
            output.unlink()
            (work / "quality-runs.json").write_text('{"total_count":0,"workflow_runs":[]}', encoding="utf-8")
            failed = subprocess.run(command, capture_output=True, text=True, check=False)
            self.assertEqual(1, failed.returncode, failed.stderr)
            self.assertFalse(output.exists())
            self.assertIn("quality.yml", failed.stderr)

    def test_dispatch_rejects_zero_sha_and_accepts_safe_integer_boundary(self) -> None:
        with self.assertRaises(rc.ContractError):
            rc.select_exact_ci_run("0" * 40, self._ref(), self._runs())
        runs = self._runs()
        runs["workflow_runs"][0].update({"id": 9007199254740991, "run_attempt": 9007199254740991})
        self.assertEqual(
            {"run_id": 9007199254740991, "run_attempt": 9007199254740991},
            rc.select_exact_ci_run(self.sha, self._ref(), runs),
        )

    @unittest.skipUnless(shutil.which("bash") and shutil.which("jq"), "workflow script requires bash and jq")
    def test_checked_in_workflow_checks_quality_before_emitting_candidate(self) -> None:
        lines = WORKFLOW.read_text(encoding="utf-8").splitlines()
        step = lines.index("      - name: Authenticate current main and successful push CI and Quality")
        start = lines.index("        run: |", step) + 1
        script = []
        for line in lines[start:]:
            if line and not line.startswith("          "):
                break
            script.append(line[10:])
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            (work / "eng").mkdir()
            shutil.copyfile(ROOT / "eng/release_contract.py", work / "eng/release_contract.py")
            binary = work / "bin"
            binary.mkdir()
            git = binary / "git"
            git.write_text('#!/usr/bin/env python3\nimport os\nprint(os.environ["DISPATCH_SHA"])\n')
            gh = binary / "gh"
            gh.write_text(
                '#!/usr/bin/env python3\nimport pathlib, sys\n'
                'path = sys.argv[-1]\n'
                'name = "quality.json" if "/quality.yml/runs?" in path else '
                '"ci.json" if "/ci.yml/runs?" in path else "ref.json" if path.endswith("/git/ref/heads/main") else None\n'
                'if name is None: raise SystemExit("unexpected API request")\n'
                'sys.stdout.write(pathlib.Path(name).read_text())\n'
            )
            git.chmod(0o755)
            gh.chmod(0o755)
            (work / "ref.json").write_text(json.dumps(self._ref()))
            (work / "ci.json").write_text(json.dumps(self._runs()))
            environment = {
                **os.environ, "PATH": str(binary) + os.pathsep + os.environ["PATH"],
                "DISPATCH_SHA": self.sha, "DISPATCH_REF": "refs/heads/main",
                "REPOSITORY": "Hexalith/Hexalith.FrontComposer", "GITHUB_OUTPUT": str(work / "outputs"),
            }
            for conclusion, expected_status in (("success", 0), ("failure", 1)):
                with self.subTest(conclusion=conclusion):
                    quality = self._quality_runs()
                    quality["workflow_runs"][0]["conclusion"] = conclusion
                    (work / "quality.json").write_text(json.dumps(quality))
                    (work / "outputs").unlink(missing_ok=True)
                    shutil.rmtree(work / "artifacts", ignore_errors=True)
                    result = subprocess.run(["bash", "-c", "\n".join(script)], cwd=work, env=environment, capture_output=True, text=True)
                    self.assertEqual(expected_status, result.returncode, result.stdout + result.stderr)
                    if expected_status == 0:
                        quality_projection = json.loads((work / "artifacts/release-source/selected-quality-run.json").read_text())
                        self.assertEqual(202, quality_projection["run_id"])
                        self.assertIn(f"candidate={self.sha}", (work / "outputs").read_text())
                    else:
                        self.assertFalse((work / "outputs").exists())

    def test_rejects_stale_main_missing_or_failed_ci_and_malformed_api(self) -> None:
        cases = []
        stale = self._ref()
        stale["object"]["sha"] = "b" * 40
        cases.append((stale, self._runs()))
        missing = self._runs()
        missing["total_count"] = 0
        missing["workflow_runs"] = []
        cases.append((self._ref(), missing))
        failed = self._runs()
        failed["workflow_runs"][0]["conclusion"] = "failure"
        cases.append((self._ref(), failed))
        cases.append((self._ref(), {"total_count": "one", "workflow_runs": {}}))
        duplicate = self._runs()
        duplicate["total_count"] = 2
        duplicate["workflow_runs"].append(copy.deepcopy(duplicate["workflow_runs"][0]))
        cases.append((self._ref(), duplicate))
        for live_ref, runs in cases:
            with self.subTest(live_ref=live_ref, runs=runs):
                with self.assertRaises(rc.ContractError):
                    rc.select_exact_ci_run(self.sha, live_ref, runs)

    def test_package_manifest_rejects_count_and_identity_drift(self) -> None:
        rc.validate_package_manifest(ROOT, ROOT / "tools/release-packages.json", 8)
        manifest = json.loads((ROOT / "tools/release-packages.json").read_text())
        with tempfile.TemporaryDirectory() as temporary:
            path = pathlib.Path(temporary) / "manifest.json"
            path.write_text(json.dumps({"packages": manifest["packages"][:-1]}))
            with self.assertRaises(rc.ContractError):
                rc.validate_package_manifest(ROOT, path, 8)
            drift = copy.deepcopy(manifest)
            drift["packages"][0]["id"] = "Hexalith.FrontComposer.Substituted"
            path.write_text(json.dumps(drift))
            with self.assertRaises(rc.ContractError):
                rc.validate_package_manifest(ROOT, path, 8)

    def test_publication_requires_non_draft_release_and_exact_tag_sha(self) -> None:
        release = {
            "id": 10,
            "tag_name": "v1.2.3",
            "draft": False,
            "immutable": True,
            "assets": [{"id": 1, "name": "pkg.nupkg"}],
        }
        tag_ref = {"ref": "refs/tags/v1.2.3", "object": {"type": "commit", "sha": self.sha}}
        rc.validate_publication(self.sha, "v1.2.3", release, tag_ref, [], require_immutable=True)
        cases = [
            (None, tag_ref, []),
            ({**release, "draft": True}, tag_ref, []),
            ({**release, "tag_name": "v1.2.4"}, tag_ref, []),
            ({**release, "immutable": False}, tag_ref, []),
            ({**release, "assets": []}, tag_ref, []),
            (release, {"ref": "refs/tags/v1.2.3", "object": {"type": "commit", "sha": "b" * 40}}, []),
            (release, {"ref": "refs/tags/v1.2.3", "object": {"type": "tag", "sha": "c" * 40}}, []),
        ]
        for changed_release, changed_ref, tag_objects in cases:
            with self.subTest(release=changed_release, tag_ref=changed_ref):
                with self.assertRaises(rc.ContractError):
                    rc.validate_publication(self.sha, "v1.2.3", changed_release, changed_ref, tag_objects, require_immutable=True)

    def test_publication_cli_require_immutable_rejects_mutable_and_empty_assets(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            tag_ref = {"ref": "refs/tags/v1.2.3", "object": {"type": "commit", "sha": self.sha}}
            (work / "tag-ref.json").write_text(json.dumps(tag_ref), encoding="utf-8")
            (work / "tag-objects.json").write_text("[]\n", encoding="utf-8")
            for label, release in (
                ("mutable", {
                    "id": 10,
                    "tag_name": "v1.2.3",
                    "draft": False,
                    "immutable": False,
                    "assets": [{"id": 1, "name": "pkg.nupkg"}],
                }),
                ("empty-assets", {
                    "id": 10,
                    "tag_name": "v1.2.3",
                    "draft": False,
                    "immutable": True,
                    "assets": [],
                }),
            ):
                with self.subTest(label=label):
                    release_path = work / f"{label}.json"
                    release_path.write_text(json.dumps(release), encoding="utf-8")
                    status = rc.main([
                        "publication",
                        "--expected-sha", self.sha,
                        "--expected-tag", "v1.2.3",
                        "--release", str(release_path),
                        "--tag-ref", str(work / "tag-ref.json"),
                        "--tag-objects", str(work / "tag-objects.json"),
                        "--require-immutable",
                    ])
                    self.assertEqual(1, status)

    def test_builds_identity_accepts_diverged_gitlink_and_rejects_pin_mismatch(self) -> None:
        approved = "a" * 40
        catalog = "b" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        rc.validate_builds_identity(workflow, publisher, evidence, approved, approved)
        rc.validate_builds_identity(workflow, publisher, evidence, catalog, approved)
        for changed_workflow, changed_publisher, changed_evidence in (
            (workflow.replace(approved, catalog), publisher, evidence),
            (workflow, publisher.replace(approved, catalog), evidence),
            (workflow, publisher, evidence.replace(approved, catalog)),
            (workflow.replace("release-publish.yml", "other.yml"), publisher, evidence),
        ):
            with self.assertRaises(rc.ContractError):
                rc.validate_builds_identity(changed_workflow, changed_publisher, changed_evidence, catalog, approved)

    def test_builds_identity_rejects_malformed_catalog_or_execution_sha(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        for catalog, execution in (("b" * 39, approved), ("B" * 40, approved), ("b" * 40, "A" * 40)):
            with self.subTest(catalog=catalog, execution=execution):
                with self.assertRaises(rc.ContractError):
                    rc.validate_builds_identity(workflow, publisher, evidence, catalog, execution)

    @staticmethod
    def _builds_identity_sources(
        approved: str,
        *,
        env_pin: str | None = None,
        prepare_checkout_pin: str | None = None,
        prepare_env_pin: str | None = None,
        input_pin: str | None = None,
        action_pin: str | None = None,
        evidence_checkout_pin: str | None = None,
    ) -> tuple[str, str, str]:
        env_pin = approved if env_pin is None else env_pin
        prepare_checkout_pin = approved if prepare_checkout_pin is None else prepare_checkout_pin
        prepare_env_pin = approved if prepare_env_pin is None else prepare_env_pin
        input_pin = approved if input_pin is None else input_pin
        action_pin = approved if action_pin is None else action_pin
        evidence_checkout_pin = approved if evidence_checkout_pin is None else evidence_checkout_pin
        workflow = (
            "env:\n"
            f"  BUILDS_EXECUTION_SHA: {env_pin}\n"
            "jobs:\n"
            "  prepare-candidate:\n"
            "    steps:\n"
            "      - name: Checkout approved Builds actions\n"
            "        uses: actions/checkout@9c091bb21b7c1c1d1991bb908d89e4e9dddfe3e0 # v7.0.0\n"
            "        with:\n"
            "          repository: Hexalith/Hexalith.Builds\n"
            f"          ref: {prepare_checkout_pin}\n"
            "          path: .hexalith/builds-execution\n"
            "      - name: Prepare and seal the pack-once candidate\n"
            "        env:\n"
            f"          HEXALITH_BUILDS_EXECUTION_SHA: {prepare_env_pin}\n"
            "        run: echo prepare\n"
            "  release:\n"
            "    uses: ./.github/workflows/release-publish.yml\n"
            "    with:\n"
            f"      builds-execution-sha: {input_pin}\n"
        )
        publisher = (
            "jobs:\n"
            "  publish:\n"
            "    steps:\n"
            f"      - uses: Hexalith/Hexalith.Builds/Github/prepare-domain-release@{action_pin}\n"
        )
        evidence = (
            "jobs:\n"
            "  verify-published-release:\n"
            "    steps:\n"
            "      - name: Checkout approved Builds actions\n"
            "        uses: actions/checkout@9c091bb21b7c1c1d1991bb908d89e4e9dddfe3e0 # v7.0.0\n"
            "        with:\n"
            "          repository: Hexalith/Hexalith.Builds\n"
            f"          ref: {evidence_checkout_pin}\n"
            "          path: .hexalith/builds-execution\n"
        )
        return workflow, publisher, evidence

    def test_builds_identity_pin_drift_names_file_field_expected_and_actual(self) -> None:
        approved = "a" * 40
        drifted = "c" * 40
        env_member = ".github/workflows/release.yml BUILDS_EXECUTION_SHA"
        prepare_checkout_member = ".github/workflows/release.yml jobs.prepare-candidate.steps Builds checkout ref"
        prepare_env_member = ".github/workflows/release.yml HEXALITH_BUILDS_EXECUTION_SHA"
        input_member = ".github/workflows/release.yml builds-execution-sha"
        action_member = (
            ".github/workflows/release-publish.yml "
            "uses: Hexalith/Hexalith.Builds/Github/prepare-domain-release@"
        )
        evidence_checkout_member = (
            ".github/workflows/release-evidence.yml jobs.verify-published-release.steps Builds checkout ref"
        )
        all_members = [
            env_member,
            prepare_checkout_member,
            prepare_env_member,
            input_member,
            action_member,
            evidence_checkout_member,
        ]
        for label, overrides, named in (
            ("workflow env drift", {"env_pin": drifted}, [env_member]),
            ("prepare-candidate checkout ref drift", {"prepare_checkout_pin": drifted}, [prepare_checkout_member]),
            ("prepare-candidate env drift", {"prepare_env_pin": drifted}, [prepare_env_member]),
            ("workflow input drift", {"input_pin": drifted}, [input_member]),
            ("publisher action drift", {"action_pin": drifted}, [action_member]),
            ("release-evidence checkout ref drift", {"evidence_checkout_pin": drifted}, [evidence_checkout_member]),
            (
                "all six members drift",
                {
                    "env_pin": drifted,
                    "prepare_checkout_pin": drifted,
                    "prepare_env_pin": drifted,
                    "input_pin": drifted,
                    "action_pin": drifted,
                    "evidence_checkout_pin": drifted,
                },
                all_members,
            ),
        ):
            with self.subTest(label):
                workflow, publisher, evidence = self._builds_identity_sources(approved, **overrides)
                with self.assertRaises(rc.ContractError) as raised:
                    rc.validate_builds_identity(workflow, publisher, evidence, "b" * 40, approved)
                message = str(raised.exception)
                for member in named:
                    self.assertIn(f'{member}: expected exactly one "{approved}"; actual "{drifted}"', message)
                for member in all_members:
                    if member not in named:
                        self.assertNotIn(member, message)

    def test_builds_identity_duplicate_or_missing_pin_reports_every_observed_value(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        duplicated = workflow + "      builds-execution-sha: " + "d" * 40 + "\n"
        with self.assertRaises(rc.ContractError) as raised:
            rc.validate_builds_identity(duplicated, publisher, evidence, "b" * 40, approved)
        self.assertIn(
            f'.github/workflows/release.yml builds-execution-sha: expected exactly one "{approved}"; '
            f'actual "{approved}", "{"d" * 40}"',
            str(raised.exception),
        )
        with self.assertRaises(rc.ContractError) as raised:
            rc.validate_builds_identity(workflow, "name: publisher\n", evidence, "b" * 40, approved)
        self.assertIn(
            "prepare-domain-release@: expected exactly one " + f'"{approved}"; actual none',
            str(raised.exception),
        )
        missing_prepare_ref = workflow.replace(f"          ref: {approved}\n", "")
        with self.assertRaises(rc.ContractError) as raised:
            rc.validate_builds_identity(missing_prepare_ref, publisher, evidence, "b" * 40, approved)
        self.assertIn(
            f'.github/workflows/release.yml jobs.prepare-candidate.steps Builds checkout ref: '
            f'expected exactly one "{approved}"; actual none',
            str(raised.exception),
        )
        missing_evidence_ref = evidence.replace(f"          ref: {approved}\n", "")
        with self.assertRaises(rc.ContractError) as raised:
            rc.validate_builds_identity(workflow, publisher, missing_evidence_ref, "b" * 40, approved)
        self.assertIn(
            f'.github/workflows/release-evidence.yml jobs.verify-published-release.steps Builds checkout ref: '
            f'expected exactly one "{approved}"; actual none',
            str(raised.exception),
        )
        duplicated_evidence_ref = evidence.replace(
            f"          ref: {approved}\n",
            f"          ref: {approved}\n          ref: {'d' * 40}\n",
        )
        with self.assertRaises(rc.ContractError) as raised:
            rc.validate_builds_identity(workflow, publisher, duplicated_evidence_ref, "b" * 40, approved)
        self.assertIn(
            f'.github/workflows/release-evidence.yml jobs.verify-published-release.steps Builds checkout ref: '
            f'expected exactly one "{approved}"; actual "{approved}", "{"d" * 40}"',
            str(raised.exception),
        )

    def test_builds_identity_rejects_labels_and_names_the_field(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        for label in ("v4.6.0", "main", "refs/heads/main", "a" * 8, "A" * 40, "a" * 41, ""):
            with self.subTest(approved=label):
                with self.assertRaises(rc.ContractError) as raised:
                    rc.validate_builds_identity(workflow, publisher, evidence, "b" * 40, label)
                self.assertIn(
                    "--approved (Builds execution SHA): expected an exact lowercase 40-hex commit; "
                    f"actual {json.dumps(label)}",
                    str(raised.exception),
                )
        for label in ("v4.6.0", "main", "a" * 8, "${{ env.BUILDS_EXECUTION_SHA }}"):
            with self.subTest(workflow_label=label):
                labelled_workflow, labelled_publisher, labelled_evidence = self._builds_identity_sources(label)
                with self.assertRaises(rc.ContractError) as raised:
                    rc.validate_builds_identity(labelled_workflow, labelled_publisher, labelled_evidence, "b" * 40, approved)
                message = str(raised.exception)
                for member in (
                    ".github/workflows/release.yml BUILDS_EXECUTION_SHA",
                    ".github/workflows/release.yml HEXALITH_BUILDS_EXECUTION_SHA",
                    ".github/workflows/release.yml builds-execution-sha",
                    ".github/workflows/release.yml jobs.prepare-candidate.steps Builds checkout ref",
                    ".github/workflows/release-publish.yml uses: Hexalith/Hexalith.Builds/Github/prepare-domain-release@",
                    ".github/workflows/release-evidence.yml jobs.verify-published-release.steps Builds checkout ref",
                ):
                    self.assertIn(
                        f'{member}: expected exactly one "{approved}"; actual {json.dumps(label)}',
                        message,
                    )

    def test_builds_identity_every_observed_value_decides_each_member(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        action = "uses: Hexalith/Hexalith.Builds/Github/prepare-domain-release@"
        input_member = '.github/workflows/release.yml builds-execution-sha: expected exactly one "' + approved + '"'
        action_member = (
            '.github/workflows/release-publish.yml uses: Hexalith/Hexalith.Builds/Github/'
            'prepare-domain-release@: expected exactly one "' + approved + '"'
        )
        prepare_checkout_member = (
            '.github/workflows/release.yml jobs.prepare-candidate.steps Builds checkout ref: '
            'expected exactly one "' + approved + '"'
        )
        evidence_checkout_member = (
            '.github/workflows/release-evidence.yml jobs.verify-published-release.steps Builds checkout ref: '
            'expected exactly one "' + approved + '"'
        )
        for label, changed_workflow, changed_publisher, changed_evidence, fragment in (
            (
                "expression beside the approved input",
                workflow + "      builds-execution-sha: ${{ env.X }}\n",
                publisher,
                evidence,
                input_member + f'; actual "{approved}", "${{{{ env.X }}}}"',
            ),
            (
                "commented approved pin beside a live branch pin",
                workflow,
                "        # " + action + approved + "\n        " + action + "main\n",
                evidence,
                action_member + '; actual "main"',
            ),
            (
                "suffixed action pin",
                workflow,
                action + approved + "-suffix\n",
                evidence,
                action_member + f'; actual "{approved}-suffix"',
            ),
            (
                "suffixed input pin",
                workflow.replace(f"builds-execution-sha: {approved}", f"builds-execution-sha: {approved}-suffix"),
                publisher,
                evidence,
                input_member + f'; actual "{approved}-suffix"',
            ),
            (
                "suffixed prepare-candidate checkout ref",
                workflow.replace(f"          ref: {approved}", f"          ref: {approved}-suffix"),
                publisher,
                evidence,
                prepare_checkout_member + f'; actual "{approved}-suffix"',
            ),
            (
                "suffixed release-evidence checkout ref",
                workflow,
                publisher,
                evidence.replace(f"          ref: {approved}", f"          ref: {approved}-suffix"),
                evidence_checkout_member + f'; actual "{approved}-suffix"',
            ),
            (
                "input value on the following line",
                workflow.replace(f"      builds-execution-sha: {approved}\n", f"      builds-execution-sha:\n        {approved}\n"),
                publisher,
                evidence,
                input_member + '; actual ""',
            ),
        ):
            with self.subTest(label):
                with self.assertRaises(rc.ContractError) as raised:
                    rc.validate_builds_identity(changed_workflow, changed_publisher, changed_evidence, "b" * 40, approved)
                self.assertIn(fragment, str(raised.exception))
        # A trailing comment after the exact SHA is accepted; commented-out lines are not pins.
        rc.validate_builds_identity(
            workflow.replace(approved, approved + "  # release pin") + "      # builds-execution-sha: main\n",
            publisher.replace(
                f"      - {action}{approved}",
                f"      # {action}main\n      - {action}{approved} # v-pin",
            ),
            evidence.replace(approved, approved + "  # evidence pin") + "          # ref: main\n",
            "b" * 40,
            approved,
        )

    def test_builds_identity_requires_active_job_input_and_action(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        action_ref = f"Hexalith/Hexalith.Builds/Github/prepare-domain-release@{approved}"
        for label, changed_workflow, changed_publisher, changed_evidence, diagnostic in (
            (
                "input in an unrelated mapping",
                workflow.replace("  release:\n    uses: ./.github/workflows/release-publish.yml\n    with:",
                                 "  release:\n    uses: ./.github/workflows/release-publish.yml\n    env:") + "    with:\n",
                publisher,
                evidence,
                "jobs.release.with.builds-execution-sha",
            ),
            (
                "delegation text in a block scalar",
                "notes: |\n" + workflow.replace("jobs:\n", ""),
                publisher,
                evidence,
                "block-form jobs",
            ),
            (
                "duplicate caller container",
                workflow + "  release:\n    name: duplicate\n",
                publisher,
                evidence,
                "exactly one block-form jobs.release",
            ),
            (
                "quoted duplicate caller job",
                workflow + '  "release":\n    name: duplicate\n',
                publisher,
                evidence,
                "exactly one block-form jobs.release",
            ),
            (
                "quoted duplicate caller input",
                workflow + '      "builds-execution-sha": main\n',
                publisher,
                evidence,
                "jobs.release.with.builds-execution-sha",
            ),
            (
                "sequence instead of caller input mapping",
                workflow.replace("  release:\n    uses: ./.github/workflows/release-publish.yml\n    with:",
                                 "  release:\n    uses: ./.github/workflows/release-publish.yml\n    - with:"),
                publisher,
                evidence,
                "exactly one block-form jobs.release.with",
            ),
            (
                "sequence instead of publisher jobs mapping",
                workflow,
                "- jobs:\n" + "".join("  " + line for line in publisher.splitlines(keepends=True)[1:]),
                evidence,
                "exactly one block-form jobs",
            ),
            (
                "sequence instead of publisher job",
                workflow,
                publisher.replace("  publish:", "  - publish:"),
                evidence,
                "exactly one block-form jobs.publish",
            ),
            (
                "sequence instead of publisher steps key",
                workflow,
                publisher.replace("    steps:", "    - steps:"),
                evidence,
                "exactly one block-form jobs.publish.steps",
            ),
            (
                "action in a different job",
                workflow,
                publisher.replace("  publish:\n", "  prepare:\n") + "  publish:\n    steps:\n",
                evidence,
                "active jobs.publish.steps action",
            ),
            (
                "action text in a folded scalar",
                workflow,
                (
                    "jobs:\n  publish:\n    steps:\n      - run: >-\n"
                    f"          uses: {action_ref}\n"
                ),
                evidence,
                "active jobs.publish.steps action",
            ),
            (
                "multiline input value",
                workflow + "        continued\n",
                publisher,
                evidence,
                "jobs.release.with.builds-execution-sha",
            ),
            (
                "duplicate step uses key",
                workflow,
                publisher + "        uses: actions/example@" + "c" * 40 + "\n",
                evidence,
                "active jobs.publish.steps action",
            ),
            (
                "step given as a mapping",
                workflow,
                publisher.replace("      - uses:", "      uses:"),
                evidence,
                "active jobs.publish.steps action",
            ),
            (
                "duplicate quoted action occurrence",
                workflow,
                publisher + f'      - uses: "{action_ref}"\n',
                evidence,
                "active jobs.publish.steps action",
            ),
            (
                "prepare-candidate checkout placed in another job",
                workflow.replace("  prepare-candidate:\n", "  other-job:\n")
                + "  prepare-candidate:\n    steps:\n      - run: echo hi\n",
                publisher,
                evidence,
                "jobs.prepare-candidate.steps",
            ),
            (
                "prepare-candidate checkout missing builds-execution path",
                workflow.replace("          path: .hexalith/builds-execution\n", "          path: .hexalith/other\n"),
                publisher,
                evidence,
                "jobs.prepare-candidate.steps.with.path",
            ),
            (
                "prepare-candidate checkout wrong action",
                workflow.replace(
                    "        uses: actions/checkout@9c091bb21b7c1c1d1991bb908d89e4e9dddfe3e0 # v7.0.0\n",
                    "        uses: actions/other@9c091bb21b7c1c1d1991bb908d89e4e9dddfe3e0\n",
                ),
                publisher,
                evidence,
                "jobs.prepare-candidate.steps Builds checkout using actions/checkout",
            ),
            (
                "prepare-candidate HEXALITH_BUILDS_EXECUTION_SHA in wrong mapping",
                workflow.replace(
                    "      - name: Prepare and seal the pack-once candidate\n        env:\n",
                    "      - name: Prepare and seal the pack-once candidate\n        with:\n",
                ),
                publisher,
                evidence,
                "jobs.prepare-candidate.steps.env.HEXALITH_BUILDS_EXECUTION_SHA",
            ),
            (
                "duplicate Builds checkout in release-evidence.yml",
                workflow,
                publisher,
                evidence
                + "      - name: Second Builds checkout\n"
                + "        uses: actions/checkout@9c091bb21b7c1c1d1991bb908d89e4e9dddfe3e0\n"
                + "        with:\n"
                + "          repository: Hexalith/Hexalith.Builds\n"
                + f"          ref: {approved}\n"
                + "          path: .hexalith/builds-execution\n",
                "jobs.verify-published-release.steps Builds checkout",
            ),
            (
                "release-evidence.yml checkout in wrong job",
                workflow,
                publisher,
                evidence.replace("  verify-published-release:\n", "  other:\n")
                + "  verify-published-release:\n    steps:\n      - run: echo hi\n",
                "jobs.verify-published-release.steps Builds checkout",
            ),
            (
                "release-evidence.yml checkout wrong repository",
                workflow,
                publisher,
                evidence.replace("          repository: Hexalith/Hexalith.Builds\n", "          repository: Evil/Builds\n"),
                "jobs.verify-published-release.steps.with.repository",
            ),
            (
                "release-evidence.yml quoted duplicate ref",
                workflow,
                publisher,
                evidence + '          "ref": main\n',
                "jobs.verify-published-release.steps Builds checkout ref",
            ),
            (
                "release.yml quoted duplicate BUILDS_EXECUTION_SHA",
                workflow.replace(
                    f"  BUILDS_EXECUTION_SHA: {approved}\n",
                    f'  BUILDS_EXECUTION_SHA: {approved}\n  "BUILDS_EXECUTION_SHA": main\n',
                ),
                publisher,
                evidence,
                "env.BUILDS_EXECUTION_SHA",
            ),
        ):
            with self.subTest(label), self.assertRaisesRegex(rc.ContractError, re.escape(diagnostic)):
                rc.validate_builds_identity(changed_workflow, changed_publisher, changed_evidence, "b" * 40, approved)

    def test_builds_identity_accepts_initial_step_marker_and_ignores_quoted_scalar_text(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        workflow = 'notes: |\n  "builds-execution-sha": main\n' + workflow
        publisher = publisher.replace("      - uses:", "      -\n        uses:")
        evidence = evidence.replace(
            "      - name: Checkout approved Builds actions\n",
            "      -\n        name: Checkout approved Builds actions\n",
        )
        rc.validate_builds_identity(workflow, publisher, evidence, "b" * 40, approved)

    def test_builds_identity_passes_checked_in_workflows(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        publisher = (ROOT / rc.RELEASE_PUBLISHER_PATH).read_text(encoding="utf-8")
        evidence = EVIDENCE_WORKFLOW.read_text(encoding="utf-8")
        match = re.search(r"(?m)^  BUILDS_EXECUTION_SHA:\s*([0-9a-f]{40})\s*$", workflow)
        self.assertIsNotNone(match)
        approved = match.group(1)
        rc.validate_builds_identity(workflow, publisher, evidence, "b" * 40, approved)

    def test_builds_identity_diagnostics_escape_control_characters(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        forged = "x\x1b[2K\r::error::forged"
        for label, args, rendered in (
            (
                "forged input value",
                (
                    workflow.replace(f"builds-execution-sha: {approved}", f"builds-execution-sha: {forged}"),
                    publisher,
                    evidence,
                    "b" * 40,
                    approved,
                ),
                json.dumps(forged),
            ),
            (
                "forged evidence checkout ref",
                (
                    workflow,
                    publisher,
                    evidence.replace(f"ref: {approved}", "ref: x\x1b[2K::error::forged"),
                    "b" * 40,
                    approved,
                ),
                json.dumps("x\x1b[2K::error::forged"),
            ),
            ("forged approved value", (workflow, publisher, evidence, "b" * 40, approved + "\n::error::forged"),
             json.dumps(approved + "\n::error::forged")),
            ("malformed gitlink", (workflow, publisher, evidence, "b" * 39, approved),
             'references/Hexalith.Builds gitlink: expected an exact lowercase 40-hex commit; actual "' + "b" * 39 + '"'),
        ):
            with self.subTest(label):
                with self.assertRaises(rc.ContractError) as raised:
                    rc.validate_builds_identity(*args)
                message = str(raised.exception)
                self.assertIn(rendered, message)
                for raw in ("\n", "\r", "\x1b"):
                    self.assertNotIn(raw, message)

    def test_builds_identity_missing_delegation_names_workflow_and_observed_uses(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        expected = (
            '.github/workflows/release.yml job uses: expected exactly one '
            '"    uses: ./.github/workflows/release-publish.yml" line; actual '
        )
        remote = "    uses: Hexalith/Hexalith.Builds/.github/workflows/domain-release.yml@" + approved
        for label, changed_workflow, actual in (
            ("other local workflow", workflow.replace("release-publish.yml", "other.yml"),
             '"    uses: ./.github/workflows/other.yml"'),
            ("trailing comment", workflow.replace("release-publish.yml", "release-publish.yml # publisher"),
             '"    uses: ./.github/workflows/release-publish.yml # publisher"'),
            ("remote reusable", workflow.replace("    uses: ./.github/workflows/release-publish.yml", remote),
             json.dumps(remote)),
            ("wrong indentation", workflow.replace("    uses:", "      uses:"),
             '"      uses: ./.github/workflows/release-publish.yml"'),
            ("carriage return", workflow.replace("\n", "\r\n"),
             '"    uses: ./.github/workflows/release-publish.yml\\r"'),
        ):
            with self.subTest(label):
                with self.assertRaises(rc.ContractError) as raised:
                    rc.validate_builds_identity(changed_workflow, publisher, evidence, "b" * 40, approved)
                self.assertIn(expected + actual, str(raised.exception))

    def test_builds_cli_reports_distinct_catalog_and_execution_sha(self) -> None:
        approved = "a" * 40
        catalog = "b" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            commit = self._builds_fixture_commit(
                root,
                {
                    ".github/workflows/release.yml": workflow,
                    ".github/workflows/release-publish.yml": publisher,
                    ".github/workflows/release-evidence.yml": evidence,
                },
                catalog,
            )
            stdout = io.StringIO()
            with contextlib.redirect_stdout(stdout):
                status = rc.main(["builds", "--root", str(root), "--commit", commit, "--approved", approved])
            self.assertEqual(0, status)
            self.assertEqual(
                {"ok": True, "builds_catalog_sha": catalog, "builds_execution_sha": approved},
                json.loads(stdout.getvalue()),
            )

    def test_builds_cli_reports_missing_or_non_gitlink_actual_entry(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        files = {
            ".github/workflows/release.yml": workflow,
            ".github/workflows/release-publish.yml": publisher,
            ".github/workflows/release-evidence.yml": evidence,
        }
        for label, extra_files in (
            ("missing gitlink", {}),
            ("regular file at gitlink path", {"references/Hexalith.Builds": "not a submodule\n"}),
        ):
            with self.subTest(label), tempfile.TemporaryDirectory() as temporary:
                root = pathlib.Path(temporary)
                commit = self._builds_fixture_commit(root, {**files, **extra_files}, None)
                stderr = self._builds_cli_rejects(
                    ["builds", "--root", str(root), "--commit", commit, "--approved", approved]
                )
                self.assertIn(
                    f"cannot resolve the candidate Builds gitlink: references/Hexalith.Builds at commit {json.dumps(commit)} "
                    "is not a 160000 gitlink entry; actual ",
                    stderr,
                )
                if extra_files:
                    blob = subprocess.run(
                        ["git", "hash-object", "references/Hexalith.Builds"], cwd=root,
                        check=True, capture_output=True, text=True,
                    ).stdout.strip()
                    self.assertIn(json.dumps(f"100644 blob {blob}\treferences/Hexalith.Builds"), stderr)
                else:
                    self.assertIn("actual none", stderr)

    @staticmethod
    def _builds_fixture_commit(root: pathlib.Path, files: dict[str, str], gitlink: str | None) -> str:
        subprocess.run(["git", "init", "-q"], cwd=root, check=True, capture_output=True)
        subprocess.run(["git", "config", "user.email", "builds-identity@example.test"], cwd=root, check=True)
        subprocess.run(["git", "config", "user.name", "Builds Identity Fixture"], cwd=root, check=True)
        for relative, content in files.items():
            path = root / relative
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding="utf-8")
        subprocess.run(["git", "add", "."], cwd=root, check=True, capture_output=True)
        if gitlink is not None:
            subprocess.run(
                ["git", "update-index", "--add", "--cacheinfo", f"160000,{gitlink},references/Hexalith.Builds"],
                cwd=root,
                check=True,
                capture_output=True,
            )
        subprocess.run(
            ["git", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "test: seed Builds identity fixture"],
            cwd=root,
            check=True,
            capture_output=True,
        )
        return subprocess.run(
            ["git", "rev-parse", "HEAD"],
            cwd=root,
            check=True,
            capture_output=True,
            text=True,
        ).stdout.strip()

    def _builds_cli_rejects(self, argv: list[str]) -> str:
        stderr = io.StringIO()
        stdout = io.StringIO()
        with contextlib.redirect_stderr(stderr), contextlib.redirect_stdout(stdout):
            status = rc.main(argv)
        self.assertEqual(1, status)
        self.assertEqual("", stdout.getvalue())
        return stderr.getvalue()

    def test_builds_cli_names_missing_workflow_or_publisher_and_commit(self) -> None:
        approved = "a" * 40
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        for label, files, missing, fragment in (
            (
                "missing release workflow",
                {".github/workflows/release-publish.yml": publisher, ".github/workflows/release-evidence.yml": evidence},
                ".github/workflows/release.yml",
                "cannot resolve the exact candidate release workflow: .github/workflows/release.yml at commit ",
            ),
            (
                "missing release publisher",
                {".github/workflows/release.yml": workflow, ".github/workflows/release-evidence.yml": evidence},
                ".github/workflows/release-publish.yml",
                "cannot resolve the exact candidate release publisher: .github/workflows/release-publish.yml at commit ",
            ),
            (
                "missing release evidence workflow",
                {".github/workflows/release.yml": workflow, ".github/workflows/release-publish.yml": publisher},
                ".github/workflows/release-evidence.yml",
                "cannot resolve the exact candidate release evidence workflow: .github/workflows/release-evidence.yml at commit ",
            ),
        ):
            with self.subTest(label), tempfile.TemporaryDirectory() as temporary:
                root = pathlib.Path(temporary)
                commit = self._builds_fixture_commit(root, files, "b" * 40)
                stderr = self._builds_cli_rejects(
                    ["builds", "--root", str(root), "--commit", commit, "--approved", approved]
                )
                self.assertIn(fragment + json.dumps(commit), stderr)
                git_error = subprocess.run(
                    ["git", "-C", str(root), "show", f"{commit}:{missing}"],
                    capture_output=True, check=False,
                )
                self.assertNotEqual(0, git_error.returncode)
                self.assertIn(
                    "actual " + json.dumps(git_error.stderr.decode("utf-8", errors="replace").strip()),
                    stderr,
                )

    def test_builds_cli_rejects_label_commit_before_git_and_reports_git_failure(self) -> None:
        approved = "a" * 40
        for label in ("HEAD", "--output=/tmp/forged", "-n", "a" * 8, "A" * 40):
            with self.subTest(commit=label):
                with unittest.mock.patch.object(rc.subprocess, "run", side_effect=AssertionError("git must not run")):
                    stderr = self._builds_cli_rejects(
                        ["builds", "--root", ".", f"--commit={label}", "--approved", approved]
                    )
                self.assertIn(
                    "--commit (FrontComposer candidate commit): expected an exact lowercase 40-hex commit; "
                    f"actual {json.dumps(label)}",
                    stderr,
                )
        workflow, publisher, evidence = self._builds_identity_sources(approved)
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            self._builds_fixture_commit(
                root,
                {
                    ".github/workflows/release.yml": workflow,
                    ".github/workflows/release-publish.yml": publisher,
                    ".github/workflows/release-evidence.yml": evidence,
                },
                "b" * 40,
            )
            unknown = "f" * 40
            stderr = self._builds_cli_rejects(
                ["builds", "--root", str(root), "--commit", unknown, "--approved", approved]
            )
            self.assertIn(
                f'cannot resolve the candidate Builds gitlink: git ls-tree failed for commit {json.dumps(unknown)}: "',
                stderr,
            )
            self.assertNotIn('""', stderr)
            self.assertNotIn("160000", stderr)

    def test_builds_cli_rejects_drift_and_labels_naming_source_and_field(self) -> None:
        committed = "a" * 40
        catalog = "b" * 40
        workflow, publisher, evidence = self._builds_identity_sources(committed)
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            commit = self._builds_fixture_commit(
                root,
                {
                    ".github/workflows/release.yml": workflow,
                    ".github/workflows/release-publish.yml": publisher,
                    ".github/workflows/release-evidence.yml": evidence,
                },
                catalog,
            )
            approved = "c" * 40
            for label, value, expected in (
                (
                    "approved differs from all committed pins",
                    approved,
                    [
                        f'.github/workflows/release.yml BUILDS_EXECUTION_SHA: expected exactly one "{approved}"; '
                        f'actual "{committed}"',
                        f'.github/workflows/release.yml HEXALITH_BUILDS_EXECUTION_SHA: expected exactly one "{approved}"; '
                        f'actual "{committed}"',
                        f'.github/workflows/release.yml builds-execution-sha: expected exactly one "{approved}"; '
                        f'actual "{committed}"',
                        f'.github/workflows/release.yml jobs.prepare-candidate.steps Builds checkout ref: '
                        f'expected exactly one "{approved}"; actual "{committed}"',
                        ".github/workflows/release-publish.yml uses: Hexalith/Hexalith.Builds/Github/"
                        f'prepare-domain-release@: expected exactly one "{approved}"; actual "{committed}"',
                        f'.github/workflows/release-evidence.yml jobs.verify-published-release.steps Builds checkout ref: '
                        f'expected exactly one "{approved}"; actual "{committed}"',
                    ],
                ),
                ("tag", "v6.0.0", ['--approved (Builds execution SHA): expected an exact lowercase 40-hex commit; actual "v6.0.0"']),
                ("branch", "main", ['--approved (Builds execution SHA): expected an exact lowercase 40-hex commit; actual "main"']),
                ("short sha", committed[:8], ["--approved (Builds execution SHA): expected an exact lowercase 40-hex commit; "
                                              f'actual "{committed[:8]}"']),
            ):
                with self.subTest(label):
                    stderr = self._builds_cli_rejects(
                        ["builds", "--root", str(root), "--commit", commit, "--approved", value]
                    )
                    for fragment in expected:
                        self.assertIn(fragment, stderr)

    def test_nuget_content_accepts_only_repository_signature_difference(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            candidate = root / "candidate.nupkg"
            published = root / "published.nupkg"
            members = {
                "Hexalith.FrontComposer.Contracts.nuspec": b"<package />",
                "lib/net10.0/Hexalith.FrontComposer.Contracts.dll": b"assembly bytes",
            }
            self._write_package(candidate, members)
            self._write_package(published, {**members, rc.NUGET_SIGNATURE_MEMBER: b"repository signature"})

            comparison = rc.compare_nuget_package_content(candidate, published)

            self.assertEqual(2, comparison["member_count"])
            self.assertNotEqual(comparison["candidate_sha256"], comparison["published_sha256"])
            self.assertEqual(rc.NUGET_SIGNATURE_MEMBER, comparison["repository_signature_member"])

    def test_nuget_content_rejects_missing_signature_payload_drift_and_unsafe_members(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            candidate = root / "candidate.nupkg"
            published = root / "published.nupkg"
            self._write_package(candidate, {"package.nuspec": b"original"})
            cases = (
                {"package.nuspec": b"original"},
                {"package.nuspec": b"changed", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"package.nuspec": b"original", "lib/net10.0/Injected.dll": b"injected", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"other.nuspec": b"original", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"../package.nuspec": b"original", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"C:/escape.dll": b"original", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"control\nname.dll": b"original", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"package.nuspec": b"original", "PACKAGE.NUSPEC": b"duplicate", rc.NUGET_SIGNATURE_MEMBER: b"signature"},
                {"package.nuspec": b"original", ".SIGNATURE.P7S": b"ambiguous signature"},
                {"package.nuspec": b"original", rc.NUGET_SIGNATURE_MEMBER: b""},
            )
            for members in cases:
                with self.subTest(members=members):
                    self._write_package(published, members)
                    with self.assertRaises(rc.ContractError):
                        rc.compare_nuget_package_content(candidate, published)

            self._write_package(candidate, {
                "package.nuspec": b"original",
                rc.NUGET_SIGNATURE_MEMBER: b"unexpected author signature",
            })
            self._write_package(published, {
                "package.nuspec": b"original",
                rc.NUGET_SIGNATURE_MEMBER: b"repository signature",
            })
            with self.assertRaises(rc.ContractError):
                rc.compare_nuget_package_content(candidate, published)

    def test_repository_signature_transcript_requires_every_expected_package(self) -> None:
        version = "2.0.0"
        package_ids = ["Hexalith.FrontComposer.Contracts", "Hexalith.FrontComposer.Schema"]
        transcript = "\n".join(
            line
            for package_id in package_ids
            for line in (
                f"Verifying {package_id}.{version}",
                "Signature type: Repository",
                "Service index: https://api.nuget.org/v3/index.json",
                f"Successfully verified package '{package_id}.{version}'.",
            )
        )
        result = rc.validate_repository_signature_transcript(transcript, package_ids, version)
        self.assertEqual(2, result["package_count"])

        for changed in (
            transcript.replace("Signature type: Repository", "Signature type: Author", 1),
            transcript.replace("Service index: https://api.nuget.org/v3/index.json", "Service index: https://packages.example.test/v3/index.json", 1),
            "\n".join(transcript.splitlines()[:4]),
            transcript + "\nSignature type: Repository\nService index: https://api.nuget.org/v3/index.json\nSuccessfully verified package 'Unexpected.Package.2.0.0'.",
        ):
            with self.subTest(transcript=changed):
                with self.assertRaises(rc.ContractError):
                    rc.validate_repository_signature_transcript(changed, package_ids, version)

        with self.assertRaises(rc.ContractError):
            rc.validate_repository_signature_transcript(transcript, [package_ids[0], package_ids[0].upper()], version)

    def test_repository_signature_transcript_requires_exact_valid_versions(self) -> None:
        package_id = "Hexalith.2.Contracts"

        def transcript(version: str, package: str = package_id) -> str:
            return (
                "Signature type: Repository\n"
                "Service index: https://api.nuget.org/v3/index.json\n"
                f"Successfully verified package '{package}.{version}'."
            )

        for version in ("1.2.3", "1.2.3-rc.1", "1.2.3-rc.1+build.9"):
            with self.subTest(valid=version):
                self.assertIsNotNone(CANDIDATE_VERSION.fullmatch(version))
                result = rc.validate_repository_signature_transcript(transcript(version), [package_id], version)
                self.assertEqual([package_id], result["packages"])

        for version in ("1..0.0", "1.", "1.2.3-rc.", "1.2.3+build..9", "1.2.3-rc.01", "01.2.3"):
            with self.subTest(malformed=version):
                self.assertIsNone(CANDIDATE_VERSION.fullmatch(version))
                plain_id = "Hexalith.Contracts"
                with self.assertRaisesRegex(rc.ContractError, "version is malformed"):
                    rc.validate_repository_signature_transcript(transcript(version, plain_id), [plain_id], version)

        for version in ("1..0.0", "1.2.3-rc.", "1.2.3+build..9", "1.2.4"):
            with self.subTest(unexpected=version):
                with self.assertRaisesRegex(rc.ContractError, "unexpected package coordinate"):
                    rc.validate_repository_signature_transcript(
                        transcript("1.2.3") + "\n" + transcript(version), [package_id], "1.2.3"
                    )

    def test_repository_signature_cli_writes_structured_eight_package_result(self) -> None:
        version = "2.0.0"
        package_ids = [package_id for package_id, _ in rc.EXPECTED_PACKAGES]
        transcript = "\n".join(
            line
            for package_id in package_ids
            for line in (
                f"Verifying {package_id}.{version}",
                "Signature type: Repository",
                "Service index: https://api.nuget.org/v3/index.json",
                f"Successfully verified package '{package_id}.{version}'.",
            )
        )
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            transcript_path = root / "verify.txt"
            output = root / "verify.json"
            transcript_path.write_text(transcript, encoding="utf-8")
            arguments = [
                "repository-signatures",
                "--transcript", str(transcript_path),
                "--version", version,
                "--output", str(output),
            ]
            for package_id in package_ids:
                arguments.extend(["--package-id", package_id])
            with contextlib.redirect_stdout(io.StringIO()):
                result = rc.main(arguments)
            self.assertEqual(0, result)
            payload = json.loads(output.read_text(encoding="utf-8"))
            self.assertTrue(payload["ok"])
            self.assertEqual(8, payload["package_count"])
            self.assertEqual(package_ids, payload["packages"])

    def test_release_planner_computes_releasable_version_without_external_origin(self) -> None:
        result, temporary_entries, trace = self._run_planner_fixture("fix: correct behavior")

        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual('{"release_required":true,"version":"1.0.1"}\n', result.stdout)
        self.assertEqual([], temporary_entries)
        self.assertNotIn("forbidden-external-origin.git", json.dumps(trace, sort_keys=True))

    def test_release_planner_reports_no_release_without_external_origin(self) -> None:
        result, temporary_entries, trace = self._run_planner_fixture("docs: explain behavior")

        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual('{"release_required":false,"version":null}\n', result.stdout)
        self.assertEqual([], temporary_entries)
        self.assertNotIn("forbidden-external-origin.git", json.dumps(trace, sort_keys=True))

    def test_release_planner_preserves_minor_and_major_version_rules(self) -> None:
        cases = (
            ("feat: add behavior", "1.1.0"),
            ("feat!: replace behavior\n\nBREAKING CHANGE: replace the contract", "2.0.0"),
        )
        for message, version in cases:
            with self.subTest(message=message):
                result, temporary_entries, trace = self._run_planner_fixture(message)

                self.assertEqual(0, result.returncode, result.stderr)
                self.assertEqual(
                    f'{{"release_required":true,"version":"{version}"}}\n',
                    result.stdout,
                )
                self.assertEqual([], temporary_entries)
                self.assertNotIn(
                    "forbidden-external-origin.git",
                    json.dumps(trace, sort_keys=True),
                )

    def test_release_planner_rejects_shallow_history_and_cleans_temporary_directory(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            source, _ = self._create_planner_repository(root, "fix: correct behavior")
            shallow = root / "shallow"
            planner_temporary = root / "planner-temporary"
            trace_path = root / "git-trace.json"
            planner_temporary.mkdir()
            self._run_git(
                root,
                "clone",
                "--quiet",
                "--depth",
                "1",
                "--branch",
                "main",
                source.as_uri(),
                str(shallow),
            )
            candidate = self._git_output(shallow, "rev-parse", "HEAD")

            result = subprocess.run(
                ["node", str(PLANNER)],
                cwd=shallow,
                check=False,
                capture_output=True,
                text=True,
                env=self._planner_environment(planner_temporary, trace_path, candidate),
            )

            self.assertNotEqual(0, result.returncode)
            self.assertEqual("", result.stdout)
            self.assertIn("complete non-shallow Git history and tags", result.stderr)
            self.assertEqual([], list(planner_temporary.iterdir()))
            self._read_trace(trace_path)

    def test_release_planner_setup_failure_emits_no_plan_and_cleans_temporary_mirror(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            working = root / "not-a-repository"
            planner_temporary = root / "planner-temporary"
            working.mkdir()
            planner_temporary.mkdir()
            env = self._planner_environment(planner_temporary, root / "git-trace.json")

            result = subprocess.run(
                ["node", str(PLANNER)],
                cwd=working,
                check=False,
                capture_output=True,
                text=True,
                env=env,
            )

            self.assertNotEqual(0, result.returncode)
            self.assertEqual("", result.stdout)
            self.assertNotEqual("", result.stderr)
            self.assertEqual([], list(planner_temporary.iterdir()))

    def test_release_planner_post_clone_failure_cleans_populated_mirror(self) -> None:
        if os.name == "nt":
            self.skipTest("the injected Git executable is a POSIX test fixture")

        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            repository, candidate = self._create_planner_repository(root, "fix: correct behavior")
            planner_temporary = root / "planner-temporary"
            trace_path = root / "git-trace.json"
            wrapper_directory = root / "git-wrapper"
            planner_temporary.mkdir()
            wrapper_directory.mkdir()
            real_git = shutil.which("git")
            self.assertIsNotNone(real_git)
            wrapper = wrapper_directory / "git"
            wrapper.write_text(
                "#!/usr/bin/env python3\n"
                "import os\n"
                "import sys\n"
                f"real_git = {real_git!r}\n"
                "if 'update-ref' in sys.argv[1:]:\n"
                "    raise SystemExit(42)\n"
                "os.execv(real_git, [real_git, *sys.argv[1:]])\n",
                encoding="utf-8",
            )
            wrapper.chmod(0o755)
            env = self._planner_environment(planner_temporary, trace_path, candidate)
            env["PATH"] = f"{wrapper_directory}{os.pathsep}{env['PATH']}"

            result = subprocess.run(
                ["node", str(PLANNER)],
                cwd=repository,
                check=False,
                capture_output=True,
                text=True,
                env=env,
            )

            self.assertNotEqual(0, result.returncode)
            self.assertEqual("", result.stdout)
            self.assertIn("update-ref", result.stderr)
            self.assertEqual([], list(planner_temporary.iterdir()))
            self._read_trace(trace_path)

    def test_release_planner_and_workflow_keep_planning_tokenless_and_read_only(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        workflow_preamble = workflow.split("\njobs:\n", 1)[0]
        plan_job = workflow.split("\n  plan-release:\n", 1)[1].split(
            "\n  prepare-candidate:\n", 1
        )[0]
        planner = PLANNER.read_text(encoding="utf-8")

        self.assertNotIn("GITHUB_TOKEN", workflow_preamble)
        self.assertNotIn("GH_TOKEN", workflow_preamble)
        self.assertIn("permissions:\n      contents: read", plan_job)
        self.assertIn("fetch-depth: 0", plan_job)
        self.assertIn("persist-credentials: false", plan_job)
        self.assertIn("- name: Install release tooling", plan_job)
        self.assertNotIn("authenticate", plan_job.lower())
        self.assertNotIn("GITHUB_TOKEN", plan_job)
        self.assertNotIn("GH_TOKEN", plan_job)
        self.assertNotIn("${{ github.token }}", plan_job)
        self.assertIn("delete plannerEnvironment.GITHUB_TOKEN", planner)
        self.assertIn("delete plannerEnvironment.GH_TOKEN", planner)
        self.assertIn("repositoryUrl: pathToFileURL(mirrorPath).href", planner)
        self.assertEqual(
            {
                "@semantic-release/commit-analyzer",
                "@semantic-release/release-notes-generator",
            },
            set(re.findall(r'"(@semantic-release/[^"]+)"', planner)),
        )

    def test_release_handoff_uses_manifest_seal_hash_scalar(self) -> None:
        workflow = WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("manifest_seal_json=\"$(jq -er '.seal.hash' \"$manifest\")\"", workflow)
        self.assertNotIn("manifest_seal_json=\"$(jq -er '.seal' \"$manifest\")\"", workflow)

    def test_release_evidence_supports_reviewed_read_only_recovery(self) -> None:
        workflow = EVIDENCE_WORKFLOW.read_text(encoding="utf-8")
        self.assertNotIn("workflow_dispatch:", workflow)
        self.assertIn("push:", workflow)
        self.assertIn(".github/release-evidence-recovery.json", workflow)
        self.assertIn("hexalith.release-evidence-recovery.v1", workflow)
        self.assertIn("Resolve authenticated Release run coordinate", workflow)
        self.assertIn("Preserve authenticated forensic evidence across exact checkout", workflow)
        self.assertIn("Restore authenticated forensic evidence after exact checkout", workflow)
        self.assertEqual(workflow.count("mv verification-evidence \"$EVIDENCE_STAGING_DIR\""), 1)
        self.assertEqual(workflow.count("mv \"$EVIDENCE_STAGING_DIR\" verification-evidence"), 1)
        self.assertNotIn("clean: false", workflow)
        self.assertIn(
            'gh api "repos/${GITHUB_REPOSITORY}/actions/runs/${run_id}/attempts/${run_attempt}"',
            workflow,
        )
        self.assertGreaterEqual(
            workflow.count("UPSTREAM_RUN_ID: ${{ steps.upstream.outputs.run-id }}"),
            4,
        )

    def _run_planner_fixture(
        self,
        change_message: str,
    ) -> tuple[subprocess.CompletedProcess[str], list[pathlib.Path], list[dict[str, object]]]:
        with tempfile.TemporaryDirectory() as temporary:
            root = pathlib.Path(temporary)
            repository, candidate = self._create_planner_repository(root, change_message)
            planner_temporary = root / "planner-temporary"
            trace_path = root / "git-trace.json"
            planner_temporary.mkdir()
            self._git(repository, "checkout", "--quiet", "--detach", candidate)
            self._git(repository, "branch", "--force", "main", "v1.0.0")
            self._git(repository, "remote", "add", "origin", "file:///forbidden-external-origin.git")

            result = subprocess.run(
                ["node", str(PLANNER)],
                cwd=repository,
                check=False,
                capture_output=True,
                text=True,
                env=self._planner_environment(planner_temporary, trace_path, candidate),
            )
            temporary_entries = list(planner_temporary.iterdir())
            trace = self._read_trace(trace_path)
            return result, temporary_entries, trace

    @staticmethod
    def _planner_environment(
        temporary: pathlib.Path,
        trace_path: pathlib.Path,
        candidate: str | None = None,
    ) -> dict[str, str]:
        env = os.environ.copy()
        env["GH_TOKEN"] = "forbidden-gh-token"
        env["GITHUB_TOKEN"] = "forbidden-github-token"
        env["GITHUB_ACTION"] = "release-plan-test"
        env["GITHUB_ACTIONS"] = "true"
        env["GITHUB_EVENT_NAME"] = "workflow_dispatch"
        env["GITHUB_REF"] = "refs/heads/main"
        env["GITHUB_REF_NAME"] = "main"
        if candidate is not None:
            env["GITHUB_SHA"] = candidate
        env["TMPDIR"] = str(temporary)
        env["GIT_TRACE2_EVENT"] = str(trace_path)
        return env

    @classmethod
    def _create_planner_repository(
        cls,
        root: pathlib.Path,
        change_message: str,
    ) -> tuple[pathlib.Path, str]:
        repository = root / "repository"
        repository.mkdir()
        cls._git(repository, "init", "--quiet", "-b", "main")
        cls._git(repository, "config", "user.email", "test@example.com")
        cls._git(repository, "config", "user.name", "Test")
        (repository / "fixture.txt").write_text("initial\n", encoding="utf-8")
        cls._git(repository, "add", "fixture.txt")
        cls._git(repository, "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", "feat: initial")
        cls._git(repository, "tag", "v1.0.0")
        (repository / "fixture.txt").write_text("changed\n", encoding="utf-8")
        cls._git(repository, "add", "fixture.txt")
        cls._git(repository, "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", change_message)
        return repository, cls._git_output(repository, "rev-parse", "HEAD")

    @staticmethod
    def _read_trace(trace_path: pathlib.Path) -> list[dict[str, object]]:
        if not trace_path.is_file():
            raise AssertionError("Git Trace2 evidence was not created")
        events = [json.loads(line) for line in trace_path.read_text(encoding="utf-8").splitlines()]
        if not events or not all(isinstance(event, dict) for event in events):
            raise AssertionError("Git Trace2 evidence is empty or malformed")
        return events

    @classmethod
    def _git_output(cls, repository: pathlib.Path, *arguments: str) -> str:
        return cls._run_git(repository, *arguments).stdout.strip()

    @classmethod
    def _git(cls, repository: pathlib.Path, *arguments: str) -> None:
        cls._run_git(repository, *arguments)

    @staticmethod
    def _run_git(repository: pathlib.Path, *arguments: str) -> subprocess.CompletedProcess[str]:
        result = subprocess.run(
            ["git", *arguments],
            cwd=repository,
            check=False,
            capture_output=True,
            text=True,
        )
        if result.returncode != 0:
            raise RuntimeError(f"git {' '.join(arguments)} failed: {result.stderr}")
        return result

    @staticmethod
    def _write_package(path: pathlib.Path, members: dict[str, bytes]) -> None:
        with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            for name, content in members.items():
                archive.writestr(name, content)


@unittest.skipUnless(all(shutil.which(tool) for tool in ("bash", "jq", "node")),
                     "publication fixture requires bash, jq, and Node with root npm dependencies")
class ReleasePublicationWorkflowTests(unittest.TestCase):
    sha = "a" * 40
    tag = "v1.2.3"
    repo = "Fixture/Publication"
    release = {"id": 10, "tag_name": tag, "draft": False, "immutable": True,
               "assets": [{"id": 1, "name": "fixture.nupkg"}]}

    @classmethod
    def setUpClass(cls) -> None:
        extract = """
            const fs = require('node:fs');
            const { load } = require('js-yaml');
            const { jobs } = load(fs.readFileSync(process.argv[1], 'utf8'));
            const matches = jobs['verify-publication'].steps.filter(step =>
                step.name === 'Require a non-draft release tag resolving to the dispatched SHA');
            if (matches.length !== 1 || typeof matches[0].run !== 'string') {
                throw new Error('Could not locate the executable publication step');
            }
            process.stdout.write(matches[0].run);
        """
        cls.script = subprocess.run(["node", "-e", extract, str(WORKFLOW)], cwd=ROOT,
                                    capture_output=True, text=True, check=True, timeout=15).stdout

    def _execute(self, work: pathlib.Path, release: dict | None, target: dict,
                 tag_objects: dict[str, dict] | None = None) -> subprocess.CompletedProcess[str]:
        (work / "eng").mkdir()
        shutil.copyfile(ROOT / "eng/release_contract.py", work / "eng/release_contract.py")
        binary = work / "bin"
        binary.mkdir()
        gh = binary / "gh"
        gh.write_text(
            "#!/usr/bin/env python3\nimport json, pathlib, sys\n"
            "responses = json.loads(pathlib.Path('github-fixtures.json').read_text(encoding='utf-8'))\n"
            "if len(sys.argv) != 3 or sys.argv[1] != 'api' or sys.argv[2] not in responses:\n"
            "    raise SystemExit('No synthetic GitHub response for this request')\n"
            "print(json.dumps(responses[sys.argv[2]]))\n",
            encoding="utf-8",
        )
        gh.chmod(0o755)
        root = f"repos/{self.repo}"
        fixtures = {f"{root}/git/ref/tags/{self.tag}": {"ref": f"refs/tags/{self.tag}", "object": target}}
        if release is not None:
            fixtures[f"{root}/releases/tags/{self.tag}"] = release
        for requested_sha, response in (tag_objects or {}).items():
            fixtures[f"{root}/git/tags/{requested_sha}"] = response
        (work / "github-fixtures.json").write_text(json.dumps(fixtures), encoding="utf-8")
        # Do not inherit credentials, GitHub endpoints, shell profiles, or Python overrides.
        environment = {"PATH": str(binary) + os.pathsep + os.environ["PATH"],
                       "REPOSITORY": self.repo, "VERSION": self.tag[1:], "DISPATCH_SHA": self.sha,
                       "GITHUB_STEP_SUMMARY": str(work / "summary")}
        return subprocess.run(["bash", "--noprofile", "--norc", "-c", self.script], cwd=work, env=environment,
                              capture_output=True, text=True, check=False, timeout=15)

    def test_publishes_evidence_for_lightweight_and_nested_annotated_tags(self) -> None:
        commit = {"type": "commit", "sha": self.sha}
        first_sha, second_sha = "b" * 40, "c" * 40
        first_target, second_target = ({"type": "tag", "sha": sha} for sha in (first_sha, second_sha))
        chain = {first_sha: {"sha": first_sha, "object": second_target},
                 second_sha: {"sha": second_sha, "object": commit}}
        for target, objects in ((commit, {}), (first_target, chain)):
            with self.subTest(tag_type=target["type"]), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                result = self._execute(work, self.release, target, objects)
                self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                self.assertEqual({"ok": True, "tag": self.tag, "source_sha": self.sha}, json.loads(result.stdout))
                evidence = work / "release-verification"
                self.assertEqual(self.release, json.loads((evidence / "github-release.json").read_text()))
                self.assertEqual({"ref": f"refs/tags/{self.tag}", "object": target},
                                 json.loads((evidence / "tag-ref.json").read_text()))
                self.assertEqual(list(objects.values()), json.loads((evidence / "tag-objects.json").read_text()))
                self.assertIn(f"Published {self.tag} from exact source {self.sha}.", (work / "summary").read_text())

    def test_fails_closed_before_writing_a_publication_summary(self) -> None:
        commit = {"type": "commit", "sha": self.sha}
        tag_sha = "b" * 40
        cases = (
            (None, commit, {}, "without the required GitHub Release"),
            ({**self.release, "immutable": False}, commit, {}, "metadata is mutable"),
            (self.release, {**commit, "sha": "c" * 40}, {}, "does not resolve to the exact dispatched SHA"),
            # jq accepts a numeric id, but the real Python validator requires an integer.
            ({**self.release, "id": 10.5}, commit, {}, "release contract rejected: GitHub Release API response has malformed id/assets"),
            # Bash resolves the commit, but Python must bind the returned tag object to the requested SHA.
            (self.release, {"type": "tag", "sha": tag_sha}, {tag_sha: {"sha": "c" * 40, "object": commit}},
             "release contract rejected: annotated tag API response does not match the requested object"),
        )
        for release, target, objects, error in cases:
            with self.subTest(error=error), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                result = self._execute(work, release, target, objects)
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                self.assertIn(error, result.stderr)
                self.assertFalse((work / "summary").exists())


@unittest.skipUnless(shutil.which("bash") and shutil.which("jq"), "workflow script requires bash and jq")
class ReleaseEvidenceWorkflowIncidentTests(unittest.TestCase):
    """DW-1739: guarantee a typed partial-publish incident on every post-publication verification failure."""

    sha = "a" * 40
    repo = "Hexalith/Hexalith.FrontComposer"
    version = "1.2.3"
    tag = "v1.2.3"

    @classmethod
    def _extract_step(cls, step_name: str) -> str:
        lines = EVIDENCE_WORKFLOW.read_text(encoding="utf-8").splitlines()
        step = lines.index(f"      - name: {step_name}")
        start = lines.index("        run: |", step) + 1
        script = []
        for line in lines[start:]:
            if line and not line.startswith("          "):
                break
            script.append(line[10:] if line.startswith("          ") else "")
        return "\n".join(script) + "\n"

    @classmethod
    def setUpClass(cls) -> None:
        cls.require_release_script = cls._extract_step("Require exact immutable GitHub Release")
        cls.download_assets_script = cls._extract_step("Download durable release assets")
        cls.verify_manifest_script = cls._extract_step("Verify sealed manifest over downloaded bytes")
        cls.reconcile_nuget_script = cls._extract_step("Download NuGet bytes and verify exact publication")
        cls.verify_signatures_script = cls._extract_step("Verify NuGet.org repository signatures of served bytes")
        cls.compose_ledger_script = cls._extract_step("Compose verification ledger record")

    def _stage_eng(self, work: pathlib.Path, *, include_evidence: bool = True) -> None:
        eng_dir = work / "eng"
        eng_dir.mkdir(parents=True, exist_ok=True)
        for name in (
            "release_contract.py",
            "release_disposition.py",
            "dependency_graph.py",
            "dependency_handoff.py",
            "workflow_source_closure.py",
        ):
            shutil.copyfile(ROOT / "eng" / name, eng_dir / name)
        if include_evidence:
            shutil.copyfile(ROOT / "eng/release_evidence.py", eng_dir / "release_evidence.py")

    def _run_step(
        self,
        work: pathlib.Path,
        script: str,
        *,
        extra_bin: pathlib.Path | None = None,
        extra_env: dict[str, str] | None = None,
    ) -> subprocess.CompletedProcess[str]:
        path_value = os.environ["PATH"]
        if extra_bin is not None:
            path_value = str(extra_bin) + os.pathsep + path_value
        env = {
            "PATH": path_value,
            "GITHUB_REPOSITORY": self.repo,
            "RELEASE_TAG": self.tag,
            "RELEASE_VERSION": self.version,
            "EXPECTED_SHA": self.sha,
            "UPSTREAM_RUN_ID": "99",
            "UPSTREAM_CONCLUSION": "success",
            "PYTHONDONTWRITEBYTECODE": "1",
        }
        if extra_env:
            env.update(extra_env)
        return subprocess.run(
            ["bash", "--noprofile", "--norc", "-c", script],
            cwd=work,
            env=env,
            capture_output=True,
            text=True,
            check=False,
            timeout=20,
        )

    def _assert_typed_incident(
        self,
        work: pathlib.Path,
        *,
        expected_phase: str,
        expected_contracts: set[str] | None = None,
    ) -> dict:
        incident_path = work / "verification-evidence/partial-publish-incident.json"
        self.assertTrue(incident_path.is_file(), "partial-publish-incident.json must be written on failure")
        payload = json.loads(incident_path.read_text(encoding="utf-8"))
        self.assertIsInstance(payload, dict)
        allowed = expected_contracts or {
            "frontcomposer.partial-publish-incident.v1",
            "frontcomposer.partial-publish-incident.v2",
        }
        self.assertIn(payload.get("decision_contract"), allowed)
        self.assertEqual("partial-publish-incident", payload.get("classification"))
        self.assertEqual(expected_phase, payload.get("failed_phase"))
        self.assertEqual(self.tag, payload.get("tag"))
        return payload

    def _assert_ledger_records_incident(self, work: pathlib.Path) -> dict:
        ledger_result = self._run_step(work, self.compose_ledger_script)
        self.assertEqual(0, ledger_result.returncode, ledger_result.stdout + ledger_result.stderr)
        ledger = json.loads((work / "verification-evidence/ledger-record.json").read_text(encoding="utf-8"))
        self.assertTrue(ledger["partial_publish_incident"])
        self.assertEqual("non-compliant", ledger["disposition"])
        return ledger

    def test_verify_manifest_failure_writes_typed_incident_and_noncompliant_ledger(self) -> None:
        cases = (
            ("missing-manifest", None, True),
            ("malformed-json", "{broken", True),
            ("non-object-json", "[]", True),
            ("invalid-seal", json.dumps({"manifest_schema": "hexalith.release-evidence.v3", "seal": {"hash": "0" * 64}}), True),
            ("helper-crash-fallback", "{broken", False),
        )
        for label, content, real_helper in cases:
            with self.subTest(label=label), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                self._stage_eng(work, include_evidence=real_helper)
                if not real_helper:
                    (work / "eng/release_evidence.py").write_text("import sys; sys.exit(2)\n", encoding="utf-8")
                (work / "release-evidence").mkdir()
                if content is not None:
                    (work / "release-evidence/sealed-manifest.json").write_text(content, encoding="utf-8")

                result = self._run_step(work, self.verify_manifest_script)
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                self.assertIn("Downloaded sealed manifest verification failed.", result.stderr)
                expected_contracts = (
                    {"frontcomposer.partial-publish-incident.v1"}
                    if real_helper
                    else {"frontcomposer.partial-publish-incident.v2"}
                )
                incident = self._assert_typed_incident(
                    work,
                    expected_phase="post-seal-verification",
                    expected_contracts=expected_contracts,
                )
                if not real_helper:
                    self.assertEqual(self.sha, incident["source_sha"])
                ledger = self._assert_ledger_records_incident(work)
                self.assertFalse(ledger["manifest_verified"])

    def test_reconcile_nuget_json_parse_and_shape_failures_write_typed_incident(self) -> None:
        valid_readiness = json.dumps({"classification": "ready", "publish_authorized": True})
        valid_checksums = json.dumps({"files": []})
        cases = (
            ("missing-manifest", None, valid_checksums, True, "downloaded sealed manifest could not be parsed as JSON"),
            ("malformed-manifest", "{not-json", valid_checksums, True, "downloaded sealed manifest could not be parsed as JSON"),
            ("non-object-manifest", "[]", valid_checksums, True, "downloaded sealed manifest must be a JSON object"),
            ("duplicate-key-manifest", '{"tag":"v1.2.3","tag":"v1.2.3"}', valid_checksums, True, "downloaded sealed manifest could not be parsed as JSON"),
            ("malformed-checksums", json.dumps({"tag": self.tag, "commit_sha": self.sha, "packages": []}), "{bad", True, "downloaded checksum evidence could not be parsed as JSON"),
            ("non-object-checksums", json.dumps({"tag": self.tag, "commit_sha": self.sha, "packages": []}), "null", True, "downloaded checksum evidence must be a JSON object"),
            ("non-dict-package-row", json.dumps({"tag": self.tag, "commit_sha": self.sha, "packages": ["bad"] * 8}), valid_checksums, True, "sealed manifest package row is malformed"),
            ("helper-crash-fallback", "{not-json", valid_checksums, False, "downloaded sealed manifest could not be parsed as JSON"),
        )
        for label, manifest_text, checksums_text, real_helper, expected_failure in cases:
            with self.subTest(label=label), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                self._stage_eng(work, include_evidence=real_helper)
                if not real_helper:
                    (work / "eng/release_evidence.py").write_text("import sys; sys.exit(2)\n", encoding="utf-8")
                evidence = work / "release-evidence"
                evidence.mkdir()
                (work / "downloaded/github").mkdir(parents=True)
                (evidence / "release-readiness.json").write_text(valid_readiness, encoding="utf-8")
                if manifest_text is not None:
                    (evidence / "sealed-manifest.json").write_text(manifest_text, encoding="utf-8")
                if checksums_text is not None:
                    (evidence / "checksums.json").write_text(checksums_text, encoding="utf-8")

                result = self._run_step(work, self.reconcile_nuget_script)
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                comparison = json.loads(
                    (work / "verification-evidence/published-byte-comparison.json").read_text(encoding="utf-8")
                )
                self.assertEqual("divergent", comparison["status"])
                self.assertTrue(
                    any(expected_failure in msg for msg in comparison["failures"]),
                    comparison["failures"],
                )
                expected_contracts = (
                    {"frontcomposer.partial-publish-incident.v1"}
                    if real_helper
                    else {"frontcomposer.partial-publish-incident.v2"}
                )
                incident = self._assert_typed_incident(
                    work,
                    expected_phase="post-seal-verification",
                    expected_contracts=expected_contracts,
                )
                if not real_helper:
                    self.assertEqual(self.sha, incident["source_sha"])
                ledger = self._assert_ledger_records_incident(work)
                self.assertFalse(ledger["published_bytes_verified"])

    def test_reconcile_nuget_malformed_package_content_stdout_writes_typed_incident(self) -> None:
        import hashlib

        for label, stdout_payload, expected_failure in (
            ("invalid-json", "{truncated", "package-content verification returned malformed JSON"),
            ("non-object-json", "[]", "package-content verification returned non-object JSON"),
        ):
            with self.subTest(label=label), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                self._stage_eng(work)
                # Stub package-content subcommand to exit 0 with malformed/non-object JSON stdout.
                (work / "eng/release_contract.py").write_text(
                    f"import sys\nprint({stdout_payload!r})\n",
                    encoding="utf-8",
                )
                site_dir = work / "site-stub"
                site_dir.mkdir()
                (site_dir / "sitecustomize.py").write_text(
                    "import io, urllib.request\n"
                    "class _Resp(io.BytesIO):\n"
                    "    def __enter__(self): return self\n"
                    "    def __exit__(self, *args): return False\n"
                    "urllib.request.urlopen = lambda url, timeout=60: _Resp(b'pkg-bytes')\n",
                    encoding="utf-8",
                )
                (work / "nupkgs").mkdir()
                (work / "downloaded/github").mkdir(parents=True)
                (work / "release-evidence").mkdir()
                pkg_bytes = b"candidate-bytes"
                pkg_hash = hashlib.sha256(pkg_bytes).hexdigest()
                rows = []
                for idx in range(8):
                    pkg_id = f"Hexalith.Pkg{idx}"
                    filename = f"{pkg_id}.{self.version}.nupkg"
                    (work / "nupkgs" / filename).write_bytes(pkg_bytes)
                    (work / "downloaded/github" / filename).write_bytes(pkg_bytes)
                    rows.append({
                        "package_id": pkg_id,
                        "version": self.version,
                        "artifact_path": f"nupkgs/{filename}",
                        "checksum": pkg_hash,
                        "symbol_artifact": "",
                    })
                sbom_bytes = b"{}\n"
                (work / "release-evidence/sbom.json").write_bytes(sbom_bytes)
                (work / "release-evidence/release-readiness.json").write_text(
                    json.dumps({"classification": "ready", "publish_authorized": True}),
                    encoding="utf-8",
                )
                (work / "release-evidence/checksums.json").write_text(
                    json.dumps({"files": []}),
                    encoding="utf-8",
                )
                (work / "release-evidence/sealed-manifest.json").write_text(
                    json.dumps({
                        "tag": self.tag,
                        "commit_sha": self.sha,
                        "sbom_hash": hashlib.sha256(sbom_bytes).hexdigest(),
                        "packages": rows,
                    }),
                    encoding="utf-8",
                )

                result = self._run_step(
                    work,
                    self.reconcile_nuget_script,
                    extra_env={"PYTHONPATH": str(site_dir)},
                )
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                comparison = json.loads(
                    (work / "verification-evidence/published-byte-comparison.json").read_text(encoding="utf-8")
                )
                self.assertEqual("divergent", comparison["status"])
                self.assertTrue(
                    any(expected_failure in msg for msg in comparison["failures"]),
                    comparison["failures"],
                )
                self._assert_typed_incident(work, expected_phase="post-seal-verification")
                self._assert_ledger_records_incident(work)

    def test_verify_repository_signatures_manifest_parse_failures_write_typed_incident(self) -> None:
        cases = (
            ("missing-manifest", 0, None, True),
            ("malformed-manifest-json", 0, "{bad", True),
            ("non-object-manifest", 0, "[]", True),
            ("wrong-package-count", 0, json.dumps({"packages": [{"package_id": "A"}] * 7}), True),
            ("empty-package-id", 0, json.dumps({"packages": [{"package_id": ""}] * 8}), True),
            ("multiline-package-id", 0, json.dumps({"packages": [{"package_id": "A\nB"}] * 8}), True),
            ("dotnet-verify-fails-with-malformed-manifest", 1, "{bad", True),
            ("helper-crash-fallback", 0, "{bad", False),
        )
        for label, dotnet_exit, manifest_text, real_helper in cases:
            with self.subTest(label=label), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                self._stage_eng(work, include_evidence=real_helper)
                if not real_helper:
                    (work / "eng/release_evidence.py").write_text("import sys; sys.exit(2)\n", encoding="utf-8")
                bin_dir = work / "bin"
                bin_dir.mkdir()
                dotnet = bin_dir / "dotnet"
                dotnet.write_text(f"#!/usr/bin/env bash\necho 'stub verify'\nexit {dotnet_exit}\n", encoding="utf-8")
                dotnet.chmod(0o755)
                (work / "downloaded/nuget").mkdir(parents=True)
                (work / "downloaded/nuget/a.nupkg").write_bytes(b"zip")
                (work / "release-evidence").mkdir()
                if manifest_text is not None:
                    (work / "release-evidence/sealed-manifest.json").write_text(manifest_text, encoding="utf-8")

                result = self._run_step(work, self.verify_signatures_script, extra_bin=bin_dir)
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                expected_contracts = (
                    {"frontcomposer.partial-publish-incident.v1"}
                    if real_helper
                    else {"frontcomposer.partial-publish-incident.v2"}
                )
                incident = self._assert_typed_incident(
                    work,
                    expected_phase="post-seal-verification",
                    expected_contracts=expected_contracts,
                )
                if not real_helper:
                    self.assertEqual(self.sha, incident["source_sha"])
                ledger = self._assert_ledger_records_incident(work)
                self.assertFalse(ledger["repository_signatures_verified"])

    def test_require_github_release_and_download_assets_failures_write_typed_incident(self) -> None:
        release = {
            "id": 10,
            "tag_name": self.tag,
            "draft": False,
            "immutable": True,
            "assets": [{"id": 1, "name": "pkg.nupkg"}],
        }
        annotated_sha = "b" * 40
        cases = (
            (
                "tag-ref-fetch-failure",
                {f"repos/{self.repo}/releases/tags/{self.tag}": json.dumps(release)},
                "tag-push",
            ),
            (
                "tag-ref-malformed-json",
                {
                    f"repos/{self.repo}/releases/tags/{self.tag}": json.dumps(release),
                    f"repos/{self.repo}/git/ref/tags/{self.tag}": "{malformed",
                },
                "tag-push",
            ),
            (
                "annotated-tag-fetch-failure",
                {
                    f"repos/{self.repo}/releases/tags/{self.tag}": json.dumps(release),
                    f"repos/{self.repo}/git/ref/tags/{self.tag}": json.dumps({
                        "ref": f"refs/tags/{self.tag}",
                        "object": {"type": "tag", "sha": annotated_sha},
                    }),
                },
                "tag-push",
            ),
            (
                "publication-contract-rejection",
                {
                    f"repos/{self.repo}/releases/tags/{self.tag}": json.dumps({**release, "id": 10.5}),
                    f"repos/{self.repo}/git/ref/tags/{self.tag}": json.dumps({
                        "ref": f"refs/tags/{self.tag}",
                        "object": {"type": "commit", "sha": self.sha},
                    }),
                },
                "github-release",
            ),
        )
        for label, responses, expected_phase in cases:
            with self.subTest(label=label), tempfile.TemporaryDirectory() as temporary:
                work = pathlib.Path(temporary)
                self._stage_eng(work)
                bin_dir = work / "bin"
                bin_dir.mkdir()
                (work / "gh-responses.json").write_text(json.dumps(responses), encoding="utf-8")
                gh = bin_dir / "gh"
                gh.write_text(
                    "#!/usr/bin/env python3\n"
                    "import json, pathlib, sys\n"
                    "data = json.loads(pathlib.Path('gh-responses.json').read_text(encoding='utf-8'))\n"
                    "if len(sys.argv) < 3 or sys.argv[1] != 'api' or sys.argv[2] not in data:\n"
                    "    raise SystemExit(1)\n"
                    "sys.stdout.write(data[sys.argv[2]])\n",
                    encoding="utf-8",
                )
                gh.chmod(0o755)
                result = self._run_step(work, self.require_release_script, extra_bin=bin_dir)
                self.assertEqual(1, result.returncode, result.stdout + result.stderr)
                incident = self._assert_typed_incident(
                    work,
                    expected_phase=expected_phase,
                    expected_contracts={"frontcomposer.partial-publish-incident.v2"},
                )
                self.assertEqual(self.sha, incident["source_sha"])
                self._assert_ledger_records_incident(work)

        with self.subTest(label="gh-release-download-failure"), tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            self._stage_eng(work)
            bin_dir = work / "bin"
            bin_dir.mkdir()
            gh = bin_dir / "gh"
            gh.write_text("#!/usr/bin/env bash\necho 'download failed' >&2\nexit 1\n", encoding="utf-8")
            gh.chmod(0o755)
            result = self._run_step(work, self.download_assets_script, extra_bin=bin_dir)
            self.assertEqual(1, result.returncode, result.stdout + result.stderr)
            self._assert_typed_incident(work, expected_phase="github-release")
            self._assert_ledger_records_incident(work)

    def _stage_eight_package_reconcile_fixture(self, work: pathlib.Path) -> dict[str, bytes]:
        """Stage eight valid unsigned candidate .nupkg/.snupkg files and return signed published payloads."""
        (work / "nupkgs").mkdir(parents=True, exist_ok=True)
        (work / "downloaded/github").mkdir(parents=True, exist_ok=True)
        (work / "release-evidence").mkdir(parents=True, exist_ok=True)

        def make_zip(members: dict[str, bytes]) -> bytes:
            buffer = io.BytesIO()
            with zipfile.ZipFile(buffer, "w", compression=zipfile.ZIP_STORED) as archive:
                for name, data in members.items():
                    archive.writestr(name, data)
            return buffer.getvalue()

        published_by_url: dict[str, bytes] = {}
        rows = []
        checksum_files = []
        for idx in range(8):
            pkg_id = f"Hexalith.Pkg{idx}"
            pkg_name = f"{pkg_id}.{self.version}.nupkg"
            sym_name = f"{pkg_id}.{self.version}.snupkg"
            members = {
                f"{pkg_id}.nuspec": f"<package><id>{pkg_id}</id></package>".encode("utf-8"),
                f"lib/net11.0/{pkg_id}.dll": f"dll-bytes-{idx}".encode("utf-8"),
            }
            candidate_bytes = make_zip(members)
            published_bytes = make_zip({**members, rc.NUGET_SIGNATURE_MEMBER: f"repo-sig-{idx}".encode("utf-8")})
            sym_bytes = make_zip({f"lib/net11.0/{pkg_id}.pdb": f"pdb-bytes-{idx}".encode("utf-8")})

            (work / "nupkgs" / pkg_name).write_bytes(candidate_bytes)
            (work / "downloaded/github" / pkg_name).write_bytes(candidate_bytes)
            (work / "nupkgs" / sym_name).write_bytes(sym_bytes)
            (work / "downloaded/github" / sym_name).write_bytes(sym_bytes)

            pkg_hash = hashlib.sha256(candidate_bytes).hexdigest()
            sym_hash = hashlib.sha256(sym_bytes).hexdigest()
            rows.append({
                "package_id": pkg_id,
                "version": self.version,
                "artifact_path": f"nupkgs/{pkg_name}",
                "checksum": pkg_hash,
                "symbol_artifact": f"nupkgs/{sym_name}",
                "symbol_checksum": sym_hash,
            })
            checksum_files.append({"path": f"nupkgs/{pkg_name}", "sha256": pkg_hash})
            checksum_files.append({"path": f"nupkgs/{sym_name}", "sha256": sym_hash})
            url = (
                f"https://api.nuget.org/v3-flatcontainer/"
                f"{pkg_id.lower()}/{self.version}/{pkg_id.lower()}.{self.version}.nupkg"
            )
            published_by_url[url] = published_bytes

        sbom_bytes = b'{"bomFormat":"CycloneDX"}\n'
        (work / "release-evidence/sbom.json").write_bytes(sbom_bytes)
        (work / "release-evidence/release-readiness.json").write_text(
            json.dumps({"classification": "ready", "publish_authorized": True}),
            encoding="utf-8",
        )
        (work / "release-evidence/checksums.json").write_text(
            json.dumps({"files": checksum_files}),
            encoding="utf-8",
        )
        (work / "release-evidence/sealed-manifest.json").write_text(
            json.dumps({
                "tag": self.tag,
                "commit_sha": self.sha,
                "sbom_hash": hashlib.sha256(sbom_bytes).hexdigest(),
                "packages": rows,
            }),
            encoding="utf-8",
        )
        return published_by_url

    def test_reconcile_nuget_polling_shares_one_global_deadline_across_all_eight_packages(self) -> None:
        """DW-1740: all eight packages share one bounded global polling budget and persist incident evidence."""
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            self._stage_eng(work)
            self._stage_eight_package_reconcile_fixture(work)
            site_dir = work / "site-stub"
            site_dir.mkdir()
            telemetry_path = work / "poll-telemetry.json"
            (site_dir / "sitecustomize.py").write_text(
                "import atexit, json, pathlib, sys, time, urllib.error, urllib.request\n"
                "if sys.argv and sys.argv[0] == '-':\n"
                "    start = 1000.0\n"
                "    clock = [start]\n"
                "    sleeps = []\n"
                "    requests = []\n"
                "    def fake_monotonic():\n"
                "        return clock[0]\n"
                "    def fake_sleep(seconds):\n"
                "        begin = clock[0]\n"
                "        clock[0] += seconds\n"
                "        sleeps.append({'start': begin, 'seconds': seconds, 'end': clock[0]})\n"
                "    def fake_urlopen(url, timeout=60):\n"
                "        begin = clock[0]\n"
                "        clock[0] += 1.0\n"
                "        requests.append({'url': url, 'timeout': timeout, 'start': begin, 'end': clock[0]})\n"
                "        raise urllib.error.HTTPError(url, 404, 'Not Found', {}, None)\n"
                "    time.monotonic = fake_monotonic\n"
                "    time.sleep = fake_sleep\n"
                "    urllib.request.urlopen = fake_urlopen\n"
                f"    atexit.register(lambda: pathlib.Path({str(telemetry_path)!r}).write_text("
                "json.dumps({'start': start, 'end': clock[0], 'sleeps': sleeps, 'requests': requests}), encoding='utf-8'))\n",
                encoding="utf-8",
            )

            result = self._run_step(
                work,
                self.reconcile_nuget_script,
                extra_env={"PYTHONPATH": str(site_dir)},
            )
            self.assertEqual(1, result.returncode, result.stdout + result.stderr)

            telemetry = json.loads(telemetry_path.read_text(encoding="utf-8"))
            global_budget = 15 * 60
            elapsed = telemetry["end"] - telemetry["start"]
            self.assertGreater(elapsed, 0)
            self.assertLessEqual(
                elapsed,
                global_budget,
                f"all 8 unavailable packages must finish within one {global_budget}s global budget, got {elapsed}s",
            )
            deadline = telemetry["start"] + global_budget
            self.assertTrue(telemetry["sleeps"], "expected backoff sleeps during polling")
            for entry in telemetry["sleeps"]:
                self.assertGreater(entry["seconds"], 0)
                self.assertLessEqual(entry["end"], deadline + 1e-6)
            for entry in telemetry["requests"]:
                self.assertGreater(entry["timeout"], 0)
                self.assertLessEqual(entry["timeout"], 60)
                self.assertLessEqual(entry["start"] + entry["timeout"], deadline + 1e-6)

            comparison = json.loads(
                (work / "verification-evidence/published-byte-comparison.json").read_text(encoding="utf-8")
            )
            self.assertEqual("divergent", comparison["status"])
            self.assertEqual([], comparison["packages"])
            for idx in range(8):
                pkg_id = f"Hexalith.Pkg{idx}"
                self.assertTrue(
                    any(pkg_id in msg and "global polling budget exhausted" in msg for msg in comparison["failures"]),
                    comparison["failures"],
                )
            self._assert_typed_incident(work, expected_phase="post-seal-verification")
            ledger = self._assert_ledger_records_incident(work)
            self.assertFalse(ledger["published_bytes_verified"])

    def test_reconcile_nuget_polling_clamps_timeout_and_fails_remaining_packages_fast_after_exhaustion(self) -> None:
        """DW-1740: slow requests clamp urlopen timeout to remaining budget and exhausted budget skips remaining network waits."""
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            self._stage_eng(work)
            self._stage_eight_package_reconcile_fixture(work)
            site_dir = work / "site-stub"
            site_dir.mkdir()
            telemetry_path = work / "poll-telemetry.json"
            (site_dir / "sitecustomize.py").write_text(
                "import atexit, json, pathlib, sys, time, urllib.error, urllib.request\n"
                "if sys.argv and sys.argv[0] == '-':\n"
                "    start = 5000.0\n"
                "    clock = [start]\n"
                "    sleeps = []\n"
                "    requests = []\n"
                "    def fake_monotonic():\n"
                "        return clock[0]\n"
                "    def fake_sleep(seconds):\n"
                "        begin = clock[0]\n"
                "        clock[0] += seconds\n"
                "        sleeps.append({'start': begin, 'seconds': seconds, 'end': clock[0]})\n"
                "    def fake_urlopen(url, timeout=60):\n"
                "        begin = clock[0]\n"
                "        # Consume min(55s, timeout) per attempt so the final attempt observes timeout < 60 and hits deadline.\n"
                "        duration = min(55.0, float(timeout))\n"
                "        clock[0] += duration\n"
                "        requests.append({'url': url, 'timeout': timeout, 'start': begin, 'end': clock[0]})\n"
                "        if duration < 55.0:\n"
                "            raise TimeoutError('socket timed out at remaining deadline')\n"
                "        raise urllib.error.HTTPError(url, 404, 'Not Found', {}, None)\n"
                "    time.monotonic = fake_monotonic\n"
                "    time.sleep = fake_sleep\n"
                "    urllib.request.urlopen = fake_urlopen\n"
                f"    atexit.register(lambda: pathlib.Path({str(telemetry_path)!r}).write_text("
                "json.dumps({'start': start, 'end': clock[0], 'sleeps': sleeps, 'requests': requests}), encoding='utf-8'))\n",
                encoding="utf-8",
            )

            result = self._run_step(
                work,
                self.reconcile_nuget_script,
                extra_env={"PYTHONPATH": str(site_dir)},
            )
            self.assertEqual(1, result.returncode, result.stdout + result.stderr)

            telemetry = json.loads(telemetry_path.read_text(encoding="utf-8"))
            global_budget = 15 * 60
            deadline = telemetry["start"] + global_budget
            self.assertLessEqual(telemetry["end"] - telemetry["start"], global_budget + 1e-6)
            # Clamped urlopen timeout (< 60) must have been passed when remaining budget fell below 60s.
            clamped = [entry for entry in telemetry["requests"] if entry["timeout"] < 60]
            self.assertTrue(clamped, f"expected at least one clamped urlopen timeout < 60: {telemetry['requests']}")
            for entry in telemetry["requests"]:
                self.assertGreater(entry["timeout"], 0)
                self.assertLessEqual(entry["start"] + entry["timeout"], deadline + 1e-6)
                # Only Hexalith.Pkg0 should have been requested; once Pkg0 exhausted the global deadline,
                # Pkg1..Pkg7 must fail fast with zero network calls or sleeps.
                self.assertIn("hexalith.pkg0", entry["url"], f"unexpected request after exhaustion: {entry}")
            for entry in telemetry["sleeps"]:
                self.assertLessEqual(entry["end"], deadline + 1e-6)

            comparison = json.loads(
                (work / "verification-evidence/published-byte-comparison.json").read_text(encoding="utf-8")
            )
            self.assertEqual("divergent", comparison["status"])
            self.assertIn(
                "Hexalith.Pkg0: NuGet package unavailable (TimeoutError; global polling budget exhausted)",
                comparison["failures"],
            )
            for idx in range(1, 8):
                self.assertIn(
                    f"Hexalith.Pkg{idx}: NuGet package unavailable (global polling budget exhausted)",
                    comparison["failures"],
                )
            self._assert_typed_incident(work, expected_phase="post-seal-verification")
            self._assert_ledger_records_incident(work)

    def test_reconcile_nuget_polling_succeeds_after_transient_retries_within_global_budget(self) -> None:
        """DW-1740: transient 404/network/HTTPException retries within the global budget still verify all 8 packages."""
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            self._stage_eng(work)
            published_by_url = self._stage_eight_package_reconcile_fixture(work)
            payload_dir = work / "nuget-payloads"
            payload_dir.mkdir()
            url_map = {}
            for idx, (url, data) in enumerate(published_by_url.items()):
                path = payload_dir / f"pkg{idx}.nupkg"
                path.write_bytes(data)
                url_map[url] = str(path)
            (work / "nuget-map.json").write_text(json.dumps(url_map), encoding="utf-8")

            site_dir = work / "site-stub"
            site_dir.mkdir()
            telemetry_path = work / "poll-telemetry.json"
            (site_dir / "sitecustomize.py").write_text(
                "import atexit, http.client, io, json, pathlib, sys, time, urllib.error, urllib.request\n"
                "if sys.argv and sys.argv[0] == '-':\n"
                "    start = 2000.0\n"
                "    clock = [start]\n"
                "    attempts = {}\n"
                "    sleeps = []\n"
                "    url_map = json.loads(pathlib.Path('nuget-map.json').read_text(encoding='utf-8'))\n"
                "    class _Resp(io.BytesIO):\n"
                "        def __enter__(self): return self\n"
                "        def __exit__(self, *args): return False\n"
                "    def fake_monotonic():\n"
                "        return clock[0]\n"
                "    def fake_sleep(seconds):\n"
                "        clock[0] += seconds\n"
                "        sleeps.append(seconds)\n"
                "    def fake_urlopen(url, timeout=60):\n"
                "        count = attempts.get(url, 0) + 1\n"
                "        attempts[url] = count\n"
                "        clock[0] += 0.5\n"
                "        if 'hexalith.pkg0' in url and count <= 2:\n"
                "            raise urllib.error.HTTPError(url, 404, 'Not Found', {}, None)\n"
                "        if 'hexalith.pkg1' in url and count == 1:\n"
                "            raise urllib.error.URLError('transient reset')\n"
                "        if 'hexalith.pkg1' in url and count == 2:\n"
                "            raise http.client.IncompleteRead(b'partial')\n"
                "        return _Resp(pathlib.Path(url_map[url]).read_bytes())\n"
                "    time.monotonic = fake_monotonic\n"
                "    time.sleep = fake_sleep\n"
                "    urllib.request.urlopen = fake_urlopen\n"
                f"    atexit.register(lambda: pathlib.Path({str(telemetry_path)!r}).write_text("
                "json.dumps({'start': start, 'end': clock[0], 'sleeps': sleeps, 'attempts': attempts}), encoding='utf-8'))\n",
                encoding="utf-8",
            )

            result = self._run_step(
                work,
                self.reconcile_nuget_script,
                extra_env={"PYTHONPATH": str(site_dir)},
            )
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)

            telemetry = json.loads(telemetry_path.read_text(encoding="utf-8"))
            self.assertEqual([30, 30, 30, 30], telemetry["sleeps"])
            self.assertLess(telemetry["end"] - telemetry["start"], 15 * 60)

            comparison = json.loads(
                (work / "verification-evidence/published-byte-comparison.json").read_text(encoding="utf-8")
            )
            self.assertEqual("verified", comparison["status"])
            self.assertEqual([], comparison["failures"])
            self.assertEqual(8, len(comparison["packages"]))
            self.assertFalse((work / "verification-evidence/partial-publish-incident.json").exists())

    def test_reconcile_nuget_polling_fails_immediately_on_non_404_http_error(self) -> None:
        """DW-1740: non-404 HTTP errors fail fast without sleeping while remaining packages still verify."""
        with tempfile.TemporaryDirectory() as temporary:
            work = pathlib.Path(temporary)
            self._stage_eng(work)
            published_by_url = self._stage_eight_package_reconcile_fixture(work)
            payload_dir = work / "nuget-payloads"
            payload_dir.mkdir()
            url_map = {}
            for idx, (url, data) in enumerate(published_by_url.items()):
                path = payload_dir / f"pkg{idx}.nupkg"
                path.write_bytes(data)
                url_map[url] = str(path)
            (work / "nuget-map.json").write_text(json.dumps(url_map), encoding="utf-8")

            site_dir = work / "site-stub"
            site_dir.mkdir()
            telemetry_path = work / "poll-telemetry.json"
            (site_dir / "sitecustomize.py").write_text(
                "import atexit, io, json, pathlib, sys, time, urllib.error, urllib.request\n"
                "if sys.argv and sys.argv[0] == '-':\n"
                "    sleeps = []\n"
                "    url_map = json.loads(pathlib.Path('nuget-map.json').read_text(encoding='utf-8'))\n"
                "    class _Resp(io.BytesIO):\n"
                "        def __enter__(self): return self\n"
                "        def __exit__(self, *args): return False\n"
                "    time.sleep = lambda seconds: sleeps.append(seconds)\n"
                "    def fake_urlopen(url, timeout=60):\n"
                "        if 'hexalith.pkg0' in url:\n"
                "            raise urllib.error.HTTPError(url, 500, 'Internal Server Error', {}, None)\n"
                "        return _Resp(pathlib.Path(url_map[url]).read_bytes())\n"
                "    urllib.request.urlopen = fake_urlopen\n"
                f"    atexit.register(lambda: pathlib.Path({str(telemetry_path)!r}).write_text("
                "json.dumps({'sleeps': sleeps}), encoding='utf-8'))\n",
                encoding="utf-8",
            )

            result = self._run_step(
                work,
                self.reconcile_nuget_script,
                extra_env={"PYTHONPATH": str(site_dir)},
            )
            self.assertEqual(1, result.returncode, result.stdout + result.stderr)

            telemetry = json.loads(telemetry_path.read_text(encoding="utf-8"))
            self.assertEqual([], telemetry["sleeps"])
            comparison = json.loads(
                (work / "verification-evidence/published-byte-comparison.json").read_text(encoding="utf-8")
            )
            self.assertEqual("divergent", comparison["status"])
            self.assertEqual(7, len(comparison["packages"]))
            self.assertEqual(
                ["Hexalith.Pkg0: NuGet package unavailable (HTTP 500)"],
                comparison["failures"],
            )
            self._assert_typed_incident(work, expected_phase="post-seal-verification")
            self._assert_ledger_records_incident(work)


DEPENDENCY_REVIEW_WORKFLOW = ROOT / ".github" / "workflows" / "dependency-review.yml"
_DEPENDENCY_REVIEW_USES_LINE_RE = re.compile(r"^\s*(?:-\s*)?uses\s*:\s*(?P<value>.+?)\s*$")
_DEPENDENCY_REVIEW_PINNED_RE = re.compile(
    r"^Hexalith/Hexalith\.Builds/\.github/workflows/dependency-review\.yml@(?P<sha>[0-9a-f]{40})$"
)
_BUILDS_REF_RE = re.compile(r"Hexalith/Hexalith\.Builds/[^\s'\",}\]]+")
_LS_TREE_BLOB_RE = re.compile(r"^100644 blob [0-9a-f]{40}\t\.github/workflows/dependency-review\.yml$")


def _extract_dependency_review_pinned_sha(workflow_text: str) -> str:
    """Validate that dependency-review.yml pins its Hexalith.Builds reusable workflow to a 40-hex commit SHA."""
    uses_values: list[str] = []
    builds_refs: list[str] = []
    for raw_line in workflow_text.splitlines():
        stripped = raw_line.lstrip()
        if not stripped or stripped.startswith("#"):
            continue
        code_part = re.split(r"\s+#", raw_line, maxsplit=1)[0]
        builds_refs.extend(_BUILDS_REF_RE.findall(code_part))
        match = _DEPENDENCY_REVIEW_USES_LINE_RE.match(code_part)
        if match is not None:
            value = match.group("value").strip()
            if len(value) >= 2 and value[0] == value[-1] and value[0] in {"'", '"'}:
                value = value[1:-1]
            uses_values.append(value)
    if len(uses_values) != 1:
        raise AssertionError(
            f"dependency-review.yml must declare exactly one uses: entry; found {uses_values!r}"
        )
    pin_match = _DEPENDENCY_REVIEW_PINNED_RE.fullmatch(uses_values[0])
    if pin_match is None:
        raise AssertionError(
            "dependency-review.yml must pin Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml "
            f"to a lowercase 40-hex commit SHA (never @main or a mutable ref); found {uses_values[0]!r}"
        )
    if builds_refs != uses_values:
        raise AssertionError(
            f"dependency-review.yml contains unexpected Hexalith.Builds references: {builds_refs!r}"
        )
    sha = pin_match.group("sha")
    if sha == "0" * 40:
        raise AssertionError("dependency-review.yml must not use the all-zero commit SHA")
    return sha


class DependencyReviewWorkflowPinTests(unittest.TestCase):
    """DW-1585: Ensure dependency-review.yml pins its Hexalith.Builds reusable workflow immutably."""

    def test_checked_in_dependency_review_workflow_pins_immutable_builds_commit(self) -> None:
        text = DEPENDENCY_REVIEW_WORKFLOW.read_text(encoding="utf-8")
        pinned_sha = _extract_dependency_review_pinned_sha(text)

        builds_submodule = ROOT / "references" / "Hexalith.Builds"
        if not (builds_submodule / ".git").exists():
            return

        commit_check = subprocess.run(
            ["git", "-C", str(builds_submodule), "cat-file", "-e", f"{pinned_sha}^{{commit}}"],
            capture_output=True,
            text=True,
            check=False,
        )
        if commit_check.returncode != 0:
            shallow = subprocess.run(
                ["git", "-C", str(builds_submodule), "rev-parse", "--is-shallow-repository"],
                capture_output=True,
                text=True,
                check=False,
            )
            if shallow.returncode == 0 and shallow.stdout.strip() == "true":
                # Shallow submodule checkouts (e.g., --depth 1 after a future catalog-only Builds advance)
                # only hold the current submodule HEAD commit; skip object-store verification in that case.
                return
            self.fail(
                f"Pinned Hexalith.Builds commit {pinned_sha} does not exist in {builds_submodule}: "
                f"{commit_check.stderr.strip()}"
            )

        ls_tree = subprocess.run(
            [
                "git",
                "-C",
                str(builds_submodule),
                "ls-tree",
                pinned_sha,
                ".github/workflows/dependency-review.yml",
            ],
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, ls_tree.returncode, ls_tree.stderr)
        self.assertRegex(
            ls_tree.stdout.strip(),
            _LS_TREE_BLOB_RE,
            "Pinned Hexalith.Builds commit must contain .github/workflows/dependency-review.yml as a regular blob.",
        )

        target = subprocess.run(
            [
                "git",
                "-C",
                str(builds_submodule),
                "show",
                f"{pinned_sha}:.github/workflows/dependency-review.yml",
            ],
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(0, target.returncode, target.stderr)
        self.assertIn("workflow_call:", target.stdout)

    def test_dependency_review_pin_validator_rejects_mutable_and_malformed_refs(self) -> None:
        base = (
            "name: Dependency Review\n"
            "on:\n"
            "  pull_request:\n"
            "    branches: [main]\n"
            "jobs:\n"
            "  dependency-review:\n"
            "    uses: {uses}\n"
        )
        invalid_uses = [
            "Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@main",
            "Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@v6.15.2",
            "Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@e4c75d97",
            "Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@" + "A" * 40,
            "Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@" + "0" * 40,
            "Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@${{ inputs.ref }}",
            "Hexalith/Hexalith.Builds/.github/workflows/other.yml@" + "a" * 40,
        ]
        for uses in invalid_uses:
            with self.subTest(uses=uses):
                with self.assertRaises(AssertionError):
                    _extract_dependency_review_pinned_sha(base.format(uses=uses))

        with self.subTest(case="missing-uses"):
            with self.assertRaises(AssertionError):
                _extract_dependency_review_pinned_sha("name: Dependency Review\njobs:\n  dependency-review: {}\n")

        with self.subTest(case="duplicate-uses"):
            duplicate = (
                base.format(uses="Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@" + "a" * 40)
                + "  second:\n"
                + "    uses: Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@main\n"
            )
            with self.assertRaises(AssertionError):
                _extract_dependency_review_pinned_sha(duplicate)

        with self.subTest(case="flow-style-mutable-ref"):
            flow_style = (
                base.format(uses="Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@" + "a" * 40)
                + "  second: { uses: Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@main }\n"
            )
            with self.assertRaises(AssertionError):
                _extract_dependency_review_pinned_sha(flow_style)

        valid_with_comment = (
            "jobs:\n"
            "  dependency-review:\n"
            "    # Never use @main here\n"
            "    uses: Hexalith/Hexalith.Builds/.github/workflows/dependency-review.yml@" + "a" * 40 + " # pinned\n"
        )
        self.assertEqual("a" * 40, _extract_dependency_review_pinned_sha(valid_with_comment))


if __name__ == "__main__":
    unittest.main()
