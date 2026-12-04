#!/usr/bin/env python3
"""
First Breath — Deterministic sanctum scaffolding.

This script runs BEFORE the conversational awakening. It creates the sanctum
folder structure, copies template files with config values substituted,
copies all capability files and their supporting references into the sanctum,
and auto-generates CAPABILITIES.md from capability prompt frontmatter.

After this script runs, the sanctum is fully self-contained — the agent does
not depend on the skill bundle location for normal operation.

This initializes the agent's runtime sanctum memory, not build-time config. It
reads config.yaml and config.user.yaml strictly to substitute values into the
sanctum templates, and it never writes or authors any config file. Build-time
customization is owned by customize.toml, a separate surface this script never
touches.

Usage:
    uv run init-sanctum.py <project-root> <skill-path>

    project-root: The root of the project (where _bmad/ lives)
    skill-path:   Path to the skill directory (where SKILL.md, references/, assets/ live)
"""

import sys
import re
import shutil
import tempfile
from datetime import date
from pathlib import Path

# --- Agent-specific configuration (set by builder) ---

SKILL_NAME = "{skillName}"
SANCTUM_DIR = SKILL_NAME

# Files that stay in the skill bundle (only used during First Breath)
SKILL_ONLY_FILES = {"{skill-only-files}"}

TEMPLATE_FILES = [
    {template-files-list}
]

# Autonomous archetypes require Pulse independently of the seed list above.
PULSE_REQUIRED = bool({if-pulse}True{/if-pulse})

# Whether the owner can teach this agent new capabilities
EVOLVABLE = {evolvable}

# --- End agent-specific configuration ---


IDENTITY_FILES = (
    "INDEX.md",
    "PERSONA.md",
    "CREED.md",
    "BOND.md",
    "MEMORY.md",
    "CAPABILITIES.md",
)


def template_output_name(template_name: str) -> str:
    """Convert a template filename to its sanctum filename."""
    output_name = template_name.replace("-template", "").upper()
    return output_name[:-3] + ".md"


def parse_yaml_config(config_path: Path) -> dict:
    """Simple YAML key-value parser. Handles top-level scalar values only."""
    config = {}
    if not config_path.exists():
        return config
    with open(config_path) as f:
        for line in f:
            line = line.strip()
            if not line or line.startswith("#"):
                continue
            if ":" in line:
                key, _, value = line.partition(":")
                value = value.strip().strip("'\"")
                if value:
                    config[key.strip()] = value
    return config


def parse_frontmatter(file_path: Path) -> dict:
    """Extract YAML frontmatter from a markdown file."""
    meta = {}
    with open(file_path) as f:
        content = f.read()

    match = re.match(r"^---\s*\n(.*?)\n---", content, re.DOTALL)
    if not match:
        return meta

    for line in match.group(1).strip().split("\n"):
        if ":" in line:
            key, _, value = line.partition(":")
            meta[key.strip()] = value.strip().strip("'\"")
    return meta


def copy_references(source_dir: Path, dest_dir: Path) -> list[str]:
    """Copy all reference files (except skill-only files) into the sanctum."""
    dest_dir.mkdir(parents=True, exist_ok=True)
    copied = []

    for source_file in sorted(source_dir.iterdir()):
        if source_file.name in SKILL_ONLY_FILES:
            continue
        if source_file.is_file():
            shutil.copy2(source_file, dest_dir / source_file.name)
            copied.append(source_file.name)

    return copied


def copy_scripts(source_dir: Path, dest_dir: Path) -> list[str]:
    """Copy any scripts the capabilities might use into the sanctum."""
    if not source_dir.exists():
        return []
    dest_dir.mkdir(parents=True, exist_ok=True)
    copied = []

    for source_file in sorted(source_dir.iterdir()):
        if source_file.is_file() and source_file.name != "init-sanctum.py":
            shutil.copy2(source_file, dest_dir / source_file.name)
            copied.append(source_file.name)

    return copied


def discover_capabilities(references_dir: Path, sanctum_refs_path: str) -> list[dict]:
    """Scan references/ for capability prompt files with frontmatter."""
    capabilities = []

    for md_file in sorted(references_dir.glob("*.md")):
        if md_file.name in SKILL_ONLY_FILES:
            continue
        meta = parse_frontmatter(md_file)
        if meta.get("name") and meta.get("code"):
            capabilities.append({
                "name": meta["name"],
                "description": meta.get("description", ""),
                "code": meta["code"],
                "source": f"{sanctum_refs_path}/{md_file.name}",
            })
    return capabilities


def generate_capabilities_md(capabilities: list[dict], evolvable: bool) -> str:
    """Generate CAPABILITIES.md content from discovered capabilities."""
    lines = [
        "# Capabilities",
        "",
        "## Built-in",
        "",
        "| Code | Name | Description | Source |",
        "|------|------|-------------|--------|",
    ]
    for cap in capabilities:
        lines.append(
            f"| [{cap['code']}] | {cap['name']} | {cap['description']} | `{cap['source']}` |"
        )

    if evolvable:
        lines.extend([
            "",
            "## Learned",
            "",
            "_Capabilities added by the owner over time. Prompts live in `capabilities/`._",
            "",
            "| Code | Name | Description | Source | Added |",
            "|------|------|-------------|--------|-------|",
            "",
            "## How to Add a Capability",
            "",
            'Tell me "I want you to be able to do X" and we\'ll create it together.',
            "I'll write the prompt, save it to `capabilities/`, and register it here.",
            "Next session, I'll know how.",
            "Load `references/capability-authoring.md` for the full creation framework.",
        ])

    lines.extend([
        "",
        "## Tools",
        "",
        "Prefer crafting your own tools over depending on external ones. A script you wrote and saved is more reliable than an external API. Use the file system creatively.",
        "",
        "### User-Provided Tools",
        "",
        "_MCP servers, APIs, or services the owner has made available. Document them here._",
    ])

    return "\n".join(lines) + "\n"


def substitute_vars(content: str, variables: dict) -> str:
    """Replace {var_name} placeholders with values from the variables dict."""
    for key, value in variables.items():
        content = content.replace(f"{{{key}}}", value)
    return content


def main():
    if len(sys.argv) < 3:
        print("Usage: uv run init-sanctum.py <project-root> <skill-path>")
        sys.exit(1)

    project_root = Path(sys.argv[1]).resolve()
    skill_path = Path(sys.argv[2]).resolve()

    # Paths
    bmad_dir = project_root / "_bmad"
    memory_dir = bmad_dir / "memory"
    sanctum_path = memory_dir / SANCTUM_DIR
    assets_dir = skill_path / "assets"
    references_dir = skill_path / "references"
    scripts_dir = skill_path / "scripts"

    template_outputs = {name: template_output_name(name) for name in TEMPLATE_FILES}
    required_files = set(IDENTITY_FILES).union(template_outputs.values())
    if PULSE_REQUIRED:
        required_files.add("PULSE.md")
    if sanctum_path.exists() or sanctum_path.is_symlink():
        missing = []
        unreadable = []
        for name in sorted(required_files):
            file_path = sanctum_path / name
            try:
                if not file_path.is_file():
                    missing.append(name)
                    continue
                with file_path.open(encoding="utf-8") as stream:
                    while stream.read(65536):
                        pass
            except (OSError, UnicodeError):
                unreadable.append(name)

        if missing or unreadable:
            print(f"Error: incomplete sanctum at {sanctum_path}.", file=sys.stderr)
            if missing:
                print(f"Missing or not regular files: {', '.join(missing)}.",
                      file=sys.stderr)
            if unreadable:
                print(f"Not readable as UTF-8: {', '.join(unreadable)}.",
                      file=sys.stderr)
            print("Restore the listed files before retrying. Existing memory "
                  "has not been modified.", file=sys.stderr)
            sys.exit(1)
        print(f"Sanctum already exists at {sanctum_path}")
        print("This agent has already been born. Skipping First Breath scaffolding.")
        sys.exit(0)

    # Do not publish a partial sanctum when the bundle cannot supply its identity.
    missing_templates = [name for name in TEMPLATE_FILES
                         if not (assets_dir / name).is_file()]
    missing_outputs = sorted(required_files.difference(template_outputs.values(),
                                                       {"CAPABILITIES.md"}))
    if missing_templates or missing_outputs:
        if missing_templates:
            print(f"Error: missing or invalid sanctum templates: "
                  f"{', '.join(missing_templates)}.", file=sys.stderr)
        if missing_outputs:
            print(f"Error: sanctum template list cannot produce: "
                  f"{', '.join(missing_outputs)}.", file=sys.stderr)
        sys.exit(1)

    # Load config
    config = {}
    for config_file in ["config.yaml", "config.user.yaml"]:
        config.update(parse_yaml_config(bmad_dir / config_file))

    # Build variable substitution map
    today = date.today().isoformat()
    variables = {
        "user_name": config.get("user_name", "friend"),
        "communication_language": config.get("communication_language", "English"),
        "birth_date": today,
        "project_root": str(project_root),
        "sanctum_path": str(sanctum_path),
    }

    published = False
    try:
        memory_dir.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(prefix=".sanctum-", dir=memory_dir) as temporary:
            # The private parent isolates partial writes. The inner directory
            # gets the same default permissions as the former final directory.
            staged = Path(temporary) / "sanctum"
            (staged / "capabilities").mkdir(parents=True)
            (staged / "sessions").mkdir()
            copied_refs = copy_references(references_dir, staged / "references")
            copied_scripts = copy_scripts(scripts_dir, staged / "scripts")
            for template_name, output_name in template_outputs.items():
                content = (assets_dir / template_name).read_text(encoding="utf-8")
                (staged / output_name).write_text(substitute_vars(content, variables), encoding="utf-8")

            # Index the copied snapshot and keep paths relative to the published tree.
            capabilities = discover_capabilities(staged / "references", "references")
            capabilities_content = generate_capabilities_md(capabilities, evolvable=EVOLVABLE)
            (staged / "CAPABILITIES.md").write_text(capabilities_content, encoding="utf-8")

            try:
                if sanctum_path.exists() or sanctum_path.is_symlink():
                    raise FileExistsError(sanctum_path)
                # Atomic for a fresh target and never overwrites a populated
                # directory. POSIX rename can replace a foreign empty directory
                # created after the presence check.
                staged.rename(sanctum_path)
                published = True
            except OSError:
                if not (sanctum_path.exists() or sanctum_path.is_symlink()):
                    raise
                print(f"Error: a sanctum appeared at {sanctum_path} during initialization. "
                      "Retry to validate it. Existing memory has not been modified.",
                      file=sys.stderr)
                sys.exit(1)
    except (OSError, UnicodeError) as error:
        if not published:
            print(f"Error: could not initialize sanctum at {sanctum_path}: {error}",
                  file=sys.stderr)
            sys.exit(1)
        print(f"Warning: sanctum was published, but staging cleanup failed: {error}",
              file=sys.stderr)

    print(f"Created sanctum at {sanctum_path}")
    print(f"  Copied {len(copied_refs)} reference files to sanctum/references/")
    for name in copied_refs:
        print(f"    - {name}")
    if copied_scripts:
        print(f"  Copied {len(copied_scripts)} scripts to sanctum/scripts/")
        for name in copied_scripts:
            print(f"    - {name}")
    for output_name in template_outputs.values():
        print(f"  Created {output_name}")
    print(f"  Created CAPABILITIES.md ({len(capabilities)} built-in capabilities discovered)")

    print()
    print("First Breath scaffolding complete.")
    print("The conversational awakening can now begin.")
    print(f"Sanctum: {sanctum_path}")


if __name__ == "__main__":
    main()
