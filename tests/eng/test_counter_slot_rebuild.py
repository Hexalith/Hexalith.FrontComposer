"""Run from the root with run-with-temp python3 tests/eng/test_counter_slot_rebuild.py.

Checks the incremental Razor build, without requiring a watcher, server or browser.
"""

from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
WEB = Path("samples/Counter/Counter.Web")


def copy_build_inputs(destination: Path) -> None:
    # Copy working sources, excluding ignored bin/obj trees and local settings.
    tracked = subprocess.check_output(
        ["git", "ls-files", "-z", "--", "src", "samples/Counter", "docs/skills/frontcomposer",
         ":(top,glob)*.props", ":(top,glob)*.targets", ".editorconfig", "global.json",
         "nuget.config", "Hexalith.FrontComposer.slnx"],
        cwd=ROOT,
    ).decode("utf-8")
    for path in tracked.rstrip("\0").split("\0"):
        target = destination / path
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / path, target)

    # Preserve the standalone or umbrella selection from Directory.Packages.props.
    for prefix in ("references", "..", "../.."):
        catalog = Path(prefix) / "Hexalith.Builds/Props"
        if (ROOT / catalog / "Directory.Packages.props").is_file():
            shutil.copytree(ROOT / catalog, (destination / catalog).resolve())
            return
    raise FileNotFoundError("Cannot locate the Hexalith.Builds package catalog")


class CounterSlotRebuildTests(unittest.TestCase):
    def test_incremental_build_replaces_badge_class_in_compiled_slot(self) -> None:
        with tempfile.TemporaryDirectory(prefix="counter-slot-") as directory:
            # Leave both parent levels inside the temporary workspace for umbrella catalogs.
            root = Path(directory) / "modules/FrontComposer"
            copy_build_inputs(root)
            slot = root / WEB / "Components/Slots/CounterCountSlot.razor"
            assembly = root / WEB / "bin/Release/net11.0/Counter.Web.dll"
            original = "counter-count-slot__value"
            updated = "counter-count-slot__rebuilt"
            source = slot.read_bytes()
            self.assertEqual(source.count(original.encode()), 1)
            build = ["dotnet", "build", str(WEB / "Counter.Web.csproj"), "-c", "Release"]

            def check_literal(expected: str, absent: str) -> None:
                # The Razor compiler emits the FluentBadge Class argument as a CLR string literal.
                image = assembly.read_bytes()
                self.assertTrue(expected.encode("utf-16-le") in image, f"Missing compiled {expected}")
                self.assertFalse(absent.encode("utf-16-le") in image, f"Unexpected compiled {absent}")

            subprocess.run(build, cwd=root, check=True, timeout=300)
            check_literal(original, updated)
            slot.write_bytes(source.replace(original.encode(), updated.encode()))
            subprocess.run([*build, "--no-restore"], cwd=root, check=True, timeout=300)
            check_literal(updated, original)


if __name__ == "__main__":
    unittest.main()
