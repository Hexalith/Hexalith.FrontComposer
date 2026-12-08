"""Smoke-test rendered FrontComposer story commit guidance on both attended routes."""

from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import unittest


REPO = Path(__file__).resolve().parents[4]
RENDER = REPO / "_bmad/scripts/render_skill.py"
SKILL = Path(".agents/skills/bmad-build")
MIRROR = Path(".claude/skills/bmad-build")


class StoryCommitGuidanceTests(unittest.TestCase):
    def test_strict_story_rule_is_visible_before_edits_and_after_review(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            workspace = Path(temp)
            (workspace / "_bmad").mkdir()
            shutil.copyfile(REPO / "_bmad/config.toml", workspace / "_bmad/config.toml")
            shutil.copytree(REPO / SKILL, workspace / SKILL)
            (workspace / MIRROR).parent.mkdir(parents=True)
            (workspace / MIRROR).symlink_to((REPO / MIRROR).readlink(), target_is_directory=True)

            for skill in (SKILL, MIRROR):
                for route in ("full", "oneshot"):
                    with self.subTest(skill=skill, route=route):
                        result = subprocess.run(
                            ["uv", "run", "--no-cache", str(RENDER), "--project-root", str(workspace),
                             "--skill", str(workspace / skill), "--require-version", "2",
                             "--set", f"workflow.route={route}"],
                            check=True, capture_output=True, text=True,
                        )
                        first_step = re.search(r"`([^`]+/step-01-clarify-and-route\.md)`", result.stdout)
                        self.assertIsNotNone(first_step, result.stdout)
                        snapshot = Path(first_step[1]).parent
                        if route == "full":
                            implement = (snapshot / "step-03-implement.md").read_text(encoding="utf-8")
                            before_edits = implement.split("Launch a subagent", maxsplit=1)[0]
                            self.assertIn("record the ID and this constraint in the plan", before_edits)
                            finish = (snapshot / "step-05-present.md").read_text(encoding="utf-8")
                        else:
                            oneshot = (snapshot / "step-oneshot.md").read_text(encoding="utf-8")
                            before_edits = oneshot.split("Build the change", maxsplit=1)[0]
                            finish = oneshot.split("### Commit", maxsplit=1)[1]
                            self.assertIn("strict story commit subject rule from Implement", finish)
                        self.assertIn("eng/validate-story-artifacts.py --story … --candidate …", before_edits)
                        self.assertIn("Conventional Commit subject", before_edits)
                        self.assertIn("A body or trailer reference alone does not count", before_edits)
                        self.assertIn("every nonexcluded path", before_edits)
                        self.assertIn("does not authorize an interim commit", before_edits)
                        self.assertIn("strict check against the new commit", finish)


if __name__ == "__main__":
    unittest.main()
