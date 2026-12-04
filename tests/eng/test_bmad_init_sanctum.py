"""Regression tests for the agent builder's generated sanctum initializer."""

import contextlib
import io
import os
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
        self.render_template(
            "init-sanctum-template.py", self.script, pulse=pulse,
            variables={"skillName": self.skill.name, "skill-only-files": "first-breath.md",
                       "template-files-list": ", ".join(map(repr, templates)),
                       "evolvable": "False"},
        )
        for name in templates:
            shutil.copyfile(BUILDER / "assets" / name, self.assets / name)

    def render_template(self, name: str, output: Path, *, pulse: bool,
                        variables: dict[str, str]) -> None:
        args = [sys.executable, str(BUILDER / "scripts" / "process-template.py"),
                str(BUILDER / "assets" / name), "-o", str(output)]
        for key, value in variables.items():
            args.extend(("--var", f"{key}={value}"))
        if pulse:
            args.extend(("--true", "pulse"))
        result = subprocess.run(args, capture_output=True, text=True, check=False)
        self.assertEqual(0, result.returncode, result.stderr)

    def initialize(self, *, env: dict[str, str] | None = None) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(self.script), str(self.root), str(self.skill)],
            capture_output=True, text=True, check=False, env=env,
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

    def test_late_template_write_failure_leaves_no_sanctum_or_staging_tree(self) -> None:
        self.render()
        write_text = Path.write_text

        def fail_final_write(path: Path, content: str, *args, **kwargs):
            if path.name == "CAPABILITIES.md":
                raise OSError("test failure writing CAPABILITIES.md")
            return write_text(path, content, *args, **kwargs)

        stdout = io.StringIO()
        stderr = io.StringIO()
        with (mock.patch.object(Path, "write_text", fail_final_write),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stdout(stdout),
              contextlib.redirect_stderr(stderr),
              self.assertRaises(SystemExit) as failure):
            runpy.run_path(str(self.script), run_name="__main__")

        self.assertEqual(1, failure.exception.code)
        self.assertIn("could not initialize sanctum", stderr.getvalue())
        self.assertFalse(self.sanctum.exists())
        self.assertEqual([], list(self.sanctum.parent.iterdir()))
        self.assertNotIn("Created sanctum", stdout.getvalue())
        self.assertNotIn("First Breath scaffolding complete", stdout.getvalue())
        retry = self.initialize()
        self.assertEqual(0, retry.returncode, retry.stderr)

    def test_reference_copy_failure_leaves_no_sanctum_or_staging_tree(self) -> None:
        self.render()
        (self.skill / "references" / "a-first.md").write_text("first", encoding="utf-8")
        (self.skill / "references" / "z-failure.md").write_text("later", encoding="utf-8")
        copy2 = shutil.copy2

        def fail_second_copy(source: Path, dest: Path, *args, **kwargs):
            if source.name == "z-failure.md":
                raise OSError("test reference copy failure")
            return copy2(source, dest, *args, **kwargs)

        stderr = io.StringIO()
        with (mock.patch.object(shutil, "copy2", fail_second_copy),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stderr(stderr),
              self.assertRaises(SystemExit) as failure):
            runpy.run_path(str(self.script), run_name="__main__")

        self.assertEqual(1, failure.exception.code)
        self.assertIn("could not initialize sanctum", stderr.getvalue())
        self.assertFalse(self.sanctum.exists())
        self.assertEqual([], list(self.sanctum.parent.iterdir()))

    def test_empty_sanctum_appearing_during_staging_is_not_replaced(self) -> None:
        self.render()
        write_text = Path.write_text

        def claim_during_final_write(path: Path, content: str, *args, **kwargs):
            if path.name == "CAPABILITIES.md":
                self.assertFalse(self.sanctum.exists())
                self.sanctum.mkdir()
            return write_text(path, content, *args, **kwargs)

        stderr = io.StringIO()
        with (mock.patch.object(Path, "write_text", claim_during_final_write),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stderr(stderr),
              self.assertRaises(SystemExit) as failure):
            runpy.run_path(str(self.script), run_name="__main__")

        self.assertEqual(1, failure.exception.code)
        self.assertIn("Retry to validate it", stderr.getvalue())
        self.assertEqual([], list(self.sanctum.iterdir()))
        self.assertEqual([self.sanctum], list(self.sanctum.parent.iterdir()))

    def test_published_tree_keeps_final_paths_and_copied_metadata(self) -> None:
        self.render()
        reference = self.skill / "references" / "sample-capability.md"
        reference.write_text("---\nname: Sample\ncode: SC\n---\nContent\n", encoding="utf-8")
        scripts = self.skill / "scripts"
        scripts.mkdir()
        script = scripts / "sample.py"
        script.write_bytes(b"pass\n")

        result = self.initialize()
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual([self.sanctum], list(self.sanctum.parent.iterdir()))
        self.assertIn(f"Created sanctum at {self.sanctum}", result.stdout)
        self.assertIn(f"Sanctum: {self.sanctum}", result.stdout)
        creed = (self.sanctum / "CREED.md").read_text(encoding="utf-8")
        self.assertIn(str(self.sanctum), creed)
        capabilities = (self.sanctum / "CAPABILITIES.md").read_text(encoding="utf-8")
        self.assertIn("`references/sample-capability.md`", capabilities)
        for source, folder in ((reference, "references"), (script, "scripts")):
            copied = self.sanctum / folder / source.name
            self.assertEqual(source.read_bytes(), copied.read_bytes())
            self.assertEqual(source.stat().st_mtime_ns, copied.stat().st_mtime_ns)

    def test_capability_index_uses_copied_references_not_edited_source(self) -> None:
        self.render()
        references = self.skill / "references"
        source = references / "sample.md"
        original = "---\nname: Copied Capability\ncode: CP\n---\n"
        source.write_text(original, encoding="utf-8")
        copy2 = shutil.copy2

        def edit_source_after_copy(src: Path, dest: Path, *args, **kwargs):
            result = copy2(src, dest, *args, **kwargs)
            if src == source:
                source.write_text("---\nname: Later Source Edit\ncode: LE\n---\n", encoding="utf-8")
                (references / "later.md").write_text(
                    "---\nname: Later Source Addition\ncode: LA\n---\n", encoding="utf-8",
                )
            return result

        stdout = io.StringIO()
        with (mock.patch.object(shutil, "copy2", edit_source_after_copy),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stdout(stdout)):
            runpy.run_path(str(self.script), run_name="__main__")

        copied = self.sanctum / "references"
        self.assertEqual(original, (copied / "sample.md").read_text(encoding="utf-8"))
        self.assertFalse((copied / "later.md").exists())
        capabilities = (self.sanctum / "CAPABILITIES.md").read_text(encoding="utf-8")
        self.assertIn("[CP] | Copied Capability", capabilities)
        self.assertIn("`references/sample.md`", capabilities)
        self.assertNotIn("Later Source", capabilities)

    def test_cleanup_error_after_promotion_warns_without_undoing_success(self) -> None:
        self.render()
        cleanup = tempfile.TemporaryDirectory.cleanup

        def finish_with_cleanup_error(temporary: tempfile.TemporaryDirectory) -> None:
            cleanup(temporary)
            if Path(temporary.name).name.startswith(".sanctum-"):
                raise OSError("test staging cleanup error")

        stdout = io.StringIO()
        stderr = io.StringIO()
        with (mock.patch.object(tempfile.TemporaryDirectory, "cleanup", finish_with_cleanup_error),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stdout(stdout),
              contextlib.redirect_stderr(stderr)):
            runpy.run_path(str(self.script), run_name="__main__")

        self.assertIn("staging cleanup failed", stderr.getvalue())
        self.assertIn("First Breath scaffolding complete", stdout.getvalue())
        self.assertTrue(all((self.sanctum / name).is_file() for name in IDENTITY_FILES))
        retry = self.initialize()
        self.assertEqual(0, retry.returncode, retry.stderr)
        self.assertIn("already been born", retry.stdout)

    def test_simultaneous_scaffold_does_not_adopt_the_other_sanctum(self) -> None:
        self.render()
        rename = Path.rename
        memory = self.sanctum / "MEMORY.md"

        def claim_sanctum(path: Path, target: Path) -> Path:
            if target == self.sanctum:
                target.mkdir()
                memory.write_bytes(b"memory created by the other initializer\n")
            return rename(path, target)

        stderr = io.StringIO()
        with (mock.patch.object(Path, "rename", claim_sanctum),
              mock.patch.object(sys, "argv", [str(self.script), str(self.root), str(self.skill)]),
              contextlib.redirect_stderr(stderr),
              self.assertRaises(SystemExit) as failure):
            runpy.run_path(str(self.script), run_name="__main__")

        self.assertEqual(1, failure.exception.code)
        self.assertIn("Retry to validate it", stderr.getvalue())
        self.assertEqual(b"memory created by the other initializer\n", memory.read_bytes())
        self.assertEqual(["MEMORY.md"], [path.name for path in self.sanctum.iterdir()])
        self.assertEqual([self.sanctum], list(self.sanctum.parent.iterdir()))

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

    def test_autonomous_seed_requires_declaring_pulse_before_creating_sanctum(self) -> None:
        pulse = True
        self.render(pulse=pulse, omit="PULSE.md")
        bootloader = self.skill / "SKILL.md"
        self.render_template("SKILL-template-bootloader.md", bootloader, pulse=pulse,
                             variables={"skillName": self.skill.name})
        self.assertIn("**Pulse Mode**", bootloader.read_text(encoding="utf-8"))
        shutil.copyfile(BUILDER / "assets" / "PULSE-template.md",
                        self.assets / "PULSE-template.md")
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("sanctum template list cannot produce: PULSE.md", result.stderr)
        self.assertFalse(self.sanctum.exists())

    def test_autonomous_seed_requires_pulse_asset_before_creating_sanctum(self) -> None:
        self.render(pulse=True)
        (self.assets / "PULSE-template.md").unlink()
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("missing or invalid sanctum templates: PULSE-template.md", result.stderr)
        self.assertFalse(self.sanctum.exists())

    def test_autonomous_seed_stays_utf8_in_a_restrictive_locale(self) -> None:
        self.render(pulse=True)
        for asset in self.assets.glob("*-template.md"):
            asset.write_text("ASCII identity seed\n", encoding="ascii")
        contents = "Préférences · 確認 · ☀\n"
        (self.assets / "PULSE-template.md").write_text(contents, encoding="utf-8")
        env = {**os.environ, "LC_ALL": "C", "PYTHONUTF8": "0",
               "PYTHONCOERCECLOCALE": "0", "PYTHONIOENCODING": "utf-8"}

        first = self.initialize(env=env)

        self.assertEqual(0, first.returncode, first.stderr)
        self.assertEqual(contents, (self.sanctum / "PULSE.md").read_text(encoding="utf-8"))
        second = self.initialize(env=env)
        self.assertEqual(0, second.returncode, second.stderr)
        self.assertIn("already been born", second.stdout)

    def test_omitted_pulse_declaration_cannot_hide_incomplete_existing_memory(self) -> None:
        self.render()
        first = self.initialize()
        self.assertEqual(0, first.returncode, first.stderr)
        self.assertFalse((self.sanctum / "PULSE.md").exists())
        before = {path.name: path.read_bytes() for path in self.sanctum.glob("*.md")}

        self.render(pulse=True, omit="PULSE.md")
        result = self.initialize()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("Missing or not regular files: PULSE.md", result.stderr)
        self.assertNotIn("already been born", result.stdout)
        self.assertEqual(before, {path.name: path.read_bytes()
                                  for path in self.sanctum.glob("*.md")})

    def test_complete_autonomous_sanctum_is_idempotent_without_seed_assets(self) -> None:
        self.render(pulse=True)
        first = self.initialize()
        self.assertEqual(0, first.returncode, first.stderr)
        pulse_file = self.sanctum / "PULSE.md"
        self.assertTrue(pulse_file.is_file())
        pulse_file.write_bytes(b"my current pulse preferences\n")
        shutil.rmtree(self.assets)

        result = self.initialize()

        self.assertEqual(0, result.returncode, result.stderr)
        self.assertIn("already been born", result.stdout)
        self.assertEqual(b"my current pulse preferences\n", pulse_file.read_bytes())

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

    def test_shipped_templates_and_substitution_guide_match(self) -> None:
        for relative_path in ("assets/init-sanctum-template.py", "assets/first-breath-template.md",
                              "assets/first-breath-config-template.md",
                              "references/template-substitution-rules.md"):
            expected = (BUILDER / relative_path).read_bytes()
            for mirror in (".agent", ".claude"):
                with self.subTest(relative_path=relative_path, mirror=mirror):
                    self.assertEqual(
                        expected,
                        (ROOT / mirror / "skills" / "bmad-agent-builder" /
                         relative_path).read_bytes(),
                    )


if __name__ == "__main__":
    unittest.main()
