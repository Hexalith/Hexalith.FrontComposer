#!/usr/bin/env python3
# /// script
# requires-python = ">=3.10"
# ///
"""
Waking — load the agent's sanctum in one pass, or route to First Breath.

Run on activation. Determines the mode from the filesystem (and the --pulse
flag) and, when the sanctum exists, prints the full identity in a single read
(INDEX, PERSONA, CREED, BOND, MEMORY, CAPABILITIES) so the agent becomes itself
in one shot instead of six. In --pulse mode it also appends PULSE.md. When no
sanctum exists, it prints a directive to run First Breath. An incomplete
sanctum reports an error without printing any identity content.

This loads runtime memory only. It never reads or writes config or customize.toml.

Usage:
    uv run wake.py <project-root> [--pulse]

    project-root: The root of the project (where _bmad/ lives)
"""

import sys
from pathlib import Path
from stat import S_ISDIR, S_ISREG

SKILL_NAME = "{skillName}"

# Load order — the "become yourself" set.
IDENTITY_FILES = [
    "INDEX.md",
    "PERSONA.md",
    "CREED.md",
    "BOND.md",
    "MEMORY.md",
    "CAPABILITIES.md",
]


def report_incomplete(sanctum: Path, *details: str) -> int:
    print(f"Error: incomplete sanctum at {sanctum}.", file=sys.stderr)
    for detail in details:
        print(detail, file=sys.stderr)
    print("Restore the listed files or directory before retrying. Existing memory "
          "has not been modified.", file=sys.stderr)
    return 1


def main() -> int:
    args = sys.argv[1:]
    pulse = "--pulse" in args
    positional = [a for a in args if not a.startswith("--")]
    if not positional:
        print("Usage: wake.py <project-root> [--pulse]", file=sys.stderr)
        return 2

    project_root = Path(positional[0]).resolve()
    sanctum = project_root / "_bmad" / "memory" / SKILL_NAME

    # Check each entry before following it so a dangling ancestor is not mistaken
    # for a truly absent sanctum.
    for directory in (sanctum.parent.parent, sanctum.parent, sanctum):
        try:
            try:
                directory.lstat()
            except FileNotFoundError:
                print("MODE: FIRST_BREATH")
                print(f"NO SANCTUM at {sanctum}")
                print("This is your one birth. Load references/first-breath.md and follow it.")
                return 0
            if S_ISDIR(directory.stat().st_mode):
                continue
        except OSError:
            pass
        return report_incomplete(
            sanctum, "Expected a readable directory.", f"Cannot use {directory}.",
        )

    required = (*IDENTITY_FILES, "PULSE.md") if pulse else IDENTITY_FILES
    identity: list[tuple[str, str]] = []
    missing: list[str] = []
    unreadable: list[str] = []
    for name in required:
        path = sanctum / name
        try:
            if not S_ISREG(path.stat().st_mode):
                missing.append(name)
                continue
            identity.append((name, path.read_text(encoding="utf-8").rstrip()))
        except FileNotFoundError:
            missing.append(name)
        except (OSError, UnicodeError):
            unreadable.append(name)
    if missing or unreadable:
        details = []
        if missing:
            details.append(f"Missing or not regular files: {', '.join(missing)}.")
        if unreadable:
            details.append(f"Not readable as UTF-8: {', '.join(unreadable)}.")
        return report_incomplete(sanctum, *details)

    print("MODE: PULSE" if pulse else "MODE: WAKING")
    print(f"Sanctum: {sanctum}")
    for name, content in identity:
        print(f"\n===== {name} =====")
        print(content)
    return 0


if __name__ == "__main__":
    # The validated identity is UTF-8 even when the caller uses a legacy locale.
    sys.stdout.reconfigure(encoding="utf-8", errors="backslashreplace")
    sys.stderr.reconfigure(encoding="utf-8", errors="backslashreplace")
    raise SystemExit(main())
