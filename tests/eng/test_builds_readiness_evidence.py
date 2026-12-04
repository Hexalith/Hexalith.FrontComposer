"""Verify the pinned Builds readiness CLI rejects contradictory execution evidence."""

import hashlib
import json
import pathlib
import shutil
import subprocess
import tempfile
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILDS = ROOT / "references/Hexalith.Builds"
EVIDENCE_CLI = "Hexalith.Builds.Evidence.Cli"
POSITIVE_DIR = pathlib.Path("test/fixtures/evidence/positive")
MODULE_FIXTURES = pathlib.Path("test/fixtures/module")
ARTIFACT = POSITIVE_DIR / "evidence/release-passed.json"
MATRIX = POSITIVE_DIR / "readiness.yaml"


def _git(directory: pathlib.Path, *args: str) -> str:
    return subprocess.run(
        ["git", "-C", str(directory), *args],
        capture_output=True,
        text=True,
        timeout=30,
        check=True,
    ).stdout.strip()


def _verify_builds_checkout(pinned_revision: str) -> None:
    revision = _git(BUILDS, "rev-parse", "HEAD")
    if revision != pinned_revision:
        raise RuntimeError(f"Hexalith.Builds checkout {revision} does not match root gitlink {pinned_revision}")
    if _git(BUILDS, "status", "--porcelain=v1", "--untracked-files=all", "--ignore-submodules=all"):
        raise RuntimeError("Hexalith.Builds must be clean to qualify the pinned CLI and fixtures")


class BuildsReadinessEvidenceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        # Build the exact consumer dependency once and capture its fixtures alongside the output.
        pinned_revision = _git(ROOT, "rev-parse", f"HEAD:{BUILDS.relative_to(ROOT).as_posix()}")
        _verify_builds_checkout(pinned_revision)
        artifacts = pathlib.Path(cls.enterClassContext(tempfile.TemporaryDirectory()))
        project = BUILDS / "src/libraries" / EVIDENCE_CLI / f"{EVIDENCE_CLI}.csproj"
        result = subprocess.run(
            [
                "dotnet", "build", str(project), "--configuration", "Debug", "--nologo",
                "--artifacts-path", str(artifacts), "-m:1", "-nr:false",
                "-p:UseSharedCompilation=false",
            ],
            cwd=BUILDS,
            capture_output=True,
            text=True,
            timeout=180,
            check=False,
        )
        if result.returncode:
            raise RuntimeError(f"Pinned evidence CLI build failed:\n{result.stdout}{result.stderr}")
        cls._executable = artifacts / "bin" / EVIDENCE_CLI / "debug" / f"{EVIDENCE_CLI}.dll"
        cls._fixtures = artifacts / "fixtures"
        for folder in (POSITIVE_DIR, MODULE_FIXTURES):
            shutil.copytree(BUILDS / folder, cls._fixtures / folder)
        _verify_builds_checkout(pinned_revision)

    def setUp(self) -> None:
        self._fixture = pathlib.Path(self.enterContext(tempfile.TemporaryDirectory()))
        # The validator uses this marker to resolve repository-relative matrix inputs.
        (self._fixture / ".git").mkdir()
        for folder in (POSITIVE_DIR, MODULE_FIXTURES):
            shutil.copytree(self._fixtures / folder, self._fixture / folder)
        self._original_artifact = (self._fixture / ARTIFACT).read_bytes()
        self._original_matrix = (self._fixture / MATRIX).read_bytes()

    def test_complete_run_evidence_with_consistent_counts_passes(self) -> None:
        for counts in ({}, {"total": 3, "passed": 2, "skipped": 1}):
            with self.subTest(counts=counts):
                if counts:
                    self._rewrite_counts(counts)
                result, payload = self._validate()

                self.assertEqual(0, result.returncode, result.stdout)
                self.assertEqual("passed", payload["status"])
                self.assertEqual([], payload["diagnostics"])

    def test_complete_run_evidence_with_inconsistent_counts_only_fails_hxe148(self) -> None:
        for field, value in (("total", 2), ("reported", False)):
            with self.subTest(field=field):
                self._rewrite_counts({field: value})
                result, payload = self._validate()

                self.assertEqual(6, result.returncode, result.stdout)
                self.assertEqual("failed", payload["status"])
                self.assertEqual("EvidencePolicy", payload["outcome"]["category"])
                diagnostics = payload["diagnostics"]
                self.assertEqual(["HXE148"], [item["ruleId"] for item in diagnostics])
                self.assertEqual("release-smoke", diagnostics[0]["row"])
                self.assertEqual("artifact_schema", diagnostics[0]["field"])

    def _rewrite_counts(self, counts: dict[str, int | bool]) -> None:
        original_hash = hashlib.sha256(self._original_artifact).hexdigest().encode("ascii")
        # The fixture has one executed artifact. Change its binding, not any other matrix row.
        self.assertEqual(1, self._original_matrix.count(original_hash))

        evidence = json.loads(self._original_artifact)
        for field, value in counts.items():
            self.assertNotEqual(value, evidence["testCounts"][field])
            evidence["testCounts"][field] = value
        # A complete run artifact must end with LF even after its counts are changed.
        modified_artifact = (json.dumps(evidence, separators=(",", ":")) + "\n").encode("utf-8")
        (self._fixture / ARTIFACT).write_bytes(modified_artifact)
        modified_hash = hashlib.sha256(modified_artifact).hexdigest().encode("ascii")
        (self._fixture / MATRIX).write_bytes(self._original_matrix.replace(original_hash, modified_hash))

    def _validate(self) -> tuple[subprocess.CompletedProcess[str], dict]:
        result = subprocess.run(
            ["dotnet", str(self._executable), "validate", str(MATRIX), "--output", "json"],
            cwd=self._fixture,
            capture_output=True,
            text=True,
            timeout=30,
            check=False,
        )
        try:
            return result, json.loads(result.stdout)
        except json.JSONDecodeError as error:
            self.fail(f"Readiness CLI did not return JSON: {error}\n{result.stdout}{result.stderr}")
