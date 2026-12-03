"""Regression tests for the agent builder's generated sanctum initializer."""

import contextlib
import io
from pathlib import Path
import runpy
import shutil
import subprocess
import sys
import tempfile
import unittest
from unittest import mock


ROOT = Path(__file__).resolve().parents[2]
BUILDER = ROOT / ".agents" / "skills" / "bmad-agent-builder"
IDENTITY_FILES = ("INDEX.md", "PERSONA.md", "CREED.md", "BOND.md", "MEMORY.md",
                  "CAPABILITIES.md")


class InitSanctumTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.skill = self.root / "example-agent"
        self.assets = self.skill / "assets"
        self.assets.mkdir(parents=True)
        (self.skill / "references").mkdir()
        self.sanctum = self.root / "_bmad" / "memory" / self.skill.name
        self.script = self.root / "init-sanctum.py"

    def render(self, *, pulse: bool = False, omit: str | None = None) -> None:
        files = (*IDENTITY_FILES, "PULSE.md") if pulse else IDENTITY_FILES
        templates = [
            f"{Path(name).stem}-template.md" for name in files
            if name not in ("CAPABILITIES.md", omit)
        ]
        result = subprocess.run(
            [sys.executable, str(BUILDER / "scripts" / "process-template.py"),
             str(BUILDER / "assets" / "init-sanctum-template.py"),
             "-o", str(self.script), "--var", f"skillName={self.skill.name}",
             "--var", "skill-only-files=first-breath.md",
             "--var", f"template-files-list={', '.join(map(repr, templates))}",
             "--var", "evolvable=False"],
            capture_output=True, text=True, check=False,
        )
        self.assertEqual(0, result.returncode, result.stderr)
        for name in templates:
            shutil.copyfile(BUILDER / "assets" / name, self.assets / name)

    def initialize(self) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(self.script), str(self.root), str(self.skill)],
            capture_output=True, text=True, check=False,
        )

    def test_existing_incomplete_memory_is_not_overwritten(self) -> None:
        self.render()
        self.sanctum.mkdir(parents=True)
        (self.sanctum / "MEMORY.md").write_bytes(b"private session memory\n")
        (self.sanctum / "PERSONA.md").mkdir()
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("incomplete sanctum", result.stderr)
        for name in set(IDENTITY_FILES) - {"MEMORY.md"}:
            self.assertIn(name, result.stderr)
        self.assertNotIn("already been born", result.stdout)
        self.assertEqual(b"private session memory\n",
                         (self.sanctum / "MEMORY.md").read_bytes())
        self.assertEqual({"MEMORY.md", "PERSONA.md"},
                         {entry.name for entry in self.sanctum.iterdir()})

    def test_complete_memory_is_idempotent_without_the_seed_assets(self) -> None:
        self.render()
        first = self.initialize()
        self.assertEqual(0, first.returncode, first.stderr)
        self.assertTrue(all((self.sanctum / name).is_file() for name in IDENTITY_FILES))
        (self.sanctum / "MEMORY.md").write_bytes(b"remember this\n")
        shutil.rmtree(self.assets)
        before = {path.name: path.read_bytes() for path in self.sanctum.glob("*.md")}
        second = self.initialize()
        self.assertEqual(0, second.returncode, second.stderr)
        self.assertIn("already been born", second.stdout)
        self.assertEqual(before, {path.name: path.read_bytes()
                                  for path in self.sanctum.glob("*.md")})

    def test_existing_invalid_utf8_memory_is_not_overwritten(self) -> None:
        self.render()
        first = self.initialize()
        self.assertEqual(0, first.returncode, first.stderr)
        memory = self.sanctum / "MEMORY.md"
        original = b"saved memory: \xff\n"
        memory.write_bytes(original)
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("Not readable as UTF-8: MEMORY.md", result.stderr)
        self.assertNotIn("already been born", result.stdout)
        self.assertEqual(original, memory.read_bytes())

    def test_simultaneous_scaffold_does_not_adopt_the_other_sanctum(self) -> None:
        self.render()
        mkdir = Path.mkdir
        memory = self.sanctum / "MEMORY.md"

        def claim_sanctum(path: Path, *args, **kwargs) -> None:
            if path == self.sanctum:
                mkdir(path, parents=True)
                memory.write_bytes(b"memory created by the other initializer\n")
            mkdir(path, *args, **kwargs)

        stderr = io.StringIO()
        with (mock.patch.object(Path, "mkdir", claim_sanctum),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stderr(stderr),
              self.assertRaises(SystemExit) as failure):
            runpy.run_path(str(self.script), run_name="__main__")

        self.assertEqual(1, failure.exception.code)
        self.assertIn("Retry to validate it", stderr.getvalue())
        self.assertEqual(b"memory created by the other initializer\n", memory.read_bytes())
        self.assertEqual(["MEMORY.md"], [path.name for path in self.sanctum.iterdir()])

    def test_configured_pulse_is_required_for_an_existing_autonomous_sanctum(self) -> None:
        self.render(pulse=True)
        first = self.initialize()
        self.assertEqual(0, first.returncode, first.stderr)
        pulse_file = self.sanctum / "PULSE.md"
        self.assertTrue(pulse_file.is_file())
        pulse_file.unlink()
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("PULSE.md", result.stderr)
        self.assertFalse(pulse_file.exists())

    def test_missing_seed_asset_fails_before_creating_sanctum(self) -> None:
        self.render()
        (self.assets / "CREED-template.md").unlink()
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("CREED-template.md", result.stderr)
        self.assertFalse(self.sanctum.exists())

    def test_missing_seed_declaration_fails_before_creating_sanctum(self) -> None:
        self.render(omit="INDEX.md")
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("INDEX.md", result.stderr)
        self.assertFalse(self.sanctum.exists())

    def test_shipped_templates_match(self) -> None:
        for filename in ("init-sanctum-template.py", "first-breath-template.md",
                         "first-breath-config-template.md"):
            expected = (BUILDER / "assets" / filename).read_bytes()
            for mirror in (".agent", ".claude"):
                with self.subTest(filename=filename, mirror=mirror):
                    self.assertEqual(
                        expected,
                        (ROOT / mirror / "skills" / "bmad-agent-builder" /
                         "assets" / filename).read_bytes(),
                    )


if __name__ == "__main__":
    unittest.main()
