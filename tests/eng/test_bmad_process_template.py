"""Executable contracts for the BMad agent builder's template processor."""

import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
PROCESSOR_PATH = Path("skills/bmad-agent-builder/scripts/process-template.py")
PROCESSOR = ROOT / ".agents" / PROCESSOR_PATH


class ProcessTemplateTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)

    def render(
        self, template: str, *options: str, metadata: bool = True,
    ) -> subprocess.CompletedProcess[str]:
        source = self.root / "agent template.md"
        source.write_text(template, encoding="utf-8")
        flags = ("--json",) if metadata else ()
        return subprocess.run(
            [sys.executable, str(PROCESSOR), str(source), *flags, *options],
            cwd=self.root, capture_output=True, encoding="utf-8", check=False, timeout=15,
            env={**os.environ, "PYTHONIOENCODING": "utf-8"},
        )

    def test_selects_branches_before_substituting_variables(self) -> None:
        result = self.render(
            "Agent: {displayName} / {displayName}\n"
            "{if-memory-agent}Memory at {project-root}/{agent.home}\n{/if-memory-agent}"
            "{if-stateless-agent}Stateless: {discarded}\n{/if-stateless-agent}"
            "{if-pulse}Pulse\n{/if-pulse}"
            "Role: {agent.role} at {project-root}\n",
            "--true", "memory-agent", "--var", "displayName=Guide = companion",
            "--var", "discarded=unused",
        )

        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual(
            "Agent: Guide = companion / Guide = companion\n"
            "Memory at {project-root}/{agent.home}\n"
            "Role: {agent.role} at {project-root}\n",
            result.stdout,
        )
        self.assertEqual(
            {
                "processed": True,
                "output_file": "<stdout>",
                "vars_substituted": ["displayName"],
                "conditions_true": ["memory-agent"],
                "conditions_false": ["stateless-agent", "pulse"],
                "tokens_remaining": ["{agent.home}", "{agent.role}", "{project-root}"],
            },
            json.loads(result.stderr),
        )

    def test_nested_blocks_respect_the_outer_and_inner_conditions(self) -> None:
        template = "A{if-outer}B{if-inner}C{/if-inner}D{/if-outer}E\n"
        for enabled, expected, kept, removed in (
            (("outer", "inner"), "ABCDE\n", {"outer", "inner"}, set()),
            (("outer",), "ABDE\n", {"outer"}, {"inner"}),
            (("inner",), "AE\n", set(), {"outer"}),
            ((), "AE\n", set(), {"outer"}),
        ):
            with self.subTest(enabled=enabled):
                flags = [value for name in enabled for value in ("--true", name)]
                result = self.render(template, *flags)
                self.assertEqual(0, result.returncode, result.stderr)
                self.assertEqual(expected, result.stdout)
                metadata = json.loads(result.stderr)
                self.assertCountEqual(kept, metadata["conditions_true"])
                self.assertCountEqual(removed, metadata["conditions_false"])

    def test_file_output_is_separate_from_json_metadata(self) -> None:
        output = self.root / "rendered agent.md"
        result = self.render(
            "Agent: {displayName}\n", "-o", str(output), "--var", "displayName=Guide",
        )

        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual("", result.stdout)
        self.assertEqual("Agent: Guide\n", output.read_text(encoding="utf-8"))
        self.assertEqual(
            {
                "processed": True,
                "output_file": str(output),
                "vars_substituted": ["displayName"],
                "conditions_true": [],
                "conditions_false": [],
                "tokens_remaining": [],
            },
            json.loads(result.stderr),
        )

    def test_default_stdout_renders_text_without_metadata(self) -> None:
        result = self.render(
            "Agent: {displayName} — rôle\n", "--var", "displayName=Guide", metadata=False,
        )

        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual("Agent: Guide — rôle\n", result.stdout)
        self.assertEqual("", result.stderr)

    def test_unmatched_and_mismatched_markers_do_not_publish_output(self) -> None:
        for template, markers in (
            ("{if-pulse}text", ("{if-pulse}",)),
            ("text{/if-pulse}", ("{/if-pulse}",)),
            ("{if-pulse}text{/if-other}", ("{if-pulse}", "{/if-other}")),
        ):
            for destination in ("stdout", "new", "existing"):
                with self.subTest(template=template, destination=destination):
                    output = self.root / f"{destination} output.md"
                    if destination == "existing":
                        output.write_text("previous output\n", encoding="utf-8")
                    flags = () if destination == "stdout" else ("-o", str(output))
                    result = self.render(template, "--true", "pulse", *flags)
                    self.assertEqual(3, result.returncode, result.stderr)
                    self.assertEqual("", result.stdout)
                    self.assertIn("leftover conditional markers", result.stderr)
                    self.assertNotIn('"processed"', result.stderr)
                    for marker in markers:
                        self.assertIn(marker, result.stderr)
                    if destination == "existing":
                        self.assertEqual("previous output\n", output.read_text(encoding="utf-8"))
                    else:
                        self.assertFalse(output.exists())

    def test_installed_processor_mirrors_match_the_exercised_script(self) -> None:
        expected = PROCESSOR.read_bytes()
        for mirror in (".agent", ".claude"):
            with self.subTest(mirror=mirror):
                self.assertEqual(expected, (ROOT / mirror / PROCESSOR_PATH).read_bytes())


if __name__ == "__main__":
    unittest.main()
