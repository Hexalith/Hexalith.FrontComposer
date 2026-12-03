"""Regressions for installed and scaffolded BMAD merge and cleanup boundaries."""

from __future__ import annotations

import contextlib
import csv
import hashlib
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
MERGE_HELP_SCRIPTS = tuple(
    ROOT / mirror / "skills" / path
    for mirror in (".agent", ".agents", ".claude")
    for path in (
        "bmad-bmb-setup/scripts/merge-help-csv.py",
        "bmad-module-builder/assets/setup-skill-template/scripts/merge-help-csv.py",
        "bmad-module-builder/assets/standalone-module-template/merge-help-csv.py",
    )
)
HELP_HEADER = "module,skill,display-name,menu-code\n"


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
        self.write_ownership(self.bmad, "bmb/alpha/SKILL.md", "core/note.txt")

    @staticmethod
    def write_marker(directory: Path, name: str) -> None:
        directory.mkdir(parents=True, exist_ok=True)
        (directory / name).write_text("keep until verified\n", encoding="utf-8")

    @staticmethod
    def write_ownership(bmad: Path, *relative_paths: str, skill_ids: dict[str, str] | None = None,
                        registered_modules: tuple[str, ...] | None = None) -> None:
        manifest = bmad / "_config" / "files-manifest.csv"
        manifest.parent.mkdir(parents=True, exist_ok=True)
        if registered_modules is None:
            registered_modules = tuple(sorted({name.split("/")[0] for name in relative_paths
                                                if "/" in name and not name.startswith("_config/")}))
        module_rows = "".join(f"  - name: {name}\n    version: 6.12.4\n" for name in registered_modules)
        manifest.with_name("manifest.yaml").write_text(
            f"installation:\n  version: 6.12.4\nmodules:\n{module_rows}ides: []\n", encoding="utf-8",
        )
        entries = tuple(dict.fromkeys((*relative_paths, "_config/manifest.yaml")))
        with manifest.open("w", encoding="utf-8", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(("type", "name", "module", "path", "hash"))
            for relative in entries:
                file = bmad / relative
                digest = hashlib.sha256(file.read_bytes()).hexdigest()
                writer.writerow(("fixture", file.stem, relative.split("/")[0], relative, digest))
        if skill_ids is None:
            skill_ids = {relative: Path(relative).parent.name for relative in relative_paths
                         if relative.endswith("/SKILL.md")}
        with manifest.with_name("skill-manifest.csv").open("w", encoding="utf-8", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(("canonicalId", "name", "description", "module", "path"))
            for path, canonical_id in skill_ids.items():
                writer.writerow((canonical_id, Path(path).parent.name, "", path.split("/")[0], f"_bmad/{path}"))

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
                (bmad / "_config").mkdir()
                (bmad / "_config" / "bmad-help.csv").write_text(
                    "module,skill,display-name,menu-code\nBMad Builder,alpha,Fixture action,AL\n", encoding="utf-8",
                )
                self.write_marker(bmad / "bmb" / "nested", "note.txt")
                self.write_marker(bmad, "config.yaml")
                self.write_ownership(
                    bmad, "bmb/alpha/SKILL.md", "core/note.txt", "bmb/nested/note.txt",
                )
                options = ("--skills-dir", str(self.skills), "--also-remove", "_config",
                           "--also-remove", "bmb/nested", "--also-remove", "core")
                exit_code, output = self.run_cleanup(*options, script=script, bmad=bmad)
                self.assertEqual(0, exit_code, output)
                self.assertEqual(["bmb", "core", "_config"], output["directories_removed"])
                self.assertEqual(7, output["files_removed_count"])
                self.assertEqual(["alpha"], output["safety_checks"]["verified_skills"])
                self.assertTrue((bmad / "config.yaml").is_file())
                self.assertTrue((self.skills / "alpha" / "SKILL.md").is_file())

                exit_code, output = self.run_cleanup(*options, script=script, bmad=bmad)
                self.assertEqual(0, exit_code, output)
                self.assertEqual([], output["directories_removed"])
                self.assertEqual(["bmb", "core", "_config", "bmb/nested"], output["directories_not_found"])

    def test_installed_and_template_cleanup_implementations_are_identical(self) -> None:
        expected = SCRIPT.read_text(encoding="utf-8")
        for script in SCRIPTS:
            with self.subTest(script=script.relative_to(ROOT)):
                self.assertEqual(expected, script.read_text(encoding="utf-8"))

    def run_help_merge(self, script: Path, bmad: Path, source: Path,
                       *legacy_flags: str) -> subprocess.CompletedProcess:
        return subprocess.run(
            [sys.executable, str(script), "--target", str(bmad / "module-help.csv"),
             "--source", str(source), *legacy_flags],
            cwd=self.root, capture_output=True, text=True, check=False,
        )

    def test_help_merge_preserves_unregistered_csvs_in_all_installed_and_template_copies(self) -> None:
        fresh = self.root / "source.csv"
        fresh.write_text(HELP_HEADER + "bmb,fresh,New row,NW\n", encoding="utf-8")
        for index, script in enumerate(MERGE_HELP_SCRIPTS):
            with self.subTest(script=script.relative_to(ROOT)):
                bmad = self.root / str(index) / "_bmad"
                legacy_csvs = (bmad / "bmb/module-help.csv", bmad / "core/module-help.csv")
                custom_rows = (b"bmb,custom-bmb,Custom module row,CB\n",
                               b"core,custom-core,Custom core row,CC\n")
                for legacy, custom in zip(legacy_csvs, custom_rows):
                    legacy.parent.mkdir(parents=True)
                    legacy.write_bytes(HELP_HEADER.encode("utf-8") + custom)
                target = bmad / "module-help.csv"
                target.write_text(
                    HELP_HEADER + "bmb,old,Old row,OL\ncore,current,Current core row,CO\n", encoding="utf-8",
                )

                result = self.run_help_merge(
                    script, bmad, fresh, "--legacy-dir", str(bmad), "--module-code", "bmb",
                )

                self.assertEqual(0, result.returncode, result.stderr)
                summary = json.loads(result.stdout)
                self.assertEqual([], summary["legacy_csvs_deleted"])
                self.assertEqual(1, summary["rows_removed"])
                self.assertEqual(1, summary["rows_added"])
                self.assertEqual(
                    HELP_HEADER + "core,current,Current core row,CO\nbmb,fresh,New row,NW\n",
                    target.read_text(encoding="utf-8"),
                )
                for legacy, custom in zip(legacy_csvs, custom_rows):
                    self.assertEqual(HELP_HEADER.encode("utf-8") + custom, legacy.read_bytes())

    def test_only_guarded_cleanup_removes_installer_owned_help_after_merge(self) -> None:
        self.write_marker(self.skills / "alpha", "SKILL.md")
        fresh = self.root / "source.csv"
        fresh.write_text(HELP_HEADER + "bmb,fresh,New row,NW\n", encoding="utf-8")
        help_paths = ("bmb/module-help.csv", "core/module-help.csv")
        for module, relative in zip(("bmb", "core"), help_paths):
            (self.bmad / relative).write_text(
                HELP_HEADER + f"{module},old,Installer row,OL\n", encoding="utf-8",
            )
        self.write_ownership(self.bmad, "bmb/alpha/SKILL.md", "core/note.txt", *help_paths)
        legacy_before = {name: (self.bmad / name).read_bytes() for name in help_paths}

        result = self.run_help_merge(MERGE_HELP_SCRIPTS[3], self.bmad, fresh)
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual(legacy_before, {name: (self.bmad / name).read_bytes() for name in help_paths})

        changed = self.bmad / help_paths[0]
        changed.write_bytes(legacy_before[help_paths[0]] + b"bmb,custom,Custom row,CU\n")
        exit_code, output = self.run_cleanup("--skills-dir", str(self.skills))
        self.assertEqual(1, exit_code, output)
        self.assertIn("Legacy installer file has changed: bmb/module-help.csv", output["error"])
        self.assertTrue(changed.read_bytes().endswith(b"bmb,custom,Custom row,CU\n"))
        self.assertEqual(legacy_before[help_paths[1]], (self.bmad / help_paths[1]).read_bytes())

        changed.write_bytes(legacy_before[help_paths[0]])
        exit_code, output = self.run_cleanup("--skills-dir", str(self.skills))
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["bmb", "core"], output["directories_removed"])
        for name in help_paths:
            self.assertFalse((self.bmad / name).exists())
        self.assertEqual(fresh.read_text(encoding="utf-8"), (self.bmad / "module-help.csv").read_text(encoding="utf-8"))

    def test_help_merge_rejects_target_links_to_legacy_csvs(self) -> None:
        fresh = self.root / "source.csv"
        fresh.write_text(HELP_HEADER + "bmb,fresh,New row,NW\n", encoding="utf-8")
        original = (HELP_HEADER + "bmb,custom,Custom row,CU\n").encode("utf-8")
        for kind in ("symlink", "hard link"):
            with self.subTest(kind=kind):
                bmad = self.root / kind / "_bmad"
                legacy = bmad / "bmb/module-help.csv"
                legacy.parent.mkdir(parents=True)
                legacy.write_bytes(original)
                target = bmad / "module-help.csv"
                try:
                    if kind == "symlink":
                        target.symlink_to(legacy)
                    else:
                        os.link(legacy, target)
                except (OSError, NotImplementedError) as error:
                    self.skipTest(f"{kind} unavailable: {error}")

                result = self.run_help_merge(MERGE_HELP_SCRIPTS[3], bmad, fresh)

                self.assertEqual(1, result.returncode)
                self.assertIn("without symbolic links or extra hard links", result.stderr)
                self.assertTrue(target.samefile(legacy))
                self.assertEqual(original, legacy.read_bytes())

    def test_incomplete_legacy_merge_options_do_not_change_target(self) -> None:
        fresh = self.root / "source.csv"
        fresh.write_text(HELP_HEADER + "bmb,fresh,New row,NW\n", encoding="utf-8")
        target = self.bmad / "module-help.csv"
        original = HELP_HEADER + "bmb,old,Old row,OL\n"
        target.write_text(original, encoding="utf-8")

        result = self.run_help_merge(MERGE_HELP_SCRIPTS[3], self.bmad, fresh, "--legacy-dir", str(self.bmad))

        self.assertEqual(1, result.returncode)
        self.assertIn("--module-code is required when --legacy-dir is provided", result.stderr)
        self.assertEqual(original, target.read_text(encoding="utf-8"))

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
        (self.skills / "alpha").mkdir()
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
        self.write_marker(self.bmad / "bmb" / "nested", "child.txt")
        self.write_marker(self.bmad / "bmb", "parent.txt")
        self.write_ownership(
            self.bmad, "bmb/alpha/SKILL.md", "core/note.txt", "bmb/nested/child.txt", "bmb/parent.txt",
        )
        exit_code, output = self.run_cleanup("--also-remove", "bmb/nested")
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["bmb", "core"], output["directories_removed"])
        self.assertEqual(["bmb/nested"], output["directories_not_found"])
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

    def test_unrelated_same_leaf_directory_is_not_authorized_by_a_manifest_entry_elsewhere(self) -> None:
        self.write_marker(self.bmad / "recreated" / "bmb", "unrelated.txt")
        self.assert_no_cleanup(
            self.run_cleanup("--also-remove", "recreated/bmb"), "outside the selected legacy module",
        )
        self.assertTrue((self.bmad / "recreated" / "bmb" / "unrelated.txt").is_file())

    def test_unknown_files_and_even_empty_unowned_directories_block_the_entire_plan(self) -> None:
        other_file = self.bmad / "core" / "unrelated.txt"
        self.write_marker(other_file.parent, other_file.name)
        self.assert_no_cleanup(
            self.run_cleanup(), "No legacy installer ownership for file 'core/unrelated.txt'",
        )
        self.assertTrue(other_file.exists())
        other_file.unlink()
        extra_directory = self.bmad / "core" / "empty-user-directory"
        extra_directory.mkdir()
        self.assert_no_cleanup(self.run_cleanup(), "No legacy installer ownership for directory")
        self.assertTrue(extra_directory.is_dir())

    def test_replaced_file_with_the_same_path_is_not_installer_owned(self) -> None:
        file = self.bmad / "core" / "note.txt"
        file.write_text("changed by the user\n", encoding="utf-8")
        self.assert_no_cleanup(self.run_cleanup(), "Legacy installer file has changed: core/note.txt")
        self.assertEqual("changed by the user\n", file.read_text(encoding="utf-8"))

    def test_crlf_checkout_of_known_utf8_text_uses_exact_installer_digest(self) -> None:
        note = self.bmad / "core" / "note.txt"
        stream_boundary = b"x" * 65535
        note.write_bytes(stream_boundary + "\né\n".encode())
        self.write_ownership(self.bmad, "bmb/alpha/SKILL.md", "core/note.txt")
        note.write_bytes(stream_boundary + "\r\né\r\n".encode())
        exit_code, output = self.run_cleanup()
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["bmb", "core"], output["directories_removed"])

    def test_do_not_normalize_binary_invalid_utf8_or_bare_carriage_returns(self) -> None:
        for relative, original, changed in (
            ("core/blob.pyc", b"raw\n", b"raw\r\n"),
            ("core/invalid.txt", b"\xff\n", b"\xff\r\n"),
            ("core/lone-cr.txt", b"raw\n", b"raw\r"),
        ):
            with self.subTest(relative=relative):
                path = self.bmad / relative
                path.write_bytes(original)
                self.write_ownership(self.bmad, "bmb/alpha/SKILL.md", "core/note.txt", relative)
                path.write_bytes(changed)
                self.assert_no_cleanup(self.run_cleanup(), f"Legacy installer file has changed: {relative}")
                path.unlink()

    def test_installer_skill_registry_identifies_canonical_copy_not_packaged_templates(self) -> None:
        module = "bmb/bmad-module-builder"
        template = module + "/assets/setup-skill-template/SKILL.md"
        self.write_marker(self.bmad / module, "SKILL.md")
        self.write_marker(self.bmad / Path(template).parent, "SKILL.md")
        self.write_ownership(self.bmad, "core/note.txt", module + "/SKILL.md", template, "bmb/alpha/SKILL.md",
                             skill_ids={module + "/SKILL.md": "builder-id",
                                        "bmb/alpha/SKILL.md": "alpha"})
        self.write_marker(self.skills / "bmad-module-builder", "SKILL.md")
        self.write_marker(self.skills / "alpha", "SKILL.md")
        self.assert_no_cleanup(self.run_cleanup("--skills-dir", str(self.skills)),
                               "Skills not found at installed location")
        self.write_marker(self.skills / "builder-id", "SKILL.md")
        exit_code, output = self.run_cleanup("--skills-dir", str(self.skills))
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["alpha", "builder-id"], output["safety_checks"]["verified_skills"])
        self.assertTrue((self.skills / "builder-id" / "SKILL.md").is_file())
        self.assertFalse((self.bmad / template).exists())

    def test_missing_malformed_conflicting_and_duplicate_manifest_rows_stop_all_removals(self) -> None:
        path = self.bmad / "_config" / "files-manifest.csv"
        contents = path.read_text(encoding="utf-8")
        path.unlink()
        self.assert_no_cleanup(self.run_cleanup(), "Missing legacy installer ownership manifest")
        for contents_to_write, message in (
            (contents.replace("type,name,module,path,hash", "type,name,owner,path,hash"),
             "Invalid legacy installer ownership manifest header"),
            (contents.replace(",core,core/note.txt,", ",bmb,core/note.txt,"),
             "Invalid legacy installer ownership row"),
            (contents + contents.splitlines()[-1] + "\n", "Ambiguous legacy installer ownership"),
            (contents + '"unterminated', "unexpected end of data"),
        ):
            with self.subTest(diagnostic=message):
                path.write_text(contents_to_write, encoding="utf-8")
                self.assert_no_cleanup(self.run_cleanup(), message)

    def test_merged_files_may_already_be_absent_and_shared_evidence_persists_until_final_module(self) -> None:
        self.write_marker(self.bmad / "tea", "standalone-data.txt")
        self.write_ownership(self.bmad, "bmb/alpha/SKILL.md", "core/note.txt",
                             "tea/standalone-data.txt")
        # A foreign file under metadata is harmless while the directory is retained.
        note = self.bmad / "_config" / "user-note.txt"
        self.write_marker(note.parent, note.name)
        # Simulate the config/help merge having already removed prior files.
        (self.bmad / "core" / "note.txt").unlink()
        exit_code, output = self.run_cleanup("--also-remove", "_config")
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["bmb", "core"], output["directories_removed"])
        self.assertEqual(
            [{"directory": "_config", "reason": "legacy-modules-remain", "modules": ["tea"]}],
            output["directories_retained"],
        )
        self.assertTrue((self.bmad / "_config" / "files-manifest.csv").is_file())
        self.assertTrue(note.is_file())
        exit_code, output = self.run_cleanup("--also-remove", "_config", module="tea")
        self.assertEqual(1, exit_code, output)
        self.assertIn("No legacy installer ownership", output["error"])
        self.assertTrue((self.bmad / "tea" / "standalone-data.txt").is_file())
        note.unlink()
        exit_code, output = self.run_cleanup("--also-remove", "_config", module="tea")
        self.assertEqual(0, exit_code, output)
        self.assertEqual(["tea", "_config"], output["directories_removed"])
        self.assertFalse((self.bmad / "_config").exists())

    def test_unrelated_or_malformed_metadata_never_uses_the_generated_registry_exception(self) -> None:
        other_file = self.bmad / "_config" / "notes.txt"
        self.write_marker(other_file.parent, other_file.name)
        self.assert_no_cleanup(self.run_cleanup("--also-remove", "_config"), "No legacy installer ownership")
        self.assertTrue(other_file.exists())
        other_file.unlink()
        other_file.with_name("bmad-help.csv").write_text(
            "module,skill,display-name,menu-code\nUser,unrelated,My personal notes,US\n", encoding="utf-8",
        )
        self.assert_no_cleanup(self.run_cleanup("--also-remove", "_config"), "Unverified legacy installer help row")
        other_file.with_name("skill-manifest.csv").write_text(
            "canonicalId,name,description,module,path\nbogus,bogus,,bmb,_bmad/bmb/bogus/SKILL.md\n",
            encoding="utf-8",
        )
        self.assert_no_cleanup(self.run_cleanup("--also-remove", "_config"), "Invalid or ambiguous legacy installer skill row")

    def test_registered_module_inventory_excludes_scaffolding_and_other_modules(self) -> None:
        self.write_marker(self.bmad / "scripts", "render_skill.py")
        self.write_marker(self.bmad / "tea", "config.yaml")
        self.write_ownership(
            self.bmad, "bmb/alpha/SKILL.md", "core/note.txt", "scripts/render_skill.py", "tea/config.yaml",
            registered_modules=("bmb", "core", "tea"),
        )
        self.assert_no_cleanup(self.run_cleanup(module="scripts"), "Legacy installer module is not registered")
        for target in ("tea", "scripts"):
            self.assert_no_cleanup(self.run_cleanup("--also-remove", target), "outside the selected legacy module")
        self.assertTrue((self.bmad / "scripts" / "render_skill.py").is_file())
        self.assertTrue((self.bmad / "tea" / "config.yaml").is_file())

    def test_ambiguous_installer_module_registry_stops_all_removals(self) -> None:
        self.write_ownership(self.bmad, "bmb/alpha/SKILL.md", "core/note.txt",
                             registered_modules=("bmb", "core", "bmb"))
        self.assert_no_cleanup(self.run_cleanup(), "Ambiguous legacy installer module")


if __name__ == "__main__":
    unittest.main()
