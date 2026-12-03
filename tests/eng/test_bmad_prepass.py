"""Executable classification contracts for the BMad agent builder pre-pass."""

import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
PREPASS_PATH = Path("skills/bmad-agent-builder/scripts/prepass.py")
PREPASS = ROOT / ".agents" / PREPASS_PATH


class AgentBuilderPrepassTests(unittest.TestCase):
    def assert_classification(
        self,
        skill: str,
        files: dict[str, str],
        expected_type: str,
        expected_memory: bool,
    ) -> None:
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory) / "fixture agent"
            for relative, content in {"SKILL.md": skill, **files}.items():
                path = root / relative
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(content, encoding="utf-8")
            # The shipped CLI supports bare Python. Ignore inherited Python
            # settings and site packages while keeping script-local imports.
            result = subprocess.run(
                [sys.executable, "-E", "-S", "-B", "-X", "utf8", str(PREPASS), str(root)],
                cwd=directory, capture_output=True, encoding="utf-8", check=False, timeout=15,
            )

        self.assertEqual(0, result.returncode, result.stderr)
        payload = json.loads(result.stdout)
        self.assertEqual(expected_type, payload["agent_type"])
        self.assertIs(expected_memory, payload["is_memory_agent"])

    def test_requires_a_runtime_memory_signal_before_selecting_the_sanctum_lens(self) -> None:
        cases = (
            ("plain agent", "Answer questions.\n", {}),
            ("builder log", "Answer questions.\n", {
                ".memlog.md": "Wake the sanctum from _bmad/memory/agent/.\n",
            }),
            ("pulse file without memory", "Answer questions.\n", {"PULSE.md": "# Pulse\n"}),
            ("wake reference without memory", "Answer questions.\n", {
                "references/pulse-wake.md": "Run the scheduled task.\n",
            }),
            ("named pulse routing without memory", "Use --pulse:{scan} to run the task.\n", {}),
            ("headless flag and seed only", "Use `--headless` and optional `--pulse`.\n", {
                "assets/PULSE-template.md": "# Pulse template\n",
            }),
        )
        for name, skill, files in cases:
            with self.subTest(case=name):
                self.assert_classification(skill, files, "stateless", False)

    def test_does_not_promote_memory_agents_on_seed_only_behavior(self) -> None:
        cases = (
            ("runtime memory path", "Read _bmad/memory/fixture/ before responding.\n", {}),
            ("wake bootloader", "Wake and load Sacred Truth.\n", {}),
            ("wake script", "Answer questions.\n", {"scripts/wake.py": "# Wake stub\n"}),
            ("sanctum seed", "Answer questions.\n", {"assets/MEMORY-template.md": "# Memory\n"}),
            ("standard Pulse Mode bootloader and seed", (
                "Reload the sanctum. In Pulse Mode (`--pulse`), load PULSE.md.\n"
            ), {"assets/PULSE-template.md": "# Pulse seed\n"}),
            ("bare flags and unrelated pulse notes", (
                "Reload the sanctum. Accept `--headless`, `--pulse`, and `-p`.\n"
            ), {"references/pulse-notes.md": "No wake behavior defined.\n"}),
        )
        for name, skill, files in cases:
            with self.subTest(case=name):
                self.assert_classification(skill, files, "memory", True)

    def test_recognizes_live_wake_behavior_on_memory_agents(self) -> None:
        cases = (
            ("deployed pulse with runtime memory path", "Read _bmad/memory/fixture/.\n", {
                "PULSE.md": "# Tasks\n",
            }),
            ("pulse wake reference with wake script", "Answer questions.\n", {
                "references/PULSE-WAKE-rules.md": "# Wake rules\n",
                "scripts/wake.py": "# Wake stub\n",
            }),
            ("autonomous wake reference with memory seed", "Answer questions.\n", {
                "references/autonomous-wake.md": "# Wake\n",
                "assets/MEMORY-template.md": "# Memory\n",
            }),
            ("long named routing flag", "Reload the sanctum. Use --pulse:{scan}.\n", {}),
            ("short named routing flag", "Wake and load Sacred Truth. Use -p:{scan}.\n", {}),
            ("default wake", "Reload the sanctum. Set a default wake behavior.\n", {}),
            ("quiet hours", "Reload the sanctum. Do not wake during quiet hours.\n", {}),
            ("recurring wake", "Reload the sanctum. Set an hourly wake frequency.\n", {}),
        )
        for name, skill, files in cases:
            with self.subTest(case=name):
                self.assert_classification(skill, files, "autonomous", True)

    def test_installed_prepass_mirrors_match_the_exercised_script(self) -> None:
        expected = PREPASS.read_bytes()
        for mirror in (".agent", ".claude"):
            with self.subTest(mirror=mirror):
                self.assertEqual(expected, (ROOT / mirror / PREPASS_PATH).read_bytes())


if __name__ == "__main__":
    unittest.main()
