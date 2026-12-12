from __future__ import annotations

import json
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / ".github/scripts/ci_governance.py"
FIXTURES = ROOT / "tests/ci-governance/fixtures/mtp-quarantine"


class QuarantineMtpEvidenceTests(unittest.TestCase):
    def _summarize(self, fixture: str | None) -> tuple[subprocess.CompletedProcess[str], dict, str]:
        with tempfile.TemporaryDirectory() as temporary:
            work = Path(temporary)
            results = work / "results"
            if fixture is None:
                results.mkdir()
            else:
                shutil.copytree(FIXTURES / fixture, results)
            markdown = work / "summary.md"
            payload = work / "summary.json"
            completed = subprocess.run(
                [
                    "python3",
                    str(SCRIPT),
                    "summarize-quarantine",
                    "--results-dir",
                    str(results),
                    "--markdown",
                    str(markdown),
                    "--json",
                    str(payload),
                    "--sha",
                    "a" * 40,
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            return completed, json.loads(payload.read_text(encoding="utf-8")), markdown.read_text(encoding="utf-8")

    def test_nested_unique_mtp_reports_aggregate_all_outcomes(self) -> None:
        completed, payload, markdown = self._summarize("nested-a")
        with tempfile.TemporaryDirectory() as temporary:
            combined = Path(temporary)
            shutil.copytree(FIXTURES / "nested-a", combined / "a")
            shutil.copytree(FIXTURES / "nested-b", combined / "b")
            output = combined / "output"
            output.mkdir()
            process = subprocess.run(
                [
                    "python3",
                    str(SCRIPT),
                    "summarize-quarantine",
                    "--results-dir",
                    str(combined),
                    "--markdown",
                    str(output / "summary.md"),
                    "--json",
                    str(output / "summary.json"),
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            combined_payload = json.loads((output / "summary.json").read_text(encoding="utf-8"))

        self.assertEqual(0, completed.returncode, completed.stderr)
        self.assertEqual(2, payload["total"])
        self.assertEqual(0, process.returncode, process.stderr)
        self.assertEqual("advisory quarantine failure", combined_payload["classification"])
        self.assertEqual(3, combined_payload["total"])
        self.assertEqual(2, combined_payload["passed"])
        self.assertEqual(1, combined_payload["failed"])
        self.assertEqual(
            {"Fixtures.ModuleA.Passes", "Fixtures.ModuleA.Fails", "Fixtures.ModuleB.AlsoPasses"},
            {result["identity"] for result in combined_payload["results"]},
        )
        self.assertIn("Total: 2", markdown)

    def test_present_zero_test_mtp_report_is_valid_zero_quarantined(self) -> None:
        completed, payload, markdown = self._summarize("zero")

        self.assertEqual(0, completed.returncode, completed.stderr)
        self.assertEqual("zero-quarantined", payload["classification"])
        self.assertEqual(0, payload["total"])
        self.assertEqual([], payload["diagnostics"])
        self.assertIn("Classification: **zero-quarantined**", markdown)

    def test_missing_trx_is_invalid_missing_evidence(self) -> None:
        completed, payload, markdown = self._summarize(None)

        self.assertEqual(1, completed.returncode)
        self.assertEqual("missing evidence", payload["classification"])
        self.assertIn("No quarantine TRX files were found.", payload["diagnostics"])
        self.assertIn("no valid execution evidence", markdown)

    def test_malformed_trx_is_invalid_evidence(self) -> None:
        completed, payload, markdown = self._summarize("malformed")

        self.assertEqual(1, completed.returncode)
        self.assertEqual("invalid evidence", payload["classification"])
        self.assertTrue(any("root element must be TestRun" in item for item in payload["diagnostics"]))
        self.assertIn("Invalid evidence", markdown)


class MtpLaneEvidenceTests(unittest.TestCase):
    def _validate(
        self,
        fixture_names: tuple[str, ...],
        *arguments: str,
        coverage: str | None = None,
    ) -> tuple[subprocess.CompletedProcess[str], dict]:
        with tempfile.TemporaryDirectory() as temporary:
            work = Path(temporary)
            results = work / "results"
            results.mkdir()
            for index, fixture_name in enumerate(fixture_names):
                shutil.copytree(FIXTURES / fixture_name, results / f"nested-{index}")
            command = [
                "python3",
                str(SCRIPT),
                "validate-mtp-evidence",
                "--results-dir",
                str(results),
                *arguments,
            ]
            if coverage is not None:
                coverage_dir = work / "coverage"
                coverage_dir.mkdir()
                (coverage_dir / "module.cobertura.xml").write_text(coverage, encoding="utf-8")
                command.extend(
                    [
                        "--coverage-dir",
                        str(coverage_dir),
                        "--expected-coverage-files",
                        "1",
                    ]
                )
            completed = subprocess.run(
                command,
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            return completed, json.loads(completed.stdout)

    def test_nested_reports_are_distinct_modules_with_nonzero_aggregate(self) -> None:
        completed, payload = self._validate(
            ("nested-a", "nested-b"),
            "--expected-trx-files",
            "2",
            "--require-tests",
            "--require-distinct-modules",
        )

        self.assertEqual(0, completed.returncode, completed.stderr)
        self.assertEqual(3, payload["total"])
        self.assertEqual(["module-a.dll", "module-b.dll"], payload["modules"])

    def test_missing_malformed_and_zero_test_reports_fail_closed(self) -> None:
        cases = (
            ((), ("--expected-trx-files", "1"), "expected 1 distinct TRX files"),
            (("malformed",), ("--require-tests",), "root element must be TestRun"),
            (("zero",), ("--require-tests",), "aggregate TRX total must be greater than zero"),
        )
        for fixtures, arguments, diagnostic in cases:
            with self.subTest(diagnostic=diagnostic):
                completed, payload = self._validate(fixtures, *arguments)
                self.assertEqual(1, completed.returncode)
                self.assertTrue(any(diagnostic in item for item in payload["diagnostics"]), payload)

    def test_exact_test_identity_allowlist_fails_closed(self) -> None:
        expected = (
            "Fixtures.Heavy.FirstProof",
            "Fixtures.Heavy.SecondProof",
        )
        completed, payload = self._validate(
            ("heavy-pass",),
            "--expected-test",
            expected[0],
            "--expected-test",
            expected[1],
        )
        self.assertEqual(0, completed.returncode, payload)
        self.assertEqual(list(expected), payload["tests"])

        for supplied in (
            (expected[0],),
            (*expected, "Fixtures.Heavy.Unexpected"),
        ):
            with self.subTest(supplied=supplied):
                arguments = tuple(
                    argument
                    for identity in supplied
                    for argument in ("--expected-test", identity)
                )
                completed, payload = self._validate(("heavy-pass",), *arguments)
                self.assertEqual(1, completed.returncode)
                self.assertTrue(
                    any("exact test identity mismatch" in item for item in payload["diagnostics"]),
                    payload,
                )

    def test_expected_tests_must_report_passing_outcomes(self) -> None:
        """A named but skipped or failed proof must not authenticate the lane."""

        for fixture, outcome in (("heavy-skipped", "NotExecuted"), ("nested-a", "Failed")):
            with self.subTest(fixture=fixture):
                identities = (
                    ("Fixtures.Heavy.FirstProof", "Fixtures.Heavy.SecondProof")
                    if fixture == "heavy-skipped"
                    else ("Fixtures.ModuleA.Fails", "Fixtures.ModuleA.Passes")
                )
                arguments = tuple(
                    argument
                    for identity in identities
                    for argument in ("--expected-test", identity)
                )
                completed, payload = self._validate((fixture,), "--require-tests", *arguments)
                self.assertEqual(1, completed.returncode, payload)
                self.assertFalse(
                    any("exact test identity mismatch" in item for item in payload["diagnostics"]),
                    payload,
                )
                self.assertTrue(
                    any(
                        "expected tests must all report Passed" in item and outcome in item
                        for item in payload["diagnostics"]
                    ),
                    payload,
                )

    def test_per_test_roll_up_is_scoped_to_allowlisted_lanes(self) -> None:
        """The solution default lane must not dump every identity it ran."""

        completed, payload = self._validate(("nested-a",), "--require-tests")
        self.assertEqual(0, completed.returncode, payload)
        self.assertEqual(2, payload["total"])
        self.assertEqual([], payload["tests"])

    def test_coverage_requires_parseable_report_with_measured_lines(self) -> None:
        valid = """<?xml version="1.0"?><coverage lines-valid="1"><packages><package><classes><class><lines><line number="1" hits="1" /></lines></class></classes></package></packages></coverage>"""
        completed, payload = self._validate(("nested-a",), "--require-tests", coverage=valid)
        self.assertEqual(0, completed.returncode, payload)

        for coverage in ("<not-coverage />", "<coverage lines-valid=\"0\" />", "<coverage"):
            with self.subTest(coverage=coverage):
                completed, payload = self._validate(("nested-a",), "--require-tests", coverage=coverage)
                self.assertEqual(1, completed.returncode)
                self.assertTrue(
                    any("malformed or empty Cobertura" in item for item in payload["diagnostics"]),
                    payload,
                )


LLM_BENCHMARK_SCRIPT = ROOT / "eng/llm_benchmark.py"


class QuarantineReintroductionEvidenceBuilderTests(unittest.TestCase):
    def _build(
        self,
        summary_content: str | None,
        *,
        preexisting_evidence: bool = False,
        sha: str = "b" * 40,
    ) -> tuple[subprocess.CompletedProcess[str], Path, Path]:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        work = Path(temporary.name)
        summary_path = work / "quarantine-summary.json"
        if summary_content is not None:
            summary_path.write_text(summary_content, encoding="utf-8")
        evidence_path = work / "reintroduction-evidence.json"
        if preexisting_evidence:
            evidence_path.write_text('{"stale": true}\n', encoding="utf-8")
        decision_path = work / "reintroduction-decision.json"
        completed = subprocess.run(
            [
                "python3",
                str(SCRIPT),
                "build-reintroduction-evidence",
                "--summary",
                str(summary_path),
                "--sha",
                sha,
                "--output-evidence",
                str(evidence_path),
                "--output-decision",
                str(decision_path),
            ],
            cwd=ROOT,
            text=True,
            capture_output=True,
            check=False,
        )
        return completed, evidence_path, decision_path

    def test_missing_or_malformed_summary_writes_honest_decision_and_clears_stale_evidence(self) -> None:
        cases = (
            ("missing", None, "missing evidence"),
            ("malformed-json", "{not-json", "invalid evidence"),
            ("non-object-json", "[]", "invalid evidence"),
            (
                "missing-evidence-classification",
                json.dumps(
                    {
                        "classification": "missing evidence",
                        "diagnostics": ["No quarantine TRX files were found."],
                        "results": [],
                    }
                ),
                "missing evidence",
            ),
            (
                "invalid-evidence-classification",
                json.dumps(
                    {
                        "classification": "invalid evidence",
                        "diagnostics": ["malformed TRX"],
                        "results": [],
                    }
                ),
                "invalid evidence",
            ),
        )
        for label, content, expected_classification in cases:
            with self.subTest(case=label):
                completed, evidence_path, decision_path = self._build(
                    content,
                    preexisting_evidence=True,
                )
                self.assertEqual(0, completed.returncode, completed.stderr)
                self.assertFalse(evidence_path.exists(), "stale evidence must be removed")
                decision = json.loads(decision_path.read_text(encoding="utf-8"))
                self.assertEqual("missing-or-invalid-evidence", decision["action"])
                self.assertEqual(expected_classification, decision["classification"])

    def test_zero_quarantined_classification_records_no_quarantined_tests(self) -> None:
        completed, evidence_path, decision_path = self._build(
            json.dumps({"classification": "zero-quarantined", "diagnostics": [], "results": []})
        )
        self.assertEqual(0, completed.returncode, completed.stderr)
        self.assertFalse(evidence_path.exists())
        decision = json.loads(decision_path.read_text(encoding="utf-8"))
        self.assertEqual("no-quarantined-tests", decision["action"])

    def test_valid_quarantined_results_emit_evidence_consumable_by_reintroduction(self) -> None:
        summary = {
            "classification": "quarantine pass",
            "diagnostics": [],
            "results": [
                {"identity": "Tests.Sample.FlakyOne", "outcome": "Passed"},
                {"identity": "Tests.Sample.FlakyTwo", "outcome": "Failed"},
            ],
        }
        completed, evidence_path, decision_path = self._build(json.dumps(summary), sha="c" * 40)
        self.assertEqual(0, completed.returncode, completed.stderr)
        self.assertTrue(evidence_path.is_file())
        self.assertFalse(decision_path.exists())
        payload = json.loads(evidence_path.read_text(encoding="utf-8"))
        self.assertEqual(2, len(payload["evidences"]))
        self.assertEqual("passed", payload["evidences"][0]["outcome"])
        self.assertEqual("Category=Quarantined", payload["evidences"][0]["filter"])
        self.assertEqual("c" * 40, payload["evidences"][0]["protected_branch_sha"])

        with tempfile.TemporaryDirectory() as temporary:
            out_decision = Path(temporary) / "decision.json"
            out_state = Path(temporary) / "state.json"
            reintro = subprocess.run(
                [
                    "python3",
                    str(SCRIPT),
                    "reintroduction",
                    "--evidence",
                    str(evidence_path),
                    "--output-state",
                    str(out_state),
                    "--output",
                    str(out_decision),
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(0, reintro.returncode, reintro.stderr)
            state = json.loads(out_state.read_text(encoding="utf-8"))
            self.assertEqual(1, state["Tests.Sample.FlakyOne"]["pass_count"])
            self.assertEqual(0, state["Tests.Sample.FlakyTwo"]["pass_count"])


class CiDurationTelemetryNormalizationTests(unittest.TestCase):
    def _normalize_and_monitor(
        self,
        raw_content: str | None,
        *,
        collection_error: str = "",
    ) -> tuple[dict, dict, str]:
        with tempfile.TemporaryDirectory() as temporary:
            work = Path(temporary)
            raw_path = work / "raw.json"
            if raw_content is not None:
                raw_path.write_text(raw_content, encoding="utf-8")
            normalized_path = work / "normalized.json"
            summary_path = work / "summary.json"
            markdown_path = work / "summary.md"

            norm = subprocess.run(
                [
                    "python3",
                    str(SCRIPT),
                    "normalize-gh-runs",
                    "--input",
                    str(raw_path),
                    "--output",
                    str(normalized_path),
                    "--workflow",
                    "CI",
                    "--lane",
                    "build-and-test",
                    "--lane-type",
                    "full-ci",
                    "--blocking",
                    "--protected-branch",
                    "--collection-error",
                    collection_error,
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(0, norm.returncode, norm.stderr)

            mon = subprocess.run(
                [
                    "python3",
                    str(SCRIPT),
                    "duration-monitor",
                    "--evidence",
                    str(normalized_path),
                    "--output",
                    str(summary_path),
                    "--markdown",
                    str(markdown_path),
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(0, mon.returncode, mon.stderr)
            return (
                json.loads(normalized_path.read_text(encoding="utf-8")),
                json.loads(summary_path.read_text(encoding="utf-8")),
                markdown_path.read_text(encoding="utf-8"),
            )

    def test_prefers_started_at_filters_noncompleted_and_clamps_negative_duration(self) -> None:
        raw_runs = [
            # Rerun 24h after createdAt, but actual run took only 5 minutes (300s): must NOT breach 15m!
            {
                "databaseId": 101,
                "headSha": "1" * 40,
                "createdAt": "2026-12-09T01:00:00Z",
                "startedAt": "2026-12-10T01:00:00Z",
                "updatedAt": "2026-12-10T01:05:00Z",
                "status": "completed",
                "conclusion": "success",
            },
            # In-progress run with null conclusion must be filtered out.
            {
                "databaseId": 102,
                "headSha": "2" * 40,
                "createdAt": "2026-12-10T02:00:00Z",
                "startedAt": "2026-12-10T02:00:00Z",
                "updatedAt": "2026-12-10T03:00:00Z",
                "status": "in_progress",
                "conclusion": None,
            },
            # Clock skew (updatedAt < startedAt) must clamp to 0 instead of negative.
            {
                "databaseId": 103,
                "headSha": "3" * 40,
                "createdAt": "2026-12-11T01:00:00Z",
                "startedAt": "2026-12-11T01:05:00Z",
                "updatedAt": "2026-12-11T01:04:00Z",
                "status": "completed",
                "conclusion": "success",
            },
            # Missing startedAt falls back to createdAt.
            {
                "databaseId": 104,
                "headSha": "4" * 40,
                "createdAt": "2026-12-12T01:00:00Z",
                "updatedAt": "2026-12-12T01:10:00Z",
                "status": "completed",
                "conclusion": "failure",
            },
            # Malformed timestamps are skipped with diagnostic instead of crashing.
            {
                "databaseId": 105,
                "headSha": "5" * 40,
                "createdAt": "not-a-timestamp",
                "updatedAt": "2026-12-12T01:10:00Z",
                "status": "completed",
                "conclusion": "success",
            },
        ]
        normalized, summary, _markdown = self._normalize_and_monitor(json.dumps(raw_runs))
        self.assertEqual(3, len(normalized["runs"]))
        self.assertEqual(2, normalized["skipped_runs"])
        by_id = {run["run_id"]: run for run in normalized["runs"]}
        self.assertEqual(300, by_id["101"]["duration_seconds"])
        self.assertEqual("2026-12-10T01:00:00Z", by_id["101"]["timestamp"])
        self.assertEqual(0, by_id["103"]["duration_seconds"])
        self.assertEqual(600, by_id["104"]["duration_seconds"])
        self.assertEqual("record-only", summary["action"])
        self.assertTrue(any("105" in diag for diag in normalized["diagnostics"]))

    def test_collection_failure_or_malformed_raw_json_degrades_to_record_only_with_diagnostics(self) -> None:
        for label, content, err in (
            ("missing-file", None, "gh run list failed"),
            ("empty-file", "", "gh run list failed"),
            ("malformed-json", "{bad", ""),
            ("non-array-json", '{"error": true}', ""),
        ):
            with self.subTest(case=label):
                normalized, summary, markdown = self._normalize_and_monitor(
                    content,
                    collection_error=err,
                )
                self.assertEqual([], normalized["runs"])
                self.assertTrue(normalized["diagnostics"])
                self.assertEqual("record-only", summary["action"])
                self.assertIn("Collection diagnostics:", markdown)

    def test_duration_monitor_excludes_non_terminal_conclusions_from_breach_streak(self) -> None:
        evidence = {
            "runs": [
                {
                    "timestamp": f"2026-12-0{day}T03:00:00Z",
                    "run_id": str(day),
                    "commit": "d" * 40,
                    "workflow": "CI",
                    "lane": "build-and-test",
                    "lane_type": "full-ci",
                    "duration_seconds": 1800,
                    "conclusion": conclusion,
                    "blocking": True,
                    "protected_branch": True,
                }
                for day, conclusion in ((1, "unknown"), (2, "in_progress"), (3, ""))
            ]
        }
        with tempfile.TemporaryDirectory() as temporary:
            work = Path(temporary)
            evidence_path = work / "evidence.json"
            output_path = work / "summary.json"
            evidence_path.write_text(json.dumps(evidence), encoding="utf-8")
            completed = subprocess.run(
                [
                    "python3",
                    str(SCRIPT),
                    "duration-monitor",
                    "--evidence",
                    str(evidence_path),
                    "--output",
                    str(output_path),
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(0, completed.returncode, completed.stderr)
            payload = json.loads(output_path.read_text(encoding="utf-8"))
            self.assertEqual("record-only", payload["action"])
            self.assertEqual([], payload["suspected_slow_lanes"])


class LlmBenchmarkResilienceTests(unittest.TestCase):
    def test_malformed_or_invalid_budget_fails_closed_and_writes_output_artifact(self) -> None:
        cases = (
            ("malformed-json", "{broken"),
            ("non-object-json", "[]"),
            (
                "boolean-cap",
                json.dumps(
                    {
                        "monthly_cap": True,
                        "consumed": 0,
                        "expires_at": "2099-01-01T00:00:00Z",
                        "provider_cost_metadata_available": True,
                        "retry_storm_detected": False,
                    }
                ),
            ),
            (
                "naive-timestamp",
                json.dumps(
                    {
                        "monthly_cap": 100,
                        "consumed": 0,
                        "expires_at": "2099-01-01T00:00:00",
                        "provider_cost_metadata_available": True,
                        "retry_storm_detected": False,
                    }
                ),
            ),
            (
                "non-boolean-retry-storm",
                json.dumps(
                    {
                        "monthly_cap": 100,
                        "consumed": 0,
                        "expires_at": "2099-01-01T00:00:00Z",
                        "provider_cost_metadata_available": True,
                        "retry_storm_detected": "true",
                    }
                ),
            ),
        )
        for label, content in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as temporary:
                work = Path(temporary)
                budget_in = work / "budget-input.json"
                budget_out = work / "budget-output.json"
                budget_in.write_text(content, encoding="utf-8")
                completed = subprocess.run(
                    [
                        "python3",
                        str(LLM_BENCHMARK_SCRIPT),
                        "budget-status",
                        "--budget",
                        str(budget_in),
                        "--output",
                        str(budget_out),
                    ],
                    cwd=ROOT,
                    text=True,
                    capture_output=True,
                    check=False,
                )
                self.assertEqual(2, completed.returncode, completed.stderr)
                self.assertTrue(budget_out.is_file(), "budget artifact must still be written")
                payload = json.loads(budget_out.read_text(encoding="utf-8"))
                self.assertEqual("budget-unknown", payload["status"])
                self.assertFalse(payload["api_spend_allowed"])

    def test_run_benchmark_handles_malformed_budget_artifact_and_below_target_classification(self) -> None:
        with tempfile.TemporaryDirectory() as temporary:
            work = Path(temporary)
            malformed_budget = work / "budget.json"
            malformed_budget.write_text("{corrupt", encoding="utf-8")
            summary_out = work / "run-summary.json"
            completed = subprocess.run(
                [
                    "python3",
                    str(LLM_BENCHMARK_SCRIPT),
                    "run-benchmark",
                    "--root",
                    ".",
                    "--budget-artifact",
                    str(malformed_budget),
                    "--output",
                    str(summary_out),
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(2, completed.returncode, completed.stderr)
            summary = json.loads(summary_out.read_text(encoding="utf-8"))
            self.assertEqual("budget-blocked", summary["classification"])
            self.assertEqual("budget-unknown", summary["budget_status"])
            self.assertEqual(20, summary["prompt_count"])

            # Valid available budget + 15/20 valid results => below-target (not invalid-evidence).
            prompt_set = json.loads(
                (ROOT / "docs/skills/frontcomposer/benchmark-prompts/v1/prompt-set.json").read_text(encoding="utf-8")
            )
            prompt_ids = [item["id"] for item in prompt_set["prompts"]]
            valid_budget = work / "valid-budget.json"
            valid_budget.write_text(
                json.dumps({"status": "available", "api_spend_allowed": True}),
                encoding="utf-8",
            )
            provider_results = work / "provider-results.json"
            provider_results.write_text(
                json.dumps(
                    {
                        "results": [
                            {
                                "prompt_id": pid,
                                "status": "valid" if idx < 15 else "legitimate-miss",
                                "compile_succeeded": idx < 15,
                                "validator_succeeded": idx < 15,
                                "failure_category": "none" if idx < 15 else "validation-shape",
                            }
                            for idx, pid in enumerate(prompt_ids)
                        ]
                    }
                ),
                encoding="utf-8",
            )
            below_out = work / "below-summary.json"
            below = subprocess.run(
                [
                    "python3",
                    str(LLM_BENCHMARK_SCRIPT),
                    "run-benchmark",
                    "--root",
                    ".",
                    "--budget-artifact",
                    str(valid_budget),
                    "--provider-results",
                    str(provider_results),
                    "--output",
                    str(below_out),
                ],
                cwd=ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(2, below.returncode, below.stderr)
            below_summary = json.loads(below_out.read_text(encoding="utf-8"))
            self.assertEqual("below-target", below_summary["classification"])
            self.assertEqual(15, below_summary["passed_count"])
            self.assertEqual(0, below_summary["invalid_evidence_count"])


class NightlyWorkflowReliabilityContractTests(unittest.TestCase):
    EXPECTED_BUILDS_SHA = "e4c75d97deb0a22ea277dcffe4712f65ba62aad0"

    def test_nightly_workflows_pin_initialize_build_to_sealed_builds_commit(self) -> None:
        submodule_line = subprocess.check_output(
            ["git", "ls-tree", "HEAD", "references/Hexalith.Builds"],
            cwd=ROOT,
            text=True,
        ).strip()
        sealed_sha = submodule_line.split()[2]
        self.assertEqual(self.EXPECTED_BUILDS_SHA, sealed_sha)

        for relative in (
            ".github/workflows/nightly.yml",
            ".github/workflows/mutation-property-nightly.yml",
            ".github/workflows/quarantine-governance-nightly.yml",
        ):
            with self.subTest(workflow=relative):
                text = (ROOT / relative).read_text(encoding="utf-8")
                self.assertNotIn("Hexalith/Hexalith.Builds/Github/initialize-build@main", text)
                self.assertIn(f"Hexalith/Hexalith.Builds/Github/initialize-build@{sealed_sha}", text)

    def test_quarantine_governance_nightly_hardens_duration_telemetry_and_reintroduction(self) -> None:
        text = (ROOT / ".github/workflows/quarantine-governance-nightly.yml").read_text(encoding="utf-8")
        self.assertIn("--status completed", text)
        self.assertIn("createdAt,startedAt,updatedAt,status,conclusion", text)
        self.assertIn("ci_governance.py normalize-gh-runs", text)
        self.assertIn("ci_governance.py build-reintroduction-evidence", text)
        self.assertIn("--results-directory ./TestResults/quarantine --report-xunit-trx --no-artifact-post-processing", text)
        self.assertNotIn('cat artifacts/quarantine/quarantine-summary.md >> "$GITHUB_STEP_SUMMARY"', text)

    def test_nightly_benchmark_and_mutation_workflows_enforce_explicit_restore_and_bounded_aggregate(self) -> None:
        nightly = (ROOT / ".github/workflows/nightly.yml").read_text(encoding="utf-8")
        self.assertIn(
            "dotnet restore tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj -p:Configuration=Release",
            nightly,
        )
        self.assertIn(
            "dotnet build tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj --configuration Release --no-restore",
            nightly,
        )
        self.assertIn("--no-build --filter-trait \"Category=Performance\"", nightly)
        self.assertIn("--no-artifact-post-processing", nightly)

        mutation = (ROOT / ".github/workflows/mutation-property-nightly.yml").read_text(encoding="utf-8")
        aggregate = mutation.split("\n  source-tools-mutation:\n", 1)[1].split("\n  lifecycle-properties:\n", 1)[0]
        self.assertIn("    timeout-minutes: 45", aggregate)
        self.assertLess(
            aggregate.index("- name: Require a reviewed candidate control pointer"),
            aggregate.index("actions/checkout@"),
            "control pointer check must fail fast before checkout and Stryker build",
        )
        lifecycle = mutation.split("\n  lifecycle-properties:\n", 1)[1]
        self.assertIn("-NoRestore", lifecycle)
        self.assertIn("if: ${{ !cancelled() && steps.restore_packages.outcome == 'success' }}", lifecycle)


if __name__ == "__main__":
    unittest.main()
