"""Verify what the BMad renderer passes through, not an agent's execution of prose."""

from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
MIRRORS = (".agent", ".agents", ".claude")
CLARIFY = "step-01-clarify-and-route.md"
IMPLEMENT = "step-03-implement.md"
PRESENT = "step-05-present.md"
ONESHOT = "step-oneshot.md"


class BmadStoryCommitGuidanceTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.project = Path(temporary.name)
        (self.project / "_bmad/custom").mkdir(parents=True)
        for config in ("config.toml", "custom/config.toml"):
            shutil.copyfile(ROOT / "_bmad" / config, self.project / "_bmad" / config)

    def render(self, mirror: str = ".agents") -> dict[str, str]:
        result = subprocess.run(
            [
                sys.executable,
                "-c",
                "from pathlib import Path; import sys; "
                "sys.path.insert(0, sys.argv[1]); from render_skill import render; "
                "print(render(Path(sys.argv[2]), Path(sys.argv[3])))",
                str(ROOT / "_bmad/scripts"),
                str(self.project),
                str(ROOT / mirror / "skills/bmad-build"),
            ],
            capture_output=True,
            encoding="utf-8",
            check=False,
            timeout=15,
        )
        self.assertEqual(0, result.returncode, result.stderr)
        snapshot = Path(result.stdout.strip()).parent
        return {
            name: (snapshot / name).read_text(encoding="utf-8").replace(str(snapshot), "{snapshot}")
            for name in (CLARIFY, IMPLEMENT, PRESENT, ONESHOT)
        }

    def test_all_default_mirrors_render_the_same_commit_guidance(self) -> None:
        default = self.render()
        for mirror in MIRRORS:
            with self.subTest(mirror=mirror):
                self.assertEqual(default, self.render(mirror))

        clarify = default[CLARIFY]
        self.assertIn("Do this even if sprint status is absent", clarify)
        self.assertIn("A local `stories.yaml` ID does not by itself establish an epic story", clarify)
        self.assertIn("Run **Story identity resolution** now", clarify)
        self.assertIn("Before exiting, run **Story identity resolution**", clarify)
        self.assertIn("> {story_commit_instruction}", default[IMPLEMENT])
        self.assertIn("if `{story_commit_id}` is empty", default[IMPLEMENT])
        for route in (PRESENT, ONESHOT):
            with self.subTest(route=route):
                self.assertIn("`{story_commit_id}` is set", default[route])
                self.assertIn("fix(9.7): Describe the change", default[route])
                self.assertIn("Leave unrelated staged and unstaged changes intact", default[route])

    def test_override_without_placeholder_keeps_the_initial_input_requirement(self) -> None:
        (self.project / "_bmad/custom/bmad-build.toml").write_text(
            '[workflow]\nimplementation_handoff = "Use an alternate handoff."\n',
            encoding="utf-8",
        )
        dispatch = self.render()[IMPLEMENT]
        self.assertNotIn("> {story_commit_instruction}", dispatch)
        self.assertLess(
            dispatch.index("insert the nonempty instruction in the initial implementer input"),
            dispatch.index("Use an alternate handoff."),
        )
