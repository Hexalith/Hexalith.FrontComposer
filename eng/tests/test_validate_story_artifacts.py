from __future__ import annotations

import ast
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import textwrap
import unittest
from dataclasses import replace
from pathlib import Path
from unittest import mock


REPO_ROOT = Path(__file__).resolve().parents[2]
VALIDATOR = REPO_ROOT / "eng" / "validate-story-artifacts.py"
# The v6 scaffold was replaced by the ticket plan template in BMad 7.2.
V6_BUILD_TEMPLATE_REVISION = "8ffd8657a27171fa3e2b5f13b770e9e20e49fc82"


def run(command: list[str], cwd: Path) -> subprocess.CompletedProcess[str]:
    return subprocess.run(command, cwd=cwd, check=False, capture_output=True, text=True)


def write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(textwrap.dedent(text).lstrip(), encoding="utf-8")


def git(cwd: Path, *args: str) -> subprocess.CompletedProcess[str]:
    return run(["git", *args], cwd)


# Story 9.7's delivered candidate. The canonical live-CLI report is pinned to this SHA
# rather than HEAD: 9.7's File List includes shared bookkeeping paths (sprint-status.yaml,
# deferred-work.md) that every later story touches, so a HEAD-relative range turns the
# blocking quality lane red on the first unrelated commit after 9.7.
STORY_9_7_DELIVERY_COMMIT = "743618d5e933f18c0d22cab78d675e96ffc251b1"
BOOTSTRAP_HISTORY_REFS = (
    "ceae00a4f9788222ed19153acfc05d68d0bc85d1",
    "fd04bdd97fbdd4976a0f213e46a316be199fd8a9",
    "2dcc43fea9aa39c42d15b1028fa5ef774b5d8b06",
    STORY_9_7_DELIVERY_COMMIT,
)
BOOTSTRAP_HISTORY_AVAILABLE = all(
    git(REPO_ROOT, "cat-file", "-e", f"{ref}^{{commit}}").returncode == 0
    for ref in BOOTSTRAP_HISTORY_REFS
)

# Pin both artifacts and candidate so later stories touching shared tracking paths
# cannot change the historical recovery regression's input.
STORY_13_7_REVIEW_COMMIT = "a706a8ae261268f839feb743e930e5311bb2a95b"
HISTORICAL_HISTORY_AVAILABLE = all(
    git(REPO_ROOT, "cat-file", "-e", f"{ref}^{{commit}}").returncode == 0
    for ref in (
        "b9e1490cfe1c51406d3c8d4dc213971d06911a24",
        "7f57da411c3abf8e1d459d0611c49632c07393a7",
        "ee9762e6c74914ccd33ec1d2caf322bdc21a10b4",
        STORY_13_7_REVIEW_COMMIT,
    )
)

# Story 11.32's immutable delivery range; its restored File List must equal this diff.
STORY_11_32_BASELINE_COMMIT = "00d4da4788692ee405a081884e78482a9556b0c3"
STORY_11_32_DELIVERY_COMMIT = "9aad029f837b8ecbd9f58e6f89ffdd76bf403bcf"
STORY_11_32_HISTORY_AVAILABLE = all(
    git(REPO_ROOT, "cat-file", "-e", f"{ref}^{{commit}}").returncode == 0
    for ref in (STORY_11_32_BASELINE_COMMIT, STORY_11_32_DELIVERY_COMMIT)
)


def load_validator_module():
    import importlib.util

    spec = importlib.util.spec_from_file_location(
        "story_artifact_validator_for_tests", VALIDATOR
    )
    module = importlib.util.module_from_spec(spec)
    sys.modules["story_artifact_validator_for_tests"] = module
    spec.loader.exec_module(module)
    return module


VALIDATOR_MODULE = load_validator_module()


def init_repo(root: Path) -> str:
    git(root, "init")
    git(root, "config", "user.email", "test@example.invalid")
    git(root, "config", "user.name", "Story Validator Test")
    write(root / "README.md", "initial\n")
    git(root, "add", "README.md")
    git(root, "commit", "-m", "initial")
    return git(root, "rev-parse", "HEAD").stdout.strip()


def commit_files(root: Path, subject: str, files: dict[str, str]) -> str:
    for path, content in files.items():
        write(root / path, content)
    git(root, "add", *files)
    result = git(root, "commit", "-m", subject)
    if result.returncode != 0:
        raise AssertionError(result.stdout + result.stderr)
    return git(root, "rev-parse", "HEAD").stdout.strip()


def story_text(
    *,
    baseline: str,
    file_list: str = "",
    tasks: str = "- [ ] Pending task",
    story_id: str = "1.1",
) -> str:
    return (
        f"---\n"
        f"baseline_commit: {baseline}\n"
        f"story_id: '{story_id}'\n"
        f"---\n\n"
        f"# Story {story_id}: Validator fixture\n\n"
        "Status: review\n\n"
        "## Tasks / Subtasks\n\n"
        f"{tasks}\n\n"
        "## Dev Agent Record\n\n"
        "### Completion Notes List\n\n"
        "- Test fixture completion notes.\n\n"
        "### File List\n\n"
        f"{file_list}\n"
    )


class StoryArtifactValidatorTests(unittest.TestCase):
    def test_bmad_build_runtime_mirrors_match_agent_sources(self) -> None:
        """Only the `.claude` copy executes, so a divergence there ships an inert change.

        The whole tree is enumerated rather than a hand-kept filename list: a fifth
        diverging file was invisible to the list. Bytes are compared because the
        repository pins `eol=crlf` for text, so a mirror written with the wrong line
        endings is itself a divergence -- reported as such rather than normalized away.

        Both build skills are enumerated: naming only `bmad-build` left the unattended
        `bmad-build-auto` mirrors unguarded, which is exactly where a divergence is
        least likely to be noticed by a human.
        """
        for skill in ("bmad-build", "bmad-build-auto"):
            with self.subTest(skill=skill):
                self._assert_mirrors_match(skill)

    def _assert_mirrors_match(self, skill: str) -> None:
        agent_root = REPO_ROOT / ".agents" / "skills" / skill
        runtime_root = REPO_ROOT / ".claude" / "skills" / skill
        agent_files = {
            path.relative_to(agent_root).as_posix()
            for path in agent_root.rglob("*")
            if path.is_file()
        }
        runtime_files = {
            path.relative_to(runtime_root).as_posix()
            for path in runtime_root.rglob("*")
            if path.is_file()
        }

        self.assertEqual(agent_files, runtime_files)
        self.assertIn("step-04-review.md", agent_files)
        for filename in sorted(agent_files):
            with self.subTest(filename=filename):
                agent_bytes = (agent_root / filename).read_bytes()
                runtime_bytes = (runtime_root / filename).read_bytes()
                if agent_bytes != runtime_bytes:
                    same_text = agent_bytes.replace(b"\r\n", b"\n") == runtime_bytes.replace(
                        b"\r\n", b"\n"
                    )
                    self.fail(
                        f"{skill}/{filename} differs between .agents and .claude "
                        + (
                            "only in line endings; the repository pins eol=crlf"
                            if same_text
                            else "in content; the runtime mirror is inert until synchronized"
                        )
                    )

    def test_story_scope_reference_and_template_define_the_report_contract(self) -> None:
        reference = (
            REPO_ROOT / "docs" / "reference" / "story-artifact-validation.md"
        ).read_text(encoding="utf-8")
        template = (
            REPO_ROOT / ".agents" / "skills" / "bmad-build" / "plan-template.md"
        ).read_text(encoding="utf-8")

        for term in (
            "`owned`",
            "`listed-unowned`",
            "`unowned`",
            "`interleaved`",
            "`unmapped`",
            "`shared`",
            "`process`",
            "`bootstrap-owned`",
            "## Commit Scope Dispositions grammar",
            "bare canonical story ID",
            "`disposition=<classification>`",
        ):
            with self.subTest(term=term):
                self.assertIn(term, reference)
        fields, failures, _ = VALIDATOR_MODULE.extract_frontmatter(template)
        self.assertEqual(failures, [])
        self.assertIn("ticket", fields)
        self.assertIn("baseline_revision", fields)

    def test_raw_tool_call_tag_line_fails_in_bmad_test_artifact(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            write(
                root / "_bmad-output/implementation-artifacts/tests/test-summary.md",
                """
                # Test Summary

                <tool_call name="functions.exec_command">
                """,
            )

            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("raw authoring sentinel", result.stderr)
            self.assertIn("_bmad-output/implementation-artifacts/tests/test-summary.md", result.stderr)
            self.assertIn('<tool_call name="functions.exec_command">', result.stderr)

    def test_raw_tool_call_tag_line_with_backtick_attribute_fails(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                """
                # Story 1.1: Validator fixture

                <tool_call name="`functions.exec_command`">
                """,
            )

            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("raw authoring sentinel", result.stderr)
            self.assertIn('<tool_call name="`functions.exec_command`">', result.stderr)

    def test_quoted_tool_call_examples_are_allowed_in_bmad_artifacts(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                """
                # Story 1.1: Validator fixture

                > <tool_call name="functions.exec_command">

                Example inline code: `<tool_call name="functions.exec_command">`

                `<tool_call name="functions.exec_command">`

                ```markdown
                <tool_call name="functions.exec_command">
                ```
                """,
            )

            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

    def test_baseline_commit_from_frontmatter_detects_missing_file_list_entry(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            write(root / story_path, story_text(baseline=baseline, file_list=f"- `{story_path}`"))
            write(root / "src/owned.txt", "owned\n")

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("baseline_commit", result.stderr)
            self.assertIn("src/owned.txt", result.stderr)
            self.assertIn("missing from story File List", result.stderr)

    def test_absent_and_empty_file_lists_ignore_checkout_roots_and_dirty_paths(self) -> None:
        story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
        expected = (
            "story File List not found or empty; changed files missing from story "
            f"File List in {story_path}\n"
        )
        for absent in (True, False):
            for dirty_paths in ((), ("notes/unrelated.txt", "src/unsafe\x1b[2J.txt")):
                with self.subTest(absent=absent, dirty_paths=dirty_paths), tempfile.TemporaryDirectory() as temp:
                    root = Path(temp)
                    baseline = init_repo(root)
                    content = story_text(baseline=baseline)
                    if absent:
                        content = content.replace("### File List", "### Notes")
                    write(root / story_path, content)
                    for path in dirty_paths:
                        write(root / path, "unrelated dirty state\n")

                    result = run(
                        [sys.executable, str(VALIDATOR), "--project-root", str(root),
                         "--story", story_path, "--skip-sentinel"],
                        root,
                    )

                    self.assertEqual(result.returncode, 1)
                    self.assertEqual(result.stderr, expected)
                    self.assertNotIn(str(root), result.stdout + result.stderr)

    def test_incomplete_file_list_explicit_scope_is_stable_and_escaped(self) -> None:
        story_path = "stories/1-1-unsafe\u2028name.md"
        missing = ("src/z.txt", "src/unsafe\x1b[2J.txt")
        diagnostics = []
        for dirty in (False, True):
            with self.subTest(dirty=dirty), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                write(root / story_path, story_text(baseline=baseline, file_list="- `src/listed.txt`"))
                if dirty:
                    write(root / "notes/unrelated.txt", "dirty\n")
                command = [
                    sys.executable, str(VALIDATOR), "--project-root", str(root),
                    "--story", story_path, "--skip-sentinel", "--changed-file", "src/listed.txt",
                ]
                for path in missing:
                    command.extend(("--changed-file", path))

                result = run(command, root)

                self.assertEqual(result.returncode, 1)
                self.assertIn(json.dumps(story_path, ensure_ascii=True), result.stderr)
                self.assertIn('"src/unsafe\\u001b[2J.txt"', result.stderr)
                self.assertLess(result.stderr.index("src/unsafe"), result.stderr.index("src/z.txt"))
                for raw in (str(root), "notes/unrelated.txt", "\x1b", "\u2028"):
                    self.assertNotIn(raw, result.stderr)
                diagnostics.append(result.stderr)
        self.assertEqual(diagnostics[0], diagnostics[1])

    def test_legacy_unusable_baselines_fall_back_to_bare_diff_for_unstaged_changes(self) -> None:
        story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
        cases = (
            ("missing", "", "missing baseline; bare diff fallback"),
            ("no-vcs", "NO_VCS", "NO_VCS baseline; bare diff fallback"),
            (
                "unresolvable",
                "missing-baseline",
                "unresolvable baseline 'missing-baseline'; bare diff fallback",
            ),
        )
        for name, baseline_value, expected_source in cases:
            with self.subTest(name=name), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                committed_baseline = init_repo(root)
                content = story_text(
                    baseline=baseline_value or committed_baseline,
                    file_list=f"- `{story_path}`",
                )
                if not baseline_value:
                    content = content.replace(
                        f"baseline_commit: {committed_baseline}\n",
                        "",
                    )
                write(root / story_path, content)
                write(root / "README.md", "unstaged\n")

                result = run(
                    [
                        sys.executable,
                        str(VALIDATOR),
                        "--project-root",
                        str(root),
                        "--story",
                        story_path,
                        "--skip-sentinel",
                    ],
                    root,
                )

                self.assertNotEqual(result.returncode, 0)
                self.assertIn("README.md", result.stderr)
                self.assertIn(f"git workspace fallback ({expected_source})", result.stderr)
                self.assertNotIn("Traceback", result.stderr)

    def test_legacy_mode_without_a_repository_reports_instead_of_raising(self) -> None:
        """The documented no-VCS path must not die on `git status`.

        `step-04-review.md`, `step-05-present.md`, and the reconciliation checklist all
        send freeform and `NO_VCS` specs down this invocation.
        """
        story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
        cases = (
            ("no classification", "", ("changed files missing from story File List",)),
            (
                "classified directory",
                "\n### Documented Unrelated Changes\n\n- `notes/scratch` - pre-existing tree.\n",
                ("classified-path coverage cannot be bounded to workspace state",),
            ),
        )
        for name, classification, expected in cases:
            with self.subTest(case=name), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                # Deliberately not a git repository.
                content = story_text(
                    baseline="NO_VCS", file_list=f"- `{story_path}`"
                ) + classification
                write(root / story_path, content)

                result = run(
                    [
                        sys.executable,
                        str(VALIDATOR),
                        "--project-root",
                        str(root),
                        "--story",
                        story_path,
                        "--changed-file",
                        "notes/scratch/dirty.txt",
                        "--changed-file",
                        story_path,
                        "--skip-sentinel",
                    ],
                    root,
                )

                self.assertNotEqual(result.returncode, 0)
                self.assertNotIn("Traceback", result.stderr)
                for fragment in expected:
                    self.assertIn(fragment, result.stderr)


    def test_passing_legacy_fallback_is_visible_in_stdout(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            content = story_text(
                baseline="unused",
                file_list=f"- `{story_path}`",
            ).replace("baseline_commit: unused\n", "")
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("degraded changed-file discovery", result.stdout)
            self.assertIn("missing baseline; bare diff fallback", result.stdout)
            self.assertIn("the declared baseline was not used", result.stdout)

    def test_malformed_disposition_fails_in_legacy_mode_with_source_line(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            content = story_text(
                baseline=baseline,
                file_list=f"- `{story_path}`",
            )
            disposition_line = len(content.splitlines()) + 4
            content += (
                "\n## Commit Scope Dispositions\n\n"
                "- `1234` | `shared` | short SHA\n"
            )
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(
                f"malformed Commit Scope Dispositions declaration at line {disposition_line}",
                result.stderr,
            )

    def test_duplicate_frontmatter_scalars_fail_closed(self) -> None:
        story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
        for key in ("story_id", "baseline_commit", "title", "status"):
            with self.subTest(key=key), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                content = story_text(
                    baseline=baseline,
                    file_list=f"- `{story_path}`",
                )
                if key == "story_id":
                    original = "story_id: '1.1'\n"
                    duplicate = original + "story_id: '9.7'\n"
                else:
                    if key == "baseline_commit":
                        original = f"baseline_commit: {baseline}\n"
                        duplicate = original + "baseline_commit: HEAD\n"
                    else:
                        original = "---\n"
                        duplicate = (
                            f"---\n{key}: 'first value'\n{key}: 'second value'\n"
                        )
                write(root / story_path, content.replace(original, duplicate))

                result = run(
                    [
                        sys.executable,
                        str(VALIDATOR),
                        "--project-root",
                        str(root),
                        "--story",
                        story_path,
                        "--candidate",
                        "HEAD",
                        "--skip-sentinel",
                    ],
                    root,
                )

                self.assertNotEqual(result.returncode, 0)
                qualifier = "critical " if key in {"story_id", "baseline_commit", "title"} else ""
                self.assertIn(
                    f"duplicate {qualifier}frontmatter key '{key}'",
                    result.stderr,
                )
                self.assertNotIn("Traceback", result.stderr)

    def test_frontmatter_story_id_allows_an_inline_template_comment(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/9-7-validator-fixture.md"
            content = story_text(
                baseline=baseline,
                file_list=f"- `{story_path}`",
                story_id="9.7",
            ).replace(
                "story_id: '9.7'",
                "story_id: '9.7' # canonical epic.story identity",
            )
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--candidate",
                    "HEAD",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("story-id: 9.7", result.stdout)

    def test_unquoted_frontmatter_apostrophe_does_not_hide_a_trailing_comment(self) -> None:
        cases = (
            ("Story 9.7 don't panic # real comment", "Story 9.7 don't panic"),
            ("James' # real comment", "James'"),
            ("'don''t' # real comment", "don't"),
        )
        for raw, expected in cases:
            with self.subTest(raw=raw):
                self.assertEqual(VALIDATOR_MODULE.parse_frontmatter_scalar(raw), expected)

    def test_legacy_story_identity_ignores_frontmatter_comments_and_fenced_h1_examples(self) -> None:
        text = (
            "---\n"
            "# Story 9.8: YAML comment, not an H1\n"
            "status: draft\n"
            "---\n\n"
            "```markdown\n"
            "# Story 9.6: fenced example\n"
            "```\n\n"
            "# Story 9.7: Actual heading\n"
        )

        story_id, failures = VALIDATOR_MODULE.extract_story_id({}, text, "fixture.md")

        self.assertEqual(story_id, "9.7")
        self.assertEqual(failures, [])

    def test_metadata_sections_ignore_frontmatter_and_fenced_heading_examples(self) -> None:
        text = (
            "---\n"
            "story_id: '9.7'\n"
            "example: |\n"
            "  ## File List\n"
            "  - `frontmatter-injected.md`\n"
            "---\n\n"
            "# Story 9.7: Metadata fixture\n\n"
            "## Examples\n\n"
            "```markdown\n"
            "## File List\n"
            "- `fence-injected.md`\n\n"
            "## Commit Scope Dispositions\n"
            f"- `{'1' * 40}` | `shared` | fenced declaration\n"
            "```\n\n"
            "## File List\n\n"
            "- `real.md`\n"
        )

        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "fixture.md"
            write(story, text)
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

        self.assertEqual(metadata.file_list, {"real.md": ""})
        self.assertEqual(metadata.commit_scope_dispositions, {})
        self.assertEqual(metadata.commit_scope_disposition_failures, [])

    def test_real_disposition_after_fenced_example_keeps_exact_source_line(self) -> None:
        malformed = "- `1234` | `shared` | real malformed declaration"
        lines = [
            "---",
            "story_id: '9.7'",
            "---",
            "",
            "# Story 9.7: Metadata fixture",
            "",
            "```markdown",
            "## Commit Scope Dispositions",
            "- `1234` | `shared` | fenced malformed declaration",
            "```",
            "",
            "## Commit Scope Dispositions",
            "",
            malformed,
        ]
        text = "\n".join(lines) + "\n"

        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "fixture.md"
            write(story, text)
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

        self.assertEqual(
            metadata.commit_scope_disposition_failures,
            [
                "malformed Commit Scope Dispositions declaration "
                f"at line {lines.index(malformed) + 1}: {json.dumps(malformed)}"
            ],
        )

    def test_explicit_empty_base_override_is_invalid(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            write(
                root / story_path,
                story_text(baseline=baseline, file_list=f"- `{story_path}`"),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--base",
                    "",
                    "--changed-file",
                    story_path,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("--base requires a non-empty ref", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_extra_file_list_entry_without_documented_exception_fails(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(baseline=baseline, file_list="- `src/not-changed.txt`"),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("src/not-changed.txt", result.stderr)
            self.assertIn("no matching story-owned change", result.stderr)

    def test_file_list_reasons_account_for_unchanged_entries(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            reasons = ("Unrelated maintenance", "Pre-existing dependency", "Documented exception", "Build blocker")
            entries = {f"src/input-{i}.txt": reason for i, reason in enumerate(reasons)}
            baseline = commit_files(root, "fixture inputs", dict.fromkeys(entries, "existing"))
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            file_list = [f"- `{story_path}`"]
            file_list.extend(f"- `{path}` - {reason}" for path, reason in entries.items())
            write(root / story_path, story_text(baseline=baseline, file_list="\n".join(file_list)))

            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root),
                          "--story", story_path, "--skip-sentinel"], root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_documented_unrelated_dirty_file_is_visible_but_not_required_in_file_list(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list=(
                        "- `_bmad-output/implementation-artifacts/1-1-validator-fixture.md`\n"
                        "- `src/owned.txt`"
                    ),
                    tasks="- [x] Update `src/owned.txt` with implementation evidence.",
                )
                + "\n### Documented Unrelated Changes\n\n- `notes/unrelated.md` - pre-existing editor scratch.\n",
            )
            write(root / "src/owned.txt", "owned\n")
            write(root / "notes/unrelated.md", "unrelated\n")

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("unrelated dirty files", result.stdout)
            self.assertIn("notes/unrelated.md", result.stdout)

    def test_top_level_documented_unrelated_bullet_cannot_bypass_file_list_check(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            write(root / "src/tracked.txt", "tracked\n")
            git(root, "add", "src/tracked.txt")
            git(root, "commit", "-m", "add tracked fixture")
            baseline = git(root, "rev-parse", "HEAD").stdout.strip()
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            write(
                root / story_path,
                story_text(baseline=baseline, file_list=f"- `{story_path}`")
                + "\n### Documented Unrelated Workspace State\n\n"
                "- `src` - pre-existing top-level directory.\n",
            )
            write(root / "src/unlisted.txt", "unlisted\n")

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("src/unlisted.txt", result.stderr)
            self.assertIn("missing from story File List", result.stderr)

    def test_classified_directory_cannot_cover_committed_paths(self) -> None:
        """A directory bullet covers uncommitted state only; committed code stays gated.

        Regression guard: prefix coverage in the File List gate once exempted an entire
        committed subtree, so a story could deliver code under a declared directory and
        still pass. Committed paths require an exact classification entry.
        """
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            write(root / "README.md", "seed\n")
            git(root, "add", "README.md")
            git(root, "commit", "-m", "seed fixture")
            baseline = git(root, "rev-parse", "HEAD").stdout.strip()
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            write(
                root / story_path,
                story_text(baseline=baseline, file_list=f"- `{story_path}`")
                + "\n### Documented Unrelated Workspace State\n\n"
                "- `src/feature` - pre-existing unrelated tree.\n",
            )
            write(root / "src/feature/committed.txt", "delivered\n")
            git(root, "add", "-A")
            git(root, "commit", "-m", "fix(1.1): deliver under a classified directory")
            write(root / "src/feature/dirty.txt", "workspace\n")

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--base",
                    baseline,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0, result.stdout)
            self.assertIn("missing from story File List", result.stderr)
            self.assertIn("src/feature/committed.txt", result.stderr)
            # The uncommitted sibling is still covered by the same directory bullet.
            self.assertNotIn("src/feature/dirty.txt", result.stderr)

    def test_checked_task_without_evidence_fails(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - pre-existing documentation exception.",
                    tasks="- [x] Update `src/missing.txt` with implementation evidence.",
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("checked task lacks evidence", result.stderr)
            self.assertIn("src/missing.txt", result.stderr)

    def test_checked_task_under_tasks_and_acceptance_is_extracted_and_validated(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            content = story_text(
                baseline=baseline,
                file_list="- `README.md` - pre-existing documentation exception.",
                tasks="- [x] Update `src/missing.txt` with implementation evidence.",
            ).replace("## Tasks / Subtasks", "## Tasks & Acceptance")
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                content,
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("checked task lacks evidence", result.stderr)
            self.assertIn("missing evidence path: src/missing.txt", result.stderr)

    def test_checked_tasks_in_a_second_recognized_section_are_also_validated(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            content = story_text(
                baseline=baseline,
                file_list="- `README.md` - pre-existing documentation exception.",
                tasks="- [x] Update `README.md` with implementation evidence.",
            )
            content += (
                "\n## Tasks & Acceptance\n\n"
                "- [x] Update `src/second-section-missing.txt` with implementation evidence.\n"
            )
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                content,
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("src/second-section-missing.txt", result.stderr)
            self.assertIn("missing evidence path: src/second-section-missing.txt", result.stderr)

    def test_checked_tasks_under_nested_execution_subsections_are_validated(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            content = story_text(
                baseline=baseline,
                file_list="- `README.md` - pre-existing documentation exception.",
                tasks=(
                    "### Review Findings\n\n"
                    "- [x] [Review][Defer] Update `src/deferred-follow-up.txt` later.\n\n"
                    "### Implementation\n\n"
                    "- [x] Update `src/nested-missing.txt` with implementation evidence."
                ),
            )
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("checked task lacks evidence", result.stderr)
            self.assertIn("missing evidence path: src/nested-missing.txt", result.stderr)
            self.assertNotIn("src/deferred-follow-up.txt", result.stderr)

    def test_task_headings_match_supported_text_at_any_markdown_level(self) -> None:
        for heading in ("## Tasks", "### Tasks / Subtasks", "#### Tasks & Acceptance"):
            with self.subTest(heading=heading):
                tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(
                    f"{heading}\n\n- [x] Update `src/owned.txt`.\n"
                )

                self.assertEqual(tasks, [(3, "Update `src/owned.txt`.")])
                self.assertEqual(failures, [])
                self.assertEqual(notices, [])

    def test_checked_tasks_ignore_frontmatter_and_fenced_examples(self) -> None:
        actual = "- [x] Update `src/actual.txt`."
        lines = [
            "---",
            "example: |",
            "  ## Tasks",
            "  - [x] Update `src/frontmatter-fake.txt`.",
            "---",
            "",
            "```markdown",
            "## Tasks / Subtasks",
            "- [x] Update `src/fenced-fake.txt`.",
            "```",
            "",
            "### Tasks & Acceptance",
            "",
            actual,
        ]

        tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(
            "\n".join(lines) + "\n"
        )

        self.assertEqual(tasks, [(lines.index(actual) + 1, actual.removeprefix("- [x] "))])
        self.assertEqual(failures, [])
        self.assertEqual(notices, [])

    def test_fence_with_info_suffix_inside_block_does_not_close_the_fence(self) -> None:
        for marker in ("```", "~~~"):
            with self.subTest(marker=marker):
                actual = "- [x] Update `src/actual.txt`."
                lines = [
                    f"{marker}markdown",
                    "## Tasks",
                    "- [x] Update `src/fenced-fake.txt`.",
                    f"{marker}not-a-closing-fence",
                    "### Tasks & Acceptance",
                    "- [x] Update `src/still-fenced-fake.txt`.",
                    marker,
                    "",
                    "#### Tasks",
                    actual,
                ]

                tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(
                    "\n".join(lines) + "\n"
                )

                self.assertEqual(
                    tasks,
                    [(lines.index(actual) + 1, actual.removeprefix("- [x] "))],
                )
                self.assertEqual(failures, [])
                self.assertEqual(notices, [])

    def test_suffixed_review_heading_is_excluded_and_stray_checked_item_is_visible(self) -> None:
        text = (
            "## Tasks & Acceptance\n\n"
            "- [x] Update `README.md`.\n\n"
            "### Review Findings -- second pass (2026-08-12)\n\n"
            "- [x] [Review][Patch] Update `src/review-only.txt`.\n\n"
            "## Completion Notes\n\n"
            "- [x] Update `src/stray.txt`.\n"
        )

        tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(text)

        self.assertEqual(tasks, [(3, "Update `README.md`.")])
        self.assertEqual(failures, [])
        self.assertEqual(len(notices), 1)
        self.assertIn("src/stray.txt", notices[0])
        self.assertNotIn("src/review-only.txt", "\n".join(notices))

    def test_stray_checked_item_notice_is_emitted_by_the_cli(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            content = story_text(
                baseline=baseline,
                file_list=f"- `{story_path}`",
                tasks="- [x] Update the story artifact.",
            )
            content += "\n## Completion Checklist\n\n- [x] Confirm reviewer handoff.\n"
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("checked item outside recognized task section", result.stdout)
            self.assertIn("Confirm reviewer handoff", result.stdout)

    def test_checked_review_findings_are_not_treated_as_execution_tasks(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            content = story_text(
                baseline=baseline,
                file_list="- `README.md` - test evidence.",
                tasks="- [x] Update `README.md` with implementation evidence.",
            ).replace(
                "## Dev Agent Record",
                "### Review Findings\n\n"
                "- [x] [Review][Defer] Update `src/deferred-follow-up.txt` later.\n\n"
                "## Dev Agent Record",
            )
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_checked_tasks_without_a_recognized_heading_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            content = story_text(
                baseline=baseline,
                file_list="- `README.md` - test evidence.",
                tasks="- [x] Update `README.md` with implementation evidence.",
            ).replace("## Tasks / Subtasks", "## Execution Plan")
            write(root / story_path, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("checked tasks found but no recognized task heading", result.stderr)

    def test_checked_task_ignores_extension_and_assembly_name_tokens(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fixture tokens", {
                ".cs": "suffix literal",
                "Hexalith.FrontComposer.Cli.Tests": "assembly name",
                "Tracked.cs": "source",
            })
            self.assertEqual(
                VALIDATOR_MODULE.extract_path_mentions(
                    "Parse `.cs` and `Tracked.cs` for `Hexalith.FrontComposer.Cli.Tests`.",
                    root=root,
                ),
                {"Tracked.cs"},
            )
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=(
                        "- [x] Parse production `.cs` files for direct declarations.\n"
                        "- [x] Run the `Hexalith.FrontComposer.Cli.Tests` suite."
                    ),
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

    def test_checked_task_ignores_explicitly_non_evidence_path_mentions(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=(
                        "- [x] Run package validation. Do not require `.nupkg` byte identity.\n"
                        "- [x] Leave planning artifacts, "
                        "`_bmad-output/implementation-artifacts/deferred-work.md`, and review provenance untouched."
                    ),
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

    def test_checked_task_non_evidence_path_does_not_hide_required_evidence(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks="- [x] Update `src/missing.txt`; do not require `.nupkg` byte identity.",
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("src/missing.txt", result.stderr)
            self.assertIn("missing evidence path: src/missing.txt", result.stderr)
            self.assertNotIn("missing evidence path: .nupkg", result.stderr)

    def test_checked_review_patch_ignores_descriptive_path_mentions(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=(
                        "- [x] [Review][Patch] `RuntimeKind` is also discussed at "
                        "`src/reference.cs:42`; `.First()`, `.g.cs`, and `Foo.cs` are examples. "
                        "Fix: keep the classifier strict."
                    ),
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

    def _assert_review_patch_task_is_strict(self, task: str, *expected_paths: str) -> None:
        """A qualified output path in a checked review task must be reconciled regardless
        of the prose around it. Phrasing must never decide enforcement."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=task,
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0, result.stdout + result.stderr)
            for expected in expected_paths:
                self.assertIn(expected, result.stderr)

    def test_checked_review_patch_keeps_action_governed_path_strict(self) -> None:
        self._assert_review_patch_task_is_strict(
            "- [x] [Review][Patch] Fix: update `src/missing.cs` with the strict classifier.",
            "missing evidence path: src/missing.cs",
        )

    def test_checked_review_patch_keeps_past_tense_claim_strict(self) -> None:
        self._assert_review_patch_task_is_strict(
            "- [x] [Review][Patch] Fix: updated `src/missing.cs` with the strict classifier.",
            "missing evidence path: src/missing.cs",
        )

    def test_checked_review_patch_keeps_non_adjacent_object_strict(self) -> None:
        self._assert_review_patch_task_is_strict(
            "- [x] [Review][Patch] Fix: update the file `src/missing.cs` in place.",
            "missing evidence path: src/missing.cs",
        )

    def test_checked_review_patch_keeps_every_path_in_a_list_strict(self) -> None:
        self._assert_review_patch_task_is_strict(
            "- [x] [Review][Patch] Fix: update `src/first.cs` and `src/second.cs` together.",
            "missing evidence path: src/first.cs, src/second.cs",
        )

    def test_checked_review_patch_keeps_qualified_hypothetical_path_strict(self) -> None:
        """Only a bare, tree-absent basename is treated as a scenario placeholder; a
        qualified path that resolves to nothing is still a phantom-fix claim."""
        self._assert_review_patch_task_is_strict(
            "- [x] [Review][Patch] Fix: add `src/Fabricated.cs` for the new seam.",
            "missing evidence path: src/Fabricated.cs",
        )

    def test_checked_review_patch_ignores_directory_and_negated_mentions(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(root / "src/scanned/keep.cs", "// scanned\n")
            subprocess.run(["git", "-C", str(root), "add", "-A"], check=True, capture_output=True)
            subprocess.run(
                ["git", "-C", str(root), "commit", "-m", "add scanned tree"],
                check=True,
                capture_output=True,
            )
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=(
                        "- [x] [Review][Patch] Fix: update the guard to scan `src/scanned` "
                        "recursively. This story did not move `src/scanned/keep.cs`."
                    ),
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

    def test_checked_deferred_review_task_accepts_preexisting_path_classification(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fixture dotfile", {".gitmodules": ""})
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=(
                        "- [x] [Review][Defer] Parse `.gitmodules` section and key names "
                        "case-insensitively - deferred, pre-existing."
                    ),
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

            path = root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            path.write_text(
                path.read_text(encoding="utf-8").replace("[Review][Defer]", "[Review][Patch]"),
                encoding="utf-8",
            )
            metadata = VALIDATOR_MODULE.parse_story_metadata(path)
            failures = VALIDATOR_MODULE.check_checked_tasks(root, path, ["README.md"], metadata)
            self.assertIn("missing evidence path: .gitmodules", "\n".join(failures))


    def test_checked_task_preserve_clause_does_not_hide_action_governed_path(self) -> None:
        # A preserve/unchanged clause must not exempt a path that a positive action verb
        # directly governs ("... update `src/ghost.cs` ..."); that path is real evidence.
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks="- [x] Keep behavior and update `src/ghost.cs` so output stays unchanged.",
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("missing evidence path: src/ghost.cs", result.stderr)

    def test_checked_deferred_review_task_rejects_nonexistent_cited_path(self) -> None:
        # A deferred task is exempt from output-path evidence reconciliation, but it may not
        # self-exempt by citing a fabricated location: a qualified path must actually exist.
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks=(
                        "- [x] [Review][Defer] Update `src/ghost.cs` handling - "
                        "deferred, pre-existing."
                    ),
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("deferred path does not exist: src/ghost.cs", result.stderr)

    def test_dotfile_file_list_entry_reconciles_without_stripping_leading_dot(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list=(
                        "- `_bmad-output/implementation-artifacts/1-1-validator-fixture.md`\n"
                        "- `.agents/skills/example/gate.py`"
                    ),
                    tasks="- [x] Update `.agents/skills/example/gate.py` with the review-promotion gate.",
                ),
            )
            write(root / ".agents/skills/example/gate.py", "gate\n")

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            # The leading dot must survive parsing, so the entry matches the real dotdir change
            # instead of being mis-reported as both missing (.agents/...) and extra (agents/...).
            self.assertNotIn("agents/skills/example/gate.py (reason: no matching", result.stderr)

    def test_submodule_pointer_path_is_not_silently_ignored(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            write(root / story_path, story_text(baseline=baseline, file_list=f"- `{story_path}`"))

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "references/Hexalith.EventStore",
                    "--changed-file",
                    story_path,
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("references/Hexalith.EventStore", result.stderr)
            self.assertIn("missing from story File List", result.stderr)


class CommitScopeEvidenceTests(unittest.TestCase):
    story_path = "_bmad-output/implementation-artifacts/9-7-validator-fixture.md"

    def write_story(
        self,
        root: Path,
        baseline: str,
        paths: list[str],
        *,
        dispositions: str = "",
        unrelated: str = "",
    ) -> None:
        file_list = "\n".join(f"- `{path}`" for path in [self.story_path, *paths])
        content = story_text(
            baseline=baseline,
            file_list=file_list,
            story_id="9.7",
        )
        if dispositions:
            content += f"\n## Commit Scope Dispositions\n\n{dispositions}\n"
        if unrelated:
            content += f"\n### Documented Unrelated Workspace State\n\n{unrelated}\n"
        write(root / self.story_path, content)

    def validate(
        self,
        root: Path,
        candidate: str = "HEAD",
        *,
        json_report: bool = False,
        base: str | None = None,
        changed_files: tuple[str, ...] = (),
        excludes: tuple[str, ...] = (),
    ) -> subprocess.CompletedProcess[str]:
        command = [
            sys.executable,
            str(VALIDATOR),
            "--project-root",
            str(root),
            "--story",
            self.story_path,
            "--candidate",
            candidate,
            "--skip-sentinel",
        ]
        if json_report:
            command.append("--json")
        if base is not None:
            command.extend(("--base", base))
        for path in changed_files:
            command.extend(("--changed-file", path))
        for pattern in excludes:
            command.extend(("--exclude", pattern))
        return run(command, root)

    def test_commit_paths_use_one_process_for_empty_normal_and_merge_diffs(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            main_branch = git(root, "branch", "--show-current").stdout.strip()
            empty_result = git(root, "commit", "--allow-empty", "-m", "docs: empty")
            self.assertEqual(empty_result.returncode, 0, empty_result.stderr)
            empty = git(root, "rev-parse", "HEAD").stdout.strip()
            # A filename can be the SHA of an adjacent record, so matching
            # hashes instead of parsing a status-then-path field is unsafe.
            owned = commit_files(root, "fix(9.7): SHA-shaped path", {empty: "content"})
            git(root, "checkout", "-b", "side")
            side = commit_files(root, "docs: side", {"side.txt": "side"})
            git(root, "checkout", main_branch)
            merge_result = git(root, "merge", "--no-ff", "side", "-m", "Merge side")
            self.assertEqual(merge_result.returncode, 0, merge_result.stderr)
            merge = git(root, "rev-parse", "HEAD").stdout.strip()
            self.write_story(root, baseline, [empty])
            story = root / self.story_path
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

            with mock.patch.object(
                VALIDATOR_MODULE, "run_subprocess", wraps=VALIDATOR_MODULE.run_subprocess,
            ) as process:
                evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                    root, baseline, "HEAD", metadata, story,
                )

            self.assertEqual(failures, [])
            self.assertIsNotNone(evidence)
            self.assertEqual([(row.sha, row.paths) for row in evidence.commits],
                             [(empty, []), (owned, [empty]), (side, ["side.txt"])])
            self.assertEqual([(row.sha, row.paths, row.classification) for row in evidence.merges],
                             [(merge, [], "no-resolution")])
            [diff] = [call for call in process.call_args_list if call.args[0][:2] == ["git", "diff-tree"]]
            self.assertEqual(diff.kwargs["input_bytes"], ("\n".join([empty, owned, side, merge]) + "\n").encode())
            self.assertIn("--stdin", diff.args[0])

    def test_commit_paths_fail_closed_on_invalid_batch_framing(self) -> None:
        first, second = "a" * 40, "b" * 40
        cases = (
            (first.encode(), "lacks a trailing NUL"),
            (first.encode() + b"\0", f"missing commit {second}"),
            (second.encode() + b"\0", "unexpected commit header"),
            (first.encode() + b"\0A\0", "missing path after status"),
            (first.encode() + b"\0R100\0one\0two\0", "unexpected status field"),
        )
        for output, failure in cases:
            with self.subTest(failure=failure), mock.patch.object(
                VALIDATOR_MODULE, "run_git_checked_bytes",
                return_value=subprocess.CompletedProcess([], 0, stdout=output, stderr=b""),
            ):
                with self.assertRaisesRegex(RuntimeError, failure):
                    VALIDATOR_MODULE.collect_commit_paths(REPO_ROOT, [first, second])

    def test_strict_scope_preserves_gitlinks_hidden_by_submodule_ignore(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "checkout"
            source = Path(temp) / "source"
            for repo in (root, source):
                repo.mkdir()
                init_repo(repo)
            path = "references/fixture"
            commands = (
                ("-c", "protocol.file.allow=always", "submodule", "add", str(source), path),
                ("config", "-f", ".gitmodules", f"submodule.{path}.ignore", "all"),
                ("add", ".gitmodules"),
                ("commit", "-m", "docs: baseline with ignored submodule"),
            )
            for args in commands:
                result = git(root, *args)
                self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            baseline = git(root, "rev-parse", "HEAD").stdout.strip()
            checkout = root / path
            git(checkout, "config", "user.email", "test@example.invalid")
            git(checkout, "config", "user.name", "Story Validator Test")
            commit_files(checkout, "docs: first gitlink advance", {"README.md": "first"})
            for args in (("add", "-f", path), ("commit", "-m", "fix(9.7): advance gitlink")):
                result = git(root, *args)
                self.assertEqual(result.returncode, 0, result.stderr)
            commit_files(checkout, "docs: second gitlink advance", {"README.md": "second"})
            self.write_story(root, baseline, [path])

            previous = git(root, "diff-tree", "--root", "--no-commit-id", "--name-only",
                           "-z", "--no-renames", "-r", "--diff-filter=ACMRTD", "HEAD", "--")
            self.assertEqual(previous.returncode, 0, previous.stderr)
            self.assertEqual(previous.stdout, "")
            legacy = VALIDATOR_MODULE.collect_workspace_evidence(root, respect_submodule_ignore=True)
            self.assertEqual(legacy.unstaged, [])

            result = self.validate(root, json_report=True)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            evidence = json.loads(result.stdout)["evidence"]
            [row] = evidence["commits"]
            self.assertEqual(row["paths"], [{"path": path, "label": "owned"}])
            self.assertEqual(evidence["workspace"]["unstaged"], [path])

    def test_commit_path_framing_failure_returns_null_json_evidence(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fix(9.7): add delivery", {"src/owned.txt": "owned"})
            self.write_story(root, baseline, ["src/owned.txt"])
            original = VALIDATOR_MODULE.run_git_checked_bytes

            def malformed_diff(root, args, operation, **kwargs):
                if args[:2] == ["git", "diff-tree"]:
                    return subprocess.CompletedProcess(args, 0, stdout=b"unterminated", stderr=b"")
                return original(root, args, operation, **kwargs)

            with (
                mock.patch.object(VALIDATOR_MODULE, "run_git_checked_bytes", side_effect=malformed_diff),
                mock.patch.object(sys, "argv", [str(VALIDATOR), "--project-root", str(root),
                                                "--story", self.story_path, "--candidate", "HEAD",
                                                "--json", "--skip-sentinel"]),
                mock.patch("builtins.print") as output,
            ):
                self.assertEqual(VALIDATOR_MODULE.main(), 1)

            report = json.loads(output.call_args.args[0])
            self.assertIsNone(report["evidence"])
            self.assertTrue(any("lacks a trailing NUL" in failure for failure in report["failures"]))

    def test_unrelated_notice_is_bounded_only_in_strict_text(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            limit = VALIDATOR_MODULE.COMMIT_SCOPE_TEXT_ROW_LIMIT
            paths = [f"notes/scratch-{i:02}.txt" for i in range(limit + 1)]
            for path in paths:
                write(root / path, "scratch")
            long_reason = "scratch " + ("y" * VALIDATOR_MODULE.COMMIT_SCOPE_TEXT_LINE_LIMIT)
            self.write_story(root, baseline, [], unrelated="\n".join(
                f"- `{path}` - {long_reason if path == paths[0] else 'scratch'}." for path in paths
            ))

            text = self.validate(root)
            raw = self.validate(root, json_report=True)
            legacy = run([sys.executable, str(VALIDATOR), "--project-root", str(root),
                          "--story", self.story_path, "--skip-sentinel"], root)

            self.assertEqual(text.returncode, 0, text.stdout + text.stderr)
            self.assertEqual(raw.returncode, 0, raw.stdout + raw.stderr)
            self.assertEqual(legacy.returncode, 0, legacy.stdout + legacy.stderr)
            notice = text.stdout.split("Commit scope evidence:", 1)[0]
            self.assertNotIn(long_reason, notice)
            self.assertNotIn(paths[-1], text.stdout)
            self.assertIn("(1 path omitted)", notice)
            self.assertIn("(1 oversized detail line omitted)", notice)
            self.assertIn("Rerun with --json", notice)
            report = json.loads(raw.stdout)
            self.assertEqual(sorted(report["evidence"]["documented_unrelated"]), paths)
            self.assertIn(long_reason, report["notices"][0])
            self.assertIn(paths[-1], legacy.stdout)
            self.assertIn(long_reason, legacy.stdout)
            self.assertNotIn("omitted", legacy.stdout)

    def test_text_summarizes_large_ranges_without_changing_json_or_validation(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            limit = VALIDATOR_MODULE.COMMIT_SCOPE_TEXT_ROW_LIMIT
            path_limit = VALIDATOR_MODULE.COMMIT_SCOPE_TEXT_PATH_LIMIT
            subject = "docs: " + ("x" * VALIDATOR_MODULE.COMMIT_SCOPE_TEXT_LINE_LIMIT)
            first_paths = {f"notes/path-{i:02}.txt": "unrelated" for i in range(path_limit + 3)}
            first = commit_files(root, subject, first_paths)
            for i in range(limit):
                empty = git(root, "commit", "--allow-empty", "-m", f"docs: filler {i}")
                self.assertEqual(empty.returncode, 0, empty.stderr)
            last = commit_files(root, "fix(9.7): hidden interleaving", {
                "src/listed.txt": "content",
                "notes/unowned-final.txt": "unlisted",
            })
            self.write_story(root, baseline, ["src/listed.txt"])

            text = self.validate(root)
            raw = self.validate(root, json_report=True)

            self.assertEqual(text.returncode, 1, text.stdout + text.stderr)
            self.assertEqual(raw.returncode, 1, raw.stdout + raw.stderr)
            self.assertNotIn("hidden interleaving", text.stdout)
            self.assertIn(f"interleaved story commit {last}", text.stderr)
            self.assertIn("notes/unowned-final.txt", text.stderr)
            self.assertIn("(2 non-merge commits omitted)", text.stdout)
            self.assertIn("(3 paths omitted)", text.stdout)
            self.assertIn("(1 oversized detail line omitted)", text.stdout)
            self.assertIn(f"{first} | story-id=no-match | disposition=unrelated | (detail line omitted)", text.stdout)
            self.assertIn("Rerun with --json", text.stdout)
            last_previous_path = list(first_paths)[-1]
            self.assertNotIn(last_previous_path, text.stdout)

            result = json.loads(raw.stdout)
            self.assertTrue(any(f"interleaved story commit {last}" in line for line in result["failures"]))
            rows = result["evidence"]["commits"]
            self.assertEqual(len(rows), limit + 2)
            self.assertEqual((rows[0]["sha"], rows[0]["subject"]), (first, subject))
            self.assertEqual([item["path"] for item in rows[0]["paths"]], list(first_paths))
            self.assertEqual(rows[-1]["sha"], last)

    def test_text_bounds_workspace_and_merge_sections_without_bounding_json(self) -> None:
        limit = VALIDATOR_MODULE.COMMIT_SCOPE_TEXT_ROW_LIMIT
        paths = [f"notes/path-{i:02}.txt" for i in range(limit + 1)]
        merges = [
            VALIDATOR_MODULE.CommitEvidence(
                sha=f"{i:040x}", subject=f"merge {i}", classification="no-resolution",
                paths=[], story_id_matches=False, disposition_reason="",
            )
            for i in range(limit + 1)
        ]
        workspace = VALIDATOR_MODULE.WorkspaceEvidence(paths, paths, paths, paths)
        evidence = VALIDATOR_MODULE.CommitScopeEvidence(
            story_id="9.7", baseline="0" * 40, candidate="1" * 40, commits=[], merges=merges,
            workspace=workspace,
        )
        unrelated = dict.fromkeys(paths, "unrelated")

        text = VALIDATOR_MODULE.format_commit_scope_evidence(evidence, {}, unrelated)
        full = VALIDATOR_MODULE.commit_scope_json(evidence, {}, unrelated)

        self.assertIn("(1 merge omitted)", text)
        self.assertEqual(text.count("(1 path omitted)"), 4)
        self.assertIn("(1 declaration omitted)", text)
        self.assertNotIn(paths[-1], text)
        self.assertTrue(all(paths == value for value in full["workspace"].values()))
        self.assertEqual(len(full["merges"]), limit + 1)
        self.assertEqual(full["documented_unrelated"], unrelated)

    def test_combined_output_prints_evidence_before_failures(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, ["src/unchanged.txt"])

            result = subprocess.run(
                [sys.executable, "-E", str(VALIDATOR), "--project-root", str(root),
                 "--story", self.story_path, "--candidate", "HEAD", "--skip-sentinel"],
                cwd=root, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
            )

            self.assertEqual(result.returncode, 1, result.stdout)
            self.assertIn("Commit scope evidence:", result.stdout)
            self.assertIn("File List entries with no matching", result.stdout)
            self.assertLess(result.stdout.index("Commit scope evidence:"),
                            result.stdout.index("File List entries with no matching"))

    def test_matching_story_commit_reports_full_sha_match_and_owned_paths(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix(9.7): add owned evidence", {"src/owned.txt": "owned\n"})
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"candidate: {candidate}", result.stdout)
            self.assertIn(f"{candidate} | story-id=match | disposition=owned", result.stdout)
            self.assertIn("owned | src/owned.txt", result.stdout)

    def test_dot_and_hyphen_story_ids_match_but_larger_story_id_does_not(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            dotted = commit_files(root, "fix(9.7): add dotted evidence", {"src/dotted.txt": "dotted\n"})
            hyphenated = commit_files(root, "test: cover story 9-7 evidence", {"src/hyphen.txt": "hyphen\n"})
            self.write_story(root, baseline, ["src/dotted.txt", "src/hyphen.txt"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{dotted} | story-id=match", result.stdout)
            self.assertIn(f"{hyphenated} | story-id=match", result.stdout)

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix(19.7): wrong story", {"src/owned.txt": "owned\n"})
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(f"{candidate} | story-id=no-match | disposition=unmapped", result.stdout)
            self.assertIn("listed-unowned | src/owned.txt", result.stdout)
            self.assertIn("unmapped story delivery commit", result.stderr)

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            padded = commit_files(root, "fix(9.70): wrong story", {"notes/padded.txt": "padded\n"})
            segmented = commit_files(root, "fix(9.7.1): wrong story", {"notes/segmented.txt": "segment\n"})
            prefixed = commit_files(root, "fix(x9.7): embedded story", {"notes/prefixed.txt": "prefix\n"})
            suffixed = commit_files(root, "fix(9.7x): embedded story", {"notes/suffixed.txt": "suffix\n"})
            versioned = commit_files(root, "build: release version 4.9.7", {"notes/versioned.txt": "version\n"})
            owned = commit_files(root, "fix(9.7): owned story", {"src/owned.txt": "owned\n"})
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            for sha in (padded, segmented, prefixed, suffixed, versioned):
                self.assertIn(f"{sha} | story-id=no-match | disposition=unrelated", result.stdout)
            self.assertIn(f"{owned} | story-id=match | disposition=owned", result.stdout)

    def test_missing_story_id_commit_touching_listed_path_fails(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix: omit story id", {"src/owned.txt": "owned\n"})
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(f"{candidate} | story-id=no-match | disposition=unmapped", result.stdout)
            self.assertIn("src/owned.txt", result.stderr)

    def test_story_id_falls_back_to_legacy_story_filename(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix(9.7): add legacy evidence", {"src/owned.txt": "owned\n"})
            content = story_text(
                baseline=baseline,
                file_list=f"- `{self.story_path}`\n- `src/owned.txt`",
                story_id="9.7",
            ).replace("story_id: '9.7'\n", "").replace(
                "# Story 9.7: Validator fixture",
                "# Validator fixture",
            )
            write(root / self.story_path, content)

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{candidate} | story-id=match | disposition=owned", result.stdout)

    def test_in_range_shared_and_process_dispositions_exclude_commits_from_ownership(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            shared = commit_files(root, "build: shared fixture", {"src/shared.txt": "shared\n"})
            process = commit_files(root, "docs: process fixture", {"src/process.txt": "process\n"})
            owned = commit_files(root, "fix(9.7): own delivery", {"src/owned.txt": "owned\n"})
            self.write_story(
                root,
                baseline,
                ["src/owned.txt"],
                dispositions=(
                    f"- `{shared}` | `shared` | shared infrastructure update\n"
                    f"- `{process}` | `process` | review transition"
                ),
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{shared} | story-id=no-match | disposition=shared", result.stdout)
            self.assertIn(f"{process} | story-id=no-match | disposition=process", result.stdout)
            shared_row = f"    - {shared} |"
            process_row = f"    - {process} |"
            owned_row = f"    - {owned} |"
            shared_report = result.stdout[
                result.stdout.index(shared_row) : result.stdout.index(process_row)
            ]
            process_report = result.stdout[
                result.stdout.index(process_row) : result.stdout.index(owned_row)
            ]
            owned_report = result.stdout[result.stdout.index(owned_row) :]
            self.assertIn("      - unowned | src/shared.txt", shared_report)
            self.assertIn("      - unowned | src/process.txt", process_report)
            self.assertIn("      - owned | src/owned.txt", owned_report)

    def test_malformed_stale_or_empty_dispositions_fail_closed(self) -> None:
        declarations = (
            ("- `1234` | `shared` | short SHA", "malformed Commit Scope Dispositions declaration"),
            ("- `1234` | `bootstrap-owned` | short SHA", "malformed Commit Scope Dispositions declaration"),
            (
                f"- `{'0' * 40}` | `shared` | stale SHA",
                "stale Commit Scope Dispositions declaration",
            ),
            (f"- `{'1' * 40}` | `other` | invalid kind", "malformed Commit Scope Dispositions declaration"),
            (f"- `{'2' * 40}` | `process` |", "malformed Commit Scope Dispositions declaration"),
            (f"- `{'3' * 40}` | `bootstrap-owned` |", "malformed Commit Scope Dispositions declaration"),
        )
        for declaration, expected_failure in declarations:
            with self.subTest(declaration=declaration), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                commit_files(root, "fix(9.7): owned fixture", {"src/owned.txt": "owned\n"})
                self.write_story(root, baseline, ["src/owned.txt"], dispositions=declaration)

                result = self.validate(root)

                self.assertNotEqual(result.returncode, 0)
                self.assertIn(expected_failure, result.stderr)

    def test_disposition_section_allows_explanatory_prose_around_declarations(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            shared = commit_files(root, "build: shared fixture", {"src/shared.txt": "shared\n"})
            commit_files(root, "fix(9.7): own delivery", {"src/owned.txt": "owned\n"})
            self.write_story(
                root,
                baseline,
                ["src/owned.txt"],
                dispositions=(
                    "These declarations keep non-owning commits visible in the report.\n\n"
                    f"- `{shared}` | `shared` | shared infrastructure update\n\n"
                    "The reason remains reviewable prose rather than parser input."
                ),
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{shared} | story-id=no-match | disposition=shared", result.stdout)

    def test_duplicate_or_conflicting_dispositions_fail_closed(self) -> None:
        for second_kind in ("shared", "process"):
            with self.subTest(second_kind=second_kind), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                disposed = commit_files(root, "build: disposed fixture", {"src/owned.txt": "first\n"})
                commit_files(root, "fix(9.7): own fixture", {"src/owned.txt": "owned\n"})
                self.write_story(
                    root,
                    baseline,
                    ["src/owned.txt"],
                    dispositions=(
                        f"- `{disposed}` | `shared` | first declaration\n"
                        f"- `{disposed}` | `{second_kind}` | duplicate declaration"
                    ),
                )

                result = self.validate(root)

                self.assertNotEqual(result.returncode, 0)
                self.assertIn("duplicate Commit Scope Dispositions declaration", result.stderr)

    def test_matching_commit_with_unowned_path_is_interleaved_even_when_path_is_unrelated(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(
                root,
                "fix(9.7): interleave delivery",
                {"src/owned.txt": "owned\n", "notes/unrelated.txt": "unrelated\n"},
            )
            self.write_story(
                root,
                baseline,
                ["src/owned.txt"],
                unrelated="- `notes/unrelated.txt` - pre-existing unrelated work.",
            )

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(f"{candidate} | story-id=match | disposition=interleaved", result.stdout)
            self.assertIn("unowned | notes/unrelated.txt", result.stdout)
            self.assertIn("interleaved story commit", result.stderr)

    def test_shared_disposition_cannot_suppress_an_interleaved_story_commit(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(
                root,
                "fix(9.7): interleave disposed delivery",
                {"src/owned.txt": "owned\n", "notes/unowned.txt": "unowned\n"},
            )
            self.write_story(
                root,
                baseline,
                ["src/owned.txt"],
                dispositions=f"- `{candidate}` | `shared` | must not mask interleaving",
            )

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(
                f"{candidate} | story-id=match | disposition=interleaved",
                result.stdout,
            )
            self.assertNotIn(
                f"{candidate} | story-id=match | disposition=shared",
                result.stdout,
            )
            self.assertIn("interleaved story commit", result.stderr)

    def test_shared_or_process_disposition_cannot_downgrade_an_owned_story_commit(self) -> None:
        for kind in ("shared", "process"):
            with self.subTest(kind=kind), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                candidate = commit_files(
                    root,
                    "fix(9.7): keep matching delivery owned",
                    {"src/owned.txt": "owned\n"},
                )
                self.write_story(
                    root,
                    baseline,
                    ["src/owned.txt"],
                    dispositions=f"- `{candidate}` | `{kind}` | must not downgrade ownership",
                )

                result = self.validate(root)

                self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
                self.assertIn(
                    f"{candidate} | story-id=match | disposition=owned",
                    result.stdout,
                )
                self.assertNotIn(f"disposition={kind}", result.stdout)
                self.assertIn("owned | src/owned.txt", result.stdout)

    def test_commit_subject_terminal_controls_are_escaped_in_report(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            subject = "docs: unsafe | line\u2028paragraph\u2029\x1b[2J subject"
            candidate = commit_files(
                root,
                subject,
                {"notes/subject.txt": "subject\n"},
            )
            self.write_story(root, baseline, [])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(
                f"{candidate} | story-id=no-match | disposition=unrelated | "
                f"{json.dumps(subject, ensure_ascii=True)}",
                result.stdout,
            )
            for raw in ("\x1b", "\u2028", "\u2029"):
                self.assertNotIn(raw, result.stdout)

    def test_disposition_reason_terminal_controls_are_escaped_in_report(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(
                root,
                "build: shared fixture",
                {"src/shared.txt": "shared\n"},
            )
            commit_files(
                root,
                "fix(9.7): own delivery",
                {"src/owned.txt": "owned\n"},
            )
            reason = "unsafe | line\u2028paragraph\u2029\x1b[31m disposition reason"
            self.write_story(
                root,
                baseline,
                ["src/owned.txt"],
                dispositions=f"- `{candidate}` | `shared` | {reason}",
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(
                f"disposition=shared | reason={json.dumps(reason, ensure_ascii=True)}",
                result.stdout,
            )
            for raw in ("\x1b", "\u2028", "\u2029"):
                self.assertNotIn(raw, result.stdout)

    def test_git_path_line_controls_are_escaped_in_report(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            unsafe_path = "notes/safe\u2028line\u2029paragraph\n    - owned | spoofed.txt"
            commit_files(
                root,
                "docs: add unusual path",
                {unsafe_path: "path\n"},
            )
            self.write_story(root, baseline, [])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(
                f"unowned | {json.dumps(unsafe_path, ensure_ascii=True)}",
                result.stdout,
            )
            for raw in ("\u2028", "\u2029", "\n    - owned | spoofed.txt"):
                self.assertNotIn(raw, result.stdout)

    def test_overlapping_classifications_name_the_closest_reason_in_both_reports(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(
                root, baseline, [],
                unrelated="- `notes/local` - editor files\n- `notes/local/cache` - cached output",
            )
            path = "notes/local/cache/index.txt"
            write(root / path, "cache")

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            rows = result.stdout.splitlines()
            self.assertIn(f"  - {path}: cached output", rows)
            self.assertIn(f"      - {path} | documented-unrelated=cached output", rows)

    def test_documented_unrelated_reasons_are_escaped_at_every_report_boundary(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            reason = "unsafe | line\u2028paragraph\u2029\x1b[31m documented reason"
            self.write_story(
                root,
                baseline,
                [],
                unrelated=f"- `notes/unrelated.txt` - {reason}",
            )
            write(root / "notes/unrelated.txt", "unrelated\n")

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            for raw in ("\x1b", "\u2028", "\u2029"):
                self.assertNotIn(raw, result.stdout)
            self.assertGreaterEqual(
                result.stdout.count(json.dumps(reason, ensure_ascii=True)),
                2,
            )

    def test_file_list_failure_paths_are_escaped(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story_path = "stories/unsafe\u2028name.md"
            story = root / story_path
            write(story, "# Fixture\n")
            unsafe_path = "notes/unsafe\x1b[2J.txt"
            unsafe_listed = "src/listed\u2029name.txt"

            failures = VALIDATOR_MODULE.check_file_list(
                root,
                story,
                VALIDATOR_MODULE.ChangedFiles([unsafe_path], "fixture", ""),
                {unsafe_listed: ""},
                {},
            )

            rendered = "\n".join(failures)
            self.assertNotIn("\x1b", rendered)
            self.assertNotIn("\u2028", rendered)
            self.assertNotIn("\u2029", rendered)
            self.assertIn(json.dumps(story_path, ensure_ascii=True), rendered)
            self.assertIn('"notes/unsafe\\u001b[2J.txt"', rendered)
            self.assertIn(json.dumps(unsafe_listed, ensure_ascii=True), rendered)

            absent = VALIDATOR_MODULE.check_file_list(
                root, story, VALIDATOR_MODULE.ChangedFiles([unsafe_path], "fixture", ""), {}, {},
            )
            self.assertEqual(len(absent), 1)
            self.assertIn(json.dumps(story_path, ensure_ascii=True), absent[0])
            self.assertNotIn("notes/unsafe", absent[0])
            self.assertNotIn("\u2028", absent[0])

    def test_c1_bidi_and_zero_width_controls_are_ascii_escaped(self) -> None:
        for value, escaped in (
            ("unsafe\x85value", "\\u0085"),
            ("unsafe\u202evalue", "\\u202e"),
            ("unsafe\u200bvalue", "\\u200b"),
        ):
            with self.subTest(value=value):
                rendered = VALIDATOR_MODULE.format_git_path(value)

                self.assertIn(escaped, rendered)
                self.assertNotIn(value, rendered)

    def test_report_delimiters_are_json_quoted_on_every_value_surface(self) -> None:
        for delimiter in ("|", "\u2028", "\u2029"):
            with self.subTest(delimiter=ascii(delimiter)):
                subject = f"subject{delimiter}value"
                disposition_reason = f"disposition{delimiter}reason"
                git_path = f"src/path{delimiter}value.txt"
                workspace_path = f"notes/workspace{delimiter}value.txt"
                documented_reason = f"documented{delimiter}reason"
                evidence = VALIDATOR_MODULE.CommitScopeEvidence(
                    story_id="9.7",
                    baseline="0" * 40,
                    candidate="1" * 40,
                    commits=[
                        VALIDATOR_MODULE.CommitEvidence(
                            sha="1" * 40,
                            subject=subject,
                            paths=[git_path],
                            story_id_matches=False,
                            classification="shared",
                            disposition_reason=disposition_reason,
                        )
                    ],
                    merges=[],
                    workspace=VALIDATOR_MODULE.WorkspaceEvidence(
                        [], [], [workspace_path], []
                    ),
                )

                report = VALIDATOR_MODULE.format_commit_scope_evidence(
                    evidence,
                    {git_path: ""},
                    {workspace_path: documented_reason},
                )

                for value in (
                    subject,
                    disposition_reason,
                    git_path,
                    workspace_path,
                    documented_reason,
                ):
                    self.assertIn(json.dumps(value, ensure_ascii=True), report)
                if delimiter != "|":
                    self.assertNotIn(delimiter, report)

        self.assertEqual(
            VALIDATOR_MODULE.format_report_value("ordinary report value"),
            "ordinary report value",
        )
        self.assertEqual(
            VALIDATOR_MODULE.format_git_path("src/ordinary-path.txt"),
            "src/ordinary-path.txt",
        )

    def test_unrelated_commit_is_reported_without_becoming_file_list_ownership(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            owned = commit_files(root, "fix(9.7): add owned evidence", {"src/owned.txt": "owned\n"})
            unrelated = commit_files(root, "docs: update another story", {"notes/other.txt": "other\n"})
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{owned} | story-id=match | disposition=owned", result.stdout)
            self.assertIn(f"{unrelated} | story-id=no-match | disposition=unrelated", result.stdout)
            self.assertIn("unowned | notes/other.txt", result.stdout)
            self.assertNotIn("notes/other.txt", result.stderr)

    def test_merge_is_listed_separately_from_non_merge_commits(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            main_branch = git(root, "branch", "--show-current").stdout.strip()
            owned = commit_files(root, "fix(9.7): add owned evidence", {"src/owned.txt": "owned\n"})
            git(root, "checkout", "-b", "side")
            unrelated = commit_files(root, "docs: add unrelated note", {"notes/side.txt": "side\n"})
            git(root, "checkout", main_branch)
            merge_result = git(root, "merge", "--no-ff", "side", "-m", "Merge side fixture")
            self.assertEqual(merge_result.returncode, 0, merge_result.stdout + merge_result.stderr)
            merge_sha = git(root, "rev-parse", "HEAD").stdout.strip()
            self.write_story(
                root,
                baseline,
                ["src/owned.txt"],
                unrelated="- `notes/side.txt` - unrelated branch fixture.",
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{owned} | story-id=match | disposition=owned", result.stdout)
            self.assertIn(f"{unrelated} | story-id=no-match | disposition=unrelated", result.stdout)
            self.assertIn(f"    - {merge_sha} | Merge side fixture", result.stdout)

    def test_merge_resolutions_use_commit_classification_in_text_and_json(self) -> None:
        cases = [
            ("fix(9.7): resolve", "", True, "owned", "owned", 0),
            ("fix(9.7): resolve", "shared", False, "interleaved", "unowned", 1),
            ("Merge side", "", True, "unmapped", "listed-unowned", 1),
            ("Merge side", "shared", True, "unmapped", "listed-unowned", 1),
            ("Merge side", "process", True, "unmapped", "listed-unowned", 1),
            ("Merge side", "shared", False, "shared", "unowned", 0),
            ("Merge side", "process", False, "process", "unowned", 0),
        ]
        for subject, declaration, listed, classification, label, status in cases:
            with self.subTest(subject=subject, declaration=declaration, listed=listed), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                main_branch = git(root, "branch", "--show-current").stdout.strip()
                git(root, "checkout", "-b", "side")
                side = commit_files(root, "docs: side", {"side.txt": "side"})
                git(root, "checkout", main_branch)
                merge = git(root, "merge", "--no-commit", "--no-ff", "side")
                self.assertEqual(merge.returncode, 0, merge.stderr)
                resolved = "merge result.txt"
                sha = commit_files(root, subject, {resolved: "resolution", "docs/_site/cache": "generated"})
                reason = "separate work"
                self.write_story(
                    root, baseline, [resolved] if listed else [],
                    dispositions=f"- `{sha}` | `{declaration}` | {reason}" if declaration else "",
                )

                result = self.validate(root, json_report=True)
                self.assertEqual(result.returncode, status, result.stdout + result.stderr)
                self.assertEqual(result.stderr, "")
                report = json.loads(result.stdout)
                self.assertEqual(bool(report["failures"]), bool(status))
                evidence = report["evidence"]
                self.assertEqual((evidence["baseline"], evidence["candidate"]), (baseline, sha))
                self.assertEqual([commit["sha"] for commit in evidence["commits"]], [side])
                [row] = evidence["merges"]
                self.assertEqual((row["sha"], row["classification"]), (sha, classification))
                self.assertEqual(row["paths"], [
                    {"path": "docs/_site/cache", "label": "excluded"},
                    {"path": resolved, "label": label},
                ])
                if classification == "interleaved":
                    self.assertEqual(row["ignored_declaration"], declaration)
                if classification in {"shared", "process"}:
                    self.assertEqual(row["disposition_reason"], reason)
                text = self.validate(root)
                self.assertEqual(text.returncode, status, text.stderr)
                merge_section = text.stdout.split("  merges:", 1)[1].split("  workspace:", 1)[0]
                self.assertIn(f"disposition={classification}", merge_section)
                self.assertIn(f"{label} | {resolved}", merge_section)
                self.assertNotIn("side.txt", merge_section)
                if classification == "interleaved":
                    self.assertIn(f"ignored-declaration={declaration}", merge_section)
                if declaration and listed and classification == "unmapped":
                    self.assertIn(f"unauthorized {declaration} disposition", text.stderr)

    def test_conflict_resolution_paths_must_differ_from_every_parent(self) -> None:
        for resolution, expected in (("third", ["README.md"]), ("main", []), ("side", [])):
            with self.subTest(resolution=resolution), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                main = git(root, "branch", "--show-current").stdout.strip()
                git(root, "checkout", "-b", "side")
                commit_files(root, "fix(9.7): side", {"README.md": "side"})
                git(root, "checkout", main)
                commit_files(root, "fix(9.7): main", {"README.md": "main"})
                conflict = git(root, "merge", "side")
                self.assertNotEqual(conflict.returncode, 0)
                commit_files(root, "fix(9.7): resolve", {"README.md": resolution})
                self.write_story(root, baseline, ["README.md"])

                result = self.validate(root, json_report=True)
                self.assertEqual(result.returncode, 0, result.stdout)
                [row] = json.loads(result.stdout)["evidence"]["merges"]
                self.assertEqual([p["path"] for p in row["paths"]], expected)
                self.assertEqual(row["classification"], "owned" if expected else "no-resolution")

    @unittest.skipUnless(os.name == "posix", "Git filename bytes require a POSIX filesystem")
    def test_json_round_trips_distinct_filename_bytes_and_reserved_prefix(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            names = [b"file-\xe9", b"file-\xea", b"git-bytes:00"]
            commit_files(root, "docs: fixture", {os.fsdecode(n): "content" for n in names})
            write(root / os.fsdecode(b"workspace-\xff"), "scratch")
            self.write_story(root, baseline, [])
            result = self.validate(root, json_report=True)
            report = json.loads(result.stdout)
            [commit] = report["evidence"]["commits"]
            self.assertEqual([row["path"] for row in commit["paths"]],
                             ["git-bytes:" + n.hex() for n in names])
            self.assertIn("git-bytes:" + b"workspace-\xff".hex(), report["evidence"]["workspace"]["untracked"])
            # Every decoded JSON string is valid Unicode, including diagnostics.
            json.dumps(report, ensure_ascii=False).encode("utf-8")

    def test_json_workspace_reasons_are_stable_between_processes(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            names = ["zeta.txt", "beta.txt", "alpha.txt"]
            for name in names:
                write(root / name, "scratch")
            self.write_story(root, baseline, [], unrelated="\n".join(f"- `{name}` - scratch." for name in names))
            with mock.patch.dict(os.environ, PYTHONHASHSEED="101"):
                first = self.validate(root, json_report=True)
            with mock.patch.dict(os.environ, PYTHONHASHSEED="202"):
                second = self.validate(root, json_report=True)
            self.assertEqual(first.returncode, 0, first.stdout)
            self.assertEqual(first.stdout, second.stdout)
            self.assertEqual(list(json.loads(first.stdout)["evidence"]["documented_unrelated"]), sorted(names))

    def test_json_reports_paths_outside_the_project_as_validation_failures(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root), "--json",
                          "--story", "../outside.md", "--candidate", "HEAD", "--skip-sentinel"], root)
            self.assertEqual(result.returncode, 1)
            self.assertEqual(result.stderr, "")
            self.assertEqual(json.loads(result.stdout), {
                "evidence": None, "notices": [], "failures": ["Path escapes project root: ../outside.md"]
            })

    def test_pathless_merge_rejects_non_owning_declarations(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            main_branch = git(root, "branch", "--show-current").stdout.strip()
            git(root, "checkout", "-b", "side")
            commit_files(root, "docs: side", {"side.txt": "side"})
            git(root, "checkout", main_branch)
            merge = git(root, "merge", "--no-ff", "side", "-m", "Merge side")
            self.assertEqual(merge.returncode, 0, merge.stderr)
            sha = git(root, "rev-parse", "HEAD").stdout.strip()
            for kind in ("shared", "process"):
                with self.subTest(kind=kind):
                    self.write_story(root, baseline, [], dispositions=f"- `{sha}` | `{kind}` | fixture")
                    result = self.validate(root, json_report=True)
                    self.assertEqual(result.returncode, 1)
                    report = json.loads(result.stdout)
                    self.assertIn(f"{kind} declaration for merge {sha} has no resolution paths", report["failures"])
                    [row] = report["evidence"]["merges"]
                    self.assertEqual((row["classification"], row["ignored_declaration"], row["paths"]),
                                     ("no-resolution", kind, []))

    def test_json_includes_diagnostics_when_evidence_cannot_be_collected(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, [])
            for ref in ("missing-ref", ""):
                with self.subTest(ref=ref):
                    result = self.validate(root, candidate=ref, json_report=True)
                    self.assertEqual(result.returncode, 1)
                    report = json.loads(result.stdout)
                    self.assertIsNone(report["evidence"])
                    self.assertTrue(report["failures"])
                    self.assertEqual(result.stderr, "")

    def test_ref_resolution_checks_git_before_interpreting_a_ref(self) -> None:
        sha = "a" * 40
        for version in ("2.29.3.windows.1", "2.30.0"):
            with self.subTest(version=version), tempfile.TemporaryDirectory() as temp, mock.patch.object(
                VALIDATOR_MODULE, "run_subprocess",
                side_effect=[
                    subprocess.CompletedProcess([], 0, f"git version {version}", ""),
                    subprocess.CompletedProcess([], 0, sha, ""),
                ],
            ) as execute:
                if version.startswith("2.29"):
                    with self.assertRaisesRegex(RuntimeError, "Git 2.30 or newer"):
                        VALIDATOR_MODULE.canonical_commit(Path(temp), "HEAD", "candidate")
                    execute.assert_called_once_with(["git", "--version"], Path(temp))
                else:
                    self.assertEqual(VALIDATOR_MODULE.canonical_commit(Path(temp), "HEAD", "candidate"), sha)

    def test_bootstrap_owned_disposition_on_a_merge_fails_closed_end_to_end(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            main_branch = git(root, "branch", "--show-current").stdout.strip()
            git(root, "checkout", "-b", "side")
            commit_files(root, "docs: add side note", {"notes/side.txt": "side\n"})
            git(root, "checkout", main_branch)
            merge_result = git(
                root,
                "merge",
                "--no-ff",
                "side",
                "-m",
                "Merge bootstrap fixture",
            )
            self.assertEqual(
                merge_result.returncode,
                0,
                merge_result.stdout + merge_result.stderr,
            )
            merge_sha = git(root, "rev-parse", "HEAD").stdout.strip()
            self.write_story(
                root,
                baseline,
                [],
                dispositions=f"- `{merge_sha}` | `bootstrap-owned` | invalid merge fixture",
            )

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(
                f"invalid bootstrap-owned disposition for {merge_sha}",
                result.stderr,
            )
            self.assertIn("must be a non-merge whose sole parent is", result.stderr)
            self.assertNotIn("must touch both guard paths", result.stderr)
            self.assertNotIn("commit/File List intersection", result.stderr)
            self.assertIn(f"    - {merge_sha} | Merge bootstrap fixture", result.stdout)

    def test_invalid_candidate_and_non_ancestral_range_fail(self) -> None:
        with self.subTest(case="invalid-candidate"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, [])

            result = self.validate(root, "missing-candidate")

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("git failure while resolving candidate", result.stderr)

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            initial = init_repo(root)
            newer = commit_files(root, "fix(9.7): newer baseline", {"src/newer.txt": "newer\n"})
            self.write_story(root, newer, [])

            result = self.validate(root, initial)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("to be an ancestor of candidate", result.stderr)

    def test_candidate_mode_rejects_empty_ref_and_changed_file_override(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, [])

            empty = self.validate(root, "")
            overridden = self.validate(root, changed_files=("README.md",))

            self.assertNotEqual(empty.returncode, 0)
            self.assertIn("--candidate requires a non-empty ref", empty.stderr)
            self.assertNotIn("Traceback", empty.stderr)
            self.assertNotEqual(overridden.returncode, 0)
            self.assertIn("--changed-file cannot be combined with --candidate", overridden.stderr)

    def test_candidate_ref_is_trimmed_before_git_resolution(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, [])

            result = self.validate(root, "  HEAD  ")

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"candidate: {baseline}", result.stdout)

    def test_candidate_mode_excludes_default_and_explicit_workspace_scratch(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, [])
            write(root / "_bmad-output/story-automator/default-scratch.md", "scratch\n")
            write(root / "notes/explicit-scratch.txt", "scratch\n")

            result = self.validate(root, excludes=("notes/**",))

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("_bmad-output/story-automator/default-scratch.md", result.stdout)
            self.assertIn("notes/explicit-scratch.txt", result.stdout)
            self.assertNotIn("missing from story File List", result.stderr)

    def test_candidate_mode_requires_a_story_argument(self) -> None:
        with self.subTest(case="non-ancestral-range"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--candidate",
                    "HEAD",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("--candidate requires --story", result.stderr)

    def test_candidate_mode_rejects_missing_and_no_vcs_baselines_before_git(self) -> None:
        cases = (
            ("", "requires a non-empty baseline_commit or --base ref"),
            ("NO_VCS", "cannot use baseline NO_VCS"),
        )
        for baseline_value, expected_failure in cases:
            with self.subTest(baseline=baseline_value), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                committed_baseline = init_repo(root)
                content = story_text(
                    baseline=baseline_value or committed_baseline,
                    file_list=f"- `{self.story_path}`",
                    story_id="9.7",
                )
                if not baseline_value:
                    content = content.replace(
                        f"baseline_commit: {committed_baseline}\n",
                        "",
                    )
                write(root / self.story_path, content)

                result = self.validate(root)

                self.assertNotEqual(result.returncode, 0)
                self.assertIn(expected_failure, result.stderr)
                self.assertNotIn("git failure while resolving baseline", result.stderr)
                self.assertNotIn("Traceback", result.stderr)

    def test_candidate_mode_base_override_replaces_frontmatter_baseline(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            initial = init_repo(root)
            overridden_base = commit_files(root, "docs: before story", {"notes/before.txt": "before\n"})
            owned = commit_files(root, "fix(9.7): owned change", {"src/owned.txt": "owned\n"})
            self.write_story(root, initial, ["src/owned.txt"])

            result = self.validate(root, base=overridden_base)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"baseline: {overridden_base}", result.stdout)
            self.assertIn(f"{owned} | story-id=match | disposition=owned", result.stdout)
            self.assertNotIn("docs: before story", result.stdout)

    def test_moving_refs_report_the_original_range(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix(9.7): add input", {"input.txt": "input"})
            self.write_story(root, baseline, ["input.txt"])
            story = root / self.story_path
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            snapshot = VALIDATOR_MODULE.collect_workspace_evidence(root)
            original = {"baseline": baseline, "candidate": candidate}
            moved = {"baseline": candidate, "candidate": baseline}

            def set_ref(name: str, sha: str) -> None:
                result = git(root, "update-ref", f"refs/heads/fixture-{name}", sha)
                self.assertEqual(result.returncode, 0, result.stderr)

            def snapshots_while_refs_move(moving):
                yield snapshot
                for name in moving:
                    set_ref(name, moved[name])
                yield snapshot

            for moving in (("baseline",), ("candidate",), ("baseline", "candidate")):
                with self.subTest(moving=moving):
                    for name, sha in original.items():
                        set_ref(name, sha)
                    with mock.patch.object(
                        VALIDATOR_MODULE, "collect_workspace_evidence",
                        side_effect=snapshots_while_refs_move(moving),
                    ):
                        evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                            root, "fixture-baseline", "fixture-candidate", metadata, story,
                        )

                    self.assertIsNotNone(evidence)
                    self.assertEqual((evidence.baseline, evidence.candidate), (baseline, candidate))
                    self.assertCountEqual(failures, [
                        f"{name} ref moved during validation: {original[name]} -> {moved[name]}"
                        for name in moving
                    ])

    def test_deleted_refs_during_validation_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix(9.7): add input", {"input.txt": "input"})
            self.write_story(root, baseline, ["input.txt"])
            story = root / self.story_path
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            snapshot = VALIDATOR_MODULE.collect_workspace_evidence(root)
            original = {"baseline": baseline, "candidate": candidate}

            def set_ref(name: str, sha: str) -> None:
                result = git(root, "update-ref", f"refs/heads/fixture-{name}", sha)
                self.assertEqual(result.returncode, 0, result.stderr)

            def delete_ref(name: str) -> None:
                result = git(root, "update-ref", "-d", f"refs/heads/fixture-{name}")
                self.assertEqual(result.returncode, 0, result.stderr)

            def snapshots_while_refs_disappear(deleting):
                yield snapshot
                for name in deleting:
                    delete_ref(name)
                yield snapshot

            for deleting in (("baseline",), ("candidate",), ("baseline", "candidate")):
                with self.subTest(deleting=deleting):
                    for name, sha in original.items():
                        set_ref(name, sha)
                    with mock.patch.object(
                        VALIDATOR_MODULE, "collect_workspace_evidence",
                        side_effect=snapshots_while_refs_disappear(deleting),
                    ):
                        evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                            root, "fixture-baseline", "fixture-candidate", metadata, story,
                        )

                    self.assertIsNotNone(evidence)
                    self.assertEqual((evidence.baseline, evidence.candidate), (baseline, candidate))
                    self.assertEqual(len(failures), len(deleting), failures)
                    for name in deleting:
                        expected_prefix = (
                            f"git failure while resolving {name} after evidence collection "
                            f"ref 'fixture-{name}':"
                        )
                        self.assertTrue(
                            any(failure.startswith(expected_prefix) for failure in failures),
                            f"expected failure starting with {expected_prefix!r}, got {failures!r}",
                        )

    def test_stable_baseline_refs_pass_validation(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            candidate = commit_files(root, "fix(9.7): add input", {"input.txt": "input"})
            self.write_story(root, baseline, ["input.txt"])
            story = root / self.story_path
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

            for name, sha in (("baseline", baseline), ("candidate", candidate)):
                result = git(root, "update-ref", f"refs/heads/fixture-{name}", sha)
                self.assertEqual(result.returncode, 0, result.stderr)

            for label, base_ref in (("branch", "fixture-baseline"), ("sha", baseline)):
                with self.subTest(base_kind=label):
                    evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                        root, base_ref, "fixture-candidate", metadata, story,
                    )
                    self.assertIsNotNone(evidence)
                    self.assertEqual((evidence.baseline, evidence.candidate), (baseline, candidate))
                    self.assertEqual(failures, [])

                    cli_result = self.validate(root, candidate="fixture-candidate", base=base_ref)
                    self.assertEqual(cli_result.returncode, 0, cli_result.stdout + cli_result.stderr)
                    self.assertIn(f"baseline: {baseline}", cli_result.stdout)

    def test_stable_workspace_snapshots_pass_commit_evidence_collection(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / self.story_path
            write(story, "# Fixture\n")
            baseline = "0" * 40
            candidate = "1" * 40
            metadata = VALIDATOR_MODULE.StoryMetadata(
                baseline_commit=baseline,
                story_id="9.7",
                metadata_failures=[],
                file_list={self.story_path: ""},
                unrelated={},
                blockers={},
                commit_scope_dispositions={},
                commit_scope_disposition_failures=[],
                checked_tasks=[],
                notices=[],
                evidence_text="",
            )
            completed = subprocess.CompletedProcess([], 0, stdout="", stderr="")
            workspace = VALIDATOR_MODULE.WorkspaceEvidence([], [], [], [])

            with (
                mock.patch.object(
                    VALIDATOR_MODULE,
                    "canonical_commit",
                    side_effect=(baseline, candidate, baseline, candidate),
                ),
                mock.patch.object(VALIDATOR_MODULE, "run_subprocess", return_value=completed),
                mock.patch.object(VALIDATOR_MODULE, "run_git_checked", return_value=completed),
                mock.patch.object(
                    VALIDATOR_MODULE,
                    "collect_workspace_evidence",
                    side_effect=(workspace, workspace),
                ),
            ):
                evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                    root,
                    baseline,
                    "stable-ref",
                    metadata,
                    story,
                )

            self.assertIsNotNone(evidence)
            self.assertEqual(failures, [])

    def test_workspace_mutation_during_collection_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / self.story_path
            write(story, "# Fixture\n")
            baseline = "0" * 40
            candidate = "1" * 40
            metadata = VALIDATOR_MODULE.StoryMetadata(
                baseline_commit=baseline,
                story_id="9.7",
                metadata_failures=[],
                file_list={self.story_path: ""},
                unrelated={},
                blockers={},
                commit_scope_dispositions={},
                commit_scope_disposition_failures=[],
                checked_tasks=[],
                notices=[],
                evidence_text="",
            )
            completed = subprocess.CompletedProcess([], 0, stdout="", stderr="")
            before = VALIDATOR_MODULE.WorkspaceEvidence([], [], [], [])
            after = VALIDATOR_MODULE.WorkspaceEvidence(
                [], [], ["notes/mutated|during-validation.txt"], []
            )

            with (
                mock.patch.object(
                    VALIDATOR_MODULE,
                    "canonical_commit",
                    side_effect=(baseline, candidate, baseline, candidate),
                ),
                mock.patch.object(VALIDATOR_MODULE, "run_subprocess", return_value=completed),
                mock.patch.object(VALIDATOR_MODULE, "run_git_checked", return_value=completed),
                mock.patch.object(
                    VALIDATOR_MODULE,
                    "collect_workspace_evidence",
                    side_effect=(before, after),
                ),
            ):
                evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                    root,
                    baseline,
                    "stable-ref",
                    metadata,
                    story,
                )

            self.assertIsNotNone(evidence)
            rendered = "\n".join(failures)
            self.assertIn("workspace state changed during validation", rendered)
            self.assertIn(
                'untracked [(none)] -> ["notes/mutated|during-validation.txt"]',
                rendered,
            )

    def test_committed_deletion_is_reported_and_reconciled(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            (root / "README.md").unlink()
            git(root, "add", "-u", "README.md")
            deleted = git(root, "commit", "-m", "fix(9.7): delete fixture")
            self.assertEqual(deleted.returncode, 0, deleted.stdout + deleted.stderr)
            candidate = git(root, "rev-parse", "HEAD").stdout.strip()
            self.write_story(root, baseline, ["README.md"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{candidate} | story-id=match | disposition=owned", result.stdout)
            self.assertIn("owned | README.md", result.stdout)

    def test_story_metadata_is_authoritative_conflict_safe_and_zero_normalizing(self) -> None:
        with self.subTest(case="invalid-explicit-id"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fix(9.7): tempting fallback", {"src/owned.txt": "owned\n"})
            invalid = story_text(
                baseline=baseline,
                file_list=f"- `{self.story_path}`\n- `src/owned.txt`",
                story_id="9.7.1",
            )
            write(root / self.story_path, invalid)

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("invalid explicit story_id", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

        with self.subTest(case="conflicting-legacy-identities"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fix(9.7): conflict fixture", {"src/owned.txt": "owned\n"})
            conflict = story_text(
                baseline=baseline,
                file_list=f"- `{self.story_path}`\n- `src/owned.txt`",
            ).replace("story_id: '1.1'\n", "title: 'Story 9.7: Title identity'\n").replace(
                "# Story 1.1: Validator fixture",
                "# Story 9.8: H1 identity",
            )
            write(root / self.story_path, conflict)

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("conflicting legacy story identities", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

        with self.subTest(case="zero-normalizing-id"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            padded = commit_files(root, "fix(09.07): padded subject spelling", {"src/owned.txt": "owned\n"})
            self.write_story(root, baseline, ["src/owned.txt"])
            story = (root / self.story_path).read_text(encoding="utf-8").replace("story_id: '9.7'", "story_id: '09-07'")
            write(root / self.story_path, story)

            result = self.validate(root)

            # A padded declaration is the same identity, not a different one: it
            # normalizes for the report and still matches the padded subject spelling.
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("story-id: 9.7", result.stdout)
            self.assertNotIn("story-id: 09.07", result.stdout)
            self.assertIn(f"{padded} | story-id=match | disposition=owned", result.stdout)

        with self.subTest(case="padded-id-matches-canonical-subject"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            canonical = commit_files(root, "fix(9.7): canonical subject spelling", {"src/owned.txt": "owned\n"})
            self.write_story(root, baseline, ["src/owned.txt"])
            story = (root / self.story_path).read_text(encoding="utf-8").replace("story_id: '9.7'", "story_id: '09-07'")
            write(root / self.story_path, story)

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{canonical} | story-id=match | disposition=owned", result.stdout)

    def test_legacy_three_segment_identity_is_not_truncated(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fix(9.7): must not inherit", {"src/owned.txt": "owned\n"})
            content = story_text(
                baseline=baseline,
                file_list=f"- `{self.story_path}`\n- `src/owned.txt`",
            ).replace("story_id: '1.1'\n", "").replace(
                "# Story 1.1: Validator fixture",
                "# Story 9.7.1: Three segment identity",
            )
            write(root / self.story_path, content)

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("invalid legacy story identity", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_nul_delimited_paths_preserve_unusual_filenames(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            unusual = (
                "notes/line\nbreak.txt",
                "notes/back\\slash.txt",
                'notes/double"quote.txt',
                "notes/évidence.txt",
                "notes/ leading-and-trailing ",
            )
            commit_files(root, "docs: add unusual paths", {path: "value\n" for path in unusual})
            self.write_story(root, baseline, [])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            for path in unusual:
                rendered = (
                    json.dumps(path, ensure_ascii=False)
                    if path != path.strip() or any(character in path for character in ('"', "\\", "\n", "\r", "\t"))
                    else path
                )
                self.assertIn(f"unowned | {rendered}", result.stdout)

    def test_unresolved_workspace_state_is_reported_from_one_porcelain_snapshot(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            main_branch = git(root, "branch", "--show-current").stdout.strip()
            git(root, "checkout", "-b", "other")
            commit_files(root, "docs: other side", {"README.md": "other\n"})
            git(root, "checkout", main_branch)
            commit_files(root, "fix(9.7): owned side", {"README.md": "owned\n"})
            conflict = git(root, "merge", "other")
            self.assertNotEqual(conflict.returncode, 0)
            self.write_story(root, baseline, ["README.md"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
            self.assertIn("strict review requires resolving index conflicts: README.md", result.stderr)
            self.assertIn("    unresolved:\n      - README.md", result.stdout)
            self.assertNotIn("    staged:\n      - README.md", result.stdout)
            self.assertNotIn("    unstaged:\n      - README.md", result.stdout)

            report = json.loads(self.validate(root, json_report=True).stdout)
            self.assertEqual(report["evidence"]["workspace"]["unresolved"], ["README.md"])
            self.assertIn("strict review requires resolving index conflicts: README.md", report["failures"])
            git(root, "add", "README.md")
            resolved = self.validate(root)
            self.assertEqual(resolved.returncode, 0, resolved.stderr)

    def test_documented_unrelated_directory_covers_changed_descendants_consistently(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(root / "notes/scratch/nested.txt", "scratch\n")
            self.write_story(
                root,
                baseline,
                [],
                unrelated="- `notes/scratch/` - bounded scratch directory.",
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(
                "notes/scratch/nested.txt | documented-unrelated=bounded scratch directory.",
                result.stdout,
            )

    def test_workspace_state_is_reported_separately_with_unrelated_annotation(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            commit_files(root, "fix(9.7): add committed evidence", {"src/owned.txt": "owned\n"})
            write(root / "src/staged.txt", "staged\n")
            git(root, "add", "src/staged.txt")
            write(root / "README.md", "unstaged\n")
            write(root / "src/untracked.txt", "untracked\n")
            write(root / "notes/unrelated.txt", "unrelated\n")
            self.write_story(
                root,
                baseline,
                ["src/owned.txt", "src/staged.txt", "README.md", "src/untracked.txt"],
                unrelated="- `notes/unrelated.txt` - editor scratch.",
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("    staged:\n      - src/staged.txt", result.stdout)
            self.assertIn("    unstaged:\n      - README.md", result.stdout)
            self.assertIn("src/untracked.txt", result.stdout)
            self.assertIn("notes/unrelated.txt | documented-unrelated=editor scratch.", result.stdout)
            self.assertIn(
                "notes/unrelated.txt | state=untracked | reason=editor scratch.",
                result.stdout,
            )

    def test_renamed_paths_are_reported_from_one_status_record(self) -> None:
        """Rename detection would fold two paths into one porcelain record.

        `git status --porcelain -z` renders a detected rename as `R  new\\0old\\0`, so the
        old path arrives as a record of its own and the strict parser rejects it as a
        malformed status row -- collapsing the whole workspace block.
        """
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            commit_files(
                root,
                "docs: seed rename fixtures",
                {"notes/original.txt": "content\n", "notes/staged.txt": "content\n"},
            )
            baseline = git(root, "rev-parse", "HEAD").stdout.strip()
            moved = git(root, "mv", "notes/original.txt", "notes/renamed.txt")
            self.assertEqual(moved.returncode, 0, moved.stdout + moved.stderr)
            committed = git(root, "commit", "-m", "fix(9.7): rename a delivered path")
            self.assertEqual(committed.returncode, 0, committed.stdout + committed.stderr)
            candidate = git(root, "rev-parse", "HEAD").stdout.strip()
            staged = git(root, "mv", "notes/staged.txt", "notes/staged-renamed.txt")
            self.assertEqual(staged.returncode, 0, staged.stdout + staged.stderr)
            self.write_story(
                root,
                baseline,
                [
                    "notes/original.txt",
                    "notes/renamed.txt",
                    "notes/staged.txt",
                    "notes/staged-renamed.txt",
                ],
            )

            result = self.validate(root)

            self.assertNotIn("malformed status row", result.stderr)
            self.assertNotIn("Traceback", result.stderr)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{candidate} | story-id=match | disposition=owned", result.stdout)
            self.assertIn("owned | notes/original.txt", result.stdout)
            self.assertIn("owned | notes/renamed.txt", result.stdout)
            staged_block = result.stdout[
                result.stdout.index("    staged:") : result.stdout.index("    unstaged:")
            ]
            self.assertIn("notes/staged.txt", staged_block)
            self.assertIn("notes/staged-renamed.txt", staged_block)

    def test_invalid_invocation_reports_only_the_invocation_error(self) -> None:
        """Nothing downstream of a rejected invocation can be true, so nothing runs."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root, base="")

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("--base requires a non-empty ref", result.stderr)
            self.assertNotIn("File List", result.stderr)
            self.assertNotIn("Commit scope evidence", result.stdout)

    def test_file_list_entry_with_a_trailing_slash_reconciles_its_path(self) -> None:
        """A directory spelling is the same entry, not a phantom plus a missing path."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            owned = commit_files(root, "fix(9.7): add owned tree", {"notes/owned.txt": "owned\n"})
            file_list = f"- `{self.story_path}`\n- `notes/owned.txt/`"
            write(
                root / self.story_path,
                story_text(baseline=baseline, file_list=file_list, story_id="9.7"),
            )

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{owned} | story-id=match | disposition=owned", result.stdout)
            self.assertIn("owned | notes/owned.txt", result.stdout)
            self.assertNotIn("missing from story File List", result.stderr)
            self.assertNotIn("no matching story-owned change", result.stderr)

    def test_exclusions_bound_committed_paths_as_they_bound_workspace_paths(self) -> None:
        """One exclusion set for classification and both halves of reconciliation.

        An excluded path is still printed -- the report never hides a path -- but it
        carries no ownership, and an unlisted one must not make a correctly-listed
        story commit fail as interleaved.
        """
        with self.subTest(case="listed"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            committed = commit_files(
                root, "fix(9.7): commit excluded scratch", {"notes/excluded.txt": "scratch\n"}
            )
            self.write_story(root, baseline, ["notes/excluded.txt"])

            result = self.validate(root, excludes=("notes/**",))

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(f"{committed} | story-id=match | disposition=owned", result.stdout)
            self.assertIn("excluded | notes/excluded.txt", result.stdout)
            self.assertIn("File List entries with no matching story-owned change", result.stderr)
            self.assertIn("notes/excluded.txt", result.stderr)

        with self.subTest(case="unlisted-default-exclusion"), tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            committed = commit_files(
                root,
                "fix(9.7): deliver with generated site output",
                {"src/owned.txt": "owned\n", "docs/_site/index.html": "generated\n"},
            )
            self.write_story(root, baseline, ["src/owned.txt"])

            result = self.validate(root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn(f"{committed} | story-id=match | disposition=owned", result.stdout)
            self.assertIn("owned | src/owned.txt", result.stdout)
            self.assertIn("excluded | docs/_site/index.html", result.stdout)
            self.assertNotIn("interleaved", result.stdout)
            self.assertNotIn("interleaved story commit", result.stderr)

    def test_new_non_owning_disposition_cannot_explain_away_listed_overlap(self) -> None:
        for kind in ("shared", "process"):
            with self.subTest(kind=kind), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                declared = commit_files(
                    root, f"build: {kind} fixture", {"src/declared.txt": "declared\n"}
                )
                commit_files(root, "fix(9.7): story delivery", {"src/owned.txt": "owned\n"})
                self.write_story(
                    root,
                    baseline,
                    ["src/owned.txt", "src/declared.txt"],
                    dispositions=f"- `{declared}` | `{kind}` | declared non-owning work",
                )

                result = self.validate(root)
                excluded = self.validate(root, excludes=("src/declared.txt",))

                self.assertNotEqual(result.returncode, 0, result.stdout + result.stderr)
                self.assertIn(f"{declared} | story-id=no-match | disposition=unmapped", result.stdout)
                self.assertIn(f"unauthorized {kind} disposition", result.stderr)
                self.assertIn("unmapped story delivery commit", result.stderr)
                self.assertNotEqual(excluded.returncode, 0, excluded.stdout + excluded.stderr)
                self.assertIn(f"unauthorized {kind} disposition", excluded.stderr)
                self.assertIn("excluded | src/declared.txt", excluded.stdout)

    def test_historical_disposition_replays_only_the_archived_overlap(self) -> None:
        for kind in ("shared", "process"):
            with self.subTest(kind=kind), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                original = init_repo(root)
                baseline = commit_files(root, "docs: baseline marker", {"base.txt": "base"})
                declared = commit_files(
                    root, "build: non-owning fixture",
                    {"src/declared.txt": "declared", "src/unlisted.txt": "unlisted"},
                )
                self.write_story(
                    root, baseline, ["src/declared.txt"],
                    dispositions=f"- `{declared}` | `{kind}` | audited historical reason",
                )
                story = root / self.story_path
                archived = commit_files(
                    root, "docs: seal historical declarations",
                    {self.story_path: story.read_text(encoding="utf-8")},
                )
                metadata = VALIDATOR_MODULE.parse_story_metadata(story)
                copied_story = story.with_name("9-7-copy.md")
                changes = (
                    (archived, baseline, story, metadata, kind),
                    ("0" * 40, baseline, story, metadata, "unmapped"),
                    (archived, baseline, copied_story, metadata, "unmapped"),
                    (archived, original, story, metadata, "unmapped"),
                    (archived, baseline, story, replace(metadata, baseline_commit=baseline[:12]), "unmapped"),
                    (archived, baseline, story, replace(metadata, story_id="9.8"), "unmapped"),
                    (archived, baseline, story, replace(metadata,
                        file_list={**metadata.file_list, "src/unlisted.txt": ""}), "unmapped"),
                    (archived, baseline, story, replace(metadata,
                        commit_scope_dispositions={declared: (kind, "edited reason")}), "unmapped"),
                )
                for pin, base, current_story, current_metadata, expected in changes:
                    with mock.patch.object(VALIDATOR_MODULE, "NON_OWNING_DISPOSITION_HISTORY", pin):
                        evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                            root, base, declared, current_metadata, current_story,
                        )
                    self.assertIsNotNone(evidence, failures)
                    decision = next(commit for commit in evidence.commits if commit.sha == declared)
                    self.assertEqual(decision.classification, expected, failures)
                    labels = dict(VALIDATOR_MODULE.labelled_commit_paths(decision, current_metadata.file_list))
                    self.assertEqual(labels["src/declared.txt"], "listed-unowned")
                    if expected == kind:
                        self.assertEqual(failures, [])
                    else:
                        self.assertTrue(any(f"unauthorized {kind} disposition" in row for row in failures), failures)
                    if pin != archived:
                        self.assertIn(f"archived story unavailable at {pin}", "\n".join(failures))

    def test_strict_mode_without_a_derivable_story_identity_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            anonymous = "_bmad-output/implementation-artifacts/validator-fixture.md"
            content = (
                story_text(baseline=baseline, file_list=f"- `{anonymous}`", story_id="9.7")
                .replace("story_id: '9.7'\n", "")
                .replace("# Story 9.7: Validator fixture", "# Validator fixture")
            )
            write(root / anonymous, content)

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    anonymous,
                    "--candidate",
                    "HEAD",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("commit scope evidence cannot run", result.stderr)
            self.assertIn("story_id must contain exactly two numeric segments", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_malformed_frontmatter_title_identity_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            content = (
                story_text(
                    baseline=baseline,
                    file_list=f"- `{self.story_path}`",
                    story_id="9.7",
                )
                .replace("story_id: '9.7'\n", "title: 'Story 9.7.1: Malformed identity'\n")
                .replace("# Story 9.7: Validator fixture", "# Validator fixture")
            )
            write(root / self.story_path, content)

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("invalid legacy story identity in title", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_explicit_story_id_conflicting_with_the_document_identity_fails_closed(self) -> None:
        cases = (
            ("filename", "_bmad-output/implementation-artifacts/9-8-validator-fixture.md", "filename=9.8"),
            ("h1", self.story_path, "H1=9.9"),
        )
        for name, path, expected in cases:
            with self.subTest(case=name), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                baseline = init_repo(root)
                content = story_text(
                    baseline=baseline, file_list=f"- `{path}`", story_id="9.7"
                )
                if name == "h1":
                    content = content.replace(
                        "# Story 9.7: Validator fixture", "# Story 9.9: Validator fixture"
                    )
                write(root / path, content)

                result = run(
                    [
                        sys.executable,
                        str(VALIDATOR),
                        "--project-root",
                        str(root),
                        "--story",
                        path,
                        "--candidate",
                        "HEAD",
                        "--skip-sentinel",
                    ],
                    root,
                )

                self.assertNotEqual(result.returncode, 0)
                self.assertIn("explicit story_id 9.7 conflicts with the story's own identity", result.stderr)
                self.assertIn(expected, result.stderr)
                self.assertNotIn("Traceback", result.stderr)

    def test_empty_explicit_story_id_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            content = story_text(
                baseline=baseline, file_list=f"- `{self.story_path}`", story_id="9.7"
            ).replace("story_id: '9.7'", "story_id: '   '")
            write(root / self.story_path, content)

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("empty explicit story_id", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_unterminated_frontmatter_is_reported_by_the_cli(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            content = story_text(
                baseline=baseline, file_list=f"- `{self.story_path}`", story_id="9.7"
            ).replace("---\n\n# Story 9.7", "\n# Story 9.7")
            write(root / self.story_path, content)

            result = self.validate(root)

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("unterminated YAML frontmatter", result.stderr)
            self.assertNotIn("Traceback", result.stderr)

    def test_non_utf8_commit_subject_is_reported_instead_of_raising(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / self.story_path
            write(story, "# Fixture\n")
            baseline = "0" * 40
            candidate = "1" * 40
            metadata = VALIDATOR_MODULE.StoryMetadata(
                baseline_commit=baseline,
                story_id="9.7",
                metadata_failures=[],
                file_list={self.story_path: ""},
                unrelated={},
                blockers={},
                commit_scope_dispositions={},
                commit_scope_disposition_failures=[],
                checked_tasks=[],
                notices=[],
                evidence_text="",
            )
            completed = subprocess.CompletedProcess([], 0, stdout="", stderr="")
            # `surrogateescape` is how an undecodable git byte reaches this code.
            log = subprocess.CompletedProcess(
                [],
                0,
                stdout=f"{candidate}\x1f{baseline}\x1ffix: caf\udce9 subject\n",
                stderr="",
            )
            paths = subprocess.CompletedProcess([], 0, stdout=candidate.encode() + b"\0", stderr=b"")
            workspace = VALIDATOR_MODULE.WorkspaceEvidence([], [], [], [])

            with (
                mock.patch.object(
                    VALIDATOR_MODULE,
                    "canonical_commit",
                    side_effect=(baseline, candidate, baseline, candidate),
                ),
                mock.patch.object(VALIDATOR_MODULE, "run_subprocess", return_value=completed),
                mock.patch.object(VALIDATOR_MODULE, "run_git_checked", return_value=log),
                mock.patch.object(
                    VALIDATOR_MODULE, "run_git_checked_bytes", return_value=paths
                ),
                mock.patch.object(
                    VALIDATOR_MODULE,
                    "collect_workspace_evidence",
                    side_effect=(workspace, workspace),
                ),
            ):
                evidence, failures = VALIDATOR_MODULE.collect_commit_scope_evidence(
                    root,
                    baseline,
                    "candidate-ref",
                    metadata,
                    story,
                )

            self.assertIsNotNone(evidence)
            self.assertIn(
                f"non-UTF-8 commit subject for commit {candidate}; the subject is not "
                "valid UTF-8 and cannot be matched against the story ID",
                failures,
            )
            report = VALIDATOR_MODULE.format_commit_scope_evidence(evidence, {}, {})
            self.assertIn("\\udce9", report)
            # The escaped rendering is what makes the report printable at all.
            report.encode("utf-8")
            [row] = VALIDATOR_MODULE.commit_scope_json(evidence, {}, {})["commits"]
            self.assertEqual(row["subject"], "git-bytes:" + evidence.commits[0].subject.encode(
                "utf-8", errors="surrogateescape"
            ).hex())


class BootstrapOwnedAuthorizationTests(unittest.TestCase):
    validator = VALIDATOR_MODULE

    def _delivered_story_text(self) -> str:
        # Keep the original story path and File List as they were at delivery.
        # The current ticket plan is not the artifact this historical grant covers.
        result = git(
            REPO_ROOT,
            "--no-replace-objects",
            "cat-file",
            "blob",
            f"{STORY_9_7_DELIVERY_COMMIT}:{self.validator.BOOTSTRAP_OWNED_STORY_PATH}",
        )
        self.assertEqual(result.returncode, 0, result.stderr)
        return result.stdout

    def _delivered_story_fixture(self) -> tuple[Path, VALIDATOR_MODULE.StoryMetadata]:
        story = REPO_ROOT / self.validator.BOOTSTRAP_OWNED_STORY_PATH
        metadata = self.validator.parse_story_text_metadata(self._delivered_story_text(), story.name)
        return story, metadata

    def test_nul_path_decoder_rejects_unterminated_output(self) -> None:
        with self.assertRaisesRegex(RuntimeError, "lacks a trailing NUL"):
            self.validator.decode_nul_paths(b"unterminated")

    def test_canonical_commit_rejects_non_full_sha_output(self) -> None:
        completed = subprocess.CompletedProcess([], 0, stdout="abc123\n", stderr="")
        with mock.patch.object(self.validator, "require_revision_lookup_git"), mock.patch.object(
            self.validator, "run_git_checked", return_value=completed
        ):
            with self.assertRaisesRegex(RuntimeError, "expected a full 40-character SHA"):
                self.validator.canonical_commit(REPO_ROOT, "HEAD", "candidate")

    def test_workspace_parser_rejects_malformed_status_rows(self) -> None:
        completed = subprocess.CompletedProcess([], 0, stdout=b"X\0", stderr=b"")
        with mock.patch.object(
            self.validator,
            "run_git_checked_bytes",
            return_value=completed,
        ):
            with self.assertRaisesRegex(RuntimeError, "malformed status row"):
                self.validator.collect_workspace_evidence(REPO_ROOT)

    def test_legacy_identity_rejects_three_segment_filename(self) -> None:
        story_id, failures = self.validator.extract_story_id(
            {},
            "# Validator fixture\n",
            "spec-9.7.1-invalid.md",
        )

        self.assertEqual(story_id, "")
        self.assertTrue(
            any("invalid legacy story identity in filename" in failure for failure in failures)
        )

    def test_ownership_contributing_classification_inventory_is_closed(self) -> None:
        self.assertEqual(
            self.validator.OWNERSHIP_CONTRIBUTING_CLASSIFICATIONS,
            frozenset({"owned", "interleaved", "bootstrap-owned", "historical-owned"}),
        )

    @unittest.skipIf(
        not BOOTSTRAP_HISTORY_AVAILABLE and not os.environ.get("CI"),
        "partial clone: Story 9.7 bootstrap history is unavailable outside CI",
    )
    def test_bootstrap_history_is_available_in_the_ci_checkout(self) -> None:
        self.assertTrue(
            BOOTSTRAP_HISTORY_AVAILABLE,
            "Story 9.7 bootstrap history must be available to the blocking validator lane",
        )

    def test_reconciliation_excludes_listed_paths_from_non_owning_classifications(self) -> None:
        evidence = self.validator.CommitScopeEvidence(
            story_id="9.7",
            baseline="0" * 40,
            candidate="1" * 40,
            commits=[
                self.validator.CommitEvidence(
                    sha="2" * 40,
                    subject="build: shared fixture",
                    paths=["src/shared.txt"],
                    story_id_matches=False,
                    classification="shared",
                    disposition_reason="shared fixture",
                ),
                self.validator.CommitEvidence(
                    sha="3" * 40,
                    subject="fix(9.7): owned fixture",
                    paths=["src/owned.txt"],
                    story_id_matches=True,
                    classification="owned",
                    disposition_reason="",
                ),
            ],
            merges=[],
            workspace=self.validator.WorkspaceEvidence([], [], [], []),
        )

        changed = self.validator.collect_reconciled_changed_files(
            REPO_ROOT,
            evidence,
            {"src/shared.txt": "", "src/owned.txt": ""},
            [],
            evidence.baseline,
        )

        self.assertEqual(changed.files, ["src/owned.txt"])

    def test_bootstrap_authorization_tuple_is_exact(self) -> None:
        self.assertEqual(self.validator.BOOTSTRAP_OWNED_STORY_ID, "9.7")
        self.assertEqual(
            self.validator.BOOTSTRAP_OWNED_BASELINE,
            "ceae00a4f9788222ed19153acfc05d68d0bc85d1",
        )
        self.assertEqual(
            self.validator.BOOTSTRAP_OWNED_COMMIT,
            "fd04bdd97fbdd4976a0f213e46a316be199fd8a9",
        )
        self.assertEqual(
            self.validator.BOOTSTRAP_OWNED_STORY_PATH,
            "_bmad-output/implementation-artifacts/"
            "spec-9-7-add-story-id-and-commit-scope-evidence.md",
        )

    def test_bootstrap_guard_path_inventory_is_exact(self) -> None:
        self.assertEqual(
            self.validator.BOOTSTRAP_OWNED_GUARD_PATHS,
            frozenset(
                {
                    "eng/validate-story-artifacts.py",
                    "eng/tests/test_validate_story_artifacts.py",
                }
            ),
        )
        self.assertLessEqual(
            self.validator.BOOTSTRAP_OWNED_GUARD_PATHS,
            self.validator.BOOTSTRAP_OWNED_PATHS,
        )

    def test_bootstrap_owned_path_inventory_is_exact(self) -> None:
        self.assertEqual(
            self.validator.BOOTSTRAP_OWNED_PATHS,
            frozenset(
                {
                    ".agents/skills/bmad-build/spec-template.md",
                    ".agents/skills/bmad-build/step-02-plan.md",
                    ".agents/skills/bmad-build/step-04-review.md",
                    ".agents/skills/bmad-build/step-05-present.md",
                    ".github/workflows/quality.yml",
                    "_bmad-output/implementation-artifacts/deferred-work.md",
                    "_bmad-output/implementation-artifacts/"
                    "spec-9-7-add-story-id-and-commit-scope-evidence.md",
                    "_bmad-output/implementation-artifacts/sprint-status.yaml",
                    "_bmad-output/implementation-artifacts/"
                    "story-review-reconciliation-checklist.md",
                    "eng/tests/test_validate_story_artifacts.py",
                    "eng/validate-story-artifacts.py",
                    "references/Hexalith.Tenants",
                    "tests/Hexalith.FrontComposer.Shell.Tests/Governance/"
                    "CiGovernanceTests.cs",
                }
            ),
        )

    def valid_authorization(self) -> dict[str, object]:
        return {
            "story_path": self.validator.BOOTSTRAP_OWNED_STORY_PATH,
            "story_id": self.validator.BOOTSTRAP_OWNED_STORY_ID,
            "declared_baseline": self.validator.BOOTSTRAP_OWNED_BASELINE,
            "resolved_baseline": self.validator.BOOTSTRAP_OWNED_BASELINE,
            "sha": self.validator.BOOTSTRAP_OWNED_COMMIT,
            "parents": [self.validator.BOOTSTRAP_OWNED_BASELINE],
            "subject_matches": False,
            "paths": set(self.validator.BOOTSTRAP_OWNED_PATHS)
            | {"_bmad-output/implementation-artifacts/spec-actions-29316660112-fix-cicd.md"},
            "file_list": set(self.validator.BOOTSTRAP_OWNED_PATHS),
            "disposition_failures": [],
            "bootstrap_declaration_count": 1,
        }

    def test_exact_historical_tuple_and_immutable_path_intersection_are_authorized(self) -> None:
        failures = self.validator.bootstrap_owned_authorization_failures(
            **self.valid_authorization()
        )

        self.assertEqual(failures, [])

    def test_every_authorization_dimension_fails_closed_when_changed(self) -> None:
        other_sha = "0" * 40
        cases = {
            "artifact": {"story_path": "_bmad-output/implementation-artifacts/copied.md"},
            "story": {"story_id": "9.8"},
            "declared-baseline": {"declared_baseline": other_sha},
            "resolved-baseline": {"resolved_baseline": other_sha},
            "commit": {"sha": other_sha},
            "no-parent": {"parents": []},
            "merge": {"parents": [self.validator.BOOTSTRAP_OWNED_BASELINE, other_sha]},
            "matching-subject": {"subject_matches": True},
            "invalid-declaration": {"disposition_failures": ["malformed declaration"]},
            "multiple-declarations": {"bootstrap_declaration_count": 2},
            "missing-touched-guard": {
                "paths": set(self.validator.BOOTSTRAP_OWNED_PATHS)
                - {"eng/validate-story-artifacts.py"}
            },
            "missing-listed-guard": {
                "file_list": set(self.validator.BOOTSTRAP_OWNED_PATHS)
                - {"eng/tests/test_validate_story_artifacts.py"}
            },
        }
        for name, change in cases.items():
            with self.subTest(name=name):
                authorization = self.valid_authorization()
                authorization.update(change)

                failures = self.validator.bootstrap_owned_authorization_failures(
                    **authorization
                )

                self.assertTrue(failures)

    def test_file_list_cannot_add_or_remove_a_bootstrap_touched_path(self) -> None:
        historically_unowned = (
            "_bmad-output/implementation-artifacts/spec-actions-29316660112-fix-cicd.md"
        )
        expanded = self.valid_authorization()
        expanded["file_list"] = set(self.validator.BOOTSTRAP_OWNED_PATHS) | {
            historically_unowned
        }
        reduced = self.valid_authorization()
        reduced["file_list"] = set(self.validator.BOOTSTRAP_OWNED_PATHS) - {
            ".agents/skills/bmad-build/spec-template.md"
        }

        expanded_failures = self.validator.bootstrap_owned_authorization_failures(**expanded)
        reduced_failures = self.validator.bootstrap_owned_authorization_failures(**reduced)

        self.assertTrue(any("unexpected" in failure for failure in expanded_failures))
        self.assertTrue(any("missing" in failure for failure in reduced_failures))

    def test_future_file_list_path_not_touched_by_bootstrap_does_not_change_authorization(self) -> None:
        authorization = self.valid_authorization()
        authorization["file_list"] = set(self.validator.BOOTSTRAP_OWNED_PATHS) | {
            "future/story-owned-path.txt"
        }

        failures = self.validator.bootstrap_owned_authorization_failures(**authorization)

        self.assertEqual(failures, [])

    def test_multiple_bootstrap_declarations_are_rejected_by_the_parser(self) -> None:
        dispositions, failures = self.validator.extract_commit_scope_dispositions(
            f"- `{self.validator.BOOTSTRAP_OWNED_COMMIT}` | `bootstrap-owned` | exact\n"
            f"- `{'0' * 40}` | `bootstrap-owned` | second"
        )

        self.assertEqual(len(dispositions), 2)
        self.assertIn(
            "multiple bootstrap-owned Commit Scope Dispositions declarations are not allowed",
            failures,
        )

    @unittest.skipUnless(
        BOOTSTRAP_HISTORY_AVAILABLE,
        "Story 9.7 bootstrap history is not available in this checkout",
    )
    def test_canonical_live_cli_report_preserves_owned_and_unowned_labels(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "clone"
            cloned = run(
                ["git", "clone", "--quiet", "--shared", str(REPO_ROOT), str(root)],
                Path(temp),
            )
            self.assertEqual(cloned.returncode, 0, cloned.stdout + cloned.stderr)
            # Both sides of this report are pinned to the delivered commit: the range,
            # and every artifact in it. Copying the live story artifact in coupled the
            # blocking quality lane to a mutable File List, so any later edit to it
            # turned `main` red. Only the validator itself comes from the working tree,
            # because the validator is what is under test.
            checked_out = run(
                ["git", "checkout", "--quiet", "--detach", STORY_9_7_DELIVERY_COMMIT],
                root,
            )
            self.assertEqual(checked_out.returncode, 0, checked_out.stdout + checked_out.stderr)
            shutil.copy2(REPO_ROOT / "eng/validate-story-artifacts.py", root / "eng/validate-story-artifacts.py")
            story = root / self.validator.BOOTSTRAP_OWNED_STORY_PATH
            result = run(
                [
                    sys.executable,
                    str(root / "eng/validate-story-artifacts.py"),
                    "--project-root",
                    str(root),
                    "--story",
                    self.validator.BOOTSTRAP_OWNED_STORY_PATH,
                    "--candidate",
                    STORY_9_7_DELIVERY_COMMIT,
                    "--skip-sentinel",
                    "--json",
                ],
                root,
            )

            self.assertTrue(story.is_file())
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            rows = {row["sha"]: row for row in json.loads(result.stdout)["evidence"]["commits"]}
            bootstrap = rows[self.validator.BOOTSTRAP_OWNED_COMMIT]
            self.assertFalse(bootstrap["story_id_matches"])
            self.assertEqual(bootstrap["classification"], "bootstrap-owned")
            labels = {item["path"]: item["label"] for item in bootstrap["paths"]}
            for path in self.validator.BOOTSTRAP_OWNED_PATHS:
                self.assertEqual(labels[path], "owned")
            self.assertEqual(
                labels["_bmad-output/implementation-artifacts/spec-actions-29316660112-fix-cicd.md"],
                "unowned",
            )
            shared = rows["2dcc43fea9aa39c42d15b1028fa5ef774b5d8b06"]
            self.assertFalse(shared["story_id_matches"])
            self.assertEqual(shared["classification"], "shared")
            labels = {item["path"]: item["label"] for item in shared["paths"]}
            self.assertEqual(labels[".github/workflows/quality.yml"], "listed-unowned")
            self.assertEqual(
                labels["tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs"],
                "listed-unowned",
            )
            later_shared = rows["c4df029050cb241f74cafd04a01f7718eae1ec0c"]
            self.assertFalse(later_shared["story_id_matches"])
            self.assertEqual(later_shared["classification"], "shared")
            [submodule_commit] = [row for sha, row in rows.items() if sha.startswith("5817f191")]
            self.assertTrue(submodule_commit["story_id_matches"])
            self.assertEqual(submodule_commit["classification"], "owned")
            labels = {item["path"]: item["label"] for item in submodule_commit["paths"]}
            self.assertEqual(labels["references/Hexalith.EventStore"], "owned")
            self.assertEqual(labels["references/Hexalith.Tenants"], "owned")

    def assert_bootstrap_has_no_ownership(
        self,
        evidence,
        failures: list[str],
        metadata,
        expected_failure: str,
    ) -> None:
        self.assertIsNotNone(evidence)
        self.assertTrue(any(expected_failure in failure for failure in failures), failures)
        bootstrap = next(
            commit
            for commit in evidence.commits
            if commit.sha == self.validator.BOOTSTRAP_OWNED_COMMIT
        )
        self.assertEqual(bootstrap.classification, "unmapped")
        rows = self.validator.commit_scope_json(evidence, metadata.file_list, {})["commits"]
        [row] = [row for row in rows if row["sha"] == self.validator.BOOTSTRAP_OWNED_COMMIT]
        self.assertNotEqual(row["classification"], "bootstrap-owned")
        labels = {item["path"]: item["label"] for item in row["paths"]}
        for path in self.validator.BOOTSTRAP_OWNED_PATHS:
            self.assertEqual(labels[path], "listed-unowned")

    @unittest.skipUnless(
        BOOTSTRAP_HISTORY_AVAILABLE,
        "Story 9.7 bootstrap history is not available in this checkout",
    )
    def test_symbolic_declared_baseline_resolving_to_exact_sha_grants_no_ownership(self) -> None:
        story, metadata = self._delivered_story_fixture()
        symbolic_baseline = f"{self.validator.BOOTSTRAP_OWNED_COMMIT}^1"
        metadata = replace(metadata, baseline_commit=symbolic_baseline)

        evidence, failures = self.validator.collect_commit_scope_evidence(
            REPO_ROOT,
            symbolic_baseline,
            "2dcc43fea9aa39c42d15b1028fa5ef774b5d8b06",
            metadata,
            story,
        )

        self.assertEqual(
            self.validator.canonical_commit(REPO_ROOT, symbolic_baseline, "test baseline"),
            self.validator.BOOTSTRAP_OWNED_BASELINE,
        )
        self.assert_bootstrap_has_no_ownership(
            evidence,
            failures,
            metadata,
            "declared story baseline_commit",
        )

    @unittest.skipUnless(
        BOOTSTRAP_HISTORY_AVAILABLE,
        "Story 9.7 bootstrap history is not available in this checkout",
    )
    def test_resolved_baseline_deviation_with_exact_declaration_grants_no_ownership(self) -> None:
        story, metadata = self._delivered_story_fixture()
        earlier_baseline = f"{self.validator.BOOTSTRAP_OWNED_BASELINE}^1"

        evidence, failures = self.validator.collect_commit_scope_evidence(
            REPO_ROOT,
            earlier_baseline,
            "2dcc43fea9aa39c42d15b1028fa5ef774b5d8b06",
            metadata,
            story,
        )

        self.assertEqual(metadata.baseline_commit, self.validator.BOOTSTRAP_OWNED_BASELINE)
        self.assertNotEqual(
            self.validator.canonical_commit(REPO_ROOT, earlier_baseline, "test baseline"),
            self.validator.BOOTSTRAP_OWNED_BASELINE,
        )
        self.assert_bootstrap_has_no_ownership(
            evidence,
            failures,
            metadata,
            "resolved baseline",
        )

    @unittest.skipUnless(
        BOOTSTRAP_HISTORY_AVAILABLE,
        "Story 9.7 bootstrap history is not available in this checkout",
    )
    def test_mutable_canonical_file_list_cannot_broaden_bootstrap_ownership(self) -> None:
        story, metadata = self._delivered_story_fixture()
        historically_unowned = (
            "_bmad-output/implementation-artifacts/spec-actions-29316660112-fix-cicd.md"
        )
        metadata = replace(
            metadata,
            file_list={**metadata.file_list, historically_unowned: ""},
        )

        evidence, failures = self.validator.collect_commit_scope_evidence(
            REPO_ROOT,
            self.validator.BOOTSTRAP_OWNED_BASELINE,
            "2dcc43fea9aa39c42d15b1028fa5ef774b5d8b06",
            metadata,
            story,
        )

        self.assertIsNotNone(evidence)
        self.assertTrue(any("unexpected" in failure for failure in failures))
        bootstrap = next(
            commit
            for commit in evidence.commits
            if commit.sha == self.validator.BOOTSTRAP_OWNED_COMMIT
        )
        self.assertEqual(bootstrap.classification, "unmapped")
        rows = self.validator.commit_scope_json(evidence, metadata.file_list, {})["commits"]
        [row] = [row for row in rows if row["sha"] == self.validator.BOOTSTRAP_OWNED_COMMIT]
        labels = {item["path"]: item["label"] for item in row["paths"]}
        self.assertEqual(labels[historically_unowned], "listed-unowned")

    @unittest.skipUnless(
        BOOTSTRAP_HISTORY_AVAILABLE,
        "Story 9.7 bootstrap history is not available in this checkout",
    )
    def test_copied_story_artifact_cannot_reuse_bootstrap_authorization(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp) / "clone"
            cloned = run(
                ["git", "clone", "--quiet", "--shared", str(REPO_ROOT), str(root)],
                Path(temp),
            )
            self.assertEqual(cloned.returncode, 0, cloned.stdout + cloned.stderr)
            copied_story = "_bmad-output/implementation-artifacts/copied-story.md"
            write(root / copied_story, self._delivered_story_text())

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    copied_story,
                    "--candidate",
                    "2dcc43fea9aa39c42d15b1028fa5ef774b5d8b06",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("invalid bootstrap-owned disposition", result.stderr)
            self.assertIn("the story artifact path must be", result.stderr)
            self.assertNotIn("disposition=bootstrap-owned", result.stdout)
            self.assertIn("disposition=unmapped", result.stdout)


class HistoricalOwnedAuthorizationTests(unittest.TestCase):
    validator = VALIDATOR_MODULE

    def authorization(self, mixed: bool) -> dict[str, object]:
        owned = (
            self.validator.HISTORICAL_OWNED_MIXED_PATHS
            if mixed else self.validator.HISTORICAL_OWNED_DELIVERY_PATHS
        )
        return {
            "story_path": self.validator.HISTORICAL_OWNED_STORY_PATH,
            "story_id": "13.7",
            "declared_baseline": self.validator.HISTORICAL_OWNED_BASELINE,
            "resolved_baseline": self.validator.HISTORICAL_OWNED_BASELINE,
            "sha": (
                self.validator.HISTORICAL_OWNED_MIXED_COMMIT
                if mixed else self.validator.HISTORICAL_OWNED_DELIVERY_COMMIT
            ),
            "parents": [
                self.validator.HISTORICAL_OWNED_MIXED_PARENT
                if mixed else self.validator.HISTORICAL_OWNED_BASELINE
            ],
            "subject_matches": mixed,
            "paths": set(owned) | (
                self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS if mixed else set()
            ),
            "file_list": set(self.validator.HISTORICAL_OWNED_DELIVERY_PATHS),
        }

    def test_authorization_identity_and_inventories_are_pinned(self) -> None:
        self.assertEqual(self.validator.HISTORICAL_OWNED_STORY_ID, "13.7")
        self.assertEqual(
            self.validator.HISTORICAL_OWNED_STORY_PATH,
            "_bmad-output/implementation-artifacts/"
            "spec-13-7-provide-reusable-ux-assertions-for-adopters.md",
        )
        self.assertEqual(self.validator.HISTORICAL_OWNED_BASELINE, "b9e1490cfe1c51406d3c8d4dc213971d06911a24")
        self.assertEqual(self.validator.HISTORICAL_OWNED_DELIVERY_COMMIT, "7f57da411c3abf8e1d459d0611c49632c07393a7")
        self.assertEqual(self.validator.HISTORICAL_OWNED_MIXED_COMMIT, "ee9762e6c74914ccd33ec1d2caf322bdc21a10b4")
        self.assertEqual(self.validator.HISTORICAL_OWNED_MIXED_PARENT, "23fdfaf7257a1bcb089908b5636c613508dd0a7a")
        # Independent inventory seals, derived from the published commits, detect
        # accidental edits to the grants without repeating the 44-path literal.
        for mixed, count, expected_digest in (
            (False, 44, "2a62a439ec711e538ad783836d0149eecebc26fdc69b43aaec64a32ab8f45de7"),
            (True, 16, "4b176f5645174070d60fca8194280fcc118244aea312e933836491d38fa8e688"),
        ):
            with self.subTest(mixed=mixed):
                paths = self.authorization(mixed)["paths"]
                self.assertEqual(len(paths), count)
                self.assertEqual(hashlib.sha256("\n".join(sorted(paths)).encode()).hexdigest(), expected_digest)
        self.assertEqual(
            self.validator.HISTORICAL_OWNED_MIXED_PATHS,
            frozenset({
                "src/Hexalith.FrontComposer.Testing/TestAccessibilityEvidenceRecorder.cs",
                "src/Hexalith.FrontComposer.Testing/UxAccessibilityAssertions.cs",
                "src/Hexalith.FrontComposer.Testing/UxAnnouncementAssertions.cs",
                "src/Hexalith.FrontComposer.Testing/UxAnnouncementCatalog.cs",
                "tests/Hexalith.FrontComposer.Testing.Tests/TestingFailureModeTests.cs",
            }),
        )
        self.assertEqual(len(self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS), 11)
        self.assertFalse(
            self.validator.HISTORICAL_OWNED_MIXED_PATHS
            & self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS
        )

    def test_exact_grants_allow_later_untouched_file_list_entries(self) -> None:
        for mixed in (False, True):
            with self.subTest(mixed=mixed):
                authorization = self.authorization(mixed)
                authorization["file_list"].add("future/story-owned.txt")
                self.assertEqual(self.validator.historical_owned_authorization_failures(**authorization), [])

    def test_every_authorization_dimension_fails_closed(self) -> None:
        other_sha = "0" * 40
        for mixed in (False, True):
            valid = self.authorization(mixed)
            owned_path = sorted(valid["paths"] & valid["file_list"])[0]
            changes = {
                "artifact": {"story_path": "_bmad-output/implementation-artifacts/copied.md"},
                "story": {"story_id": "13.8"},
                "declared-baseline": {"declared_baseline": other_sha},
                "symbolic-baseline": {"declared_baseline": self.validator.HISTORICAL_OWNED_DELIVERY_COMMIT + "^1"},
                "resolved-baseline": {"resolved_baseline": other_sha},
                "commit": {"sha": other_sha},
                "root": {"parents": []},
                "parent": {"parents": [other_sha]},
                "merge": {"parents": valid["parents"] + [other_sha]},
                "subject-match": {"subject_matches": not mixed},
                "missing-touched-path": {"paths": valid["paths"] - {owned_path}},
                "extra-touched-path": {"paths": valid["paths"] | {"eng/unapproved.py"}},
                "missing-owned-entry": {"file_list": valid["file_list"] - {owned_path}},
            }
            for name, change in changes.items():
                with self.subTest(mixed=mixed, dimension=name):
                    authorization = {**valid, **change}
                    failures = self.validator.historical_owned_authorization_failures(**authorization)
                    self.assertTrue(failures)
                    if name in ("missing-touched-path", "missing-owned-entry"):
                        self.assertIn(owned_path, "\n".join(failures))
                    elif name == "extra-touched-path":
                        self.assertIn("eng/unapproved.py", "\n".join(failures))
        for unowned in sorted(self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS):
            with self.subTest(ownership_expansion=unowned):
                authorization = self.authorization(True)
                authorization["file_list"].add(unowned)
                failures = self.validator.historical_owned_authorization_failures(**authorization)
                self.assertTrue(failures)
                self.assertIn(unowned, "\n".join(failures))
                authorization = self.authorization(True)
                authorization["paths"].remove(unowned)
                failures = self.validator.historical_owned_authorization_failures(**authorization)
                self.assertTrue(failures)
                self.assertIn(unowned, "\n".join(failures))

    def test_story_prose_cannot_declare_historical_ownership(self) -> None:
        dispositions, failures = self.validator.extract_commit_scope_dispositions(
            f"- `{self.validator.HISTORICAL_OWNED_DELIVERY_COMMIT}` | `historical-owned` | forged grant"
        )
        self.assertEqual(dispositions, {})
        self.assertTrue(any("malformed Commit Scope Dispositions" in failure for failure in failures))

    def clone_review_candidate(self, temp: str) -> Path:
        root = Path(temp) / "clone"
        result = run(["git", "clone", "--quiet", "--shared", "--no-checkout", str(REPO_ROOT), str(root)], Path(temp))
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        result = git(root, "checkout", "--quiet", "--detach", STORY_13_7_REVIEW_COMMIT)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        return root

    def validate(self, root: Path) -> subprocess.CompletedProcess[str]:
        # Execute the current validator against clean, pinned historical artifacts.
        # Copying it into this clone would introduce an unrelated dirty path.
        return run([
            sys.executable, str(VALIDATOR), "--project-root", str(root),
            "--story", self.validator.HISTORICAL_OWNED_STORY_PATH, "--candidate", "HEAD", "--json",
        ], root)

    @unittest.skipIf(
        not HISTORICAL_HISTORY_AVAILABLE and not os.environ.get("CI"),
        "partial clone: Story 13.7 recovery history is unavailable outside CI",
    )
    def test_pinned_live_cli_reconciles_owned_paths_and_retains_all_unowned_paths(self) -> None:
        self.assertTrue(HISTORICAL_HISTORY_AVAILABLE, "Story 13.7 recovery history is required in CI")
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_review_candidate(temp)
            result = self.validate(root)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            rows = {row["sha"]: row for row in json.loads(result.stdout)["evidence"]["commits"]}
            for mixed in (False, True):
                authorization = self.authorization(mixed)
                row = rows[authorization["sha"]]
                self.assertEqual(row["story_id_matches"], mixed)
                self.assertEqual(row["classification"], "historical-owned")
                labels = {item["path"]: item["label"] for item in row["paths"]}
                for path in authorization["paths"] & authorization["file_list"]:
                    self.assertEqual(labels[path], "owned")
                if mixed:
                    for path in self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS:
                        self.assertEqual(labels[path], "unowned")

    @unittest.skipUnless(HISTORICAL_HISTORY_AVAILABLE, "Story 13.7 recovery history is unavailable")
    def test_collector_refuses_copied_artifact_baseline_drift_and_ownership_expansion(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_review_candidate(temp)
            story = root / self.validator.HISTORICAL_OWNED_STORY_PATH
            metadata = self.validator.parse_story_metadata(story)
            baseline = self.validator.HISTORICAL_OWNED_BASELINE
            cases = (
                ("copied-artifact", metadata, baseline, root / "copied-story.md"),
                ("wrong-story", replace(metadata, story_id="13.8"), baseline, story),
                ("declared-baseline", replace(metadata, baseline_commit=baseline + "^0"), baseline, story),
                ("resolved-baseline", metadata, baseline + "^1", story),
                ("expanded-inventory", replace(metadata, file_list={**metadata.file_list, ".github/workflows/quality.yml": ""}), baseline, story),
            )
            for name, changed_metadata, base, artifact in cases:
                with self.subTest(name=name):
                    evidence, failures = self.validator.collect_commit_scope_evidence(
                        root, base, STORY_13_7_REVIEW_COMMIT, changed_metadata, artifact,
                    )
                    self.assertIsNotNone(evidence)
                    self.assertTrue(failures)
                    targets = [commit for commit in evidence.commits if commit.sha in (
                        self.validator.HISTORICAL_OWNED_DELIVERY_COMMIT,
                        self.validator.HISTORICAL_OWNED_MIXED_COMMIT,
                    )]
                    self.assertEqual(len(targets), 2)
                    # Expanding only the mixed inventory does not invalidate the
                    # original delivery's separate, still-exact intersection.
                    rejected = targets[-1:] if name == "expanded-inventory" else targets
                    self.assertTrue(all(commit.classification != "historical-owned" for commit in rejected))
            for kind in ("shared", "process"):
                with self.subTest(ignored_declaration=kind):
                    declarations = {
                        self.validator.HISTORICAL_OWNED_DELIVERY_COMMIT: (kind, "non-owning declaration"),
                        self.validator.HISTORICAL_OWNED_MIXED_COMMIT: (kind, "non-owning declaration"),
                    }
                    evidence, failures = self.validator.collect_commit_scope_evidence(
                        root, baseline, STORY_13_7_REVIEW_COMMIT,
                        replace(metadata, commit_scope_dispositions=declarations), story,
                    )
                    self.assertEqual(failures, [])
                    targets = [commit for commit in evidence.commits if commit.sha in declarations]
                    self.assertEqual(len(targets), 2)
                    self.assertTrue(all(commit.classification == "historical-owned" for commit in targets))
                    self.assertTrue(all(commit.inert_declaration == kind for commit in targets))
                    rows = self.validator.commit_scope_json(evidence, metadata.file_list, {})["commits"]
                    historical_rows = [row for row in rows if row["sha"] in declarations]
                    self.assertEqual([row["ignored_declaration"] for row in historical_rows], [kind, kind])
                    changed = self.validator.collect_reconciled_changed_files(root, evidence, metadata.file_list, [], baseline)
                    self.assertTrue(self.validator.HISTORICAL_OWNED_DELIVERY_PATHS <= set(changed.files))
                    self.assertFalse(self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS & set(changed.files))
                    [mixed_row] = [row for row in historical_rows if row["sha"] == self.validator.HISTORICAL_OWNED_MIXED_COMMIT]
                    labels = {item["path"]: item["label"] for item in mixed_row["paths"]}
                    for path in self.validator.HISTORICAL_OWNED_MIXED_UNOWNED_PATHS:
                        self.assertEqual(labels[path], "unowned")

    @unittest.skipUnless(HISTORICAL_HISTORY_AVAILABLE, "Story 13.7 recovery history is unavailable")
    def test_future_story_commits_still_fail_unmapped_and_interleaved(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_review_candidate(temp)
            git(root, "config", "user.email", "test@example.invalid")
            git(root, "config", "user.name", "Historical Recovery Test")
            path = "src/Hexalith.FrontComposer.Testing/UxRect.cs"
            for subject, files, expected in (
                ("fix: omit story identifier", {path: "future delivery\n"}, "unmapped"),
                ("fix(13.7): mix future delivery", {path: "next delivery\n", "notes/unrelated.txt": "unrelated\n"}, "interleaved"),
            ):
                with self.subTest(expected=expected):
                    sha = commit_files(root, subject, files)
                    result = self.validate(root)
                    self.assertNotEqual(result.returncode, 0)
                    output = json.loads(result.stdout)
                    [row] = [row for row in output["evidence"]["commits"] if row["sha"] == sha]
                    self.assertEqual(row["classification"], expected)
                    self.assertTrue(any(f"{expected} story" in failure for failure in output["failures"]))

    @unittest.skipUnless(HISTORICAL_HISTORY_AVAILABLE, "Story 13.7 recovery history is unavailable")
    def test_exclusions_do_not_reshape_the_historical_authorization(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_review_candidate(temp)
            story = root / self.validator.HISTORICAL_OWNED_STORY_PATH
            metadata = self.validator.parse_story_metadata(story)
            excluded_owned = "src/Hexalith.FrontComposer.Testing/UxAnnouncementCatalog.cs"
            excludes = [excluded_owned, ".github/workflows/quality.yml"]
            evidence, failures = self.validator.collect_commit_scope_evidence(
                root, metadata.baseline_commit, STORY_13_7_REVIEW_COMMIT, metadata, story, excludes,
            )
            self.assertEqual(failures, [])
            rows = self.validator.commit_scope_json(evidence, metadata.file_list, {})["commits"]
            excluded_paths = {item["path"] for row in rows for item in row["paths"] if item["label"] == "excluded"}
            self.assertIn(excluded_owned, excluded_paths)
            self.assertIn(".github/workflows/quality.yml", excluded_paths)
            changed = self.validator.collect_reconciled_changed_files(
                root, evidence, metadata.file_list, excludes, metadata.baseline_commit,
            )
            self.assertNotIn(excluded_owned, changed.files)
            self.assertNotIn(".github/workflows/quality.yml", changed.files)
            self.assertIn("src/Hexalith.FrontComposer.Testing/UxRect.cs", changed.files)


class Story172HistoryRecoveryTests(unittest.TestCase):
    validator = VALIDATOR_MODULE
    BASELINE = "66250f89230e1b261b51ce873c83d96176a9d325"
    # The published cutover is the first candidate with the canonical v7 plan
    # and all seventeen reviewed rows. No local or future commit is needed.
    CANDIDATE = "5c1740532b112b5a5f3e281cf9fb9ae7073711c7"
    BOOKKEEPING = "90bd0f62c12412184299abade0dd91f18d8301fb"
    BOOKKEEPING_PARENT = "85eaea969d1abeef4defc7a5a5646d0bb935a92a"
    BOOKKEEPING_SUBJECT = "fix: story 17.2"
    BOOKKEEPING_REFERENCE = "docs/reference/story-artifact-validation.md"
    PLAN = (
        "_bmad-output/initiative-frontcomposer/tickets/"
        "epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/"
        "story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md"
    )
    RUNBOOK = "docs/release-incident-response.md"
    DOCS_TESTS = "tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs"
    ALIASES = {
        "_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md": PLAN,
        "_bmad-output/implementation-artifacts/sprint-status.yaml":
            "_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml",
        "_bmad-output/implementation-artifacts/epic-17-context.md":
            "_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md",
        "_bmad-output/implementation-artifacts/deferred-work.md":
            "_bmad-output/initiative-frontcomposer/deferred-work.md",
    }
    OWNED = {
        "b23b4cb91d974b4266a9369a85e6dae32163a893": True,
        "eae2cccfce573837bf238d195c0bf75267a577f5": True,
        "36b1775364284cc952e1e8b8c77fe8fc6c7e5148": True,
        "ad278791dbfbeabc70ceb589c2512ac4325c158d": True,
        "0b7925e899b340929ba8a03373756b327770d0e2": True,
        "9d1e4f4939b5991bd754b781fd0130f40c0736e0": False,
        "7ff569d890afa9ac430981b9acfa115c476cb2f2": False,
        "fc0bdb93e185bc72ba8b19fee5180085966f9c8e": False,
    }
    MIGRATION = "5c1740532b112b5a5f3e281cf9fb9ae7073711c7"
    OVERLAPS = {
        MIGRATION: {*ALIASES.values(), DOCS_TESTS},
        "be9b965ab1e7dc2eb144872e746f5143465864a1": {DOCS_TESTS},
        "ed60b9843f26aa08fd6125ec424b9cf0f20b930e": {DOCS_TESTS},
        "793b956688e40e2770b62d3f2566776229795841": {"docs/how-to/index.md", "docs/toc.yml", DOCS_TESTS},
        "d5ee9faeca4025a049a038143aac4bcce237c0ef": {"docs/how-to/index.md", "docs/toc.yml"},
        "7cd673a19f49480ef2674aa2bd85bfbb18bb440a": {DOCS_TESTS},
        "8758f064381939c8a568c206a78fefff21e28804": {DOCS_TESTS},
        "8d70061f7ad6b8a3205f2b16d635ca14616b09f4": {DOCS_TESTS},
        "210277a638f7a6fac844840d56c2d1762e442e9d": {DOCS_TESTS},
    }
    HISTORY_AVAILABLE = git(
        REPO_ROOT, "--no-replace-objects", "merge-base", "--is-ancestor", BASELINE, CANDIDATE,
    ).returncode == 0

    def clone_candidate(self, temp: str, candidate: str = CANDIDATE) -> Path:
        if not os.environ.get("CI") and (
            not self.HISTORY_AVAILABLE or git(
                REPO_ROOT, "--no-replace-objects", "merge-base", "--is-ancestor", self.CANDIDATE, candidate,
            ).returncode != 0
        ):
            self.skipTest(f"partial clone: pinned Story 17.2 candidate {candidate} is unavailable outside CI")
        root = Path(temp) / "story-17-2"
        result = run(["git", "clone", "--quiet", "--shared", "--no-checkout", str(REPO_ROOT), str(root)], Path(temp))
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        result = git(root, "checkout", "--quiet", "--detach", candidate)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        return root

    def validate(self, root: Path, *args: str, story: str = PLAN) -> subprocess.CompletedProcess[str]:
        return run([
            sys.executable, str(VALIDATOR), "--project-root", str(root),
            "--story", story, "--candidate", "HEAD", "--json", *args,
        ], root)

    def raw_paths(self, root: Path, sha: str) -> list[str]:
        # Compare with each full parent-to-commit diff, independently of the
        # validator's batched parser and the inventory pins.
        result = git(root, "--no-replace-objects", "diff-tree", "--name-only", "--no-renames",
                     "--ignore-submodules=none", "-r", "-z", sha + "^1", sha)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        return result.stdout.split("\0")[:-1]

    def test_pinned_cli_reports_exact_owned_and_non_owning_rows_and_raw_paths(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp)
            result = self.validate(root)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            evidence = json.loads(result.stdout)["evidence"]
            self.assertEqual(evidence["baseline"], self.BASELINE)
            self.assertEqual(evidence["candidate"], self.CANDIDATE)
            self.assertEqual(evidence["story_id"], "17.2")
            rows = {row["sha"]: row for row in evidence["commits"] + evidence["merges"]}
            self.assertEqual({sha for sha, row in rows.items() if row["classification"] == "historical-owned"},
                             self.OWNED.keys())
            self.assertEqual({sha for sha, row in rows.items() if row["classification"] == "historical-overlap"},
                             self.OVERLAPS.keys())
            self.assertFalse(any(row["classification"] == "historical-bookkeeping" for row in rows.values()))
            reconciled = set()
            for sha, expected_match in self.OWNED.items():
                with self.subTest(sha=sha):
                    self.assertEqual(rows[sha]["story_id_matches"], expected_match)
                    expected = [
                        {"path": path, "label": "owned", **(
                            {"reconciles_to": self.ALIASES[path]} if path in self.ALIASES else {}
                        )} for path in sorted(self.raw_paths(root, sha))
                    ]
                    self.assertEqual(rows[sha]["paths"], expected)
                    reconciled.update(item.get("reconciles_to", item["path"]) for item in expected)
            metadata = self.validator.parse_story_metadata(root / self.PLAN)
            self.assertEqual(reconciled, metadata.file_list.keys())
            for sha, overlap in self.OVERLAPS.items():
                with self.subTest(sha=sha):
                    self.assertFalse(rows[sha]["story_id_matches"])
                    self.assertEqual(rows[sha]["paths"], [
                        {"path": path, "label": "listed-unowned" if path in overlap else "unowned"}
                        for path in sorted(self.raw_paths(root, sha))
                    ])
            for sha, row in rows.items():
                if sha not in self.OWNED:
                    self.assertFalse(any(item["label"] == "owned" for item in row["paths"]), sha)
            scope, failures = self.validator.collect_commit_scope_evidence(
                root, self.BASELINE, self.CANDIDATE, metadata, root / self.PLAN,
            )
            self.assertEqual(failures, [])
            non_owning = replace(scope, commits=[commit for commit in scope.commits if commit.sha in self.OVERLAPS])
            self.assertEqual(
                self.validator.collect_reconciled_changed_files(root, non_owning, metadata.file_list, [], self.BASELINE).files,
                [],
            )
            self.assertEqual(self.validator.declared_non_owning_paths(non_owning, metadata.file_list), frozenset())

    def test_published_bookkeeping_is_visible_but_contributes_no_evidence(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp, self.BOOKKEEPING)
            story = root / self.PLAN
            metadata = self.validator.parse_story_metadata(story)
            result = self.validate(root)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            evidence = json.loads(result.stdout)["evidence"]
            self.assertEqual(evidence["candidate"], self.BOOKKEEPING)
            rows = evidence["commits"] + evidence["merges"]
            [row] = [row for row in rows if row["classification"] == "historical-bookkeeping"]
            self.assertEqual(row["sha"], self.BOOKKEEPING)
            self.assertEqual(row["subject"], self.BOOKKEEPING_SUBJECT)
            self.assertTrue(row["story_id_matches"])
            paths = sorted(self.raw_paths(root, self.BOOKKEEPING))
            self.assertEqual(len(paths), 14)
            self.assertEqual(row["paths"], [
                {"path": path, "label": "listed-unowned" if path == self.PLAN else "unowned"}
                for path in paths
            ])
            owners = [row for row in rows if row["classification"] == "historical-owned"]
            self.assertEqual(len(owners), 8)
            self.assertEqual({row["sha"] for row in owners}, self.OWNED.keys())
            overlaps = [row for row in rows if row["classification"] == "historical-overlap"]
            self.assertEqual(len(overlaps), 9)
            self.assertEqual({row["sha"] for row in overlaps}, self.OVERLAPS.keys())
            [migration] = [row for row in overlaps if row["sha"] == self.MIGRATION]
            self.assertEqual(len(migration["paths"]), 1163)

            scope, failures = self.validator.collect_commit_scope_evidence(
                root, self.BASELINE, self.BOOKKEEPING, metadata, story,
            )
            self.assertEqual(failures, [])
            collect_changed = self.validator.collect_reconciled_changed_files
            changed = collect_changed(root, scope, metadata.file_list, [], self.BASELINE)
            self.assertEqual(len(changed.files), 10)
            self.assertEqual(set(changed.files), metadata.file_list.keys())
            isolated = replace(scope, commits=[row for row in scope.commits if row.sha == self.BOOKKEEPING], merges=[])
            self.assertEqual(len(isolated.commits), 1)
            self.assertEqual(collect_changed(root, isolated, metadata.file_list, [], self.BASELINE).files, [])
            self.assertEqual(self.validator.declared_non_owning_paths(isolated, metadata.file_list), frozenset())

            for kind in ("shared", "process"):
                with self.subTest(kind=kind):
                    declared = replace(metadata, commit_scope_dispositions={
                        **metadata.commit_scope_dispositions, self.BOOKKEEPING: (kind, "non-owning prose"),
                    })
                    scope, failures = self.validator.collect_commit_scope_evidence(
                        root, self.BASELINE, self.BOOKKEEPING, declared, story, [self.BOOKKEEPING_REFERENCE],
                    )
                    self.assertEqual(failures, [])
                    [bookkeeping] = [row for row in scope.commits if row.sha == self.BOOKKEEPING]
                    self.assertEqual(bookkeeping.classification, "historical-bookkeeping")
                    self.assertEqual(bookkeeping.inert_declaration, kind)
                    self.assertEqual(bookkeeping.excluded_paths, (self.BOOKKEEPING_REFERENCE,))

    def history_rows_and_paths(self, root: Path, shas: tuple[str, ...]) -> tuple[
        list[tuple[str, list[str], str]], dict[str, list[str]],
    ]:
        rows = []
        paths = {}
        for sha in shas:
            result = git(root, "--no-replace-objects", "show", "-s", "--format=%P%x1f%s", sha)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            parent, subject = result.stdout.rstrip("\n").split("\x1f", 1)
            rows.append((sha, parent.split(), subject))
            paths[sha] = self.raw_paths(root, sha)
        return rows, paths

    def test_history_drift_and_intersection_mutations_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp)
            story = root / self.PLAN
            metadata = self.validator.parse_story_metadata(story)
            valid_rows, raw_paths = self.history_rows_and_paths(root, (*self.OWNED, *self.OVERLAPS))
            check = self.validator.story_17_2_history_failures
            self.assertEqual(check(metadata, self.BASELINE, valid_rows, raw_paths), [])
            first_sha, first_parent, first_subject = valid_rows[0]
            ledger_source = "_bmad-output/implementation-artifacts/deferred-work.md"
            ledger_archive = "_bmad-output/initiative-frontcomposer/deferred-work-archive.md"
            cases = (
                ("story ID", replace(metadata, story_id="17.8"), self.BASELINE, valid_rows, raw_paths),
                ("declared baseline_commit", replace(metadata, declared_baseline_commit=self.BASELINE + "^0"),
                 self.BASELINE, valid_rows, raw_paths),
                ("resolved baseline", metadata, "0" * 40, valid_rows, raw_paths),
                ("is missing", metadata, self.BASELINE, [row for row in valid_rows if row[0] != self.MIGRATION], raw_paths),
                ("is missing", metadata, self.BASELINE, valid_rows, {k: v for k, v in raw_paths.items() if k != first_sha}),
                ("sole parent", metadata, self.BASELINE, [(first_sha, first_parent + ["0" * 40], first_subject), *valid_rows[1:]], raw_paths),
                ("subject story-ID match", metadata, self.BASELINE, [(first_sha, first_parent, "different subject"), *valid_rows[1:]], raw_paths),
                ("raw path inventory", metadata, self.BASELINE, valid_rows, {**raw_paths, first_sha: raw_paths[first_sha][1:]}),
                ("raw path inventory", metadata, self.BASELINE, valid_rows, {
                    **raw_paths, self.MIGRATION: [
                        "replacement.md" if path == ledger_archive else path for path in raw_paths[self.MIGRATION]
                    ],
                }),
                ("File List intersection", replace(metadata, file_list={**metadata.file_list, ledger_source: ""}),
                 self.BASELINE, valid_rows, raw_paths),
                ("File List intersection", replace(metadata, file_list={**metadata.file_list, ledger_archive: ""}),
                 self.BASELINE, valid_rows, raw_paths),
                ("File List intersection", replace(metadata, file_list={k: v for k, v in metadata.file_list.items() if k != self.DOCS_TESTS}),
                 self.BASELINE, valid_rows, raw_paths),
            )
            for expected, changed_metadata, baseline, rows, paths in cases:
                with self.subTest(expected=expected, metadata=changed_metadata.file_list.keys() - metadata.file_list.keys()):
                    self.assertIn(expected, "\n".join(check(changed_metadata, baseline, rows, paths)))

    def test_bookkeeping_pins_refuse_drift_atomically(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp, self.BOOKKEEPING)
            story = root / self.PLAN
            metadata = self.validator.parse_story_metadata(story)
            sha = self.BOOKKEEPING
            valid_rows, raw_paths = self.history_rows_and_paths(root, (*self.OWNED, *self.OVERLAPS, sha))
            check = self.validator.story_17_2_history_failures
            self.assertEqual(check(metadata, self.BASELINE, valid_rows, raw_paths), [])
            book_paths = raw_paths[sha]
            for label, parents, subject, paths in (
                ("sole parent", ["0" * 40], self.BOOKKEEPING_SUBJECT, book_paths),
                ("sole parent", [self.BOOKKEEPING_PARENT, self.MIGRATION], self.BOOKKEEPING_SUBJECT, book_paths),
                ("subject must equal", [self.BOOKKEEPING_PARENT], "docs: story 17.2", book_paths),
                ("raw path inventory", [self.BOOKKEEPING_PARENT], self.BOOKKEEPING_SUBJECT, book_paths[1:]),
                ("raw path inventory", [self.BOOKKEEPING_PARENT], self.BOOKKEEPING_SUBJECT,
                 [*book_paths[:-1], "replacement.md"]),
                ("raw path inventory", [self.BOOKKEEPING_PARENT], self.BOOKKEEPING_SUBJECT, [*book_paths, book_paths[0]]),
            ):
                with self.subTest(label=label, parents=parents, subject=subject, count=len(paths)):
                    failures = check(
                        metadata, self.BASELINE, [*valid_rows[:-1], (sha, parents, subject)], {**raw_paths, sha: paths},
                    )
                    self.assertTrue(any(sha in failure and label in failure for failure in failures), failures)

            wider = replace(metadata, file_list={**metadata.file_list, self.BOOKKEEPING_REFERENCE: ""})
            narrower = replace(metadata, file_list={path: why for path, why in metadata.file_list.items() if path != self.PLAN})
            for expected, changed_metadata, baseline, artifact, excludes in (
                ("File List intersection", wider, self.BASELINE, story, [self.BOOKKEEPING_REFERENCE]),
                ("File List intersection", narrower, self.BASELINE, story, [self.PLAN]),
                ("story ID", replace(metadata, story_id="17.8"), self.BASELINE, story, []),
                ("declared baseline_commit", replace(metadata, declared_baseline_commit=self.BASELINE[:12]),
                 self.BASELINE, story, []),
                ("declared baseline_revision", replace(metadata, declared_baseline_revision=self.BASELINE[:12]),
                 self.BASELINE, story, []),
                ("resolved baseline", metadata, next(iter(self.OWNED)), story, []),
                ("canonical plan path", metadata, self.BASELINE, root / "copied-plan.md", []),
            ):
                with self.subTest(expected=expected, excludes=excludes):
                    evidence, failures = self.validator.collect_commit_scope_evidence(
                        root, baseline, sha, changed_metadata, artifact, excludes,
                    )
                    self.assertTrue(any(expected in failure for failure in failures), failures)
                    if expected == "File List intersection":
                        self.assertTrue(any(sha in failure and expected in failure for failure in failures), failures)
                    rows = evidence.commits + evidence.merges
                    if expected == "canonical plan path":
                        self.assertTrue(any(sha in failure and self.PLAN in failure and artifact.name in failure
                                            for failure in failures if expected in failure), failures)
                        [bookkeeping] = [row for row in rows if row.sha == sha]
                        self.assertEqual(bookkeeping.classification, "interleaved")
                    self.assertFalse(any(row.classification.startswith("historical-") for row in rows))
                    self.assertTrue(all(not row.reconciles_to for row in rows))

    def test_each_baseline_declaration_must_be_present_and_exact(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp)
            story = root / self.PLAN
            original = story.read_text(encoding="utf-8")
            for field in ("baseline_commit", "baseline_revision"):
                declaration = f'{field}: "{self.BASELINE}"\n'
                self.assertIn(declaration, original)
                for value in (self.BASELINE[:1], None):
                    with self.subTest(field=field, value=value):
                        updated = f'{field}: "{value}"\n' if value is not None else ""
                        story.write_text(original.replace(declaration, updated, 1), encoding="utf-8")
                        # Resolve the original range even when the edited field is
                        # normally chosen as the baseline. Its raw value must still fail.
                        result = self.validate(root, "--base", self.BASELINE)
                        self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                        output = json.loads(result.stdout)
                        self.assertTrue(any(f"declared {field} must equal" in failure for failure in output["failures"]))
                        evidence = output["evidence"]
                        self.assertEqual(evidence["baseline"], self.BASELINE)
                        rows = evidence["commits"] + evidence["merges"]
                        self.assertFalse(any(row["classification"].startswith("historical-") for row in rows))
                        self.assertFalse(any("reconciles_to" in path for row in rows for path in row["paths"]))

    def test_grants_are_atomic_and_exclusions_cannot_authorize_wider_overlap(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp)
            story = root / self.PLAN
            metadata = self.validator.parse_story_metadata(story)
            ledger_archive = "_bmad-output/initiative-frontcomposer/deferred-work-archive.md"
            wider = replace(metadata, file_list={**metadata.file_list, ledger_archive: ""})
            evidence, failures = self.validator.collect_commit_scope_evidence(
                root, self.BASELINE, self.CANDIDATE, wider, story, [ledger_archive],
            )
            self.assertTrue(any(self.MIGRATION in failure and "File List intersection" in failure for failure in failures))
            self.assertFalse(any(row.classification.startswith("historical-") for row in evidence.commits))
            for artifact, candidate in (
                (root / "copied-plan.md", self.CANDIDATE),
                (story, "fc0bdb93e185bc72ba8b19fee5180085966f9c8e"),
            ):
                with self.subTest(artifact=artifact, candidate=candidate):
                    evidence, failures = self.validator.collect_commit_scope_evidence(
                        root, self.BASELINE, candidate, metadata, artifact,
                    )
                    self.assertTrue(failures)
                    self.assertFalse(any(row.classification.startswith("historical-") for row in evidence.commits))
                    self.assertTrue(all(not row.reconciles_to for row in evidence.commits))

    def test_excluding_either_spelling_hides_ownership_without_changing_authorization(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp)
            story = root / self.PLAN
            metadata = self.validator.parse_story_metadata(story)
            src = "_bmad-output/implementation-artifacts/epic-17-context.md"
            dest = self.ALIASES[src]
            for exclusion in (src, dest):
                with self.subTest(exclusion=exclusion):
                    evidence, failures = self.validator.collect_commit_scope_evidence(
                        root, self.BASELINE, self.CANDIDATE, metadata, story, [exclusion],
                    )
                    self.assertEqual(failures, [])
                    [row] = [row for row in evidence.commits if row.sha == next(iter(self.OWNED))]
                    self.assertEqual(row.classification, "historical-owned")
                    self.assertEqual(row.reconciles_to[src], dest)
                    self.assertEqual(dict(self.validator.labelled_commit_paths(row, metadata.file_list))[src], "excluded")
                    changed = self.validator.collect_reconciled_changed_files(
                        root, evidence, metadata.file_list, [exclusion], self.BASELINE,
                    )
                    self.assertNotIn(dest, changed.files)
                    self.assertNotIn(src, changed.files)
                    self.assertIn(self.RUNBOOK, changed.files)
                    result = self.validate(root, "--exclude", exclusion)
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    [failure] = [
                        failure for failure in json.loads(result.stdout)["failures"]
                        if failure.startswith("File List entries with no matching story-owned change")
                    ]
                    self.assertIn(f"{dest} (reason: historical source {src} reconciles here", failure)
                    self.assertIn("narrow the exclusion", failure)
                    self.assertNotIn("remove the entry", failure)

    def test_historical_labels_cannot_be_declared_by_story_prose(self) -> None:
        for sha, kind in (
            (self.MIGRATION, "historical-owned"),
            (self.MIGRATION, "historical-overlap"),
            (self.BOOKKEEPING, "historical-bookkeeping"),
        ):
            with self.subTest(sha=sha, kind=kind):
                dispositions, failures = self.validator.extract_commit_scope_dispositions(
                    f"- `{sha}` | `{kind}` | forged disposition",
                )
                self.assertEqual(dispositions, {})
                self.assertTrue(any("malformed Commit Scope Dispositions" in failure for failure in failures))

    def test_bookkeeping_sibling_and_later_mixed_commit_still_fail_as_interleaved(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp, self.BOOKKEEPING)
            git(root, "config", "user.email", "test@example.invalid")
            git(root, "config", "user.name", "Story 17.2 Bookkeeping Test")
            same_content = git(root, "--no-replace-objects", "show", "-s", "--format=%T %P%n%s", self.BOOKKEEPING)
            self.assertEqual(same_content.returncode, 0, same_content.stdout + same_content.stderr)
            tree, parent = same_content.stdout.splitlines()[0].split()
            self.assertEqual(parent, self.BOOKKEEPING_PARENT)
            sibling_result = git(root, "commit-tree", tree, "-p", parent, "-m", self.BOOKKEEPING_SUBJECT)
            self.assertEqual(sibling_result.returncode, 0, sibling_result.stdout + sibling_result.stderr)
            sibling = sibling_result.stdout.strip()
            self.assertNotEqual(sibling, self.BOOKKEEPING)
            self.assertEqual(git(root, "show", "-s", "--format=%T %P%n%s", sibling).stdout, same_content.stdout)
            self.assertEqual(self.raw_paths(root, sibling), self.raw_paths(root, self.BOOKKEEPING))
            later = commit_files(root, self.BOOKKEEPING_SUBJECT, {
                self.PLAN: (root / self.PLAN).read_text(encoding="utf-8") + "\nLater bookkeeping.\n",
                self.BOOKKEEPING_REFERENCE: "# unrelated documentation update\n",
            })
            for sha, has_bookkeeping in ((sibling, False), (later, True)):
                with self.subTest(sha=sha):
                    checkout = git(root, "checkout", "--quiet", "--detach", sha)
                    self.assertEqual(checkout.returncode, 0, checkout.stdout + checkout.stderr)
                    result = self.validate(root)
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    output = json.loads(result.stdout)
                    rows = {row["sha"]: row for row in output["evidence"]["commits"]}
                    self.assertEqual(rows[sha]["classification"], "interleaved")
                    self.assertTrue(rows[sha]["story_id_matches"])
                    self.assertTrue(any(f"interleaved story commit {sha}" in failure for failure in output["failures"]))
                    self.assertEqual(
                        {row["sha"] for row in rows.values() if row["classification"] == "historical-bookkeeping"},
                        {self.BOOKKEEPING} if has_bookkeeping else set(),
                    )

    def test_future_and_workspace_paths_keep_ordinary_strict_rules(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = self.clone_candidate(temp)
            git(root, "config", "user.email", "test@example.invalid")
            git(root, "config", "user.name", "Story 17.2 History Recovery Test")
            source = "_bmad-output/implementation-artifacts/epic-17-context.md"
            write(root / source, "old path reopened in workspace\n")
            result = self.validate(root)
            self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
            self.assertIn(source, "\n".join(json.loads(result.stdout)["failures"]))
            (root / source).unlink()
            for subject, files, expected in (
                ("docs: omit story ID", {self.RUNBOOK: "unmapped current path\n"}, "unmapped"),
                ("docs(17.2): mixed maintenance", {
                    self.PLAN: (root / self.PLAN).read_text(encoding="utf-8") + "\nFuture receipt.\n",
                    source: "legacy source is not aliased in future history\n",
                    "eng/validate-story-artifacts.py": "# unrelated maintenance in mixed commit\n",
                }, "interleaved"),
            ):
                with self.subTest(expected=expected):
                    sha = commit_files(root, subject, files)
                    result = self.validate(root)
                    self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
                    output = json.loads(result.stdout)
                    row = next(row for row in output["evidence"]["commits"] if row["sha"] == sha)
                    self.assertEqual(row["classification"], expected)
                    self.assertTrue(any(f"{expected} story" in failure for failure in output["failures"]))
                    self.assertTrue(all("reconciles_to" not in item for item in row["paths"]))


class ReviewVerifierTests(unittest.TestCase):
    STORY_KEY = "1-1-validator-fixture"
    STORY_REL = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
    SPRINT_REL = "_bmad-output/implementation-artifacts/sprint-status.yaml"

    def _init_repo_with_validator(self, root: Path, *, commit_validator: bool = False) -> str:
        baseline = init_repo(root)
        (root / "eng").mkdir(exist_ok=True)
        shutil.copy2(VALIDATOR, root / "eng/validate-story-artifacts.py")
        if commit_validator:
            git(root, "add", "eng/validate-story-artifacts.py")
            result = git(root, "commit", "-m", "chore: add story artifact validator")
            if result.returncode != 0:
                raise AssertionError(result.stdout + result.stderr)
            baseline = git(root, "rev-parse", "HEAD").stdout.strip()
        return baseline

    def test_incomplete_review_reports_workflow_not_complete(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / self.SPRINT_REL,
                """
                development_status:
                  1-1-validator-fixture: review
                """,
            )
            write(
                root / self.STORY_REL,
                story_text(baseline=baseline),
            )

            result = VALIDATOR_MODULE.review_completion(
                project_root=str(root),
                story_key=self.STORY_KEY,
            )

            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "workflow_not_complete")
            self.assertEqual(result["sprint_status"], "review")

    def test_artifact_validation_failure_prevents_done_review_completion(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = self._init_repo_with_validator(root)
            write(
                root / self.SPRINT_REL,
                """
                development_status:
                  1-1-validator-fixture: done
                """,
            )
            write(
                root / self.STORY_REL,
                story_text(baseline=baseline, file_list=f"- `{self.STORY_REL}`"),
            )
            write(root / "src/owned.txt", "owned\n")

            result = VALIDATOR_MODULE.review_completion(
                project_root=str(root),
                story_key=self.STORY_KEY,
            )

            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "artifact_validation_failed")
            self.assertIn("src/owned.txt", str(result.get("artifactValidationOutput")))

    def test_empty_file_list_prevents_done_review_completion(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = self._init_repo_with_validator(root)
            write(
                root / self.SPRINT_REL,
                """
                development_status:
                  1-1-validator-fixture: done
                """,
            )
            write(root / self.STORY_REL, story_text(baseline=baseline))
            write(root / "src/owned.txt", "owned\n")

            result = VALIDATOR_MODULE.review_completion(
                project_root=str(root),
                story_key=self.STORY_KEY,
            )

            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "artifact_validation_failed")
            self.assertIn(
                "story File List not found or empty",
                str(result.get("artifactValidationOutput")),
            )

    def test_done_story_with_valid_artifacts_verifies_completion(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = self._init_repo_with_validator(root, commit_validator=True)
            write(
                root / self.SPRINT_REL,
                """
                # Header comment
                project: frontcomposer
                development_status: # active queue
                  # Story completed and verified
                  1-1-validator-fixture: "done" # inline comment
                other_section:
                  1-1-validator-fixture: review
                """,
            )
            write(root / "src/owned.txt", "owned\n")
            write(
                root / self.STORY_REL,
                story_text(
                    baseline=baseline,
                    tasks="- [x] Create `src/owned.txt`",
                    file_list=(
                        f"- `{self.STORY_REL}`\n"
                        f"- `{self.SPRINT_REL}`\n"
                        "- `src/owned.txt`"
                    ),
                ).replace("Status: review", "Status: done", 1),
            )

            result = VALIDATOR_MODULE.review_completion(
                project_root=root,
                story_key=self.STORY_KEY,
            )

            self.assertTrue(result["verified"], result)
            self.assertEqual(result["reason"], "verified")
            self.assertEqual(result["sprint_status"], "done")
            self.assertIn(
                "Story artifact validation passed.",
                str(result.get("artifactValidationOutput")),
            )

    def test_non_done_statuses_and_missing_story_key_report_workflow_not_complete(self) -> None:
        cases = (
            ("in-progress", "1-1-validator-fixture: in-progress", "in-progress"),
            ("ready-for-dev", "1-1-validator-fixture: ready-for-dev", "ready-for-dev"),
            ("backlog", "1-1-validator-fixture: backlog", "backlog"),
            ("blocked", "1-1-validator-fixture: blocked", "blocked"),
            ("in-review-alias", "1-1-validator-fixture: 'in-review' # alias", "review"),
            ("quoted-review", '1-1-validator-fixture: "review" # waiting', "review"),
            ("absent-key", "1-2-other-story: done", ""),
        )
        for label, row, expected_status in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                init_repo(root)
                write(
                    root / self.SPRINT_REL,
                    f"development_status:\n  {row}\n",
                )

                result = VALIDATOR_MODULE.review_completion(
                    project_root=str(root),
                    story_key=self.STORY_KEY,
                )

                self.assertFalse(result["verified"])
                self.assertEqual(result["reason"], "workflow_not_complete")
                self.assertEqual(result["sprint_status"], expected_status)

    def test_missing_sprint_status_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)

            result = VALIDATOR_MODULE.review_completion(
                project_root=str(root),
                story_key=self.STORY_KEY,
            )

            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "sprint_status_missing")

    def test_missing_validator_script_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / self.SPRINT_REL,
                """
                development_status:
                  1-1-validator-fixture: done
                """,
            )
            write(
                root / self.STORY_REL,
                story_text(baseline=baseline, file_list=f"- `{self.STORY_REL}`"),
            )

            result = VALIDATOR_MODULE.review_completion(
                project_root=str(root),
                story_key=self.STORY_KEY,
            )

            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "artifact_validation_failed")
            self.assertIn(
                "eng/validate-story-artifacts.py",
                str(result.get("artifactValidationOutput")),
            )

    def test_missing_story_markdown_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self._init_repo_with_validator(root)
            write(
                root / self.SPRINT_REL,
                """
                development_status:
                  1-1-validator-fixture: done
                """,
            )

            result = VALIDATOR_MODULE.review_completion(
                project_root=str(root),
                story_key=self.STORY_KEY,
            )

            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "artifact_validation_failed")
            self.assertIn(self.STORY_REL, str(result.get("artifactValidationOutput")))

    def test_malformed_sprint_status_and_duplicate_keys_fail_closed(self) -> None:
        malformed_cases = (
            ("missing-section", "project: frontcomposer\n"),
            (
                "nested-development-status",
                "other_section:\n  development_status:\n    1-1-validator-fixture: done\n",
            ),
            (
                "inline-flow-mapping",
                "development_status: {1-1-validator-fixture: done}\n",
            ),
            (
                "duplicate-section-separated",
                (
                    "development_status:\n"
                    "  1-1-validator-fixture: review\n"
                    "other_section:\n"
                    "  key: value\n"
                    "development_status:\n"
                    "  1-1-validator-fixture: done\n"
                ),
            ),
            (
                "duplicate-story-key",
                (
                    "development_status:\n"
                    "  1-1-validator-fixture: review\n"
                    "  1-1-validator-fixture: done\n"
                ),
            ),
            (
                "duplicate-quoted-and-unquoted-key",
                (
                    "development_status:\n"
                    "  1-1-validator-fixture: review\n"
                    '  "1-1-validator-fixture": done\n'
                ),
            ),
            (
                "empty-status-value",
                "development_status:\n  1-1-validator-fixture:\n",
            ),
            (
                "comment-only-status-value",
                "development_status:\n  1-1-validator-fixture: # done\n",
            ),
            (
                "unsupported-status",
                "development_status:\n  1-1-validator-fixture: shipped\n",
            ),
            (
                "unterminated-double-quote",
                'development_status:\n  1-1-validator-fixture: "done\n',
            ),
            (
                "unterminated-single-quote",
                "development_status:\n  1-1-validator-fixture: 'done\n",
            ),
            (
                "trailing-junk-after-quote",
                'development_status:\n  1-1-validator-fixture: "done" extra\n',
            ),
            (
                "tab-indentation",
                "development_status:\n\t1-1-validator-fixture: done\n",
            ),
            (
                "inconsistent-indentation",
                (
                    "development_status:\n"
                    "  1-2-other: done\n"
                    "    1-1-validator-fixture: done\n"
                ),
            ),
            (
                "missing-colon",
                "development_status:\n  1-1-validator-fixture done\n",
            ),
            (
                "sequence-under-development-status",
                "development_status:\n- 1-1-validator-fixture: done\n",
            ),
            (
                "garbled-top-level-line",
                "development_status:\n  1-1-validator-fixture: done\nnot valid yaml\n",
            ),
        )
        for label, content in malformed_cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                init_repo(root)
                (root / self.SPRINT_REL).parent.mkdir(parents=True, exist_ok=True)
                (root / self.SPRINT_REL).write_text(content, encoding="utf-8")

                result = VALIDATOR_MODULE.review_completion(
                    project_root=str(root),
                    story_key=self.STORY_KEY,
                )

                self.assertFalse(result["verified"], f"{label}: {result}")
                self.assertEqual(result["reason"], "sprint_status_invalid", f"{label}: {result}")

    def test_invalid_story_key_and_path_traversal_fail_closed(self) -> None:
        bad_keys = (
            "",
            "   ",
            "../1-1-validator-fixture",
            "sub/1-1-validator-fixture",
            "sub\\1-1-validator-fixture",
            "1-1..validator-fixture",
            ".hidden",
            "-leading-dash",
            "1-1 validator",
            "1-1\nvalidator",
            "1-1\x00validator",
        )
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            for bad_key in bad_keys:
                with self.subTest(story_key=bad_key):
                    result = VALIDATOR_MODULE.review_completion(
                        project_root=str(root),
                        story_key=bad_key,
                    )
                    self.assertFalse(result["verified"])
                    self.assertEqual(result["reason"], "invalid_story_key")

    def test_invalid_project_root_and_symlink_escapes_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            missing_root = Path(temp) / "does-not-exist"
            result = VALIDATOR_MODULE.review_completion(
                project_root=missing_root,
                story_key=self.STORY_KEY,
            )
            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "invalid_project_root")

        with tempfile.TemporaryDirectory() as temp, tempfile.TemporaryDirectory() as outside:
            root = Path(temp)
            self._init_repo_with_validator(root)
            outside_sprint = Path(outside) / "sprint-status.yaml"
            outside_sprint.write_text(
                "development_status:\n  1-1-validator-fixture: done\n",
                encoding="utf-8",
            )
            sprint_link = root / self.SPRINT_REL
            sprint_link.parent.mkdir(parents=True, exist_ok=True)
            sprint_link.symlink_to(outside_sprint)

            result = VALIDATOR_MODULE.review_completion(
                project_root=root,
                story_key=self.STORY_KEY,
            )
            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "sprint_status_unreadable")

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = self._init_repo_with_validator(root, commit_validator=True)
            write(
                root / self.SPRINT_REL,
                "development_status:\n  1-1-validator-fixture: done\n",
            )
            escaped_story = root / "escaped.md"
            write(escaped_story, story_text(baseline=baseline, file_list="- `escaped.md`"))
            (root / self.STORY_REL).symlink_to(escaped_story)

            result = VALIDATOR_MODULE.review_completion(
                project_root=root,
                story_key=self.STORY_KEY,
            )
            self.assertFalse(result["verified"])
            self.assertEqual(result["reason"], "artifact_validation_failed")
            self.assertIn("escapes", str(result.get("artifactValidationOutput")))

    def test_validator_timeout_and_exec_error_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = self._init_repo_with_validator(root, commit_validator=True)
            write(
                root / self.SPRINT_REL,
                "development_status:\n  1-1-validator-fixture: done\n",
            )
            write(
                root / self.STORY_REL,
                story_text(baseline=baseline, file_list=f"- `{self.STORY_REL}`"),
            )

            with mock.patch.object(
                VALIDATOR_MODULE,
                "run_subprocess",
                side_effect=subprocess.TimeoutExpired(
                    cmd=["python3", "validate-story-artifacts.py"],
                    timeout=5.0,
                    output="partial stdout",
                ),
            ):
                timeout_result = VALIDATOR_MODULE.review_completion(
                    project_root=root,
                    story_key=self.STORY_KEY,
                    timeout_seconds=5.0,
                )

            self.assertFalse(timeout_result["verified"])
            self.assertEqual(timeout_result["reason"], "artifact_validation_failed")
            self.assertIn("timed out", str(timeout_result.get("artifactValidationOutput")))
            self.assertIn("partial stdout", str(timeout_result.get("artifactValidationOutput")))

            with mock.patch.object(
                VALIDATOR_MODULE,
                "run_subprocess",
                side_effect=OSError("exec failed"),
            ):
                os_error_result = VALIDATOR_MODULE.review_completion(
                    project_root=root,
                    story_key=self.STORY_KEY,
                )

            self.assertFalse(os_error_result["verified"])
            self.assertEqual(os_error_result["reason"], "artifact_validation_failed")
            self.assertIn("exec failed", str(os_error_result.get("artifactValidationOutput")))

            for bad_timeout in (0, -1, True, float("nan"), float("inf")):
                with self.subTest(timeout_seconds=bad_timeout):
                    with self.assertRaises(ValueError):
                        VALIDATOR_MODULE.review_completion(
                            project_root=root,
                            story_key=self.STORY_KEY,
                            timeout_seconds=bad_timeout,
                        )


class PathMentionRejectionTests(unittest.TestCase):
    """Pin each non-output-path rejection class directly.

    End-to-end story fixtures cannot isolate these: a bare token is rejected by the
    tree-absent-basename rule before the extension filter runs. Qualified tokens
    and tracked basename fixtures exercise the other rules independently.
    """

    def setUp(self) -> None:
        self.validator = VALIDATOR_MODULE
        self.root = Path(REPO_ROOT)

    def _rejected(self, token: str) -> bool:
        return self.validator.mention_is_not_an_output_path(token, self.root)

    def test_bare_suffix_literals_are_rejected(self) -> None:
        """Rejected via the tree-absent-basename rule; there is no separate suffix rule."""
        for token in (".g.cs", ".generated.cs", ".designer.cs", ".AssemblyInfo.cs", ".razor.cs"):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))

    def test_path_line_coordinates_are_rejected(self) -> None:
        for token in (
            "src/Foo.cs:42",
            "tests/Bar.cs:487-496",
            "eng/baz.py:1,7",
        ):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))

    def test_invocation_tokens_are_rejected(self) -> None:
        # The qualified form is the load-bearing case: a directory-carrying token skips
        # the bare-basename rule, so only the invocation rule can reject it.
        for token in (".First()", "Foo.Bar()", "GetMethod(name)", "src/Foo.Bar()", "eng/x.py:run()"):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))

    def test_elided_citations_are_rejected(self) -> None:
        self.assertTrue(self._rejected(".../CommandAuthorizationResource.cs"))

    def test_directories_are_rejected(self) -> None:
        self.assertTrue(self._rejected("src/Hexalith.FrontComposer.Shell"))
        self.assertTrue(self._rejected("eng"))

    def test_tree_absent_bare_basenames_are_rejected(self) -> None:
        for token in ("Foo.cs", "Foo.Handlers.cs", "NotARealFileAnywhere.cs"):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))

    def test_real_output_paths_are_never_rejected(self) -> None:
        """The fail-closed floor: anything that could denote produced work stays strict."""
        for token in (
            "src/Hexalith.FrontComposer.Shell/Extensions/DomainBootstrapMarker.cs",
            "eng/validate-story-artifacts.py",
            "src/Fabricated.cs",
            "src/does/not/exist/Phantom.cs",
        ):
            with self.subTest(token=token):
                self.assertFalse(self._rejected(token))

    def test_tree_present_bare_basename_stays_strict(self) -> None:
        self.assertFalse(self._rejected("validate-story-artifacts.py"))

    def test_path_line_column_coordinates_are_rejected(self) -> None:
        """The grep/compiler `file:line:column` form is a citation, not an output."""
        for token in ("src/reference.cs:487:12", "tests/Bar.cs:42-50:3", "src/Makefile:42"):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))

    def test_colon_token_without_a_line_number_stays_strict(self) -> None:
        """Pins the coordinate rule's shape: widening it to `":" in token` must fail here."""
        self.assertFalse(self._rejected("src/Foo.cs:abc"))
        self.assertFalse(self._rejected("src/weird:name.cs"))

    def test_mid_token_elisions_are_rejected(self) -> None:
        """extract_file_list_entry rejects `...` anywhere; both parsers must agree."""
        for token in ("src/.../Shell/Services/Widget.cs", "src/…/Widget.cs"):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))

    def test_dot_prefixed_real_paths_are_never_rejected(self) -> None:
        """Pins the ellipsis rule's shape: narrowing it to `startswith(".")` must fail here."""
        for token in (".github/workflows/ci.yml", ".editorconfig", ".gitmodules"):
            with self.subTest(token=token):
                self.assertFalse(self._rejected(token))

    def test_creation_claim_keeps_a_bare_basename_strict(self) -> None:
        """A file the story claims to have created is tree-absent by construction."""
        for token in ("NewStrictGuard.cs", "PendingCommandBatchReducers.cs"):
            with self.subTest(token=token):
                self.assertTrue(self._rejected(token))
                self.assertFalse(
                    self.validator.mention_is_not_an_output_path(
                        token, self.root, creation_claimed=True
                    )
                )

    def test_creation_verbs_are_detected_within_the_clause(self) -> None:
        claims = (
            "Fix: add `NewStrictGuard.cs` implementing the check.",
            "Fix: create a new file `NewStrictGuard.cs` for the seam.",
            "Fix: generate `NewStrictGuard.cs` from the template.",
            "Fix: created `NewStrictGuard.cs` for the seam.",
            "Fix: added `NewStrictGuard.cs` implementing the check.",
            "Fix: wrote `NewStrictGuard.cs` from the template.",
        )
        for text in claims:
            with self.subTest(text=text):
                self.assertTrue(
                    self.validator.mention_claims_creation(text, text.index("`"))
                )
        # A prior sentence's creation verb must not govern a later clause.
        text = "Fix: create the seam. The idiomatic `Foo.cs` split stays supported."
        self.assertFalse(self.validator.mention_claims_creation(text, text.index("`")))

    def test_task_verb_inflections_cover_the_complete_vocabulary(self) -> None:
        # Independent expected forms require each vocabulary addition to choose its
        # past tense and participle explicitly, including irregular spellings.
        inflections = {
            "add": "adds added",
            "change": "changes changed",
            "create": "creates created",
            "delete": "deletes deleted",
            "edit": "edits edited",
            "extend": "extends extended",
            "generate": "generates generated",
            "implement": "implements implemented",
            "introduce": "introduces introduced",
            "modify": "modifies modified",
            "move": "moves moved",
            "remove": "removes removed",
            "rename": "renames renamed",
            "require": "requires required",
            "retarget": "retargets retargeted",
            "split": "splits",
            "touch": "touches touched",
            "update": "updates updated",
            "wire": "wires wired",
            "write": "writes wrote written",
        }
        vocabulary = set(self.validator.ACTION_VERBS).union(
            self.validator.CREATION_VERBS, self.validator.NEGATION_ONLY_VERBS
        )
        self.assertEqual(vocabulary, set(inflections))
        for verb, forms in inflections.items():
            with self.subTest(verb=verb):
                self.assertEqual(
                    set(self.validator.verb_alternation((verb,)).split("|")),
                    {verb, *forms.split()},
                )

    def test_past_tense_preserve_clause_does_not_hide_action_governed_path(self) -> None:
        # Past-tense "updated" must trip the preserve-clause exception the same way "update" does.
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                story_text(
                    baseline=baseline,
                    file_list="- `README.md` - test evidence.",
                    tasks="- [x] Keep behavior and updated `src/ghost.cs` so output stays unchanged.",
                ),
            )

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                    "--changed-file",
                    "README.md",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("missing evidence path: src/ghost.cs", result.stderr)

    def test_past_tense_creation_claim_keeps_bare_basename_strict(self) -> None:
        text = "Fix: created `PhantomNew.cs` for the guard."
        self.assertTrue(self.validator.mention_claims_creation(text, text.index("`")))
        self.assertFalse(
            self.validator.mention_is_not_an_output_path(
                "PhantomNew.cs", self.root, creation_claimed=True
            )
        )

    def test_negation_and_positive_verb_sets_cannot_drift(self) -> None:
        """`remove` was a negation verb but not a positive one, so a genuine deletion
        claim inside a preservation clause was suppressed while `delete` was enforced.

        The expected vocabulary is spelled out rather than read from the module: deriving
        it from ACTION_VERBS would let a dropped verb shrink the loop instead of failing.
        """
        expected = {
            "add",
            "change",
            "create",
            "delete",
            "edit",
            "extend",
            "generate",
            "implement",
            "modify",
            "move",
            "remove",
            "rename",
            "retarget",
            "split",
            "touch",
            "update",
            "wire",
            "write",
        }
        self.assertEqual(set(self.validator.ACTION_VERBS), expected)
        for verb in sorted(expected):
            with self.subTest(verb=verb):
                self.assertIsNotNone(
                    self.validator.POSITIVE_ACTION.search(f"and {verb} ")
                )
                self.assertIsNotNone(
                    self.validator.NEGATED_ACTION.search(f"this story did not {verb} ")
                )

    def test_unlistable_tree_fails_closed(self) -> None:
        """A tree that cannot be listed must not exempt every bare basename wholesale."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.assertTrue(self.validator.basename_exists_in_tree("Anything.cs", root))
            self.assertFalse(self.validator.path_is_tracked("references/Thing", root))


class DocumentParsingHardeningTests(unittest.TestCase):
    """What a story artifact's text is allowed to mean.

    Every case here decides whether author-controlled content becomes document
    structure. A regression in any of them silently changes which paths, tasks, and
    declarations the strict gate sees.
    """

    def test_repeated_sections_are_compact_and_report_original_line_numbers(self) -> None:
        first_row = "- `first.md`"
        second_row = "- `second.md`"
        lines = [
            "## File List", first_row,
            "## Commit Scope Dispositions", "- `" + "a" * 40 + "` | `shared` | earlier",
            "## Notes", *(["other section"] * 300),
            "## File List", second_row,
            "### Commit Scope Dispositions", "```", "| example", "```", "| malformed",
        ]
        text = "\n".join(lines)
        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "story.md"
            story.write_text(text, encoding="utf-8")
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

        self.assertEqual(VALIDATOR_MODULE.extract_sections(text)["file list"], first_row + "\n" + second_row)
        self.assertEqual(list(metadata.file_list), ["first.md", "second.md"])
        self.assertEqual(metadata.commit_scope_dispositions, {"a" * 40: ("shared", "earlier")})
        self.assertEqual(metadata.commit_scope_disposition_failures, [
            f"malformed Commit Scope Dispositions declaration at line {len(lines)}: "
            + VALIDATOR_MODULE.format_report_value("| malformed"),
            f"Commit Scope Dispositions must be a level-2 heading; found level 3 at line {len(lines) - 4}",
        ])

    def test_only_the_first_real_h1_can_supply_a_story_id(self) -> None:
        for title, expected_id in [("Overview", ""), ("Story 2.7: First title", "2.7")]:
            with self.subTest(title=title), tempfile.TemporaryDirectory() as temp:
                story = Path(temp) / "story.md"
                story.write_text(
                    f"```md\n# Story 4.8: Example\n```\n# {title}\n# Story 9.7: Later\n",
                    encoding="utf-8",
                )
                metadata = VALIDATOR_MODULE.parse_story_metadata(story)
                self.assertEqual((metadata.story_id, metadata.metadata_failures), (expected_id, []))

    def test_h1_closes_evidence_and_reports_a_wrong_level_disposition_heading(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / "story.md"
            story.write_text(
                "## Tasks\n- [x] Run validation.\n## Test Evidence\n# Appendix\n"
                "Blocker example.\n# Commit Scope Dispositions\n| example\n",
                encoding="utf-8",
            )
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            failures = VALIDATOR_MODULE.check_checked_tasks(root, story, [], metadata)
        self.assertEqual(metadata.commit_scope_disposition_failures, [
            "Commit Scope Dispositions must be a level-2 heading; found level 1 at line 6"
        ])
        self.assertEqual(len(failures), 1)
        self.assertIn("checked task lacks evidence in story.md:2", failures[0])

    def test_claimed_outputs_need_path_evidence_across_verb_forms(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / "story.md"
            story.write_text(
                "## Blockers\n- `src/Missing.cs` - outstanding blocker\n## Tasks\n",
                encoding="utf-8",
            )
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            for verb in ("Wrote", "Written", "Modified", "Split", "Introduced", "Updated"):
                task = f"{verb} `src/Missing.cs`."
                with self.subTest(verb=verb):
                    checked = replace(metadata, checked_tasks=[(4, task)])
                    failures = VALIDATOR_MODULE.check_checked_tasks(root, story, [], checked)
                    self.assertEqual(len(failures), 1)
                    self.assertIn("missing evidence path: src/Missing.cs", failures[0])
                    self.assertEqual(
                        VALIDATOR_MODULE.check_checked_tasks(root, story, ["src/Missing.cs"], checked),
                        [],
                    )
            for task in (
                "See `src/Missing.cs`.",
                "See `tools/write.py` and `src/Missing.cs`.",
                "Do not modify `src/Missing.cs`.",
            ):
                with self.subTest(task=task):
                    checked = replace(metadata, checked_tasks=[(4, task)])
                    self.assertEqual(VALIDATOR_MODULE.check_checked_tasks(root, story, [], checked), [])

    def test_dirty_basename_shorthand_needs_a_declared_path(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / "story.md"
            write(story, "## Tasks\n- [x] Add `owned.txt`.")
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            dirty = ["notes/unrelated/owned.txt"]
            for changed in ([], dirty):
                with self.subTest(changed=changed):
                    failures = VALIDATOR_MODULE.check_checked_tasks(root, story, changed, metadata)
                    self.assertIn("missing evidence path: owned.txt", "\n".join(failures))

            listed = replace(metadata, file_list={"src/owned.txt": ""})
            self.assertEqual(VALIDATOR_MODULE.check_checked_tasks(root, story, dirty, listed), [])
            self.assertEqual(VALIDATOR_MODULE.check_checked_tasks(root, story, ["owned.txt"], metadata), [])

    def test_checked_gitlink_claim_requires_pointer_evidence(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            revision = init_repo(root)
            story = root / "story.md"
            for path in ("references/Library", "Vendor"):
                with self.subTest(path=path):
                    (root / path).mkdir(parents=True)
                    indexed = git(root, "update-index", "--add", "--cacheinfo", f"160000,{revision},{path}")
                    self.assertEqual(indexed.returncode, 0, indexed.stderr)
            (root / "src/Ordinary").mkdir(parents=True)
            write(story, "## Tasks\n- [x] Update `references/Library` and `Vendor`.\n"
                  "- [x] Parse `src/Ordinary` for source files.")
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            failures = VALIDATOR_MODULE.check_checked_tasks(root, story, ["README.md"], metadata)
            self.assertEqual(len(failures), 1)
            self.assertIn("missing evidence path: Vendor, references/Library", failures[0])
            self.assertEqual(VALIDATOR_MODULE.check_checked_tasks(
                root, story, ["references/Library", "Vendor"], metadata,
            ), [])

            colliding = replace(metadata, file_list={"elsewhere/Vendor": ""})
            failures = VALIDATOR_MODULE.check_checked_tasks(root, story, ["references/Library"], colliding)
            self.assertIn("missing evidence path: Vendor", "\n".join(failures))
            self.assertEqual(VALIDATOR_MODULE.check_checked_tasks(
                root, story, ["references/Library"], metadata, {"Vendor": "accepted submodule drift"},
            ), [])

    def test_only_visible_html_comment_surroundings_supply_general_evidence(self) -> None:
        cases = [
            ("<!-- Blocker example -->", False),
            ("<!-- first --> <!-- second -->", False),
            ("- <!-- Tests passed -->", False),
            ("1. <!-- Hidden result -->", False),
            ("<!-- template -->\n    Blocker example", False),
            ("<!-- notes\n```example\n-->\nTests passed.", True),
            ("<!-- Hidden\n## Blockers\n- `report.md` - template only\n-->", False),
            ("<!-- Hidden\nBlocker example\n-->", False),
            ("<!-- first --> test passed <!-- second -->", True),
            ("<!-- hidden\n-->test passed", True),
            ("The log contains `<!--`. Tests passed.", True),
            ("<!-- hidden\n## Test Evidence\nBlocker example\n-->", False),
        ]
        for body, visible in cases:
            with self.subTest(body=body), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                story = root / "story.md"
                write(story, f"## Tasks\n- [x] Run validation.\n## Test Evidence\n{body}\n")
                metadata = VALIDATOR_MODULE.parse_story_metadata(story)
                failures = VALIDATOR_MODULE.check_checked_tasks(root, story, [], metadata)
                self.assertEqual(metadata.metadata_failures, [])
                self.assertEqual(not failures, visible, failures)

    def test_task_comments_and_literal_multiline_delimiters(self) -> None:
        cases = [
            ("- [x] Run validation. <!-- blocker -->", "", False),
            ("- [x] Run validation. Blocked by SDK setup. <!-- note -->", "", True),
            ("- [x] Run validation.", "## Notes\n`example\n<!--\nend`\n## Test Evidence\nTests passed.", True),
            ("- [x] Run validation.", "## Notes\n`unmatched\n\n<!-- template\n## Test Evidence\nresult\n-->", False),
        ]
        for task, body, has_evidence in cases:
            with self.subTest(task=task, body=body), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                story = root / "story.md"
                write(story, f"## Tasks\n{task}\n{body}")
                metadata = VALIDATOR_MODULE.parse_story_metadata(story)
                self.assertEqual(metadata.metadata_failures, [])
                failures = VALIDATOR_MODULE.check_checked_tasks(root, story, [], metadata)
                self.assertEqual(not failures, has_evidence, failures)

    def test_comment_tail_cannot_introduce_a_heading_or_file_list_row(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / "story.md"
            write(story, "## Tasks\n- [x] Run validation.\n## Notes\n"
                  "<!-- template -->## Test Evidence\nExample only.\n"
                  "## File List\n<!-- template -->- `ghost.md`\n"
                  "<!-- multiline\n-->- `also-ghost.md`\n")
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)
            self.assertEqual(metadata.file_list, {})
            self.assertFalse(metadata.evidence_text.strip())
            self.assertEqual(len(VALIDATOR_MODULE.check_checked_tasks(root, story, [], metadata)), 1)

    def test_unclosed_html_comment_reports_its_source_line(self) -> None:
        _, failures = VALIDATOR_MODULE.scan_semantic_lines(
            "## Test Evidence\n<!-- template\n## Tasks\n- [x] Run validation."
        )
        self.assertEqual(failures, ["unterminated HTML comment opened at line 2"])

    def test_fenced_and_indented_blockers_do_not_supply_checked_task_evidence(self) -> None:
        message = "Blocker recorded by the reviewer."
        examples = [("fenced", f"```md\n{message}\n```"), ("indented", "    " + message)]
        for case, evidence in [("prose", message), *examples]:
            with self.subTest(case=case), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                story = root / "story.md"
                story.write_text(
                    f"## Tasks\n- [x] Run validation.\n## Test Evidence\n\n{evidence}\n",
                    encoding="utf-8",
                )
                metadata = VALIDATOR_MODULE.parse_story_metadata(story)
                failures = VALIDATOR_MODULE.check_checked_tasks(root, story, [], metadata)
                self.assertEqual(metadata.checked_tasks, [(2, "Run validation.")])
                if case == "prose":
                    self.assertIn(message, metadata.evidence_text)
                    self.assertEqual(failures, [])
                else:
                    self.assertFalse(metadata.evidence_text.strip())
                    self.assertEqual(len(failures), 1)
                    self.assertIn("checked task lacks evidence in story.md:2", failures[0])

    def test_indented_example_is_not_parsed_as_document_structure(self) -> None:
        text = (
            "---\n"
            "story_id: '9.7'\n"
            "---\n\n"
            "# Story 9.7: Indented example fixture\n\n"
            "## Examples\n\n"
            "    ## File List\n"
            "    - `indented-fake.md`\n"
            "    ## Tasks\n"
            "    - [x] Update `src/indented-fake.txt`.\n\n"
            "## File List\n\n"
            "- `real.md`\n\n"
            "## Tasks\n\n"
            "- [x] Update `real.md`.\n"
        )

        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "spec-9-7-indented-fixture.md"
            write(story, text)
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

        self.assertEqual(metadata.file_list, {"real.md": ""})
        self.assertEqual([task for _, task in metadata.checked_tasks], ["Update `real.md`."])
        self.assertEqual(metadata.notices, [])
        self.assertEqual(metadata.metadata_failures, [])

    def test_indented_continuation_of_a_list_item_keeps_its_meaning(self) -> None:
        """Only a real indented code block is dropped, not list continuation text."""
        text = (
            "## File List\n\n"
            "- `real.md`\n\n"
            "    Continuation prose for the entry above.\n\n"
            "- `second.md`\n"
        )

        self.assertEqual(
            VALIDATOR_MODULE.extract_story_file_list(
                VALIDATOR_MODULE.extract_sections(text).get("file list", "")
            ),
            {"real.md": "", "second.md": ""},
        )

    def test_empty_task_section_does_not_demote_checked_tasks_to_notices(self) -> None:
        """A present-but-empty task section must not turn checked work into a notice.

        The failure also has to say which state it is: an empty recognized section is
        not "no recognized task heading matched", and claiming so was itself false.
        """
        for case, text in (
            ("empty section", "## Tasks\n\n## Completion Notes\n\n- [x] Update `src/owned.txt`.\n"),
            (
                "unchecked-only section",
                "## Tasks\n\n- [ ] Pending work.\n\n## Completion Notes\n\n"
                "- [x] Update `src/owned.txt`.\n",
            ),
        ):
            with self.subTest(case=case):
                tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(text)

                self.assertEqual(tasks, [])
                self.assertEqual(len(failures), 1)
                self.assertIn(
                    "checked items were found outside every recognized task section",
                    failures[0],
                )
                self.assertIn("src/owned.txt", failures[0])
                self.assertNotIn("no recognized task heading matched", failures[0])
                self.assertEqual(len(notices), 1)

    def test_level_one_task_heading_does_not_open_a_task_section(self) -> None:
        """`# Tasks` is a document title; opening a section there closed on nothing."""
        text = "# Tasks\n\n## Verification\n\n- [x] Update `src/owned.txt`.\n"

        tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(text)

        self.assertEqual(tasks, [])
        self.assertEqual(len(failures), 1)
        self.assertIn("no recognized task heading matched", failures[0])

    def test_checked_items_are_collected_from_every_list_marker(self) -> None:
        for marker in ("-", "*", "+", "1.", "2)"):
            with self.subTest(marker=marker):
                tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(
                    f"## Tasks\n\n{marker} [x] Update `src/owned.txt`.\n"
                )

                self.assertEqual(tasks, [(3, "Update `src/owned.txt`.")])
                self.assertEqual(failures, [])
                self.assertEqual(notices, [])

    def test_nested_recognized_task_heading_keeps_the_outer_section_open(self) -> None:
        text = (
            "## Tasks & Acceptance\n\n"
            "### Tasks\n\n"
            "- [x] Update `src/nested.txt`.\n\n"
            "### Acceptance Criteria\n\n"
            "- [x] Update `src/sibling.txt`.\n\n"
            "## Verification\n\n"
            "- [x] Update `src/outside.txt`.\n"
        )

        tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(text)

        self.assertEqual(
            [task for _, task in tasks],
            ["Update `src/nested.txt`.", "Update `src/sibling.txt`."],
        )
        self.assertEqual(failures, [])
        self.assertEqual(len(notices), 1)
        self.assertIn("src/outside.txt", notices[0])

    def test_suffixed_task_headings_are_recognized(self) -> None:
        for heading in (
            "## Tasks & Acceptance -- loop 2",
            "### Tasks / Subtasks (revised)",
            "## Tasks: execution",
        ):
            with self.subTest(heading=heading):
                tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(
                    f"{heading}\n\n- [x] Update `src/owned.txt`.\n"
                )

                self.assertEqual(tasks, [(3, "Update `src/owned.txt`.")])
                self.assertEqual(failures, [])
                self.assertEqual(notices, [])

    def test_unrelated_heading_sharing_a_task_prefix_is_not_a_task_section(self) -> None:
        self.assertFalse(VALIDATOR_MODULE.is_task_heading("taskset overview"))
        self.assertTrue(VALIDATOR_MODULE.is_task_heading("tasks"))

    def test_nested_frontmatter_keys_are_not_promoted_to_the_document(self) -> None:
        values, failures, invalid = VALIDATOR_MODULE.extract_frontmatter(
            "---\n"
            "story_id: '9.7'\n"
            "context:\n"
            "  story_id: '1.1'\n"
            "  nested: 'value'\n"
            "---\n\n"
            "# Story 9.7: Nested frontmatter fixture\n"
        )

        self.assertEqual(values["story_id"], "9.7")
        self.assertNotIn("nested", values)
        self.assertEqual(failures, [])
        self.assertEqual(invalid, set())

    def test_unterminated_frontmatter_is_reported(self) -> None:
        values, failures, _ = VALIDATOR_MODULE.extract_frontmatter(
            "---\nstory_id: '9.7'\n\n## File List\n\n- `real.md`\n"
        )

        self.assertEqual(
            failures,
            ["unterminated YAML frontmatter: the opening '---' has no closing '---' line"],
        )
        self.assertEqual(values.get("story_id"), "9.7")

    def test_frontmatter_boundaries_agree_across_parsers(self) -> None:
        text = (
            "\ufeff---\n"
            "title: 'Story 9.7: a --- b'\n"
            "story_id: '9.7'\n"
            "---\n\n"
            "## File List\n\n"
            "- `real.md`\n"
        )

        values, failures, _ = VALIDATOR_MODULE.extract_frontmatter(text)
        sections = VALIDATOR_MODULE.extract_sections(text)

        self.assertEqual(values["title"], "Story 9.7: a --- b")
        self.assertEqual(values["story_id"], "9.7")
        self.assertEqual(failures, [])
        self.assertEqual(sections.get("file list", "").strip(), "- `real.md`")

    def test_double_quoted_scalar_escapes_are_resolved(self) -> None:
        cases = (
            ('"a\\"b"', 'a"b'),
            ('"line\\nbreak"', "line\nbreak"),
            ('"c:\\\\path"', "c:\\path"),
            ('"\\u00e9"', "\u00e9"),
        )
        for raw, expected in cases:
            with self.subTest(raw=raw):
                self.assertEqual(VALIDATOR_MODULE.parse_frontmatter_scalar(raw), expected)

    def test_empty_and_conflicting_explicit_story_ids_fail_closed(self) -> None:
        empty_id, empty_failures = VALIDATOR_MODULE.extract_story_id(
            {"story_id": "  "}, "# Story 1.1: Fixture\n", "1-1-fixture.md"
        )
        conflicting_id, conflicting_failures = VALIDATOR_MODULE.extract_story_id(
            {"story_id": "9.7"}, "# Story 9.9: Fixture\n", "9-8-fixture.md"
        )

        self.assertEqual(empty_id, "")
        self.assertIn("empty explicit story_id", empty_failures[0])
        self.assertEqual(conflicting_id, "")
        self.assertIn("H1=9.9", conflicting_failures[0])
        self.assertIn("filename=9.8", conflicting_failures[0])

    def test_padded_story_identities_normalize_and_still_match(self) -> None:
        story_id, failures = VALIDATOR_MODULE.extract_story_id(
            {"story_id": "09-07"}, "# Story 9.7: Fixture\n", "9-7-fixture.md"
        )
        matcher = VALIDATOR_MODULE.story_id_pattern("09.07")

        self.assertEqual(story_id, "9.7")
        self.assertEqual(failures, [])
        self.assertIsNotNone(matcher.search("fix(9.7): canonical"))
        self.assertIsNotNone(matcher.search("fix(09.07): padded"))
        self.assertIsNone(matcher.search("chore: bump to 19.7"))
        self.assertIsNone(matcher.search("chore: release 1.09.07"))

    def test_disposition_prose_and_thematic_breaks_are_not_malformed(self) -> None:
        sha = "a" * 40
        body = (
            "Explanatory prose about the declarations.\n"
            "- A prose bullet naming `eng/validate-story-artifacts.py` for context.\n"
            "---\n"
            "* * *\n"
            f"- `{sha}` | `shared` | shared infrastructure update\n"
        )

        dispositions, failures = VALIDATOR_MODULE.extract_commit_scope_dispositions(body)

        self.assertEqual(dispositions, {sha: ("shared", "shared infrastructure update")})
        self.assertEqual(failures, [])

    def test_declaration_attempts_with_other_markers_are_reported_malformed(self) -> None:
        sha = "b" * 40
        for row in (
            f"* `{sha}` | `shared` | reason",
            f"+ `{sha}` | `shared` | reason",
            f"`{sha}` | `shared` | reason",
            f"- `{sha}` `shared` reason",
        ):
            with self.subTest(row=row):
                dispositions, failures = VALIDATOR_MODULE.extract_commit_scope_dispositions(
                    row + "\n"
                )

                self.assertEqual(dispositions, {})
                self.assertEqual(len(failures), 1)
                self.assertIn(
                    "malformed Commit Scope Dispositions declaration", failures[0]
                )

    def test_malformed_declaration_echo_is_escaped(self) -> None:
        row = "- `1234` | `shared` | reason\x1b[31m"

        _, failures = VALIDATOR_MODULE.extract_commit_scope_dispositions(row + "\n")

        self.assertEqual(len(failures), 1)
        self.assertIn(json.dumps(row), failures[0])

    def test_commit_scope_dispositions_heading_level_is_exact(self) -> None:
        sha = "c" * 40
        text = (
            "---\n"
            "story_id: '9.7'\n"
            "---\n\n"
            "# Story 9.7: Heading level fixture\n\n"
            "### Commit Scope Dispositions\n\n"
            f"- `{sha}` | `shared` | shared infrastructure update\n"
        )

        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "spec-9-7-heading-fixture.md"
            write(story, text)
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

        self.assertIn(
            "Commit Scope Dispositions must be a level-2 heading",
            "\n".join(metadata.commit_scope_disposition_failures),
        )

    def test_format_git_path_uses_one_escaping_boundary(self) -> None:
        for path in ('notes/\u00e9"quote.txt', "notes/\u00e9\x1b.txt", "notes/ \u00e9 "):
            with self.subTest(path=path):
                self.assertEqual(
                    VALIDATOR_MODULE.format_git_path(path),
                    json.dumps(path, ensure_ascii=True),
                )
        self.assertEqual(
            VALIDATOR_MODULE.format_git_path("notes/\u00e9.txt"), "notes/\u00e9.txt"
        )

    def test_every_git_invocation_routes_through_the_module_boundary(self) -> None:
        """Tests substitute one module attribute; no caller may bypass it.

        Patching the stdlib `subprocess` module instead is process-wide and unsafe
        under a parallel runner, so the indirection itself is pinned here. The check is
        structural rather than textual: counting occurrences in the source broke on any
        comment or docstring that named the call.
        """
        tree = ast.parse(VALIDATOR.read_text(encoding="utf-8"))
        enclosing: dict[int, str] = {}
        for node in ast.walk(tree):
            if isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef)):
                for child in ast.walk(node):
                    enclosing.setdefault(id(child), node.name)
        callers = {
            enclosing.get(id(node), "<module>")
            for node in ast.walk(tree)
            if isinstance(node, ast.Call)
            and isinstance(node.func, ast.Attribute)
            and node.func.attr == "run"
            and isinstance(node.func.value, ast.Name)
            and node.func.value.id == "subprocess"
        }

        self.assertEqual(callers, {"run_subprocess"})

    def test_indented_block_scalar_delimiter_does_not_end_frontmatter(self) -> None:
        """A `---` inside a block scalar is content; only a column-zero one delimits.

        Accepting an indented delimiter dropped every key after it -- including
        `story_id`, whose loss falls back to inference with no failure at all.
        """
        text = (
            "---\n"
            "description: |\n"
            "  Example spec body:\n"
            "  ---\n"
            "  title: 'Story 1.1: not this document'\n"
            "story_id: '9.7'\n"
            "---\n\n"
            "# Story 9.7: Block scalar fixture\n\n"
            "## File List\n\n"
            "- `real.md`\n"
        )

        values, failures, _ = VALIDATOR_MODULE.extract_frontmatter(text)
        sections = VALIDATOR_MODULE.extract_sections(text)

        self.assertEqual(values["story_id"], "9.7")
        self.assertEqual(failures, [])
        self.assertEqual(sections.get("file list", "").strip(), "- `real.md`")
        self.assertEqual(
            VALIDATOR_MODULE.extract_story_id(values, text, "spec-9-7-fixture.md"),
            ("9.7", []),
        )

    def test_unterminated_fence_is_reported_rather_than_truncating(self) -> None:
        text = (
            "---\n"
            "story_id: '9.7'\n"
            "---\n\n"
            "# Story 9.7: Unterminated fence fixture\n\n"
            "```markdown\n"
            "## File List\n"
            "- `swallowed.md`\n"
        )

        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "spec-9-7-fence-fixture.md"
            write(story, text)
            metadata = VALIDATOR_MODULE.parse_story_metadata(story)

        self.assertEqual(metadata.file_list, {})
        self.assertIn(
            "unterminated fenced code block opened at line 7",
            "\n".join(metadata.metadata_failures),
        )

    def test_unreadable_story_artifact_is_reported_rather_than_raising(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            undecodable = Path(temp) / "spec-9-7-binary-fixture.md"
            undecodable.write_bytes(b"---\nstory_id: '9.7'\n---\n\n# Story 9.7: caf\xe9\n")
            missing = Path(temp) / "spec-9-7-absent-fixture.md"

            for case, story in (("undecodable", undecodable), ("missing", missing)):
                with self.subTest(case=case):
                    metadata = VALIDATOR_MODULE.parse_story_metadata(story)

                    self.assertEqual(metadata.file_list, {})
                    self.assertEqual(metadata.story_id, "")
                    self.assertIn(
                        "story artifact cannot be read as UTF-8 text",
                        "\n".join(metadata.metadata_failures),
                    )

    def test_out_of_range_codepoint_escape_does_not_raise(self) -> None:
        for raw, expected in (
            ('"\\U0011FFFF"', "U0011FFFF"),
            ('"\\Uffffffff"', "Uffffffff"),
            ('"\\U0001F600"', "\U0001f600"),
        ):
            with self.subTest(raw=raw):
                self.assertEqual(VALIDATOR_MODULE.parse_frontmatter_scalar(raw), expected)

    def test_tab_indented_example_is_not_parsed_as_document_structure(self) -> None:
        """A tab is four columns of indentation, so a tab-indented example is an example."""
        text = (
            "## Examples\n\n"
            "\t## File List\n"
            "\t- `tab-injected.md`\n\n"
            "## File List\n\n"
            "- `real.md`\n"
        )

        self.assertEqual(
            VALIDATOR_MODULE.extract_story_file_list(
                VALIDATOR_MODULE.extract_sections(text).get("file list", "")
            ),
            {"real.md": ""},
        )

    def test_top_level_review_findings_without_a_task_section_is_silent(self) -> None:
        """Reviewer bookkeeping is excluded whether or not a task section is open.

        Seven repository artifacts carry a top-level `## Review Findings` with no task
        section before it; losing this exclusion turns each of them into a hard failure.
        """
        text = (
            "# Story 11.13: Fixture\n\n"
            "## Review Findings\n\n"
            "- [x] [Review][Patch] Update `src/review-only.txt`.\n\n"
            "### Follow-up\n\n"
            "- [x] [Review][Defer] Update `src/deferred-only.txt`.\n"
        )

        tasks, failures, notices = VALIDATOR_MODULE.extract_checked_tasks(text)

        self.assertEqual(tasks, [])
        self.assertEqual(failures, [])
        self.assertEqual(notices, [])

    def test_checked_task_failures_escape_author_controlled_text(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            story = root / "spec-9-7-escaping\u2028fixture.md"
            write(story, "# Story 9.7: Escaping fixture\n")
            lacks_evidence = "Update the report\x1b[2J | pipe"
            deferred = (
                "[Review][Defer] Update `src/does-not-exist.txt` -- deferred, "
                "pre-existing\x1b[2J | pipe"
            )
            metadata = VALIDATOR_MODULE.StoryMetadata(
                baseline_commit="0" * 40,
                story_id="9.7",
                metadata_failures=[],
                file_list={},
                unrelated={},
                blockers={},
                commit_scope_dispositions={},
                commit_scope_disposition_failures=[],
                checked_tasks=[(3, lacks_evidence), (4, deferred)],
                notices=[],
                evidence_text="",
            )

            failures = VALIDATOR_MODULE.check_checked_tasks(root, story, [], metadata)

            rendered = "\n".join(failures)
            self.assertIn("checked task lacks evidence", rendered)
            self.assertIn("deferred review task cites nonexistent path", rendered)
            self.assertIn(f"lacks evidence in {json.dumps(story.name)}:3:", rendered)
            self.assertIn(f"nonexistent path in {json.dumps(story.name)}:4:", rendered)
            self.assertNotIn("\u2028", rendered)
            self.assertIn(json.dumps(lacks_evidence), rendered)
            self.assertIn(json.dumps(deferred), rendered)
            self.assertNotIn("\x1b", rendered)

    def test_unresolvable_base_override_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            baseline = init_repo(root)
            story_path = "_bmad-output/implementation-artifacts/1-1-validator-fixture.md"
            write(
                root / story_path,
                story_text(baseline=baseline, file_list=f"- `{story_path}`"),
            )
            write(root / "README.md", "unstaged\n")

            result = run(
                [
                    sys.executable,
                    str(VALIDATOR),
                    "--project-root",
                    str(root),
                    "--story",
                    story_path,
                    "--base",
                    "missing-baseline",
                    "--skip-sentinel",
                ],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn("--base ref cannot be used", result.stderr)
            self.assertNotIn("Traceback", result.stderr)


class ClassifiedUnrelatedTests(unittest.TestCase):
    """Pin the classification-as-evidence mechanism.

    The story author writes the Documented Unrelated section, so this set grants evidence
    from prose the author controls. Every bound on it must be independently load-bearing.
    """

    @staticmethod
    def _module():
        import importlib.util

        spec = importlib.util.spec_from_file_location("story_artifact_validator", VALIDATOR)
        module = importlib.util.module_from_spec(spec)
        sys.modules["story_artifact_validator"] = module
        spec.loader.exec_module(module)
        return module

    def setUp(self) -> None:
        self.validator = self._module()

    def test_classified_directory_covers_nested_paths(self) -> None:
        covered = self.validator.path_is_classified_unrelated(
            "references/Hexalith.Builds/Props/Directory.Packages.props",
            {"references/Hexalith.Builds"},
        )
        self.assertTrue(covered)

    def test_report_reason_uses_the_most_specific_matching_path(self) -> None:
        entries = [("dir/parent", "parent"), ("dir/parent/child/", "child"),
                   ("dir/parent/child/file", "file")]
        for ordered in (entries, list(reversed(entries))):
            classified = dict(ordered)
            for path, expected in (
                ("dir/parent/child/file", "file"),
                ("dir/parent/child/other", "child"),
                ("dir/parent/childish/file", "parent"),
                ("dir/parental/file", ""),
            ):
                with self.subTest(path=path, order=list(classified)):
                    self.assertEqual(self.validator.classified_path_reason(path, classified), expected)

    def test_classification_matches_whole_segments_only(self) -> None:
        """`references/Hexalith.BuildsExtra` is not covered by `references/Hexalith.Builds`."""
        covered = self.validator.path_is_classified_unrelated(
            "references/Hexalith.BuildsExtra/x.cs",
            {"references/Hexalith.Builds"},
        )
        self.assertFalse(covered)

    def test_trailing_slash_classification_covers_the_same_paths(self) -> None:
        for entry in ("references/Hexalith.Builds", "references/Hexalith.Builds/"):
            with self.subTest(entry=entry):
                self.assertTrue(
                    self.validator.path_is_classified_unrelated(
                        "references/Hexalith.Builds/Props/Directory.Packages.props",
                        {entry},
                    )
                )

    def test_cli_unrelated_normalizes_a_trailing_slash(self) -> None:
        classified = self.validator.parse_cli_unrelated(
            REPO_ROOT,
            ["references/Hexalith.Builds/"],
            ["accepted submodule drift"],
        )

        self.assertEqual(
            classified,
            {"references/Hexalith.Builds": "accepted submodule drift"},
        )

    def test_top_level_directory_classification_is_refused(self) -> None:
        """One `src` bullet must not exempt every path beneath it."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            write(root / "src/real.cs", "// real\n")
            git(root, "add", "src/real.cs")
            git(root, "commit", "-m", "add src")

            usable = self.validator.usable_classified_paths(
                root, {"src": "pre-existing", "src/real.cs": "pre-existing"}, set()
            )

            self.assertNotIn("src", usable)
            self.assertIn("src/real.cs", usable)

    def test_top_level_directory_classification_is_refused_without_workdir_dir(self) -> None:
        """Refuse bare `src` even when the working-tree directory is gone but paths remain tracked."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            write(root / "src/real.cs", "// real\n")
            git(root, "add", "src/real.cs")
            git(root, "commit", "-m", "add src")
            # Remove the working-tree directory without untracking: is_dir() alone would miss this.
            import shutil

            shutil.rmtree(root / "src")

            usable = self.validator.usable_classified_paths(
                root, {"src": "pre-existing"}, set()
            )

            self.assertNotIn("src", usable)

    def test_bare_top_level_in_changed_refused_when_tracked_listing_fails(self) -> None:
        """When git ls-files fails, a bare name present only in `changed` must not be usable."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            # No git repository → the index cannot confirm the path.
            usable = self.validator.usable_classified_paths(
                root, {"src": "pre-existing"}, {"src"}
            )
            self.assertNotIn("src", usable)

    def test_classification_of_an_unreal_path_is_refused(self) -> None:
        """A story must not account for a fabricated path by inventing a bullet for it."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)

            usable = self.validator.usable_classified_paths(
                root, {"src/ghost.cs": "pre-existing"}, set()
            )
            self.assertEqual(usable, set())

            dirty = self.validator.usable_classified_paths(
                root, {"src/ghost.cs": "pre-existing"}, {"src/ghost.cs"}
            )
            self.assertEqual(dirty, {"src/ghost.cs"})

    def _run_story(self, root: Path, unrelated_section: str, task: str) -> subprocess.CompletedProcess[str]:
        baseline = init_repo(root)
        write(root / "references/Hexalith.Builds/Props/Directory.Packages.props", "<Project />\n")
        git(root, "add", "references/Hexalith.Builds/Props/Directory.Packages.props")
        git(root, "commit", "-m", "add builds")
        write(
            root / "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
            story_text(baseline=baseline, file_list="- `README.md` - test evidence.", tasks=task)
            + unrelated_section,
        )
        return run(
            [
                sys.executable,
                str(VALIDATOR),
                "--project-root",
                str(root),
                "--story",
                "_bmad-output/implementation-artifacts/1-1-validator-fixture.md",
                "--changed-file",
                "README.md",
                "--skip-sentinel",
            ],
            root,
        )

    def test_classified_path_counts_as_evidence_end_to_end(self) -> None:
        task = (
            "- [x] [Review][Patch] Fix: update "
            "`references/Hexalith.Builds/Props/Directory.Packages.props` for the pin."
        )
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            result = self._run_story(
                root,
                "\n### Documented Unrelated Workspace State\n\n"
                "- `references/Hexalith.Builds` - accepted submodule drift.\n",
                task,
            )
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            result = self._run_story(root, "", task)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(
                "references/Hexalith.Builds/Props/Directory.Packages.props", result.stderr
            )

    def test_classified_basename_counts_as_evidence(self) -> None:
        """Pins the classified_unrelated contribution to the basename evidence set."""
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            result = self._run_story(
                root,
                "\n### Documented Unrelated Workspace State\n\n"
                "- `references/Hexalith.Builds/Props/Directory.Packages.props`"
                " - accepted submodule drift.\n",
                "- [x] [Review][Patch] Fix: update `Directory.Packages.props` for the pin.",
            )
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


class ReviewLoop10HardeningTests(unittest.TestCase):
    """Regressions for the review-loop-10 parser, exclusion and report fixes.

    Every guard here was reverted one at a time and re-run; each is caught.
    """

    story_path = "_bmad-output/implementation-artifacts/story-loop10.md"

    def setUp(self) -> None:
        self.validator = VALIDATOR_MODULE

    # --- document structure -------------------------------------------------

    def test_indented_example_under_a_list_item_does_not_open_a_real_section(self) -> None:
        """An authoring example must never inject File List entries.

        The heading matcher used to run on `line.strip()`, so a four-space example
        nested under a numbered instruction opened a live `## File List` whose entries
        merged into the canonical one -- letting a path that only ever appeared in
        prose account for a real changed file.
        """
        text = (
            "---\nstory_id: '1.1'\nbaseline_commit: 'abc'\n---\n\n"
            "## Design Notes\n\n"
            "1. An authoring example follows:\n\n"
            "    ## File List\n\n"
            "    - `injected/path.md`\n\n"
            "## File List\n\n"
            "- `real/path.md`\n"
        )
        sections = self.validator.extract_sections(text)
        entries = self.validator.extract_story_file_list(sections.get("file list", ""))
        self.assertEqual(list(entries), ["real/path.md"])

    def test_top_level_indented_example_stays_ignored(self) -> None:
        """The list-indent fix must not reopen the plain indented-code case."""
        text = (
            "---\nstory_id: '1.1'\nbaseline_commit: 'abc'\n---\n\n"
            "## Design Notes\n\nAn authoring example follows:\n\n"
            "    ## File List\n\n    - `injected/path.md`\n\n"
            "## File List\n\n- `real/path.md`\n"
        )
        sections = self.validator.extract_sections(text)
        entries = self.validator.extract_story_file_list(sections.get("file list", ""))
        self.assertEqual(list(entries), ["real/path.md"])

    def test_deeply_indented_example_inside_a_list_is_example_content(self) -> None:
        """An example at the list's content column plus four is an indented code block."""
        text = (
            "---\nstory_id: '1.1'\nbaseline_commit: 'abc'\n---\n\n"
            "## Design Notes\n\n"
            "1. Example:\n\n"
            "       - `deep/example.md`\n\n"
            "## File List\n\n- `real/path.md`\n"
        )
        sections = self.validator.extract_sections(text)
        self.assertNotIn("deep/example.md", sections.get("design notes", ""))

    def test_nested_bullets_inside_a_list_keep_their_meaning(self) -> None:
        """The example threshold is measured from the list's content column.

        Measuring it from column zero instead would swallow every ordinary nested
        bullet and wrapped list continuation as example content.
        """
        text = (
            "---\nstory_id: '1.1'\nbaseline_commit: 'abc'\n---\n\n"
            "## Tasks / Subtasks\n\n"
            "- [x] Outer task\n\n"
            "    - [x] Nested task that must stay visible\n"
        )
        tasks, _, _ = self.validator.extract_checked_tasks(text)
        self.assertTrue(
            any("Nested task that must stay visible" in line for _, line in tasks),
            tasks,
        )

    def test_a_second_dispositions_heading_at_another_level_fails_closed(self) -> None:
        """`extract_sections` merges every occurrence, so every one must be levelled.

        Validating only the first occurrence let a later `### Commit Scope
        Dispositions` contribute live declarations the pinned-heading guard never saw.
        """
        with tempfile.TemporaryDirectory() as temp:
            story = Path(temp) / "story.md"
            write(
                story,
                "---\nstory_id: '1.1'\nbaseline_commit: 'abc'\n---\n\n"
                "## Commit Scope Dispositions\n\n"
                "- `" + "a" * 40 + "` | `shared` | legitimate row\n\n"
                "### Commit Scope Dispositions\n\n"
                "- `" + "b" * 40 + "` | `shared` | smuggled row\n\n"
                "## File List\n\n- `a.md`\n",
            )
            metadata = self.validator.parse_story_metadata(story)
            self.assertTrue(
                any(
                    "must be a level-2 heading" in failure
                    for failure in metadata.commit_scope_disposition_failures
                ),
                metadata.commit_scope_disposition_failures,
            )

    def test_html_comment_in_the_dispositions_section_is_not_a_declaration(self) -> None:
        """The shipped scaffold explains the grammar using the row delimiter itself."""
        dispositions, failures = self.validator.extract_commit_scope_dispositions(
            "<!-- Each declaration must contain a SHA, a kind, and\n"
            "     a non-empty reason, separated by ` | `. -->\n"
        )
        self.assertEqual(dispositions, {})
        self.assertEqual(failures, [])

    def test_historical_spec_template_dispositions_scaffold_parses(self) -> None:
        """Replay the dispositions scaffold the migrated records were built with."""
        for skill_root in (".agents", ".claude"):
            template = f"{skill_root}/skills/bmad-build/spec-template.md"
            with self.subTest(mirror=skill_root):
                historical = git(REPO_ROOT, "show", f"{V6_BUILD_TEMPLATE_REVISION}:{template}")
                self.assertEqual(historical.returncode, 0, historical.stderr)
                sections = self.validator.extract_sections(historical.stdout)
                self.assertIn("commit scope dispositions", sections)
                _, failures = self.validator.extract_commit_scope_dispositions(
                    sections["commit scope dispositions"]
                )
                self.assertEqual(failures, [], failures)

    # --- exclusions ---------------------------------------------------------

    def test_default_exclusions_cover_repository_root_directories(self) -> None:
        """`fnmatch` cannot match an absent leading segment, so `**/bin/**` missed root."""
        patterns = self.validator.DEFAULT_EXCLUDE_PATTERNS
        for path in ("bin/Debug/x.dll", "obj/x.g.cs", "node_modules/y", "docs/_site"):
            with self.subTest(path=path):
                self.assertTrue(self.validator.is_excluded(path, patterns))

    def test_exclusions_do_not_over_match_similarly_named_paths(self) -> None:
        for path in ("binary/keep.cs", "obj.txt", "src/real.cs"):
            with self.subTest(path=path):
                self.assertFalse(
                    self.validator.is_excluded(path, self.validator.DEFAULT_EXCLUDE_PATTERNS)
                )

    # --- CLI ----------------------------------------------------------------

    def test_unrelated_and_reason_must_pair(self) -> None:
        """A mistyped escape hatch classified the wrong path with the wrong reason."""
        self.assertTrue(self.validator.cli_unrelated_failures(["a"], ["r1", "r2"]))
        self.assertTrue(self.validator.cli_unrelated_failures(["a", "b"], ["r1"]))
        self.assertTrue(self.validator.cli_unrelated_failures(["a"], ["  "]))
        self.assertEqual(self.validator.cli_unrelated_failures(["a"], ["r1"]), [])
        self.assertEqual(self.validator.cli_unrelated_failures(["a"], []), [])

    # --- identity -----------------------------------------------------------

    def test_lone_surrogate_escape_is_rejected_rather_than_built(self) -> None:
        """A surrogate passes `chr` but cannot be encoded for a subprocess argument."""
        resolved = self.validator.unescape_double_quoted("\\uD800")
        self.assertNotIn("\ud800", resolved)

    # --- determinism --------------------------------------------------------

    def test_classified_heading_order_is_stable(self) -> None:
        """A reviewable report must render the same bytes on every run."""
        self.assertIsInstance(self.validator.DOCUMENTED_UNRELATED_HEADINGS, tuple)
        self.assertIsInstance(self.validator.DOCUMENTED_BLOCKER_HEADINGS, tuple)


class RepositoryIntegrityTests(unittest.TestCase):
    """Git-backed fixtures for the maintained Epic 11 corpus contract."""

    @staticmethod
    def artifact(story_id: str, status: str = "done", extra: str = "", tasks: str = "- [x] Done") -> str:
        number = re.match(r"11\.(\d+)", story_id).group(1)
        return (
            "---\n"
            f"title: 'Story {story_id}: Fixture'\nstatus: '{status}'\n{extra}---\n\n"
            f"# Story {story_id}: Fixture\n\n## Tasks & Acceptance\n\n{tasks}\n\n"
            f"## Code Map\n\n- `src/story-{number}.txt` -- delivery.\n"
        )

    def make_fixture(self, root: Path) -> dict[str, object]:
        baseline = init_repo(root)
        impl = root / "_bmad-output/implementation-artifacts"
        planning = root / "_bmad-output/planning-artifacts"
        rows: list[str] = ["  epic-11: in-progress", "  epic-11-retrospective: optional"]
        children: list[str] = []
        paths: dict[str, Path] = {}
        for story_id, filename in VALIDATOR_MODULE.EPIC_11_CHILD_ARTIFACTS.items():
            key = VALIDATOR_MODULE.EPIC_11_CHILD_QUEUE_KEYS[story_id]
            rows.append(f"  {key}: done")
            children.append(f"- **{story_id} — Fixture (`{filename}`, done).**")
            paths[story_id] = impl / filename
            write(paths[story_id], self.artifact(story_id))
        planning_rows: list[str] = []
        for number in range(25, 33):
            story_id = f"11.{number}"
            status = "in-progress" if number == 32 else "done"
            rows.append(f"  11-{number}-story: {status}")
            paths[story_id] = impl / f"spec-11-{number}-story.md"
            write(paths[story_id], self.artifact(story_id, status))
            write(root / f"src/story-{number}.txt", "delivery\n")
            planning_rows.extend(
                [f"### Story {story_id}: Fixture", "", f"**Status:** {status}.", ""]
            )
        write(
            impl / "spec-11-25-eventstore-3-106-evidence-reconciliation.md",
            "---\ntitle: 'Reconcile successor evidence'\nstatus: 'in-review'\n---\n",
        )
        write(impl / "epic-11-retro-2026-09-10.md", "# Historical retrospective\n")
        actions: list[str] = []
        for index, (action_id, story_id) in enumerate(
            VALIDATOR_MODULE.EPIC_11_ACTION_STORIES.items(), start=1
        ):
            number = story_id.split(".")[1]
            status = "open" if index in {1, 8} else "done"
            actions.extend(
                [
                    f'  - id: "{action_id}"',
                    "    epic: 11",
                    f"    status: {status}",
                    *([f'    closed: "2026-09-{14 + index:02d}"'] if status == "done" else []),
                    f'    implementation_story: "{story_id}"',
                    '    ref: "_bmad-output/implementation-artifacts/epic-11-retro-2026-09-10.md"',
                    "    evidence:",
                    f'      - "_bmad-output/implementation-artifacts/spec-11-{number}-story.md"',
                ]
            )
        write(
            impl / "sprint-status.yaml",
            "development_status:\n" + "\n".join(rows) + "\naction_items:\n" + "\n".join(actions) + "\n",
        )
        write(planning / "epics.md", "# Epics\n\n" + "\n".join(children + planning_rows))
        git(root, "add", ".")
        committed = git(root, "commit", "-m", "test: materialize integrity fixture")
        self.assertEqual(committed.returncode, 0, committed.stdout + committed.stderr)
        return {
            "baseline": baseline,
            "head": git(root, "rev-parse", "HEAD").stdout.strip(),
            "impl": impl,
            "planning": planning,
            "paths": paths,
        }

    def assert_mutation(self, mutation, expected: str) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            mutation(root, fixture)
            failures = "\n".join(VALIDATOR_MODULE.validate_repository_integrity(root))
            self.assertIn(expected, failures, failures)

    def test_consistent_fixture_and_live_repository_pass(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            self.make_fixture(root)
            self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(root), [])
        self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(REPO_ROOT), [])

    def migrate_fixture(self, root: Path) -> tuple[str, Path, Path]:
        fixture = self.make_fixture(root)
        initiative = root / VALIDATOR_MODULE.V7_INITIATIVE
        archive = initiative / "archive-v6"
        epic = initiative / "tickets/epic-fixture"
        leaves = epic / "tickets"
        leaves.mkdir(parents=True)
        archive.mkdir()
        (fixture["impl"] / "sprint-status.yaml").rename(archive / "sprint-status.yaml")
        (fixture["planning"] / "epics.md").rename(archive / "epics.md")
        write(initiative / "initiative-frontcomposer.md",
              "---\ntype: initiative\ntitle: Fixture\nstatus: in-progress\n---\n")
        write(initiative / "tickets/tickets.toml",
              '[[epic]]\nid = 11\nslug = "epic-fixture"\ntitle = "Fixture"\n')
        write(epic / "epic-fixture.md", "---\ntype: epic\ntitle: Fixture\nstatus: in-progress\n---\n")
        entries = []
        for ref, source in fixture["paths"].items():
            entry = ref.split(".")[1]
            key = VALIDATOR_MODULE.EPIC_11_CHILD_QUEUE_KEYS.get(ref, f"11-{entry}-story")
            typed = entry if entry.isdigit() else json.dumps(entry)
            entries.append(f'''[[entry]]
id = {typed}
type = "story"
title = "Fixture"
description = "Fixture"
verify = "Fixture"
v6_key = "{key}"
''')
            target = leaves / f"story-{entry}-plan.md"
            old_path = source.relative_to(root).as_posix()
            text = source.read_text(encoding="utf-8").replace(
                "\n---\n", f"\nticket: {typed}\ntype: chore\nv6_source: '{old_path}'\n---\n", 1,
            )
            write(target, text)
            source.unlink()
        (leaves / "tickets.toml").write_text("\n".join(entries), encoding="utf-8")
        for script in ("tickets.py", "frontmatter.py"):
            script_dir = root / "_bmad/method/scripts"
            script_dir.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(REPO_ROOT / "_bmad/method/scripts" / script, script_dir / script)
        return fixture["head"], initiative, leaves

    def test_valid_v7_does_not_obey_archived_status(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            archived, initiative, leaves = self.migrate_fixture(root)
            with mock.patch.object(VALIDATOR_MODULE, "V6_MIGRATION_REVISION", archived):
                self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(root), [])
                plan = leaves / "story-32-plan.md"
                plan.write_text(
                    plan.read_text(encoding="utf-8").replace("status: 'in-progress'", "status: 'in-review'"),
                    encoding="utf-8",
                )
                self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(root), [])
                self.assertIn(b"11-32-story: in-progress", (initiative / "archive-v6/sprint-status.yaml").read_bytes())

    def test_malformed_v7_and_lost_history_fail_closed(self) -> None:
        cases = {
            "archive changed": "v6 archive epics.md differs",
            "malformed breakdown": "tickets.py status failed",
            "missing plan": "started v7 ticket 11.32 is missing its plan",
            "lost provenance": "required v6_source provenance is missing",
            "wrong v6 key": "reassigns v6_key",
            "blocked completion": "done Story 11.28 has unresolved required/review",
            "deleted corpus": "required initiative tickets/tickets.toml is missing",
        }
        for mutation, expected in cases.items():
            with self.subTest(mutation=mutation), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                archived, initiative, leaves = self.migrate_fixture(root)
                path = leaves / "story-32-plan.md"
                match mutation:
                    case "archive changed":
                        with (initiative / "archive-v6/epics.md").open("a", encoding="utf-8") as file:
                            file.write("\nchanged\n")
                    case "malformed breakdown":
                        write(leaves / "tickets.toml", "[invalid\n")
                    case "missing plan":
                        path.unlink()
                    case "lost provenance":
                        write(path, re.sub(r"(?m)^v6_source: .*\n", "", path.read_text(encoding="utf-8")))
                    case "wrong v6 key":
                        breakdown = leaves / "tickets.toml"
                        write(breakdown, breakdown.read_text(encoding="utf-8").replace('id = 32', 'id = 33'))
                        write(path, path.read_text(encoding="utf-8").replace("ticket: 32", "ticket: 33"))
                    case "blocked completion":
                        plan = leaves / "story-28-plan.md"
                        write(plan, plan.read_text(encoding="utf-8").replace("- [x] Done", "- [ ] Required"))
                    case "deleted corpus":
                        self.assertEqual(git(root, "add", ".").returncode, 0)
                        committed = git(root, "commit", "-m", "test: materialize v7 fixture")
                        self.assertEqual(committed.returncode, 0, committed.stderr)
                        shutil.rmtree(initiative)
                        self.assertEqual(git(root, "add", "-u").returncode, 0)
                with mock.patch.object(VALIDATOR_MODULE, "V6_MIGRATION_REVISION", archived):
                    failures = "\n".join(VALIDATOR_MODULE.validate_repository_integrity(root))
                    self.assertIn(expected, failures)

    def test_v7_plan_accepts_baseline_revision(self) -> None:
        baseline = "1" * 40
        text = f"---\nticket: 32\nbaseline_revision: {baseline}\n---\n"
        metadata = VALIDATOR_MODULE.parse_story_text_metadata(text, "story-plan.md")
        self.assertEqual(metadata.baseline_commit, baseline)
        conflict = text.replace("ticket: 32", f"ticket: 32\nbaseline_commit: {'2' * 40}")
        invalid = VALIDATOR_MODULE.parse_story_text_metadata(conflict, "story-plan.md")
        self.assertIn("conflicting baseline_commit and baseline_revision values", invalid.metadata_failures)

    def test_declared_epic_lifecycle_conflicts_fail_global_cli(self) -> None:
        cases = (
            *(("done", status, "99-1-story") for status in ("backlog", "ready-for-dev", "blocked", "in-progress", "review")),
            *(("backlog", status, "99-1-story") for status in ("ready-for-dev", "blocked", "in-progress", "review", "done")),
            ("done", "in-progress", "99-1A"),
            ("done", "review", "99.2B"),
        )
        for epic_status, child_status, child_key in cases:
            with self.subTest(epic=epic_status, child=child_status, key=child_key), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                fixture = self.make_fixture(root)
                sprint = fixture["impl"] / "sprint-status.yaml"
                sprint.write_text(
                    sprint.read_text(encoding="utf-8").replace(
                        "development_status:\n",
                        f"development_status:\n  epic-99: {epic_status}\n"
                        f"  {child_key}: {child_status}\n",
                    ),
                    encoding="utf-8",
                )

                result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

                self.assertEqual(result.returncode, 1)
                self.assertEqual(
                    result.stderr,
                    f"repository integrity: sprint epic-99={epic_status!r} disagrees "
                    f"with child {child_key}={child_status!r}; expected every numeric "
                    f"child to be {epic_status}\n",
                )

    def test_mixed_case_epic_key_conflict_fails_global_cli(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "development_status:\n",
                    "development_status:\n  Epic-99: done\n  99-1-story: in-progress\n",
                ),
                encoding="utf-8",
            )

            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

            self.assertEqual(result.returncode, 1)
            self.assertEqual(
                result.stderr,
                "repository integrity: sprint Epic-99='done' disagrees with child "
                "99-1-story='in-progress'; expected every numeric child to be done\n",
            )

    def test_unsupported_epic_specific_statuses_fail_global_cli(self) -> None:
        for status in ("review", "blocked", "ready-for-dev", "optional"):
            with self.subTest(status=status), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                fixture = self.make_fixture(root)
                sprint = fixture["impl"] / "sprint-status.yaml"
                sprint.write_text(
                    sprint.read_text(encoding="utf-8").replace(
                        "development_status:\n",
                        f"development_status:\n  epic-99: {status}\n  99-1-story: done\n",
                    ),
                    encoding="utf-8",
                )

                result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

                self.assertEqual(result.returncode, 1)
                self.assertEqual(
                    result.stderr,
                    "repository integrity: sprint epic-99 has unsupported epic lifecycle "
                    f"status {status!r}; expected backlog, in-progress, or done\n",
                )

    def test_done_epic_fails_after_all_numeric_children_are_deleted(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            sprint = fixture["impl"] / "sprint-status.yaml"
            text = sprint.read_text(encoding="utf-8").replace(
                "development_status:\n",
                "development_status:\n  epic-99: done\n  99-1-story: done\n"
                "  99.2A: done\n  epic-99-retrospective: done\n",
            )
            sprint.write_text(text, encoding="utf-8")
            command = [sys.executable, str(VALIDATOR), "--project-root", str(root)]
            result = run(command, root)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

            sprint.write_text(
                text.replace("  99-1-story: done\n", "").replace("  99.2A: done\n", ""),
                encoding="utf-8",
            )
            result = run(command, root)

            self.assertEqual(result.returncode, 1)
            self.assertEqual(
                result.stderr,
                "repository integrity: sprint epic-99='done' has no numeric child rows\n",
            )

    def test_epic_numeric_components_are_zero_normalized_without_integer_limits(self) -> None:
        oversized = "9" * 4301
        for epic_number, child_number in (
            (oversized, "0" + oversized),
            ("00099", "99"),
            ("99", "00099"),
            ("000", "0"),
        ):
            with self.subTest(digits=len(epic_number), leading_zero=epic_number.startswith("0")), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                fixture = self.make_fixture(root)
                sprint = fixture["impl"] / "sprint-status.yaml"
                sprint.write_text(
                    sprint.read_text(encoding="utf-8").replace(
                        "development_status:\n",
                        f"development_status:\n  epic-{epic_number}: done\n"
                        f"  {child_number}-1A: in-progress\n",
                    ),
                    encoding="utf-8",
                )

                result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

                self.assertEqual(result.returncode, 1)
                self.assertEqual(
                    result.stderr,
                    f"repository integrity: sprint epic-{epic_number}='done' disagrees "
                    f"with child {child_number}-1A='in-progress'; expected every numeric "
                    "child to be done\n",
                )

    def test_epic_lifecycle_ignores_retrospectives_actions_and_allows_pending_closure(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "development_status:\n",
                    "development_status:\n"
                    "  epic-98: backlog\n  98-1-story: backlog\n  epic-98-retrospective: done\n"
                    "  epic-99: done\n  99-1-story: done\n  099.2b: done\n"
                    "  epic-99-retrospective: optional\n  E99R-AI-1: in-progress\n"
                    "  epic-100: in-progress\n  100-1-story: done\n  100-2-story: backlog\n",
                ),
                encoding="utf-8",
            )

            result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_epic_story_action_drift_is_stable_across_roots_and_dirty_state(self) -> None:
        diagnostics = []
        rows = [
            "  epic-99: backlog", "  99-1-story: done", "  epic-98: done",
            "  98-2B: review", "  099.2b: in-progress", "  98-1A: backlog",
        ]
        for dirty in (False, True):
            with self.subTest(dirty=dirty), tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                fixture = self.make_fixture(root)
                sprint = fixture["impl"] / "sprint-status.yaml"
                sprint.write_text(
                    sprint.read_text(encoding="utf-8").replace(
                        "  epic-11: in-progress", "  epic-11: done"
                    ).replace(
                        "development_status:\n",
                        "development_status:\n" + "\n".join(reversed(rows) if dirty else rows) + "\n",
                    ),
                    encoding="utf-8",
                )
                story = fixture["paths"]["11.28"]
                story.write_text(
                    story.read_text(encoding="utf-8").replace("status: 'done'", "status: 'review'"),
                    encoding="utf-8",
                )
                if dirty:
                    write(root / "notes/unrelated.txt", "dirty\n")

                result = run([sys.executable, str(VALIDATOR), "--project-root", str(root)], root)

                self.assertEqual(result.returncode, 1)
                lifecycle = [
                    line for line in result.stderr.splitlines()
                    if line.startswith("repository integrity: sprint epic-")
                ]
                self.assertEqual(lifecycle, [
                    "repository integrity: sprint epic-11='done' disagrees with child "
                    "11-32-story='in-progress'; expected every numeric child to be done",
                    "repository integrity: sprint epic-98='done' disagrees with child "
                    "98-1A='backlog'; expected every numeric child to be done",
                    "repository integrity: sprint epic-98='done' disagrees with child "
                    "98-2B='review'; expected every numeric child to be done",
                    "repository integrity: sprint epic-99='backlog' disagrees with child "
                    "099.2b='in-progress'; expected every numeric child to be backlog",
                    "repository integrity: sprint epic-99='backlog' disagrees with child "
                    "99-1-story='done'; expected every numeric child to be backlog",
                ])
                for contradiction in (
                    "Story 11.28 status mismatch: artifact 'review', sprint 11-28-story='done'",
                    "E11R-AI-4 is done while its active Story 11.28 artifact is review; expected open",
                ):
                    self.assertIn(contradiction, result.stderr)
                self.assertNotIn(str(root), result.stderr)
                self.assertNotIn("notes/unrelated.txt", result.stderr)
                diagnostics.append(result.stderr)
        self.assertEqual(diagnostics[0], diagnostics[1])

    @unittest.skipIf(
        not STORY_11_32_HISTORY_AVAILABLE and not os.environ.get("CI"),
        "partial clone: Story 11.32 delivery history is unavailable outside CI",
    )
    def test_live_story_11_32_file_list_equals_immutable_delivery_and_cli_passes(self) -> None:
        self.assertTrue(STORY_11_32_HISTORY_AVAILABLE, "Story 11.32 delivery history is required in CI")
        story_path = "_bmad-output/implementation-artifacts/spec-11-32-epic-11-artifact-integrity-enforcement.md"
        diff = git(
            REPO_ROOT, "diff", "--name-only", "-z",
            STORY_11_32_BASELINE_COMMIT, STORY_11_32_DELIVERY_COMMIT,
        )
        self.assertEqual(diff.returncode, 0, diff.stdout + diff.stderr)
        paths = sorted(path for path in diff.stdout.split("\0") if path)
        self.assertEqual(len(paths), 21)
        def verify_story(root: Path) -> None:
            metadata = VALIDATOR_MODULE.parse_story_metadata(root / story_path)
            self.assertEqual(metadata.metadata_failures, [])
            self.assertEqual(metadata.baseline_commit, STORY_11_32_BASELINE_COMMIT)
            self.assertEqual(sorted(metadata.file_list), paths)

            command = [sys.executable, str(VALIDATOR), "--story", story_path]
            for path in paths:
                command.extend(("--changed-file", path))
            result = run(command, root)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertIn("Story artifact validation passed.", result.stdout)

        if (REPO_ROOT / story_path).is_file():
            verify_story(REPO_ROOT)
        else:
            # Rewrites of live v7 links must not retarget historical evidence to
            # files or approval identities that did not exist in the delivery.
            historical = VALIDATOR_MODULE.historical_blob(REPO_ROOT, story_path)
            self.assertIsNotNone(historical)
            with tempfile.TemporaryDirectory() as temp:
                root = Path(temp)
                snapshot = root / story_path
                snapshot.parent.mkdir(parents=True)
                snapshot.write_bytes(historical)
                verify_story(root)

    def test_repository_integrity_conflict_makes_global_cli_exit_nonzero(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "  11-25-story: done\n",
                    "  11-25-story: done\n  11-25-story: done\n",
                ),
                encoding="utf-8",
            )

            result = run(
                [sys.executable, str(VALIDATOR), "--project-root", str(root)],
                root,
            )

            self.assertNotEqual(result.returncode, 0)
            self.assertIn(
                "duplicate development_status key '11-25-story'",
                result.stderr,
            )

    def test_missing_required_ledgers_fail_closed(self) -> None:
        for relative, is_directory, expected in (
            (
                "_bmad-output/implementation-artifacts",
                True,
                "required implementation-artifacts directory is missing",
            ),
            (
                "_bmad-output/implementation-artifacts/sprint-status.yaml",
                False,
                "required sprint-status.yaml is missing",
            ),
            (
                "_bmad-output/planning-artifacts",
                True,
                "required planning-artifacts directory is missing",
            ),
            (
                "_bmad-output/planning-artifacts/epics.md",
                False,
                "required epics.md is missing",
            ),
        ):
            with self.subTest(relative=relative):
                def remove(root, _, path=relative, directory=is_directory):
                    target = root / path
                    shutil.rmtree(target) if directory else target.unlink()

                self.assert_mutation(remove, expected)

    def test_tracked_implementation_anchor_survives_combined_corpus_deletion(self) -> None:
        def remove_maintained_corpus(root, fixture):
            (fixture["impl"] / "sprint-status.yaml").unlink()
            shutil.rmtree(fixture["planning"])
            for path in fixture["impl"].glob("*.md"):
                path.unlink()

        self.assert_mutation(
            remove_maintained_corpus,
            "required sprint-status.yaml is missing",
        )

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            init_repo(root)
            write(
                root / "_bmad-output/implementation-artifacts/1-1-sentinel-fixture.md",
                "# Story 1.1: Sentinel fixture\n",
            )
            git(root, "add", ".")
            git(root, "commit", "-m", "test: add unrelated sentinel fixture")
            self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(root), [])

    def test_malformed_duplicate_and_unsupported_sprint_rows_fail_closed(self) -> None:
        def replace(fixture, old, new):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(old, new),
                encoding="utf-8",
            )

        cases = (
            (
                lambda r, f: replace(
                    f, "  11-25-story: done\n", "  11-25-story: done\n  11-25-story: done\n"
                ),
                "duplicate development_status key '11-25-story'",
            ),
            (
                lambda r, f: replace(f, "  11-25-story: done", "  11-25-story done"),
                "malformed development_status row",
            ),
            (
                lambda r, f: replace(f, "  11-25-story: done", "  11-25-story: shipped"),
                "sprint key '11-25-story' has unsupported lifecycle status 'shipped'",
            ),
        )
        for mutation, expected in cases:
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_independent_child_manifest_rejects_missing_family_parent_and_status_drift(self) -> None:
        def remove_family(root, fixture):
            sprint = fixture["impl"] / "sprint-status.yaml"
            text = sprint.read_text(encoding="utf-8")
            for story_id in ("11.18a", "11.18b", "11.18c"):
                fixture["paths"][story_id].unlink()
                key = VALIDATOR_MODULE.EPIC_11_CHILD_QUEUE_KEYS[story_id]
                text = re.sub(rf"^  {re.escape(key)}:.*\n", "", text, flags=re.MULTILINE)
            sprint.write_text(text, encoding="utf-8")

        def add_parent(root, fixture):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "development_status:\n", "development_status:\n  11-17: done\n"
                ), encoding="utf-8"
            )

        def add_suffixed_parent(root, fixture):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "development_status:\n",
                    "development_status:\n"
                    "  11-17-mechanical-one-type-per-file-split: done\n",
                ),
                encoding="utf-8",
            )

        def status_drift(root, fixture):
            path = fixture["paths"]["11.19d"]
            path.write_text(path.read_text(encoding="utf-8").replace("'done'", "'review'", 1), encoding="utf-8")

        def remove_child_queue_row(root, fixture):
            sprint = fixture["impl"] / "sprint-status.yaml"
            key = VALIDATOR_MODULE.EPIC_11_CHILD_QUEUE_KEYS["11.18b"]
            sprint.write_text(
                re.sub(
                    rf"^  {re.escape(key)}:.*\n",
                    "",
                    sprint.read_text(encoding="utf-8"),
                    flags=re.MULTILINE,
                ),
                encoding="utf-8",
            )

        def add_noncanonical_parent(root, fixture, key):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "development_status:\n",
                    f"development_status:\n  {key}: done\n",
                ),
                encoding="utf-8",
            )

        for mutation, expected in (
            (remove_family, "required materialized child Story 11.18a artifact is missing"),
            (add_parent, "nonimplementable parent/unknown child queue key"),
            (add_suffixed_parent, "nonimplementable parent/unknown child queue key"),
            (
                lambda r, f: add_noncanonical_parent(r, f, "11.017"),
                "nonimplementable parent/unknown child queue key is not allowed: 11.017",
            ),
            (
                lambda r, f: add_noncanonical_parent(r, f, "011-018-parent"),
                "nonimplementable parent/unknown child queue key is not allowed: 011-018-parent",
            ),
            (
                remove_child_queue_row,
                "required materialized child Story 11.18b queue key is missing",
            ),
            (status_drift, "child Story 11.19d status mismatch"),
        ):
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_malformed_identity_and_status_metadata_fail_closed(self) -> None:
        def change(root, fixture, old, new):
            path = fixture["paths"]["11.25"]
            path.write_text(path.read_text(encoding="utf-8").replace(old, new), encoding="utf-8")

        cases = (
            (lambda r, f: change(r, f, "status: 'done'\n", ""), "missing lifecycle status"),
            (lambda r, f: change(r, f, "status: 'done'", "status: 'donne'"), "unsupported lifecycle status 'donne'"),
            (lambda r, f: change(r, f, "status: 'done'", "status: 'done'\nstatus: 'done'"), "duplicate frontmatter key 'status'"),
            (
                lambda r, f: change(r, f, "status: 'done'", "status: 'done'\nstory_id: ''"),
                "Story artifact _bmad-output/implementation-artifacts/spec-11-25-story.md "
                "has invalid story_id ''; expected '<epic>.<story>'",
            ),
            (
                lambda r, f: change(
                    r,
                    f,
                    "title: 'Story 11.25: Fixture'",
                    "title: 'Story 11.x: Fixture'",
                ),
                "Story artifact _bmad-output/implementation-artifacts/spec-11-25-story.md "
                "has malformed title Story identity 'Story 11.x: Fixture'",
            ),
            (
                lambda r, f: change(
                    r,
                    f,
                    "# Story 11.25: Fixture",
                    "# Story 11.x: Fixture",
                ),
                "Story artifact _bmad-output/implementation-artifacts/spec-11-25-story.md "
                "has malformed H1 Story identity 'Story 11.x: Fixture'",
            ),
            (
                lambda r, f: change(
                    r,
                    f,
                    "# Story 11.25: Fixture",
                    "# Story 11.25: Fixture\n\nStatus: done\nStatus: review",
                ),
                "repository integrity: Story 11.25 artifact "
                "_bmad-output/implementation-artifacts/spec-11-25-story.md: "
                "conflicting lifecycle statuses: done, review",
            ),
            (
                lambda r, f: change(
                    r,
                    f,
                    "Story 11.25: Fixture",
                    "Story 12.25: Fixture",
                ),
                "filename identifies Story 11.25 but document identifies Story 12.25",
            ),
            (lambda r, f: change(r, f, "# Story 11.25: Fixture", "# Story 11.26: Fixture"), "conflicting Story identities"),
        )
        for mutation, expected in cases:
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_space_delimited_epic_identity_is_discovered_under_unrelated_slug(self) -> None:
        def add_space_delimited_artifact(root, fixture):
            write(
                fixture["impl"] / "unrelated-slug.md",
                self.artifact("11.25").replace("Story 11.25:", "Story 11.25"),
            )

        self.assert_mutation(
            add_space_delimited_artifact,
            "Story 11.25 has duplicate active artifacts",
        )

    def test_duplicate_and_invalid_supersession_records_fail(self) -> None:
        def duplicate(root, fixture):
            write(fixture["impl"] / "11-25-story.md", self.artifact("11.25"))

        def supersede(fixture, target):
            path = fixture["paths"]["11.25"]
            path.write_text(
                path.read_text(encoding="utf-8").replace(
                    "status: 'done'", f"status: 'superseded'\nsuperseded_by: '{target}'"
                ), encoding="utf-8"
            )

        cases = (
            (duplicate, "Story 11.25 has duplicate active artifacts"),
            (
                lambda r, f: (
                    f["paths"]["11.25"].write_text(
                        f["paths"]["11.25"].read_text(encoding="utf-8").replace(
                            "status: 'done'",
                            "status: 'done'\n"
                            "superseded_by: '_bmad-output/implementation-artifacts/"
                            "spec-11-26-story.md'",
                        ),
                        encoding="utf-8",
                    )
                ),
                "active Story 11.25 artifact "
                "_bmad-output/implementation-artifacts/spec-11-25-story.md "
                "declares superseded_by but status is 'done'",
            ),
            (lambda r, f: supersede(f, "_bmad-output/implementation-artifacts/missing.md"), "has missing successor"),
            (lambda r, f: supersede(f, "_bmad-output/implementation-artifacts/spec-11-25-story.md"), "cannot supersede itself"),
            (lambda r, f: supersede(f, "_bmad-output/implementation-artifacts/spec-11-26-story.md"), "targets different Story 11.26"),
            (lambda r, f: supersede(f, str(f["paths"]["11.26"])), "must use a repository-relative superseded_by path"),
        )
        for mutation, expected in cases:
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_superseded_artifact_cannot_target_another_superseded_record(self) -> None:
        def create_chain(root, fixture):
            original = fixture["paths"]["11.25"]
            original.write_text(
                original.read_text(encoding="utf-8").replace(
                    "status: 'done'",
                    "status: 'superseded'\n"
                    "superseded_by: '_bmad-output/implementation-artifacts/11-25-shadow.md'",
                ),
                encoding="utf-8",
            )
            write(
                fixture["impl"] / "11-25-shadow.md",
                self.artifact(
                    "11.25",
                    "superseded",
                    "superseded_by: '_bmad-output/implementation-artifacts/"
                    "spec-11-25-story.md'\n",
                ),
            )

        self.assert_mutation(
            create_chain,
            "targets another superseded record",
        )

    def test_unchecked_disposition_fails_and_peer_heading_ends_review_scope(self) -> None:
        def unchecked_required(root, fixture):
            path = fixture["paths"]["11.25"]
            path.write_text(
                path.read_text(encoding="utf-8").replace(
                    "- [x] Done", "- [ ] Required task"
                ),
                encoding="utf-8",
            )

        def unchecked(root, fixture):
            path = fixture["paths"]["11.25"]
            path.write_text(
                path.read_text(encoding="utf-8").replace(
                    "- [x] Done", "- [x] Done\n\n### Review Findings\n\n- [ ] [Review][Defer] Still unresolved"
                ), encoding="utf-8"
            )
        self.assert_mutation(
            unchecked_required,
            "done Story 11.25 has unresolved required/review item",
        )
        self.assert_mutation(unchecked, "done Story 11.25 has unresolved required/review item")

        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            path = fixture["paths"]["11.25"]
            path.write_text(
                path.read_text(encoding="utf-8").replace(
                    "- [x] Done",
                    "- [x] Done\n\n### Review Findings\n\n- [x] [Review][Patch] Done\n\n"
                    "### Other checklist\n\n- [ ] Not part of review",
                ), encoding="utf-8"
            )
            self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(root), [])

    def test_planning_zero_multiple_and_status_mismatch_fail(self) -> None:
        def sprint_replace(fixture, old, new):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(sprint.read_text(encoding="utf-8").replace(old, new), encoding="utf-8")

        def planning_mismatch(root, fixture):
            epics = fixture["planning"] / "epics.md"
            epics.write_text(
                epics.read_text(encoding="utf-8").replace(
                    "### Story 11.25: Fixture\n\n**Status:** done.",
                    "### Story 11.25: Fixture\n\n**Status:** review.",
                ), encoding="utf-8"
            )

        def planning_replace(fixture, old, new):
            epics = fixture["planning"] / "epics.md"
            epics.write_text(
                epics.read_text(encoding="utf-8").replace(old, new),
                encoding="utf-8",
            )

        def unexpected_child(root, fixture):
            epics = fixture["planning"] / "epics.md"
            epics.write_text(
                epics.read_text(encoding="utf-8")
                + "\n- **11.18d — Unexpected "
                "(`11-18-unexpected-child.md`, done).**\n",
                encoding="utf-8",
            )

        cases = (
            (lambda r, f: sprint_replace(f, "  11-25-story: done\n", ""), "planning Story 11.25 maps to 0 sprint rows"),
            (lambda r, f: sprint_replace(f, "  11-25-story: done\n", "  11-25-story: done\n  11-25-decoy: done\n"), "planning Story 11.25 maps to 2 sprint rows"),
            (planning_mismatch, "planning Story 11.25 status 'review' disagrees"),
            (
                lambda r, f: planning_replace(
                    f,
                    "### Story 11.25: Fixture",
                    "### Story 11.25 Fixture",
                ),
                "malformed maintained Story 11 heading",
            ),
            (
                lambda r, f: planning_replace(
                    f,
                    "### Story 11.25: Fixture\n\n**Status:** done.",
                    "### Story 11.25: Fixture\n\n**Status:** done_foo.",
                ),
                "planning Story 11.25 has unsupported status 'done_foo'",
            ),
            (
                unexpected_child,
                "unexpected planning child Story 11.18d",
            ),
        )
        for mutation, expected in cases:
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_revision_shape_and_delivery_provenance_fail_closed(self) -> None:
        def set_revision(fixture, revision):
            path = fixture["paths"]["11.25"]
            path.write_text(
                path.read_text(encoding="utf-8").replace(
                    "status: 'done'\n", f"status: 'done'\nfinal_revision: '{revision}'\n"
                ), encoding="utf-8"
            )

        def set_blob_revision(root, fixture):
            write(root / "blob.txt", "not a commit\n")
            blob = git(root, "hash-object", "-w", "blob.txt").stdout.strip()
            set_revision(fixture, blob)

        def set_nonancestor_revision(root, fixture):
            tree = git(root, "write-tree").stdout.strip()
            unrelated = git(root, "commit-tree", tree, "-m", "unrelated root").stdout.strip()
            set_revision(fixture, unrelated)

        for mutation, expected in (
            (lambda r, f: set_revision(f, f["head"].upper()), "noncanonical final_revision"),
            (lambda r, f: set_revision(f, "0" * 40), "does not exist"),
            (set_blob_revision, "is a blob object, not a commit"),
            (set_nonancestor_revision, "is not an ancestor of HEAD"),
            (lambda r, f: set_revision(f, f["baseline"]), "has no changed non-artifact delivery path"),
        ):
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_root_delivery_commit_changed_paths_are_inspected(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            git(root, "init")
            git(root, "config", "user.email", "test@example.invalid")
            git(root, "config", "user.name", "Story Validator Test")
            write(root / "src/story-25.txt", "delivery\n")
            git(root, "add", ".")
            git(root, "commit", "-m", "fix(11.25): root delivery")
            revision = git(root, "rev-parse", "HEAD").stdout.strip()
            artifact_path = root / "spec-11-25-story.md"
            write(artifact_path, self.artifact("11.25"))
            artifact = VALIDATOR_MODULE.RepositoryStoryArtifact(
                artifact_path, "11.25", "done", "", revision, (), frozenset({"src/story-25.txt"})
            )
            self.assertEqual(VALIDATOR_MODULE.validate_final_revisions(root, {"11.25": artifact}), [])

    def test_merge_delivery_commit_changed_paths_are_inspected(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            original_branch = git(root, "branch", "--show-current").stdout.strip()
            git(root, "checkout", "-b", "story-delivery")
            write(root / "src/story-25.txt", "delivery from topic\n")
            git(root, "add", "src/story-25.txt")
            git(root, "commit", "-m", "fix(11.25): update delivery")
            git(root, "checkout", original_branch)
            write(root / "src/main-only.txt", "main change\n")
            git(root, "add", "src/main-only.txt")
            git(root, "commit", "-m", "test: diverge main")
            merged = git(
                root,
                "merge",
                "--no-ff",
                "story-delivery",
                "-m",
                "fix(11.25): merge delivery",
            )
            self.assertEqual(merged.returncode, 0, merged.stdout + merged.stderr)
            revision = git(root, "rev-parse", "HEAD").stdout.strip()
            artifact = VALIDATOR_MODULE.RepositoryStoryArtifact(
                fixture["paths"]["11.25"],
                "11.25",
                "done",
                "",
                revision,
                (),
                frozenset({"src/story-25.txt"}),
            )

            self.assertEqual(
                VALIDATOR_MODULE.validate_final_revisions(root, {"11.25": artifact}),
                [],
            )

    def test_e11r_duplicate_fields_dates_and_unrelated_evidence_fail(self) -> None:
        def sprint_replace(fixture, old, new):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(sprint.read_text(encoding="utf-8").replace(old, new), encoding="utf-8")

        def unrelated(root, fixture):
            write(fixture["impl"] / "generic.md", "generic\n")
            sprint_replace(
                fixture,
                "_bmad-output/implementation-artifacts/spec-11-28-story.md",
                "_bmad-output/implementation-artifacts/generic.md",
            )

        def ref_is_not_evidence(root, fixture):
            sprint_replace(
                fixture,
                '    ref: "_bmad-output/implementation-artifacts/epic-11-retro-2026-09-10.md"\n'
                '    evidence:\n'
                '      - "_bmad-output/implementation-artifacts/spec-11-28-story.md"',
                '    ref: "_bmad-output/implementation-artifacts/spec-11-28-story.md"',
            )

        def sibling_field_ends_evidence(root, fixture):
            sprint_replace(
                fixture,
                '    evidence:\n'
                '      - "_bmad-output/implementation-artifacts/spec-11-28-story.md"',
                '    evidence:\n'
                '    notes: "not evidence"\n'
                '      - "_bmad-output/implementation-artifacts/spec-11-28-story.md"',
            )

        cases = (
            (lambda r, f: sprint_replace(f, '  - id: "E11R-AI-4"\n    epic: 11\n    status: done', '  - id: "E11R-AI-4"\n    epic: 11\n    status: done\n    status: open'), "E11R-AI-4 has duplicate field 'status'"),
            (
                lambda r, f: sprint_replace(
                    f,
                    '  - id: "E11R-AI-4"\n    epic: 11\n    status: done\n'
                    '    closed: "2026-09-18"',
                    '  - id: "E11R-AI-4"\n    epic: 11\n    status: open',
                ),
                "repository integrity: E11R-AI-4 remains open while its active "
                "Story 11.28 artifact is done",
            ),
            (lambda r, f: sprint_replace(f, 'closed: "2026-09-17"', 'closed: "17-09-2026"'), "done status requires an ISO YYYY-MM-DD closed date"),
            (lambda r, f: sprint_replace(f, 'closed: "2026-09-17"', 'closed: "2026-02-31"'), "done status requires an ISO YYYY-MM-DD closed date"),
            (lambda r, f: sprint_replace(f, '  - id: "E11R-AI-4"\n    epic: 11', '  - id: "E11R-AI-4"\n    epic: eleven'), "E11R-AI-4 epic must be 11"),
            (lambda r, f: sprint_replace(f, 'implementation_story: "11.28"', 'implementation_story: "11.29"'), "E11R-AI-4 implementation_story must be 11.28"),
            (
                lambda r, f: sprint_replace(
                    f,
                    '  - id: "E11R-AI-5"',
                    "  - id: E11R-AI-4",
                ),
                "duplicate retrospective action E11R-AI-4",
            ),
            (
                ref_is_not_evidence,
                "E11R-AI-4 is missing required evidence",
            ),
            (
                lambda r, f: sprint_replace(
                    f,
                    "spec-11-28-story.md",
                    "spec-11-28-story.md.bak",
                ),
                "E11R-AI-4 evidence does not include the active Story 11.28 artifact",
            ),
            (
                sibling_field_ends_evidence,
                "E11R-AI-4 evidence does not include the active Story 11.28 artifact",
            ),
            (unrelated, "E11R-AI-4 evidence does not include the active Story 11.28 artifact"),
        )
        for mutation, expected in cases:
            with self.subTest(expected=expected):
                self.assert_mutation(mutation, expected)

    def test_e11r_unquoted_ids_status_transitions_and_successor_are_enforced(self) -> None:
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            fixture = self.make_fixture(root)
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    '  - id: "E11R-AI-4"',
                    "  - id: E11R-AI-4",
                ),
                encoding="utf-8",
            )
            self.assertEqual(VALIDATOR_MODULE.validate_repository_integrity(root), [])

        def done_action_for_open_ai8(root, fixture):
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    '  - id: "E11R-AI-8"\n    epic: 11\n    status: open',
                    '  - id: "E11R-AI-8"\n    epic: 11\n    status: done\n'
                    '    closed: "2026-09-22"',
                ),
                encoding="utf-8",
            )

        def done_story_for_open_ai8(root, fixture):
            story = fixture["paths"]["11.32"]
            story.write_text(
                story.read_text(encoding="utf-8").replace(
                    "status: 'in-progress'", "status: 'done'"
                ),
                encoding="utf-8",
            )
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "  11-32-story: in-progress", "  11-32-story: done"
                ),
                encoding="utf-8",
            )
            epics = fixture["planning"] / "epics.md"
            epics.write_text(
                epics.read_text(encoding="utf-8").replace(
                    "### Story 11.32: Fixture\n\n**Status:** in-progress.",
                    "### Story 11.32: Fixture\n\n**Status:** done.",
                ),
                encoding="utf-8",
            )

        def done_action_for_open_story(root, fixture):
            story = fixture["paths"]["11.28"]
            story.write_text(
                story.read_text(encoding="utf-8").replace(
                    "status: 'done'", "status: 'review'"
                ),
                encoding="utf-8",
            )
            sprint = fixture["impl"] / "sprint-status.yaml"
            sprint.write_text(
                sprint.read_text(encoding="utf-8").replace(
                    "  11-28-story: done", "  11-28-story: review"
                ),
                encoding="utf-8",
            )
            epics = fixture["planning"] / "epics.md"
            epics.write_text(
                epics.read_text(encoding="utf-8").replace(
                    "### Story 11.28: Fixture\n\n**Status:** done.",
                    "### Story 11.28: Fixture\n\n**Status:** review.",
                ),
                encoding="utf-8",
            )

        self.assert_mutation(
            done_action_for_open_ai8,
            "E11R-AI-8 must remain open until Story 11.32 is done",
        )
        self.assert_mutation(
            done_story_for_open_ai8,
            "E11R-AI-8 must remain open until Story 11.32 is done",
        )
        self.assert_mutation(
            done_action_for_open_story,
            "E11R-AI-4 is done while its active Story 11.28 artifact is review; "
            "expected open",
        )
        self.assert_mutation(
            lambda r, f: (
                f["impl"]
                / "spec-11-25-eventstore-3-106-evidence-reconciliation.md"
            ).unlink(),
            "required E11R-AI-1 successor evidence is missing",
        )


if __name__ == "__main__":
    unittest.main()
