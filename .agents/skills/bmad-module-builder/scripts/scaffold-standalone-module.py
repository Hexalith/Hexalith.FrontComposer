#!/usr/bin/env python3
# /// script
# requires-python = ">=3.10"
# ///
"""Scaffold standalone module infrastructure into an existing skill.

Copies template files (module-setup.md, merge scripts) into the skill directory
and generates a .claude-plugin/marketplace.json for distribution. The LLM writes
module.yaml and module-help.csv directly to the skill's assets/ folder before
running this script.
"""

import argparse
import json
import stat
import sys
import tempfile
from pathlib import Path


def reject_duplicate_json_members(pairs: list[tuple[str, object]]) -> dict[str, object]:
    result: dict[str, object] = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate JSON member {key!r}")
        result[key] = value
    return result


def reject_nonfinite_json_constant(value: str) -> None:
    raise ValueError(f"non-finite JSON constant {value!r}")


def prepare_marketplace(
    path: Path, plugin: dict[str, object], generated_metadata: dict[str, str]
) -> str | None:
    if path.is_symlink():
        raise ValueError("marketplace must not be a symbolic link")
    try:
        existing = path.read_text(encoding="utf-8")
    except FileNotFoundError:
        marketplace = {
            "name": plugin["name"],
            "owner": {"name": ""},
            "license": "",
            "homepage": "",
            "repository": "",
            "keywords": ["bmad"],
            "plugins": [plugin],
        }
    else:
        try:
            marketplace = json.loads(
                existing,
                object_pairs_hook=reject_duplicate_json_members,
                parse_constant=reject_nonfinite_json_constant,
            )
        except json.JSONDecodeError as exc:
            raise ValueError(f"invalid marketplace JSON: {exc}") from exc
        if not isinstance(marketplace, dict):
            raise ValueError("marketplace must be an object")
        plugins = marketplace.get("plugins")
        if not isinstance(plugins, list):
            raise ValueError("plugins must be an array")

        names: set[str] = set()
        matching = None
        for registration in plugins:
            name = registration.get("name") if isinstance(registration, dict) else None
            if not isinstance(name, str) or not name.strip():
                raise ValueError("each plugin must have a non-empty name")
            if name in names:
                raise ValueError(f"duplicate plugin name {name!r}")
            names.add(name)
            if name == plugin["name"]:
                matching = registration

        if matching is None:
            plugins.append(plugin)
        else:
            if any(matching.get(key) != plugin[key] for key in ("source", "skills")):
                raise ValueError(f"plugin {plugin['name']!r} is already registered for a different source or skill")
            if all(key in matching and matching[key] == value for key, value in generated_metadata.items()):
                return None
            matching.update(generated_metadata)

    return json.dumps(marketplace, indent=2, allow_nan=False) + "\n"


def write_marketplace(path: Path, content: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".marketplace-", dir=path.parent) as temp:
        prepared = Path(temp) / path.name
        prepared.write_text(content, encoding="utf-8")
        if path.exists():
            prepared.chmod(stat.S_IMODE(path.stat().st_mode))
        prepared.replace(path)


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Scaffold standalone module infrastructure into an existing skill"
    )
    parser.add_argument(
        "--skill-dir",
        required=True,
        help="Path to the existing skill directory (must contain SKILL.md)",
    )
    parser.add_argument(
        "--module-code",
        required=True,
        help="Module code (2-4 letter abbreviation, e.g. 'exc')",
    )
    parser.add_argument(
        "--module-name",
        required=True,
        help="Module display name (e.g. 'Excalidraw Tools')",
    )
    parser.add_argument(
        "--marketplace-dir",
        default=None,
        help="Directory to create .claude-plugin/ in (defaults to skill-dir parent)",
    )
    parser.add_argument(
        "--verbose", action="store_true", help="Print progress to stderr"
    )
    args = parser.parse_args()

    template_dir = (
        Path(__file__).resolve().parent.parent
        / "assets"
        / "standalone-module-template"
    )
    skill_dir = Path(args.skill_dir).resolve()
    marketplace_dir = (
        Path(args.marketplace_dir).resolve() if args.marketplace_dir else skill_dir.parent
    )

    # --- Validation ---

    if not template_dir.is_dir():
        print(
            json.dumps({"status": "error", "message": f"Template not found: {template_dir}"}),
            file=sys.stdout,
        )
        return 2

    if not skill_dir.is_dir():
        print(
            json.dumps({"status": "error", "message": f"Skill directory not found: {skill_dir}"}),
            file=sys.stdout,
        )
        return 2

    if not (skill_dir / "SKILL.md").is_file():
        print(
            json.dumps({"status": "error", "message": f"No SKILL.md found in {skill_dir}"}),
            file=sys.stdout,
        )
        return 2

    module_yaml_path = skill_dir / "assets" / "module.yaml"
    if not module_yaml_path.is_file():
        print(
            json.dumps({
                "status": "error",
                "message": f"assets/module.yaml not found in {skill_dir} — the LLM must write it before running this script",
            }),
            file=sys.stdout,
        )
        return 2

    # Validate an existing marketplace before changing any scaffold files.
    marketplace_json = marketplace_dir / ".claude-plugin" / "marketplace.json"
    generated_metadata = {}
    try:
        yaml_text = module_yaml_path.read_text(encoding="utf-8")
    except (OSError, UnicodeError) as exc:
        print(json.dumps({"status": "error", "message": f"{module_yaml_path}: {exc}"}))
        return 2
    for line in yaml_text.splitlines():
        key, separator, value = line.strip().partition(":")
        if separator and key in ("description", "module_version"):
            marketplace_key = "version" if key == "module_version" else key
            generated_metadata[marketplace_key] = value.strip().strip('"').strip("'")
    plugin = {
        "name": args.module_code,
        "source": "./",
        "description": generated_metadata.get("description", ""),
        "version": generated_metadata.get("version", "1.0.0"),
        "author": {"name": ""},
        "skills": [f"./{skill_dir.name}"],
    }
    try:
        marketplace_content = prepare_marketplace(marketplace_json, plugin, generated_metadata)
    except (OSError, ValueError) as exc:
        print(json.dumps({"status": "error", "message": f"{marketplace_json}: {exc}"}))
        return 2

    # --- Copy template files ---

    files_created: list[str] = []
    files_skipped: list[str] = []
    warnings: list[str] = []

    # 1. Copy module-setup.md to assets/ (alongside module.yaml and module-help.csv)
    assets_dir = skill_dir / "assets"
    assets_dir.mkdir(exist_ok=True)
    src_setup = template_dir / "module-setup.md"
    dst_setup = assets_dir / "module-setup.md"
    if args.verbose:
        print(f"Copying module-setup.md to {dst_setup}", file=sys.stderr)
    dst_setup.write_bytes(src_setup.read_bytes())
    files_created.append("assets/module-setup.md")

    # 2. Copy merge scripts to scripts/
    scripts_dir = skill_dir / "scripts"
    scripts_dir.mkdir(exist_ok=True)

    for script_name in ("merge-config.py", "merge-help-csv.py"):
        src = template_dir / script_name
        dst = scripts_dir / script_name
        if dst.exists():
            msg = f"scripts/{script_name} already exists — skipped to avoid overwriting"
            files_skipped.append(f"scripts/{script_name}")
            warnings.append(msg)
            if args.verbose:
                print(f"SKIP: {msg}", file=sys.stderr)
        else:
            if args.verbose:
                print(f"Copying {script_name} to {dst}", file=sys.stderr)
            dst.write_bytes(src.read_bytes())
            dst.chmod(0o755)
            files_created.append(f"scripts/{script_name}")

    marketplace_artifact = ".claude-plugin/marketplace.json"
    if marketplace_content is None:
        files_skipped.append(marketplace_artifact)
    else:
        if args.verbose:
            print(f"Writing marketplace.json to {marketplace_json}", file=sys.stderr)
        try:
            write_marketplace(marketplace_json, marketplace_content)
        except OSError as exc:
            print(json.dumps({"status": "error", "message": f"{marketplace_json}: {exc}"}))
            return 2
        files_created.append(marketplace_artifact)

    # --- Result ---

    result = {
        "status": "success",
        "skill_dir": str(skill_dir),
        "module_code": args.module_code,
        "files_created": files_created,
        "files_skipped": files_skipped,
        "warnings": warnings,
        "marketplace_json": str(marketplace_json),
    }
    print(json.dumps(result, indent=2))
    return 0


if __name__ == "__main__":
    sys.exit(main())
