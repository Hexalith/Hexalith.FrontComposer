#!/usr/bin/env python3
# /// script
# requires-python = ">=3.10"
# ///
"""Tests for scaffold-setup-skill.py"""

import errno
import json
import os
import runpy
import shutil
import stat
import subprocess
import sys
import tempfile
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
from pathlib import Path
from unittest import SkipTest
from unittest.mock import patch

SCRIPT = Path(__file__).resolve().parent.parent / "scaffold-setup-skill.py"
TEMPLATE_DIR = Path(__file__).resolve().parent.parent.parent / "assets" / "setup-skill-template"


def run_scaffold(tmp: Path, *, rename=None, script: Path = SCRIPT, **kwargs) -> tuple[int, dict]:
    """Run the scaffold script and return (exit_code, parsed_json)."""
    target_dir = kwargs.get("target_dir", str(tmp / "output"))
    Path(target_dir).mkdir(parents=True, exist_ok=True)

    module_code = kwargs.get("module_code", "tst")
    module_name = kwargs.get("module_name", "Test Module")

    yaml_path = tmp / "module.yaml"
    csv_path = tmp / "module-help.csv"
    yaml_path.write_text(kwargs.get("yaml_content", f'code: {module_code}\nname: "{module_name}"\n'))
    csv_content = kwargs.get(
        "csv_content",
        "module,skill,display-name,menu-code,description,action,args,phase,after,before,required,output-location,outputs\n"
        f'{module_name},{module_code}-example,Example,EX,An example skill,do-thing,,anytime,,,false,output_folder,artifact\n',
    )
    if isinstance(csv_content, bytes):
        csv_path.write_bytes(csv_content)
    else:
        csv_path.write_text(csv_content, encoding="utf-8")

    cmd = [
        sys.executable,
        str(script),
        "--target-dir", target_dir,
        "--module-code", module_code,
        "--module-name", module_name,
        "--module-yaml", str(yaml_path),
        "--module-csv", str(csv_path),
    ]
    stderr = ""
    if rename is None:
        result = subprocess.run(cmd, capture_output=True, text=True)
        returncode, stdout = result.returncode, result.stdout
        stderr = result.stderr
    else:
        output, error = StringIO(), StringIO()
        main = runpy.run_path(str(script))["main"]
        with (
            patch.object(sys, "argv", cmd[1:]),
            patch.object(Path, "rename", rename),
            redirect_stdout(output),
            redirect_stderr(error),
        ):
            returncode = main()
        stdout, stderr = output.getvalue(), error.getvalue()
    try:
        data = json.loads(stdout)
    except json.JSONDecodeError:
        data = {"raw_stdout": stdout, "raw_stderr": stderr}
    return returncode, data


def test_basic_scaffold():
    """Test that scaffolding creates the expected structure."""
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()

        code, data = run_scaffold(tmp, target_dir=str(target_dir))
        assert code == 0, f"Script failed: {data}"
        assert data["status"] == "success"
        assert data["setup_skill"] == "tst-setup"

        setup_dir = target_dir / "tst-setup"
        assert setup_dir.is_dir()
        assert (setup_dir / "SKILL.md").is_file()
        assert (setup_dir / "scripts" / "merge-config.py").is_file()
        assert (setup_dir / "scripts" / "merge-help-csv.py").is_file()
        assert (setup_dir / "scripts" / "cleanup-legacy.py").is_file()
        assert (setup_dir / "assets" / "module.yaml").is_file()
        assert (setup_dir / "assets" / "module-help.csv").is_file()


def test_skill_md_frontmatter_substitution():
    """Test that SKILL.md placeholders are replaced."""
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()

        code, data = run_scaffold(
            tmp,
            target_dir=str(target_dir),
            module_code="xyz",
            module_name="XYZ Studio",
        )
        assert code == 0

        skill_md = (target_dir / "xyz-setup" / "SKILL.md").read_text()
        assert "xyz-setup" in skill_md
        assert "XYZ Studio" in skill_md
        assert "{setup-skill-name}" not in skill_md
        assert "{module-name}" not in skill_md
        assert "{module-code}" not in skill_md


def test_template_frontmatter_uses_quoted_name_placeholder():
    """Test that the template frontmatter is valid before substitution."""
    template_skill_md = (TEMPLATE_DIR / "SKILL.md").read_text()
    assert 'name: "{setup-skill-name}"' in template_skill_md


def test_generated_files_written():
    """Test that module.yaml and module-help.csv contain generated content."""
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()

        custom_yaml = 'code: abc\nname: "ABC Module"\ndescription: "Custom desc"\n'
        custom_csv = "module,skill,display-name,menu-code,description,action,args,phase,after,before,required,output-location,outputs\nABC Module,bmad-abc-thing,Do Thing,DT,Does the thing,run,,anytime,,,false,output_folder,report\n"

        code, data = run_scaffold(
            tmp,
            target_dir=str(target_dir),
            module_code="abc",
            module_name="ABC Module",
            yaml_content=custom_yaml,
            csv_content=custom_csv,
        )
        assert code == 0

        yaml_content = (target_dir / "abc-setup" / "assets" / "module.yaml").read_text()
        assert "ABC Module" in yaml_content
        assert "Custom desc" in yaml_content

        csv_content = (target_dir / "abc-setup" / "assets" / "module-help.csv").read_text()
        assert "bmad-abc-thing" in csv_content
        assert "DT" in csv_content


def test_anti_zombie_replaces_existing():
    """Test that an existing setup skill is replaced cleanly."""
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()

        # First scaffold
        run_scaffold(tmp, target_dir=str(target_dir))
        stale_file = target_dir / "tst-setup" / "stale-marker.txt"
        stale_file.write_text("should be removed")

        # Second scaffold should remove stale file
        code, data = run_scaffold(tmp, target_dir=str(target_dir))
        assert code == 0
        assert not stale_file.exists()
        assert list(target_dir.iterdir()) == [target_dir / "tst-setup"]


def snapshot_tree(path: Path) -> dict[Path, bytes]:
    return {entry.relative_to(path): entry.read_bytes() for entry in path.rglob("*") if entry.is_file()}


def installed_setup(tmp: Path) -> Path:
    code, data = run_scaffold(tmp, module_name="Previous version")
    assert code == 0, data
    target = tmp / "output" / "tst-setup"
    (target / "custom.txt").write_text("previous user's file", encoding="utf-8")
    return target


def test_generation_failure_leaves_previous_skill_unchanged():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)

        code, data = run_scaffold(root, module_name="New version", csv_content=b"\xff")

        assert code == 2, data
        assert data["status"] == "error"
        assert "utf-8" in data["message"]
        assert snapshot_tree(target) == prior
        assert list(target.parent.iterdir()) == [target]


def test_missing_staged_helper_leaves_previous_skill_unchanged():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)
        script = root / "incomplete-builder" / "scripts" / SCRIPT.name
        script.parent.mkdir(parents=True)
        shutil.copy2(SCRIPT, script)
        template = script.parent.parent / "assets" / "setup-skill-template"
        shutil.copytree(TEMPLATE_DIR, template)
        (template / "scripts" / "merge-config.py").unlink()

        code, data = run_scaffold(root, script=script, module_name="New version")

        assert code == 2, data
        assert data["status"] == "error"
        assert "Incomplete staged setup skill" in data["message"]
        assert "scripts/merge-config.py" in data["message"]
        assert snapshot_tree(target) == prior
        assert list(target.parent.iterdir()) == [target]


def test_busy_live_directory_is_never_deleted():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)

        def fail_first_rename(source: Path, destination: Path) -> None:
            assert source == target.resolve()
            assert destination.name == "previous"
            raise OSError(errno.EBUSY, "injected busy live directory")

        code, data = run_scaffold(root, rename=fail_first_rename, module_name="New version")

        assert code == 2, data
        assert data["status"] == "error"
        assert "busy live directory" in data["message"]
        assert snapshot_tree(target) == prior
        assert list(target.parent.iterdir()) == [target]


def test_promotion_failure_restores_previous_skill():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        custom = target / "custom.txt"
        link = target / "link.txt"
        if os.name == "posix":
            custom.chmod(0o751)
            link.symlink_to(custom.name)
        prior_mode = stat.S_IMODE(custom.stat().st_mode)
        prior = snapshot_tree(target)
        real_rename = Path.rename
        attempts = []

        def fail_promotion(source: Path, destination: Path) -> Path:
            attempts.append((source.name, destination.name))
            if source.name == "replacement":
                assert "New version" in (source / "SKILL.md").read_text(encoding="utf-8")
                assert (source / "assets" / "module-help.csv").is_file()
                assert snapshot_tree(source.parent / "previous") == prior
                raise OSError("injected replace failure")
            return real_rename(source, destination)

        code, data = run_scaffold(root, rename=fail_promotion, module_name="New version")

        assert code == 2, data
        assert data["status"] == "error"
        assert "injected replace failure" in data["message"]
        assert attempts == [("tst-setup", "previous"), ("replacement", "tst-setup"), ("previous", "tst-setup")]
        assert snapshot_tree(target) == prior
        assert stat.S_IMODE(custom.stat().st_mode) == prior_mode
        if os.name == "posix":
            assert link.is_symlink()
            assert link.readlink() == Path(custom.name)
        assert list(target.parent.iterdir()) == [target]


def test_rollback_failure_reports_intact_backup():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)
        real_rename = Path.rename

        def fail_promotion_and_rollback(source: Path, destination: Path) -> Path:
            if source.name in {"replacement", "previous"}:
                raise OSError(f"injected {source.name} move failure")
            return real_rename(source, destination)

        code, data = run_scaffold(root, rename=fail_promotion_and_rollback, module_name="New version")

        assert code == 2, data
        assert data["status"] == "error"
        assert "injected replacement move failure" in data["message"]
        assert "injected previous move failure" in data["message"]
        assert not target.exists()
        backup = Path(data["recovery_path"])
        assert backup.parent.parent == target.parent.resolve()
        assert backup.name == "previous"
        assert snapshot_tree(backup) == prior


def test_occupied_rollback_destination_is_not_replaced():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)
        real_rename = Path.rename

        def occupy_destination(source: Path, destination: Path) -> Path:
            if source.name == "replacement":
                destination.mkdir()
                (destination / "new.txt").write_text("leave intact", encoding="utf-8")
                raise FileExistsError("injected destination collision")
            assert source.name != "previous", "rollback must not overwrite an occupied destination"
            return real_rename(source, destination)

        code, data = run_scaffold(root, rename=occupy_destination, module_name="New version")

        assert code == 2, data
        assert data["status"] == "error"
        assert "destination became occupied before rollback" in data["message"]
        assert (target / "new.txt").read_text(encoding="utf-8") == "leave intact"
        assert snapshot_tree(Path(data["recovery_path"])) == prior


def test_cleanup_failure_reports_completed_install_and_retained_workspace():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)

        def fail_cleanup(path: Path) -> None:
            assert path.parent == target.parent.resolve()
            assert path.name.startswith(".bmad-setup-")
            raise OSError("injected cleanup failure")

        with patch.object(shutil, "rmtree", fail_cleanup):
            code, data = run_scaffold(root, rename=Path.rename, module_name="New version")

        assert code == 0, data
        assert data["status"] == "success"
        assert "New version" in (target / "SKILL.md").read_text(encoding="utf-8")
        warning = data["cleanup_warning"]
        assert "injected cleanup failure" in warning["message"]
        workspace = Path(warning["workspace"])
        backup = Path(warning["backup_path"])
        assert backup.parent == workspace
        assert snapshot_tree(backup) == prior


def test_detected_mounted_directory_leaves_backup_intact():
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        target = installed_setup(root)
        prior = snapshot_tree(target)

        def is_mount(path: Path) -> bool:
            return path.parts[-2:] == ("previous", "assets")

        with patch.object(os.path, "ismount", is_mount):
            code, data = run_scaffold(root, rename=Path.rename, module_name="New version")

        assert code == 0, data
        assert data["status"] == "success"
        assert "New version" in (target / "SKILL.md").read_text(encoding="utf-8")
        warning = data["cleanup_warning"]
        assert "Found a mounted directory under the prior skill" in warning["message"]
        assert snapshot_tree(Path(warning["backup_path"])) == prior


def test_invalid_module_codes_are_rejected_before_changing_existing_skills():
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        existing = target_dir / "tst-setup"
        existing.mkdir(parents=True)
        marker = existing / "keep.txt"
        marker.write_text("unchanged", encoding="utf-8")

        for module_code in ("", ".", "two/parts", r"two\parts", "two:parts", "two parts"):
            code, data = run_scaffold(tmp, module_code=module_code)
            assert code == 2, data
            assert data["status"] == "error"
            assert "single identifier" in data["message"]
            assert list(target_dir.iterdir()) == [existing]
            assert marker.read_text(encoding="utf-8") == "unchanged"


def test_absolute_module_code_is_rejected_by_target_validation():
    resolve_target = runpy.run_path(str(SCRIPT))["resolve_setup_target"]
    with tempfile.TemporaryDirectory() as tmp:
        parent = Path(tmp)
        root = parent / "output"
        root.mkdir()
        absolute_prefix = parent / "other"
        outside = parent / "other-setup"
        outside.mkdir()
        marker = outside / "keep.txt"
        marker.write_text("unchanged", encoding="utf-8")

        try:
            resolve_target(root, str(absolute_prefix))
        except ValueError as exc:
            assert "single identifier" in str(exc)
        else:
            raise AssertionError("an absolute module code passed target validation")

        assert marker.read_text(encoding="utf-8") == "unchanged"
        assert not list(root.iterdir())


def directory_symlink(link: Path, destination: Path) -> None:
    try:
        link.symlink_to(destination, target_is_directory=True)
    except OSError as exc:
        if getattr(exc, "winerror", None) == 1314:
            raise SkipTest("Creating symlinks requires Windows Developer Mode or elevated privileges") from exc
        raise


def test_linked_destination_is_never_replaced():
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()
        destination = target_dir / "tst-setup"

        # A destination alias must be refused even if its target is in the selected root.
        for linked_dir in (tmp / "other", target_dir / "other", tmp / "missing"):
            if linked_dir.name != "missing":
                linked_dir.mkdir()
                (linked_dir / "keep.txt").write_text("unchanged", encoding="utf-8")
            directory_symlink(destination, linked_dir)

            code, data = run_scaffold(tmp)
            assert code == 2, data
            assert data["status"] == "error"
            assert "must not be a symbolic link or redirect" in data["message"]
            assert destination.is_symlink()
            assert destination.resolve() == linked_dir.resolve()
            if linked_dir.name == "missing":
                assert not linked_dir.exists()
            else:
                assert (linked_dir / "keep.txt").read_text(encoding="utf-8") == "unchanged"
            destination.unlink()


def test_selected_root_alias_is_resolved_without_changing_reported_location():
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        root = tmp / "skills"
        root.mkdir()
        alias = tmp / "output"
        directory_symlink(alias, root)

        code, data = run_scaffold(tmp, module_code="cs3")
        assert code == 0, data
        assert data["location"] == str(alias / "cs3-setup")
        assert (root / "cs3-setup" / "SKILL.md").is_file()


def test_existing_destination_file_is_not_replaced():
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()
        destination = target_dir / "tst-setup"
        destination.write_text("unchanged", encoding="utf-8")

        code, data = run_scaffold(tmp)
        assert code == 2, data
        assert data["status"] == "error"
        assert "must be a directory" in data["message"]
        assert destination.read_text(encoding="utf-8") == "unchanged"


def test_missing_target_dir():
    """Test error when target directory doesn't exist."""
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        nonexistent = tmp / "nonexistent"

        # Write valid source files
        yaml_path = tmp / "module.yaml"
        csv_path = tmp / "module-help.csv"
        yaml_path.write_text('code: tst\nname: "Test"\n')
        csv_path.write_text("header\n")

        cmd = [
            sys.executable,
            str(SCRIPT),
            "--target-dir", str(nonexistent),
            "--module-code", "tst",
            "--module-name", "Test",
            "--module-yaml", str(yaml_path),
            "--module-csv", str(csv_path),
        ]
        result = subprocess.run(cmd, capture_output=True, text=True)
        assert result.returncode == 2
        data = json.loads(result.stdout)
        assert data["status"] == "error"


def test_missing_source_file():
    """Test error when module.yaml source doesn't exist."""
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        target_dir = tmp / "output"
        target_dir.mkdir()

        # Remove the yaml after creation to simulate missing file
        yaml_path = tmp / "module.yaml"
        csv_path = tmp / "module-help.csv"
        csv_path.write_text("header\n")
        # Don't create yaml_path

        cmd = [
            sys.executable,
            str(SCRIPT),
            "--target-dir", str(target_dir),
            "--module-code", "tst",
            "--module-name", "Test",
            "--module-yaml", str(yaml_path),
            "--module-csv", str(csv_path),
        ]
        result = subprocess.run(cmd, capture_output=True, text=True)
        assert result.returncode == 2
        data = json.loads(result.stdout)
        assert data["status"] == "error"


if __name__ == "__main__":
    tests = [
        test_basic_scaffold,
        test_skill_md_frontmatter_substitution,
        test_template_frontmatter_uses_quoted_name_placeholder,
        test_generated_files_written,
        test_anti_zombie_replaces_existing,
        test_generation_failure_leaves_previous_skill_unchanged,
        test_missing_staged_helper_leaves_previous_skill_unchanged,
        test_busy_live_directory_is_never_deleted,
        test_promotion_failure_restores_previous_skill,
        test_rollback_failure_reports_intact_backup,
        test_occupied_rollback_destination_is_not_replaced,
        test_cleanup_failure_reports_completed_install_and_retained_workspace,
        test_detected_mounted_directory_leaves_backup_intact,
        test_invalid_module_codes_are_rejected_before_changing_existing_skills,
        test_absolute_module_code_is_rejected_by_target_validation,
        test_linked_destination_is_never_replaced,
        test_selected_root_alias_is_resolved_without_changing_reported_location,
        test_existing_destination_file_is_not_replaced,
        test_missing_target_dir,
        test_missing_source_file,
    ]
    passed = 0
    failed = 0
    skipped = 0
    for test in tests:
        try:
            test()
            print(f"  PASS: {test.__name__}")
            passed += 1
        except SkipTest as e:
            print(f"  SKIP: {test.__name__}: {e}")
            skipped += 1
        except AssertionError as e:
            print(f"  FAIL: {test.__name__}: {e}")
            failed += 1
        except Exception as e:
            print(f"  ERROR: {test.__name__}: {e}")
            failed += 1
    print(f"\n{passed} passed, {failed} failed, {skipped} skipped")
    sys.exit(1 if failed else 0)
