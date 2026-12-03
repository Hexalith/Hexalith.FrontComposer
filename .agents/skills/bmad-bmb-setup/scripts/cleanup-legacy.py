#!/usr/bin/env python3
# /// script
# requires-python = ">=3.9"
# dependencies = []
# ///
"""Remove legacy module directories from _bmad/ after config migration.

After the merge scripts have updated shared config and help, this script
removes the verified installer directory trees. The config merge may have
deleted migrated config files, but legacy help CSVs stay in place until
this cleanup verifies their ownership. Installed skill copies and the
shared config and help at _bmad/ root are not cleanup targets.

The installer file manifest must attest to every legacy file and directory
before anything is removed. When --skills-dir is provided, the script also
verifies that every legacy skill has an installed copy.

Run only while this setup process has exclusive ownership of the cleanup and
installation trees. Path and directory checks detect redirects and replacements
at check time, but do not synchronize concurrent filesystem writers.

Exit codes: 0=success (including nothing to remove), 1=validation error, 2=runtime error
"""

import argparse
import codecs
import csv
import hashlib
import json
import os
import re
import shutil
import stat
import sys
from dataclasses import dataclass
from pathlib import Path, PurePosixPath
from typing import Optional


class PathValidationError(ValueError):
    """The cleanup plan cannot be confined to its configured roots or verified."""


@dataclass(frozen=True)
class CleanupTarget:
    name: str
    path: Path
    identity: Optional[tuple[int, int]]


FILES_MANIFEST = "_config/files-manifest.csv"
INSTALLER_MANIFEST = "_config/manifest.yaml"
SKILL_MANIFEST = "_config/skill-manifest.csv"
METADATA_CSV_HEADERS = {
    "_config/bmad-help.csv": {"module", "skill", "display-name", "menu-code"},
}
IDENTIFIER = r"[A-Za-z0-9][A-Za-z0-9_-]*"
INSTALLER_TEXT_SUFFIXES = {".cjs", ".csv", ".groovy", ".html", ".json", ".md", ".py", ".toml", ".txt", ".yaml", ".yml"}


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
        help="Additional installer-owned directories under _bmad/ to remove (repeatable)",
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


def regular_file(path: Path) -> None:
    if not stat.S_ISREG(path.lstat().st_mode):
        raise PathValidationError(f"Legacy path is not a regular file: {path}")


def load_ownership(root: Path) -> dict[str, str]:
    path = contained_path(root, FILES_MANIFEST, "ownership")
    try:
        regular_file(path)
    except FileNotFoundError as error:
        raise PathValidationError(f"Missing legacy installer ownership manifest: {path}") from error

    owned = {}
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.DictReader(stream, strict=True)
        if rows.fieldnames != ["type", "name", "module", "path", "hash"]:
            raise PathValidationError(f"Invalid legacy installer ownership manifest header: {path}")
        for row in rows:
            relative = row["path"]
            if (
                None in row or not all(isinstance(value, str) for value in row.values())
                or not relative or re.search(r"[\\:\x00-\x1f]", relative)
                or any(part in {"", ".", ".."} for part in relative.split("/"))
                or row["module"] != relative.split("/")[0]
                or not re.fullmatch(r"[a-f0-9]{64}", row["hash"])
            ):
                raise PathValidationError(f"Invalid legacy installer ownership row {rows.line_num}: {path}")
            if relative in owned:
                raise PathValidationError(f"Ambiguous legacy installer ownership for {relative!r}")
            owned[relative] = row["hash"]
    return owned


def verify_hash(path: Path, relative: str, expected: str) -> None:
    regular_file(path)
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(65536), b""):
            digest.update(block)
        if digest.hexdigest() == expected:
            return
        # A Git CRLF checkout can transport inventoried LF text. Never
        # normalize binaries, invalid UTF-8 or standalone carriage returns.
        if path.suffix.lower() in INSTALLER_TEXT_SUFFIXES:
            stream.seek(0)
            if normalized_text_hash(stream) == expected:
                return
    raise PathValidationError(f"Legacy installer file has changed: {relative}")


def normalized_text_hash(stream) -> Optional[str]:
    decoder = codecs.getincrementaldecoder("utf-8")()
    digest = hashlib.sha256()
    pending = b""
    try:
        for block in iter(lambda: stream.read(65536), b""):
            if re.search(rb"[\x00-\x08\x0b\x0c\x0e-\x1f\x7f]", block):
                return None
            decoder.decode(block)
            buffer = pending + block
            # Preserve a CR at the boundary until its successor is known.
            pending = b"\r" if buffer.endswith(b"\r") else b""
            digest.update((buffer[:-1] if pending else buffer).replace(b"\r\n", b"\n"))
        decoder.decode(b"", final=True)
    except UnicodeError:
        return None
    digest.update(pending)
    return digest.hexdigest()


def load_installer_modules(root: Path, owned: dict[str, str]) -> set[str]:
    path = contained_path(root, INSTALLER_MANIFEST, "ownership")
    if INSTALLER_MANIFEST not in owned or not path.exists():
        raise PathValidationError(f"Missing legacy installer module manifest: {path}")
    verify_hash(path, INSTALLER_MANIFEST, owned[INSTALLER_MANIFEST])
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    starts = [index for index, line in enumerate(lines) if line.rstrip() == "modules:"]
    if len(starts) != 1:
        raise PathValidationError(f"Invalid legacy installer modules list: {path}")
    modules = set()
    # Read only the bounded shape emitted by the legacy installer's YAML writer.
    # Reject alternate YAML representations rather than guessing ownership.
    for line in lines[starts[0] + 1:]:
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        if re.match(r"^[A-Za-z][A-Za-z0-9_-]*:", line):
            break
        match = re.fullmatch(rf"  - name: (\"|')?({IDENTIFIER})(?(1)\1)[ \t]*", line)
        if match:
            name = match[2]
            if name in modules:
                raise PathValidationError(f"Ambiguous legacy installer module {name!r}")
            modules.add(name)
        elif not modules or not re.fullmatch(r"    [A-Za-z][A-Za-z0-9_-]*:.*", line):
            raise PathValidationError(f"Unsupported legacy installer module record: {path}")
    if not modules:
        raise PathValidationError(f"Missing names in legacy installer modules list: {path}")
    return modules


def load_installed_skills(root: Path, owned: dict[str, str],
                          modules: set[str]) -> dict[str, tuple[str, str]]:
    path = contained_path(root, SKILL_MANIFEST, "ownership")
    try:
        regular_file(path)
    except FileNotFoundError:
        return {}
    skills = {}
    ids = set()
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.DictReader(stream, strict=True)
        if rows.fieldnames != ["canonicalId", "name", "description", "module", "path"]:
            raise PathValidationError(f"Invalid legacy installer skill manifest header: {path}")
        for row in rows:
            if None in row or not all(isinstance(value, str) for value in row.values()):
                raise PathValidationError(f"Invalid legacy installer skill row {rows.line_num}: {path}")
            qualified = row["path"]
            relative = qualified.removeprefix("_bmad/")
            canonical_id = row["canonicalId"]
            name = row["name"]
            if (
                qualified == relative or relative not in owned or not relative.endswith("/SKILL.md")
                or relative.split("/")[0] != row["module"] or row["module"] not in modules
                or not re.fullmatch(IDENTIFIER, canonical_id) or not re.fullmatch(IDENTIFIER, name)
                or relative in skills or canonical_id.casefold() in ids
            ):
                raise PathValidationError(f"Invalid or ambiguous legacy installer skill row {rows.line_num}: {path}")
            skills[relative] = (canonical_id, name)
            ids.add(canonical_id.casefold())
    return skills


def verify_owned_file(root: Path, path: Path, owned: dict[str, str],
                      installed_skills: dict[str, tuple[str, str]]) -> None:
    relative = path.relative_to(root).as_posix()
    if relative in owned:
        verify_hash(path, relative, owned[relative])
        return
    if relative not in {FILES_MANIFEST, SKILL_MANIFEST} and relative not in METADATA_CSV_HEADERS:
        raise PathValidationError(f"No legacy installer ownership for file {relative!r}")
    # These three generated registries are not inventoried (the file manifest
    # cannot contain its own hash). Authorize only their actual reserved paths
    # in an intact installer metadata directory.
    # The file inventory, module manifest and skill registry were verified before
    # scanning. The help catalogue must also agree with the registry.
    regular_file(path)
    if relative in METADATA_CSV_HEADERS:
        with path.open(encoding="utf-8-sig", newline="") as stream:
            rows = csv.DictReader(stream, strict=True)
            header = rows.fieldnames or []
            if (not METADATA_CSV_HEADERS[relative].issubset(header)
                    or len(header) != len(set(header))):
                raise PathValidationError(f"Invalid legacy installer metadata: {relative}")
            names = {name for skill in installed_skills.values() for name in skill}
            has_rows = False
            for row in rows:
                has_rows = True
                if None in row or not all(isinstance(value, str) for value in row.values()) or not row["module"]:
                    raise PathValidationError(f"Invalid legacy installer metadata row {rows.line_num}: {relative}")
                if row["skill"] == "_meta":
                    valid = not (row["display-name"] or row["menu-code"] or row.get("action"))
                else:
                    valid = row["skill"] in names and bool(row["display-name"] and row["menu-code"])
                if not valid:
                    raise PathValidationError(f"Unverified legacy installer help row {rows.line_num}: {relative}")
            if names and not has_rows:
                raise PathValidationError(f"No help rows for registered installer skills: {relative}")


def scan_target(root: Path, target: CleanupTarget, owned: dict[str, str],
                owned_directories: set[str],
                installed_skills: dict[str, tuple[str, str]]) -> tuple[int, set[str]]:
    path = current_directory(root, target)
    if path is None:
        return 0, set()
    if os.path.ismount(path):
        raise PathValidationError(f"Legacy installer directory crosses a mount: {path}")

    file_count = 0
    skill_files = set()
    for directory, subdirectories, files in os.walk(path, onerror=raise_scan_error, followlinks=False):
        base = Path(directory)
        if base.relative_to(root).as_posix() not in owned_directories:
            raise PathValidationError(f"No legacy installer ownership for directory {base.relative_to(root)}")
        if "SKILL.md" in files:
            skill_files.add((base / "SKILL.md").relative_to(root).as_posix())
        for name in subdirectories:
            child = base / name
            if child.is_symlink() or resolve_path(child, "cleanup scan") != child or os.path.ismount(child):
                raise PathValidationError(f"Legacy installer directory redirects or crosses a mount: {child}")
        for name in files:
            verify_owned_file(root, base / name, owned, installed_skills)
            file_count += 1
    return file_count, skill_files


def remaining_legacy_modules(root: Path, modules: set[str], targets: list[CleanupTarget]) -> list[str]:
    """Find registered module trees still needing the shared installer evidence."""
    removals = [target.path for target in targets if target.identity is not None]
    remaining = set()
    for module in modules:
        path = root / module
        if any(path.is_relative_to(target) for target in removals):
            continue
        try:
            mode = path.lstat().st_mode
        except FileNotFoundError:
            continue
        if stat.S_ISDIR(mode) or stat.S_ISLNK(mode):
            remaining.add(module)
    return sorted(remaining)


def verify_skills_installed(
    scanned: list[tuple[CleanupTarget, int, set[str]]], skills_dir: Path,
    installed_skills: dict[str, tuple[str, str]], verbose: bool = False
) -> list:
    """Verify installed skill paths without accepting anything that will be deleted."""
    targets = [target.path for target, _, _ in scanned]
    if any(skills_dir.is_relative_to(path) for path in targets):
        raise PathValidationError("Configured --skills-dir is inside a cleanup target")

    all_verified = []
    missing = []

    for target, _, skill_files in scanned:
        skill_names = set()
        for skill_file in sorted(skill_files):
            if skill_file in installed_skills:
                skill_names.add(installed_skills[skill_file][0])
            elif "assets" not in skill_file.split("/")[1:-1]:
                raise PathValidationError(f"Legacy skill is not registered at its installer path: {skill_file}")
            # A packaged asset such as a setup-skill template is not
            # independently installed unless the registry declares it.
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
            marker = contained_path(skills_dir, f"{skill_name}/SKILL.md", "--skills-dir", allow_alias=True)
            try:
                regular_file(marker)
            except FileNotFoundError:
                marker_present = False
            else:
                marker_present = True
            if marker_present and not marker.is_relative_to(installed_path):
                raise PathValidationError(f"Installed skill marker redirects outside its skill: {skill_name}")
            if marker_present:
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
    retained = []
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
            if name == args.module_code and path.parent != bmad_dir:
                raise PathValidationError("The module code must name a direct installer module directory")
            targets.append(CleanupTarget(name, path, directory_identity(path)))

        owned = {}
        modules = set()
        installed_skills = {}
        if any(target.identity is not None for target in targets):
            owned = load_ownership(bmad_dir)
            modules = load_installer_modules(bmad_dir, owned)
            if args.module_code not in modules:
                raise PathValidationError(f"Legacy installer module is not registered: {args.module_code!r}")
            for target in targets:
                relative = target.path.relative_to(bmad_dir)
                if (relative.parts[0] not in {args.module_code, "core", "_config"}
                        or relative.parts[0] == "_config" and len(relative.parts) > 1
                        or target.identity is not None and relative.parts[0] == "core" and "core" not in modules):
                    raise PathValidationError(f"Cleanup target is outside the selected legacy module, core, or installer metadata: {target.name!r}")
            installed_skills = load_installed_skills(bmad_dir, owned, modules)
        if any(target.path == bmad_dir / "_config" and target.identity is not None for target in targets):
            remaining = remaining_legacy_modules(bmad_dir, modules, targets)
            if remaining:
                retained = [{"directory": "_config", "reason": "legacy-modules-remain", "modules": remaining}]
                targets = [target for target in targets if target.path != bmad_dir / "_config"]
        owned_directories = {
            parent.as_posix() for relative in owned for parent in PurePosixPath(relative).parents
        }
        scanned = [
            (target, *scan_target(bmad_dir, target, owned, owned_directories, installed_skills))
            for target in targets
        ]
        if skills_dir is not None:
            if args.verbose:
                print(f"Verifying skills installed at {skills_dir}", file=sys.stderr)
            verified_skills = verify_skills_installed(scanned, skills_dir, installed_skills, args.verbose)
    except (OSError, PathValidationError, csv.Error, UnicodeError) as error:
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
    if retained:
        result["directories_retained"] = retained

    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
