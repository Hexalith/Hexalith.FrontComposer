#!/usr/bin/env python3
# /// script
# requires-python = ">=3.9"
# dependencies = []
# ///
"""Remove legacy module directories from _bmad/ after config migration.

After merge-config.py and merge-help-csv.py have migrated config data and
deleted individual legacy files, this script removes the now-redundant
directory trees. These directories contain skill files that are already
installed at .claude/skills/ (or equivalent) — only the config files at
_bmad/ root need to persist.

When --skills-dir is provided, the script verifies that every skill found
in the legacy directories exists at the installed location before removing
anything. Directories without skills (like _config/) are removed directly.

Run only while this setup process has exclusive ownership of the cleanup and
installation trees. Path and directory checks detect redirects and replacements
at check time, but do not synchronize concurrent filesystem writers.

Exit codes: 0=success (including nothing to remove), 1=validation error, 2=runtime error
"""

import argparse
import json
import os
import shutil
import stat
import sys
from dataclasses import dataclass
from pathlib import Path
from typing import Optional


class PathValidationError(ValueError):
    """The cleanup plan cannot be confined to its configured roots."""


@dataclass(frozen=True)
class CleanupTarget:
    name: str
    path: Path
    identity: Optional[tuple[int, int]]


def parse_args():
    parser = argparse.ArgumentParser(
        description="Remove legacy module directories from _bmad/ after config migration."
    )
    parser.add_argument(
        "--bmad-dir",
        required=True,
        help="Path to the _bmad/ directory",
    )
    parser.add_argument(
        "--module-code",
        required=True,
        help="Module code being cleaned up (e.g. 'bmb')",
    )
    parser.add_argument(
        "--also-remove",
        action="append",
        default=[],
        help="Additional directory names under _bmad/ to remove (repeatable)",
    )
    parser.add_argument(
        "--skills-dir",
        help="Path to .claude/skills/ — enables safety verification that skills "
        "are installed before removing legacy copies",
    )
    parser.add_argument(
        "--verbose",
        action="store_true",
        help="Print detailed progress to stderr",
    )
    return parser.parse_args()


def resolve_path(path: Path, option: str) -> Path:
    try:
        # Strictly resolve the closest existing prefix. A broken or looping
        # symlink is an existing entry, not an already-cleaned missing directory.
        prefix = path
        missing_parts = []
        while True:
            try:
                prefix.lstat()
                break
            except FileNotFoundError:
                if prefix.parent == prefix:
                    raise
                missing_parts.append(prefix.name)
                prefix = prefix.parent
        resolved_prefix = prefix.resolve(strict=True)
        return Path(os.path.normpath(resolved_prefix.joinpath(*reversed(missing_parts))))
    except (OSError, RuntimeError) as error:
        raise PathValidationError(f"Cannot resolve {option} path {str(path)!r}: {error}") from error


def directory_identity(path: Path, *, require_directory: bool = False) -> Optional[tuple[int, int]]:
    try:
        entry = path.stat()
    except FileNotFoundError:
        return None
    if not stat.S_ISDIR(entry.st_mode):
        if require_directory:
            raise PathValidationError(f"Configured root is not a directory: {path}")
        return None
    return entry.st_dev, entry.st_ino


def resolve_root(value: str, option: str) -> Path:
    root = resolve_path(Path(value), option)
    directory_identity(root, require_directory=True)
    return root


def contained_path(root: Path, name: str, option: str, *, allow_alias: bool = False) -> Path:
    """Resolve a strict descendant and optionally reject redirected descendants."""
    relative = Path(name)
    if relative.anchor or not relative.parts or ".." in relative.parts:
        raise PathValidationError(f"{option} entry {name!r} must be a relative descendant path")

    target = root / relative
    resolved = resolve_path(target, option)
    if resolved == root or not resolved.is_relative_to(root):
        raise PathValidationError(f"{option} entry {name!r} resolves outside the configured root")
    if not allow_alias and resolved != target:
        raise PathValidationError(f"{option} entry {name!r} redirects to a different directory")
    return resolved


def current_directory(root: Path, target: CleanupTarget) -> Optional[Path]:
    """Fail closed if an entry changed since preflight, except if it is now absent."""
    path = contained_path(root, target.name, "cleanup")
    identity = directory_identity(path)
    if identity is None:
        return None
    if identity != target.identity:
        raise PathValidationError(f"Cleanup directory {target.name!r} changed after validation")
    return path


def raise_scan_error(error: OSError) -> None:
    raise error


def scan_target(root: Path, target: CleanupTarget) -> tuple[int, set[str]]:
    path = current_directory(root, target)
    if path is None:
        return 0, set()

    file_count = 0
    skill_names = set()
    for directory, subdirectories, files in os.walk(path, onerror=raise_scan_error, followlinks=False):
        base = Path(directory)
        if "SKILL.md" in files or "SKILL.md" in subdirectories:
            skill_names.add(base.name)
        file_count += sum((base / name).is_file() for name in files)
        # Directory symlinks and junctions are removed as entries, never traversed.
        subdirectories[:] = [
            name for name in subdirectories
            if not (base / name).is_symlink() and resolve_path(base / name, "cleanup scan") == base / name
        ]
    return file_count, skill_names


def verify_skills_installed(
    scanned: list[tuple[CleanupTarget, int, set[str]]], skills_dir: Path, verbose: bool = False
) -> list:
    """Verify installed skill paths without accepting anything that will be deleted."""
    targets = [target.path for target, _, _ in scanned]
    if any(skills_dir.is_relative_to(path) for path in targets):
        raise PathValidationError("Configured --skills-dir is inside a cleanup target")

    all_verified = []
    missing = []

    for target, _, skill_names in scanned:
        if not skill_names:
            if verbose:
                print(
                    f"No skills found in {target.name}/ — skipping verification",
                    file=sys.stderr,
                )
            continue

        for skill_name in sorted(skill_names):
            installed_path = contained_path(skills_dir, skill_name, "--skills-dir", allow_alias=True)
            if any(installed_path.is_relative_to(path) or path.is_relative_to(installed_path) for path in targets):
                raise PathValidationError(f"Installed skill {skill_name!r} overlaps a cleanup target")
            if directory_identity(installed_path) is not None:
                all_verified.append(skill_name)
                if verbose:
                    print(
                        f"Verified: {skill_name} exists at {installed_path}",
                        file=sys.stderr,
                    )
            else:
                missing.append(skill_name)
                if verbose:
                    print(
                        f"MISSING: {skill_name} not found at {installed_path}",
                        file=sys.stderr,
                    )

    if missing:
        error_result = {
            "status": "error",
            "error": "Skills not found at installed location",
            "missing_skills": missing,
            "skills_dir": str(skills_dir),
        }
        print(json.dumps(error_result, indent=2))
        sys.exit(1)

    return sorted(set(all_verified))


def cleanup_directories(
    bmad_dir: Path, scanned: list[tuple[CleanupTarget, int, set[str]]], verbose: bool = False
) -> tuple:
    """Remove scanned targets that still identify their originally checked directories."""
    removed = []
    not_found = []
    total_files = 0
    removed_file_counts: dict[Path, int] = {}

    for target, file_count, _ in scanned:
        try:
            path = current_directory(bmad_dir, target)
            if path is None:
                not_found.append(target.name)
                if verbose:
                    print(f"Not a directory (skipping): {target.path}", file=sys.stderr)
                continue
            # Earlier explicit nested removals already account for those files.
            file_count -= sum(
                count for previous, count in removed_file_counts.items() if previous.is_relative_to(path)
            )
            if verbose:
                print(f"Removing {path} ({file_count} files)", file=sys.stderr)
            # Check once more after any progress output, immediately before removal.
            if current_directory(bmad_dir, target) is None:
                not_found.append(target.name)
                continue
            shutil.rmtree(path)
        except (OSError, PathValidationError) as error:
            error_result = {
                "status": "error",
                "error": f"Failed to remove {target.path}: {error}",
                "directories_removed": removed,
                "directories_failed": target.name,
            }
            print(json.dumps(error_result, indent=2))
            sys.exit(2)

        removed.append(target.name)
        removed_file_counts[path] = file_count
        total_files += file_count

    return removed, not_found, total_files


def reject_unresolved_paths(named_paths: list[tuple[str, str]]) -> None:
    """Exit with a clear error if any path argument still contains the literal
    ``{project-root}`` token. That token is meaningful only inside config
    values; filesystem path arguments must be resolved by the caller. Failing
    loudly here prevents silently operating on a junk ``{project-root}/`` directory.
    """
    for name, value in named_paths:
        if value and "{project-root}" in value:
            print(
                json.dumps(
                    {
                        "status": "error",
                        "error": (
                            f"Unresolved '{{project-root}}' token in {name} path: {value!r}. "
                            "Resolve '{project-root}' to the actual project root before running "
                            "this script — it is a filesystem path, not a config value."
                        ),
                    },
                    indent=2,
                )
            )
            sys.exit(1)


def main():
    args = parse_args()

    reject_unresolved_paths(
        [("--bmad-dir", args.bmad_dir), ("--skills-dir", args.skills_dir)]
    )

    dirs_to_remove = dict.fromkeys([args.module_code, "core", *args.also_remove])
    if args.verbose:
        print(f"Directories to remove: {list(dirs_to_remove)}", file=sys.stderr)

    verified_skills = None
    skills_dir = None
    try:
        if not args.bmad_dir or args.skills_dir == "":
            raise PathValidationError("Configured root paths must not be empty")
        bmad_dir = resolve_root(args.bmad_dir, "--bmad-dir")
        if args.skills_dir is not None:
            skills_dir = resolve_root(args.skills_dir, "--skills-dir")
        # Validate the entire plan, including missing targets, before scanning or deleting.
        targets = []
        for name in dirs_to_remove:
            path = contained_path(bmad_dir, name, "cleanup")
            targets.append(CleanupTarget(name, path, directory_identity(path)))

        scanned = [(target, *scan_target(bmad_dir, target)) for target in targets]
        if skills_dir is not None:
            if args.verbose:
                print(f"Verifying skills installed at {skills_dir}", file=sys.stderr)
            verified_skills = verify_skills_installed(scanned, skills_dir, args.verbose)
    except (OSError, PathValidationError) as error:
        print(json.dumps({"status": "error", "error": str(error)}, indent=2))
        sys.exit(1)

    removed, not_found, total_files = cleanup_directories(bmad_dir, scanned, args.verbose)

    # Build result
    result = {
        "status": "success",
        "bmad_dir": str(bmad_dir),
        "directories_removed": removed,
        "directories_not_found": not_found,
        "files_removed_count": total_files,
    }

    if skills_dir is not None:
        result["safety_checks"] = {
            "skills_verified": True,
            "skills_dir": str(skills_dir),
            "verified_skills": verified_skills,
        }
    else:
        result["safety_checks"] = None

    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
