"""Filesystem-boundary regressions for installed and scaffolded BMAD cleanup scripts."""

from __future__ import annotations

import contextlib
import io
import json
import os
from pathlib import Path
import runpy
import subprocess
import sys
import tempfile
import unittest
from unittest import mock


ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = tuple(
    ROOT / mirror / "skills" / path
    for mirror in (".agent", ".agents", ".claude")
    for path in (
        "bmad-bmb-setup/scripts/cleanup-legacy.py",
        "bmad-module-builder/assets/setup-skill-template/scripts/cleanup-legacy.py",
    )
)
SCRIPT = SCRIPTS[2]


class CleanupLegacyContainmentTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.bmad = self.root / "_bmad"
        self.skills = self.root / "installed"
        self.outside = self.root / "outside"
        self.write_marker(self.bmad / "bmb" / "alpha", "SKILL.md")
        self.write_marker(self.bmad / "core", "note.txt")
        self.write_marker(self.bmad, "config.yaml")
        self.write_marker(self.outside, "unrelated.txt")
        self.skills.mkdir()

    @staticmethod
    def write_marker(directory: Path, name: str) -> None:
        directory.mkdir(parents=True, exist_ok=True)
        (directory / name).write_text("keep until verified\n", encoding="utf-8")

    def link(self, path: Path, target: Path) -> None:
        try:
            path.symlink_to(target, target_is_directory=True)
        except (OSError, NotImplementedError) as error:
            self.skipTest(f"directory symlinks unavailable: {error}")

    def run_cleanup(self, *args: str, script: Path = SCRIPT, bmad: Path | None = None,
                    module: str = "bmb") -> tuple[int, dict]:
        result = subprocess.run(
            [sys.executable, str(script), "--bmad-dir", str(bmad if bmad is not None else self.bmad),
             "--module-code", module, *args],
            cwd=self.root, capture_output=True, text=True, check=False,
        )
        self.assertIn(result.returncode, {0, 1}, result.stderr + result.stdout)
        return result.returncode, json.loads(result.stdout)

    def assert_no_cleanup(self, result: tuple[int, dict], diagnostic: str) -> None:
        exit_code, output = result
        self.assertEqual(1, exit_code, output)
        self.assertEqual("error", output["status"])
        self.assertIn(diagnostic, output["error"])
        self.assertTrue((self.bmad / "bmb" / "alpha" / "SKILL.md").is_file())
        self.assertTrue((self.bmad / "core" / "note.txt").is_file())
        self.assertTrue((self.outside / "unrelated.txt").is_file())

    def test_valid_cleanup_and_idempotence_for_all_installed_and_template_copies(self) -> None:
        self.write_marker(self.skills / "alpha", "SKILL.md")
        for index, script in enumerate(SCRIPTS):
            with self.subTest(script=script.relative_to(ROOT)):
                bmad = self.root / str(index) / "_bmad"
                self.write_marker(bmad / "bmb" / "alpha", "SKILL.md")
                self.write_marker(bmad / "core", "note.txt")
                self.write_marker(bmad / "_config", "config.yaml")
                self.write_marker(bmad / "extra" / "nested", "note.txt")
                self.write_marker(bmad, "config.yaml")
                options = ("--skills-dir", str(self.skills), "--also-remove", "_config",
                           "--also-remove", "extra/nested", "--also-remove", "core")
                exit_code, output = self.run_cleanup(*options, script=script, bmad=bmad)
                self.assertEqual(0, exit_code, output)
                self.assertEqual(["bmb", "core", "_config", "extra/nested"], output["directories_removed"])
                self.assertEqual(4, output["files_removed_count"])
                self.assertEqual(["alpha"], output["safety_checks"]["verified_skills"])
                self.assertTrue((bmad / "config.yaml").is_file())
                self.assertTrue((self.skills / "alpha" / "SKILL.md").is_file())

                exit_code, output = self.run_cleanup(*options, script=script, bmad=bmad)
                self.assertEqual(0, exit_code, output)
                self.assertEqual([], output["directories_removed"])
                self.assertEqual(["bmb", "core", "_config", "extra/nested"], output["directories_not_found"])

    def test_invalid_module_or_later_addition_does_not_remove_any_target(self) -> None:
        for name in (".", "", "..", "../outside", "missing/../../outside",
                     str(self.outside), str(self.bmad / "core")):
            with self.subTest(option="--also-remove", name=name):
                self.assert_no_cleanup(self.run_cleanup("--also-remove", name), "relative descendant")
            with self.subTest(option="--module-code", name=name):
                self.assert_no_cleanup(self.run_cleanup(module=name), "relative descendant")

    def test_redirected_deletion_candidates_fail_before_deletion(self) -> None:
        self.link(self.bmad / "redirect-out", self.outside)
        self.link(self.bmad / "redirect-in", self.bmad / "core")
        for name, diagnostic in (
            ("redirect-out", "outside the configured root"),
            ("redirect-out/missing", "outside the configured root"),
            ("redirect-in", "different directory"),
        ):
            with self.subTest(name=name):
                self.assert_no_cleanup(self.run_cleanup("--also-remove", name), diagnostic)

    def test_missing_installed_skill_still_prevents_all_cleanup(self) -> None:
        self.assert_no_cleanup(
            self.run_cleanup("--skills-dir", str(self.skills)), "Skills not found at installed location",
        )

    def test_installed_skill_redirect_cannot_verify_a_legacy_skill(self) -> None:
        self.link(self.skills / "alpha", self.outside)
        self.assert_no_cleanup(
            self.run_cleanup("--skills-dir", str(self.skills)), "--skills-dir entry 'alpha' resolves outside",
        )

    def test_installed_root_or_member_cannot_be_part_of_the_deletion_plan(self) -> None:
        for location in (self.bmad / "bmb", self.bmad / "bmb" / "alpha"):
            with self.subTest(location=location):
                self.assert_no_cleanup(
                    self.run_cleanup("--skills-dir", str(location)), "inside a cleanup target",
                )
        self.link(self.bmad / "alpha", self.bmad / "bmb" / "alpha")
        self.assert_no_cleanup(
            self.run_cleanup("--skills-dir", str(self.bmad)), "overlaps a cleanup target",
        )

    def test_broken_and_looping_redirects_are_not_treated_as_missing(self) -> None:
        self.link(self.bmad / "broken", self.root / "nonexistent")
        self.link(self.bmad / "loop", self.bmad / "loop")
        for name in ("broken", "broken/missing", "loop"):
            with self.subTest(name=name):
                self.assert_no_cleanup(self.run_cleanup("--also-remove", name), "Cannot resolve")

    def test_existing_nondirectory_roots_are_invalid(self) -> None:
        existing_file = self.bmad / "config.yaml"
        self.assert_no_cleanup(self.run_cleanup(bmad=existing_file), "not a directory")
        self.assert_no_cleanup(
            self.run_cleanup("--skills-dir", str(existing_file)), "not a directory",
        )

    def test_scan_failure_before_deletion_is_reported_as_json(self) -> None:
        module = runpy.run_path(str(SCRIPT))
        real_walk = os.walk

        def fail_on_second_target(path, *args, **kwargs):
            if path == self.bmad / "core":
                kwargs["onerror"](PermissionError("cannot scan the second target"))
            return real_walk(path, *args, **kwargs)

        with (
            mock.patch.object(sys, "argv", [str(SCRIPT), "--bmad-dir", str(self.bmad),
                                            "--module-code", "bmb"]),
            mock.patch.object(os, "walk", side_effect=fail_on_second_target),
            contextlib.redirect_stdout(io.StringIO()) as output,
            self.assertRaises(SystemExit) as failure,
        ):
            module["main"]()
        self.assert_no_cleanup((failure.exception.code, json.loads(output.getvalue())), "cannot scan")

    def test_explicit_nested_removal_does_not_double_count_files(self) -> None:
        self.write_marker(self.bmad / "extra" / "nested", "child.txt")
        self.write_marker(self.bmad / "extra", "parent.txt")
        exit_code, output = self.run_cleanup("--also-remove", "extra/nested", "--also-remove", "extra")
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["bmb", "core", "extra/nested", "extra"], output["directories_removed"])
        self.assertEqual(4, output["files_removed_count"])

    def test_explicit_root_aliases_and_contained_installed_alias_preserve_verification(self) -> None:
        bmad_alias = self.root / "bmad-alias"
        skills_alias = self.root / "skills-alias"
        self.link(bmad_alias, self.bmad)
        self.link(skills_alias, self.skills)
        self.write_marker(self.skills / "targets" / "alpha", "SKILL.md")
        self.link(self.skills / "alpha", self.skills / "targets" / "alpha")
        exit_code, output = self.run_cleanup("--skills-dir", str(skills_alias), bmad=bmad_alias)
        self.assertEqual(0, exit_code, output)
        self.assertEqual(str(self.bmad.resolve()), output["bmad_dir"])
        self.assertEqual(str(self.skills.resolve()), output["safety_checks"]["skills_dir"])
        self.assertEqual(["alpha"], output["safety_checks"]["verified_skills"])
        self.assertEqual(["bmb", "core"], output["directories_removed"])


if __name__ == "__main__":
    unittest.main()
