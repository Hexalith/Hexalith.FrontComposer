#!/usr/bin/env python3
# /// script
# requires-python = ">=3.10"
# ///
"""Scaffold a BMad module setup skill from template.

Stages the setup-skill-template, generated assets, and updated SKILL.md
before installing the completed {code}-setup/ directory.
"""

import argparse
import json
import os
import re
import shutil
import sys
import tempfile
from pathlib import Path


REQUIRED_FILES = frozenset({
    "SKILL.md",
    "assets/module.yaml",
    "assets/module-help.csv",
    "scripts/merge-config.py",
    "scripts/merge-help-csv.py",
    "scripts/cleanup-legacy.py",
})


class SetupRecoveryError(RuntimeError):
    """The previous skill could not be restored but is retained for recovery."""

    def __init__(self, backup: Path, promotion_error: BaseException, rollback_error: BaseException):
        self.backup = backup
        super().__init__(
            f"Setup skill promotion failed ({promotion_error}); "
            f"rollback failed ({rollback_error}). Previous skill saved at {backup}"
        )


def resolve_setup_target(skills_dir: Path, module_code: str) -> Path:
    """Return a real, direct child of the explicitly selected skills directory."""
    if re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_-]*", module_code) is None:
        raise ValueError("Module code must be a single identifier using letters, digits, hyphens, or underscores")

    try:
        root = skills_dir.resolve(strict=True)
    except FileNotFoundError as exc:
        raise ValueError(f"Target directory not found: {skills_dir}") from exc
    if not root.is_dir():
        raise ValueError(f"Target directory not found: {skills_dir}")

    target = root / f"{module_code}-setup"
    validate_destination(target)
    return target


def validate_destination(target: Path) -> None:
    # Equality also rejects directory junctions and links to a sibling inside root.
    if target.is_symlink() or target.resolve() != target:
        raise ValueError("Setup skill destination must not be a symbolic link or redirect")
    if target.exists() and not target.is_dir():
        raise ValueError("Setup skill destination must be a directory")


def stage_setup(
    stage: Path,
    template: Path,
    setup_name: str,
    module_code: str,
    module_name: str,
    module_yaml: Path,
    module_csv: Path,
) -> list[str]:
    shutil.copytree(template, stage)
    skill_md = stage / "SKILL.md"
    content = skill_md.read_text(encoding="utf-8")
    content = content.replace("{setup-skill-name}", setup_name)
    content = content.replace("{module-name}", module_name)
    content = content.replace("{module-code}", module_code)
    skill_md.write_text(content, encoding="utf-8")

    (stage / "assets" / "module.yaml").write_text(module_yaml.read_text(encoding="utf-8"), encoding="utf-8")
    (stage / "assets" / "module-help.csv").write_text(module_csv.read_text(encoding="utf-8"), encoding="utf-8")

    files = [path.relative_to(stage) for path in stage.rglob("*") if path.is_file()]
    if missing := REQUIRED_FILES.difference(path.as_posix() for path in files):
        raise ValueError(f"Incomplete staged setup skill; missing: {', '.join(sorted(missing))}")
    return sorted(map(str, files))


def find_mounted_directory(root: Path) -> Path | None:
    """Detect ordinary mounted directories without following directory aliases."""
    pending = [root]
    while pending:
        directory = pending.pop()
        if directory.is_symlink():
            continue
        if os.path.ismount(directory):
            return directory
        if directory.resolve() != directory:
            continue
        with os.scandir(directory) as children:
            pending.extend(
                Path(child.path) for child in children if child.is_dir(follow_symlinks=False)
            )
    return None


def cleanup_workspace(workspace: Path, backup: Path) -> dict[str, str] | None:
    warning = {"workspace": str(workspace)}
    try:
        if backup.exists():
            warning["backup_path"] = str(backup)
            if mount := find_mounted_directory(backup):
                raise OSError(f"Found a mounted directory under the prior skill: {mount}")
        shutil.rmtree(workspace)
    except (OSError, RuntimeError, KeyboardInterrupt) as exc:
        warning["message"] = f"Could not remove setup scaffold workspace {workspace}: {str(exc) or 'interrupted'}"
        print(warning["message"], file=sys.stderr)
        return warning
    return None


def install_setup(
    target: Path,
    template: Path,
    module_code: str,
    module_name: str,
    module_yaml: Path,
    module_csv: Path,
    verbose: bool,
) -> tuple[list[str], dict[str, str] | None]:
    workspace = Path(tempfile.mkdtemp(prefix=".bmad-setup-", dir=target.parent))
    stage = workspace / "replacement"
    backup = workspace / "previous"
    discard_workspace = True
    cleanup_warning = None
    try:
        if verbose:
            print(f"Staging replacement for {target}", file=sys.stderr)
        files = stage_setup(stage, template, target.name, module_code, module_name, module_yaml, module_csv)
        validate_destination(target)

        # Portable replacement of a nonempty directory needs two renames. Do not
        # discard the old directory unless promotion or restoration completed.
        discard_workspace = False
        try:
            if target.exists():
                target.rename(backup)
            stage.rename(target)
        except (OSError, KeyboardInterrupt) as promotion_error:
            try:
                if backup.exists():
                    if target.exists() or target.is_symlink():
                        raise FileExistsError("Setup skill destination became occupied before rollback")
                    backup.rename(target)
            except (OSError, KeyboardInterrupt) as rollback_error:
                raise SetupRecoveryError(backup, promotion_error, rollback_error) from rollback_error
            discard_workspace = True
            raise

        discard_workspace = True
    finally:
        if discard_workspace:
            cleanup_warning = cleanup_workspace(workspace, backup)
    return files, cleanup_warning


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Scaffold a BMad module setup skill from template"
    )
    parser.add_argument(
        "--target-dir",
        required=True,
        help="Directory to create the setup skill in (the user's skills folder)",
    )
    parser.add_argument(
        "--module-code",
        required=True,
        help="Module code (e.g. 'cis' or 'bmad-loop')",
    )
    parser.add_argument(
        "--module-name",
        required=True,
        help="Module display name (e.g. 'Creative Intelligence Suite')",
    )
    parser.add_argument(
        "--module-yaml",
        required=True,
        help="Path to the generated module.yaml content file",
    )
    parser.add_argument(
        "--module-csv",
        required=True,
        help="Path to the generated module-help.csv content file",
    )
    parser.add_argument(
        "--verbose", action="store_true", help="Print progress to stderr"
    )
    args = parser.parse_args()

    template_dir = Path(__file__).resolve().parent.parent / "assets" / "setup-skill-template"
    if not template_dir.is_dir():
        print(
            json.dumps({"status": "error", "message": f"Template not found: {template_dir}"}),
            file=sys.stdout,
        )
        return 2

    for source_path in [args.module_yaml, args.module_csv]:
        if not Path(source_path).is_file():
            print(
                json.dumps({"status": "error", "message": f"Source file not found: {source_path}"}),
                file=sys.stdout,
            )
            return 2

    try:
        target = resolve_setup_target(Path(args.target_dir), args.module_code)
        files_created, cleanup_warning = install_setup(
            target,
            template_dir,
            args.module_code,
            args.module_name,
            Path(args.module_yaml),
            Path(args.module_csv),
            args.verbose,
        )
    except SetupRecoveryError as exc:
        print(json.dumps({"status": "error", "message": str(exc), "recovery_path": str(exc.backup)}))
        return 2
    except (OSError, RuntimeError, ValueError, KeyboardInterrupt) as exc:
        print(json.dumps({"status": "error", "message": str(exc) or "Scaffold interrupted"}))
        return 2

    result = {
        "status": "success",
        "setup_skill": target.name,
        "location": str(Path(args.target_dir) / target.name),
        "files_created": files_created,
        "files_count": len(files_created),
    }
    if cleanup_warning is not None:
        result["cleanup_warning"] = cleanup_warning
    print(json.dumps(result, indent=2))
    return 0


if __name__ == "__main__":
    sys.exit(main())
