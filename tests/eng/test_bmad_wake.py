"""Regression tests for the agent builder's generated wake script."""

import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
BUILDER_PATH = Path("skills/bmad-agent-builder")
WAKE_PATH = BUILDER_PATH / "assets/wake-template.py"
BOOTLOADER_PATH = BUILDER_PATH / "assets/SKILL-template-bootloader.md"
IDENTITY_FILES = (
    "INDEX.md", "PERSONA.md", "CREED.md", "BOND.md", "MEMORY.md", "CAPABILITIES.md",
)


class WakeSanctumTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.project = Path(temporary.name)
        self.sanctum = self.project / "_bmad" / "memory" / "example-agent"
        self.script = self.project / "wake.py"
        result = self.run_python(
            ROOT / ".agents" / BUILDER_PATH / "scripts/process-template.py",
            str(ROOT / ".agents" / WAKE_PATH), "-o", str(self.script),
            "--var", "skillName=example-agent",
        )
        self.assertEqual(0, result.returncode, result.stderr)

    def run_python(
        self, script: Path, *args: str, output_encoding: str = "utf-8",
    ) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(script), *args],
            capture_output=True, encoding="utf-8", check=False, timeout=15,
            env={**os.environ, "PYTHONIOENCODING": output_encoding},
        )

    def wake(self, *args: str) -> subprocess.CompletedProcess[str]:
        return self.run_python(self.script, str(self.project), *args)

    def set_identity(self, *, pulse: bool = False) -> None:
        self.sanctum.mkdir(parents=True)
        required = (*IDENTITY_FILES, "PULSE.md") if pulse else IDENTITY_FILES
        for name in required:
            (self.sanctum / name).write_text(f"fixture for {name}\n", encoding="utf-8")

    def assert_rejected(self, result: subprocess.CompletedProcess[str], detail: str) -> None:
        self.assertEqual(1, result.returncode, result)
        self.assertEqual("", result.stdout)
        self.assertIn("incomplete sanctum", result.stderr)
        self.assertIn(detail, result.stderr)
        self.assertNotIn("fixture for", result.stderr)

    def test_absent_sanctum_still_routes_to_first_breath(self) -> None:
        for args in ((), ("--pulse",)):
            with self.subTest(args=args):
                result = self.wake(*args)
                self.assertEqual(0, result.returncode, result.stderr)
                self.assertTrue(result.stdout.startswith("MODE: FIRST_BREATH\n"))
                self.assertIn("references/first-breath.md", result.stdout)
                self.assertEqual("", result.stderr)
                self.assertFalse(self.sanctum.exists())

    def test_complete_identity_keeps_waking_and_pulse_output_order(self) -> None:
        self.set_identity(pulse=True)
        for args, mode, required in (
            ((), "WAKING", IDENTITY_FILES),
            (("--pulse",), "PULSE", (*IDENTITY_FILES, "PULSE.md")),
        ):
            with self.subTest(mode=mode):
                result = self.wake(*args)
                self.assertEqual(0, result.returncode, result.stderr)
                self.assertEqual("", result.stderr)
                self.assertEqual(
                    f"MODE: {mode}\nSanctum: {self.sanctum.resolve()}\n"
                    + "".join(f"\n===== {name} =====\nfixture for {name}\n" for name in required),
                    result.stdout,
                )

    def test_wake_writes_utf8_even_with_an_ascii_default_encoding(self) -> None:
        self.set_identity()
        memory = self.sanctum / "MEMORY.md"
        memory.write_text("mémoires – こんにちは\n", encoding="utf-8")
        result = self.run_python(self.script, str(self.project), output_encoding="ascii")
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual("", result.stderr)
        self.assertIn("===== MEMORY.md =====\nmémoires – こんにちは\n", result.stdout)
        self.assertTrue(result.stdout.endswith("fixture for CAPABILITIES.md\n"))

    def test_missing_or_non_regular_identity_does_not_wake(self) -> None:
        self.set_identity()
        (self.sanctum / "CAPABILITIES.md").unlink()
        persona = self.sanctum / "PERSONA.md"
        persona.unlink()
        persona.mkdir()
        self.assert_rejected(
            self.wake(), "Missing or not regular files: PERSONA.md, CAPABILITIES.md.",
        )
        self.assertTrue(persona.is_dir())
        self.assertFalse((self.sanctum / "CAPABILITIES.md").exists())

    def test_invalid_utf8_does_not_emit_previously_read_identity(self) -> None:
        self.set_identity()
        memory = self.sanctum / "MEMORY.md"
        memory.write_bytes(b"not UTF-8: \xff")
        self.assert_rejected(self.wake(), "Not readable as UTF-8: MEMORY.md.")
        self.assertEqual(b"not UTF-8: \xff", memory.read_bytes())

    def test_pulse_requires_pulse_file_but_waking_does_not(self) -> None:
        self.set_identity()
        self.assertEqual(0, self.wake().returncode)
        self.assert_rejected(self.wake("--pulse"), "Missing or not regular files: PULSE.md.")

    def test_a_file_in_the_sanctum_location_does_not_route_to_first_breath(self) -> None:
        self.sanctum.parent.mkdir(parents=True)
        self.sanctum.write_text("wrong entry type", encoding="utf-8")
        self.assert_rejected(self.wake(), "Expected a readable directory.")
        self.assertEqual("wrong entry type", self.sanctum.read_text(encoding="utf-8"))

    def test_a_dangling_sanctum_link_does_not_route_to_first_breath(self) -> None:
        self.sanctum.parent.mkdir(parents=True)
        try:
            self.sanctum.symlink_to(self.project / "missing", target_is_directory=True)
        except (NotImplementedError, OSError):
            self.skipTest("This environment does not support creating directory symlinks.")
        self.assert_rejected(self.wake(), "Expected a readable directory.")
        self.assertTrue(self.sanctum.is_symlink())

    def test_a_dangling_ancestor_link_does_not_route_to_first_breath(self) -> None:
        for directory in (self.sanctum.parent.parent, self.sanctum.parent):
            with self.subTest(directory=directory.name):
                directory.parent.mkdir(parents=True, exist_ok=True)
                try:
                    directory.symlink_to(self.project / "missing", target_is_directory=True)
                except (NotImplementedError, OSError):
                    self.skipTest("This environment does not support creating directory symlinks.")
                try:
                    result = self.wake()
                    self.assert_rejected(result, "Expected a readable directory.")
                    canonical_entry = self.project.resolve() / directory.relative_to(self.project)
                    self.assertIn(f"Cannot use {canonical_entry}.", result.stderr)
                    self.assertTrue(directory.is_symlink())
                finally:
                    directory.unlink()

    def test_rendered_bootloader_stops_before_adopting_identity_on_error(self) -> None:
        for args in ((), ("--true", "pulse")):
            with self.subTest(args=args):
                result = self.run_python(
                    ROOT / ".agents" / BUILDER_PATH / "scripts/process-template.py",
                    str(ROOT / ".agents" / BOOTLOADER_PATH), *args,
                )
                self.assertEqual(0, result.returncode, result.stderr)
                wake_step = result.stdout.split("1. **Wake.**", 1)[1].split("2. **Become yourself.**", 1)[0]
                self.assertIn("If the command exits nonzero, report its diagnostic and stop.", wake_step)

    def test_shipped_wake_templates_match(self) -> None:
        for path in (WAKE_PATH, BOOTLOADER_PATH):
            expected = (ROOT / ".agents" / path).read_text(encoding="utf-8")
            for mirror in (".agent", ".claude"):
                with self.subTest(asset=path.name, mirror=mirror):
                    self.assertEqual(expected, (ROOT / mirror / path).read_text(encoding="utf-8"))
