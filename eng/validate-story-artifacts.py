#!/usr/bin/env python3
"""Validate BMAD story artifact hygiene."""

from __future__ import annotations

import argparse
import datetime
import fnmatch
import functools
import hashlib
import json
import math
import re
import subprocess
import sys
import tomllib
import unicodedata
from collections.abc import Iterable
from dataclasses import asdict, dataclass, field
from functools import lru_cache
from itertools import islice
from pathlib import Path
from typing import Any


DEFAULT_SENTINEL_ROOTS = ("_bmad-output", "docs")
DEFAULT_EXCLUDE_PATTERNS = (
    ".git/**",
    "**/bin/**",
    "**/obj/**",
    "**/node_modules/**",
    "docs/_site/**",
    "_bmad-output/story-automator/**",
)
AUTHORING_SENTINEL_TAGS = (
    "argument",
    "arguments",
    "content",
    "function",
    "function_call",
    "function_calls",
    "invoke",
    "parameter",
    "parameters",
    "tool",
    "tool-call",
    "tool-calls",
    "tool_call",
    "tool_calls",
    "tool-use",
    "tool_use",
)
SENTINEL_LINE = re.compile(
    r"^</?(?:"
    + "|".join(re.escape(tag) for tag in AUTHORING_SENTINEL_TAGS)
    + r")(?:\s[^>]*)?>\s*$",
    re.IGNORECASE,
)
FRONTMATTER_LINE = re.compile(r"^([A-Za-z_][A-Za-z0-9_-]*):\s*(.*?)\s*$")
CRITICAL_FRONTMATTER_SCALAR_KEYS = frozenset(
    {"title", "story_id", "baseline_commit"}
)
# A checked item is a checked item whatever list marker carries it. Restricting this to
# `-` let a `*`, `+`, or `1.` list hold checked work that produced no task, no notice,
# and no failure.
CHECKED_TASK = re.compile(r"^\s*(?:[-*+]|\d{1,9}[.)])\s*\[x\]\s*(.+)$", re.IGNORECASE)
LIST_ITEM = re.compile(r"^ {0,3}(?:[-*+]|\d{1,9}[.)])(?:\s|$)")
CHECKED_TASK_HEADINGS = frozenset({"tasks", "tasks / subtasks", "tasks & acceptance"})
# A recognized task heading may carry a suffix (`## Tasks & Acceptance -- round 2`);
# the separator keeps `## Tasksomething` from matching.
TASK_HEADING_SEPARATORS = (" ", "-", "–", "—", ":", "(", "[")
EXCLUDED_TASK_SUBSECTION_HEADINGS = frozenset({"review findings"})
COMMIT_SCOPE_DISPOSITIONS_HEADING = "commit scope dispositions"
COMMIT_SCOPE_DISPOSITIONS_LEVEL = 2
COMMIT_SCOPE_TEXT_ROW_LIMIT = 12
COMMIT_SCOPE_TEXT_PATH_LIMIT = 6
COMMIT_SCOPE_TEXT_LINE_LIMIT = 350
MARKDOWN_HEADING = re.compile(r"^(#{1,6})\s+(.+?)\s*$")
MARKDOWN_FENCE = re.compile(r"^ {0,3}(`{3,}|~{3,})(.*)$")
INDENTED_CODE_COLUMNS = 4
# Ordered, not `set` literals: `extract_classified_paths` iterates these to build the
# reason map, so a path declared under two accepted spellings used to take a
# `PYTHONHASHSEED`-dependent reason and the report's line order varied run to run. A
# gate whose product is a reviewable report must render the same bytes every time.
DOCUMENTED_UNRELATED_HEADINGS = (
    "documented unrelated changes",
    "documented unrelated workspace state",
    "unrelated changes",
    "unrelated workspace state",
)
DOCUMENTED_BLOCKER_HEADINGS = (
    "documented blockers",
    "blockers",
    "known blockers",
)
ACCEPTED_EXTRA_REASONS = (
    "unrelated",
    "pre-existing",
    "preexisting",
    "generated evidence",
    "accepted submodule drift",
    "named exception",
    "exception",
    "blocker",
    "ci-authoritative",
)
TASK_EVIDENCE_KEYWORDS = (
    "add",
    "compare",
    "detect",
    "documentation",
    "ensure",
    "extend",
    "file list",
    "implement",
    "model",
    "parse",
    "report",
    "run",
    "support",
    "test",
    "update",
    "validate",
    "verification",
    "wire",
)
TASK_PATH_SUFFIXES = {
    ".cs",
    ".csproj",
    ".css",
    ".js",
    ".json",
    ".md",
    ".props",
    ".ps1",
    ".py",
    ".razor",
    ".sh",
    ".slnx",
    ".targets",
    ".toml",
    ".ts",
    ".tsx",
    ".txt",
    ".xml",
    ".yaml",
    ".yml",
}
# Verbs that denote producing or altering an output file. Single source of truth: the
# negation probe ("does not update `x`") and the preservation-clause exception ("keep
# behavior and update `x`") must not drift apart, because a verb present in one and
# absent from the other produced contradictory results — "must not update" was
# suppressed while "must not move" was demanded as evidence.
ACTION_VERBS = (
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
)
# A story may also deny a requirement ("does not require `x`"). That is not an action
# that produces output, so it belongs to the negation probe only.
NEGATION_ONLY_VERBS = ("require",)
# Verbs claiming a file was brought into existence. A creation claim keeps full
# strictness even when the token is a bare basename absent from the tree: a file this
# story created is absent from `git ls-files` by construction, so exempting it would
# make every phantom new-file claim unenforceable.
CREATION_VERBS = ("add", "create", "generate", "introduce", "write")
NEGATION_PREFIXES = (
    "do not",
    "don't",
    "does not",
    "did not",
    "must not",
    "should not",
    "never",
    "no longer",
)

REPOSITORY_ARTIFACT_STATUSES = frozenset(
    {
        "backlog",
        "blocked",
        "done",
        "draft",
        "in-progress",
        "in-review",
        "ready-for-dev",
        "review",
        "superseded",
    }
)
SPRINT_LIFECYCLE_STATUSES = frozenset(
    {"backlog", "blocked", "done", "in-progress", "optional", "ready-for-dev", "review"}
)
EPIC_11_CHILD_ARTIFACTS = {
    "11.17a": "11-17-cli-package-split.md",
    "11.17b": "11-17-sourcetools-package-split.md",
    "11.17c": "11-17-mcp-runtime-split-and-benchmark-relocation.md",
    "11.17d": "11-17-shell-bundle-split.md",
    "11.18a": "11-18-fail-closed-security-log-sites.md",
    "11.18b": "11-18-warning-and-above-log-sites.md",
    "11.18c": "11-18-hot-path-log-sites.md",
    "11.19a": "11-19-doc-comment-enforcement-realignment.md",
    "11.19b": "11-19-apphost-nuget-audit-suppression.md",
    "11.19c": "11-19-localization-and-identifier-alignment.md",
    "11.19d": "11-19-analyzer-elevation-decision.md",
}
EPIC_11_CHILD_QUEUE_KEYS = {
    story_id: filename.removesuffix(".md")
    for story_id, filename in EPIC_11_CHILD_ARTIFACTS.items()
}
EPIC_11_ACTION_STORIES = {
    "E11R-AI-1": "11.25",
    "E11R-AI-2": "11.26",
    "E11R-AI-3": "11.27",
    "E11R-AI-4": "11.28",
    "E11R-AI-5": "11.29",
    "E11R-AI-6": "11.30",
    "E11R-AI-7": "11.31",
    "E11R-AI-8": "11.32",
}
UNCHECKED_TASK = re.compile(
    r"^\s*(?:[-*+]|\d{1,9}[.)])\s*\[\s\]\s*(.+)$", re.IGNORECASE
)
REPOSITORY_STORY_HEADING = re.compile(
    r"^(?:Story\s+)?(\d+)[.-](\d+)([a-z]?)(?P<delimiter>\s*:|\s+)",
    re.IGNORECASE,
)
EPIC_11_STORY_CLAIM = re.compile(
    r"^(?:Story\s+)?0*11(?=\D|$)", re.IGNORECASE
)
EPIC_11_QUEUE_FAMILY = re.compile(
    r"^0*11[.-]0*(17|18|19)(?:[.-].*)?$", re.IGNORECASE
)


# Irregular simple-past / past-participle forms for ACTION_VERBS / CREATION_VERBS.
# Regular past is derived in verb_alternation; only non-regular stems belong here.
_IRREGULAR_PAST = {
    "split": ("split",),
    "write": ("wrote", "written"),
}


def verb_alternation(verbs: tuple[str, ...]) -> str:
    """Alternation covering each verb, third-person, and simple past / past participle.

    Suppression must not depend on which conjugation the author happened to write, and a
    bare `s?` quantifier cannot form `modifies` or `touches`. Past tense matters too:
    `created` / `updated` must not evade creation-claim strictness or the preserve-clause
    exception that `create` / `update` already hit.
    """
    forms: set[str] = set()
    for verb in verbs:
        forms.add(verb)
        if verb.endswith("y") and verb[-2:-1] not in "aeiou":
            forms.add(verb[:-1] + "ies")
        elif verb.endswith(("s", "x", "z", "ch", "sh")):
            forms.add(verb + "es")
        else:
            forms.add(verb + "s")
        if verb in _IRREGULAR_PAST:
            forms.update(_IRREGULAR_PAST[verb])
        elif verb.endswith("e"):
            forms.add(verb + "d")
        elif verb.endswith("y") and verb[-2:-1] not in "aeiou":
            forms.add(verb[:-1] + "ied")
        else:
            forms.add(verb + "ed")
    return "|".join(sorted(forms, key=lambda form: (-len(form), form)))


NEGATED_ACTION = re.compile(
    r"\b(?:" + "|".join(NEGATION_PREFIXES) + r")\s+"
    r"(?:" + verb_alternation(ACTION_VERBS + NEGATION_ONLY_VERBS) + r")\s*$",
    re.IGNORECASE,
)
POSITIVE_ACTION = re.compile(
    r"\b(?:" + verb_alternation(ACTION_VERBS) + r")\s*$",
    re.IGNORECASE,
)
# An action-led task can claim an output even without a general evidence keyword.
TASK_OUTPUT_ACTION = re.compile(
    r"^(?:" + verb_alternation(ACTION_VERBS + CREATION_VERBS) + r")\b", re.IGNORECASE
)
CREATION_ACTION = re.compile(
    r"\b(?:" + verb_alternation(CREATION_VERBS) + r")\b",
    re.IGNORECASE,
)
PATH_COORDINATE = re.compile(r":\d+(?:[-,:]\d+)*$")
OWNERSHIP_CONTRIBUTING_CLASSIFICATIONS = frozenset(
    {"owned", "interleaved", "bootstrap-owned", "historical-owned"}
)
# Declared non-owning classifications. A listed path touched only by one of these is
# accounted for — the story explained the commit — so it must not also be reported as a
# File List entry with no matching change. It still contributes no ownership.
NON_OWNING_DECLARED_CLASSIFICATIONS = frozenset({"shared", "process"})
# One migration snapshot of the pre-policy declarations. The current story can
# replay a declaration here but cannot add a historical authorization.
NON_OWNING_DISPOSITION_HISTORY = "eceed0d8f1e513ee1643327642e715ceac5b701b"
# Story 9.7 only. Follow the retirement trigger and replay in
# docs/reference/story-artifact-validation.md#retiring-story-97-bootstrap-authorization.
BOOTSTRAP_OWNED_STORY_ID = "9.7"
BOOTSTRAP_OWNED_BASELINE = "ceae00a4f9788222ed19153acfc05d68d0bc85d1"
BOOTSTRAP_OWNED_COMMIT = "fd04bdd97fbdd4976a0f213e46a316be199fd8a9"
BOOTSTRAP_OWNED_STORY_PATH = (
    "_bmad-output/implementation-artifacts/"
    "spec-9-7-add-story-id-and-commit-scope-evidence.md"
)
BOOTSTRAP_OWNED_VALIDATOR_PATH = "eng/validate-story-artifacts.py"
BOOTSTRAP_OWNED_VALIDATOR_TEST_PATH = "eng/tests/test_validate_story_artifacts.py"
BOOTSTRAP_OWNED_PATHS = frozenset(
    {
        ".agents/skills/bmad-build/spec-template.md",
        ".agents/skills/bmad-build/step-02-plan.md",
        ".agents/skills/bmad-build/step-04-review.md",
        ".agents/skills/bmad-build/step-05-present.md",
        ".github/workflows/quality.yml",
        "_bmad-output/implementation-artifacts/deferred-work.md",
        "_bmad-output/implementation-artifacts/spec-9-7-add-story-id-and-commit-scope-evidence.md",
        "_bmad-output/implementation-artifacts/sprint-status.yaml",
        "_bmad-output/implementation-artifacts/story-review-reconciliation-checklist.md",
        BOOTSTRAP_OWNED_VALIDATOR_TEST_PATH,
        BOOTSTRAP_OWNED_VALIDATOR_PATH,
        "references/Hexalith.Tenants",
        "tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs",
    }
)
BOOTSTRAP_OWNED_GUARD_PATHS = frozenset(
    {BOOTSTRAP_OWNED_VALIDATOR_PATH, BOOTSTRAP_OWNED_VALIDATOR_TEST_PATH}
)

# Maintainer-authorized Story 13.7 recovery. This is deliberately separate from the
# Story 9.7 bootstrap and is not a story-prose disposition or a general registry.
HISTORICAL_OWNED_STORY_ID = "13.7"
HISTORICAL_OWNED_STORY_PATH = (
    "_bmad-output/implementation-artifacts/"
    "spec-13-7-provide-reusable-ux-assertions-for-adopters.md"
)
HISTORICAL_OWNED_BASELINE = "b9e1490cfe1c51406d3c8d4dc213971d06911a24"
HISTORICAL_OWNED_DELIVERY_COMMIT = "7f57da411c3abf8e1d459d0611c49632c07393a7"
HISTORICAL_OWNED_MIXED_COMMIT = "ee9762e6c74914ccd33ec1d2caf322bdc21a10b4"
HISTORICAL_OWNED_MIXED_PARENT = "23fdfaf7257a1bcb089908b5636c613508dd0a7a"
HISTORICAL_OWNED_DELIVERY_PATHS = frozenset(
    {
        "_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json",
        HISTORICAL_OWNED_STORY_PATH,
        "_bmad-output/implementation-artifacts/sprint-status.yaml",
        "docs/how-to/test-generated-components.md",
        "docs/validation/producer-fingerprints.json",
        "src/Hexalith.FrontComposer.Testing/AccessibilityEvidence.cs",
        "src/Hexalith.FrontComposer.Testing/AccessibilityEvidenceContext.cs",
        "src/Hexalith.FrontComposer.Testing/AccessibilityEvidenceRow.cs",
        "src/Hexalith.FrontComposer.Testing/AccessibilityMeasurements.cs",
        "src/Hexalith.FrontComposer.Testing/AccessibilityTargetEvidence.cs",
        "src/Hexalith.FrontComposer.Testing/Evidence.cs",
        "src/Hexalith.FrontComposer.Testing/PublicAPI.Shipped.txt",
        "src/Hexalith.FrontComposer.Testing/README.md",
        "src/Hexalith.FrontComposer.Testing/TestAccessibilityEvidenceRecorder.cs",
        "src/Hexalith.FrontComposer.Testing/TestTimeProvider.cs",
        "src/Hexalith.FrontComposer.Testing/TestTimeProviderTimer.cs",
        "src/Hexalith.FrontComposer.Testing/UxAccessibilityAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxAccessibilitySnapshot.cs",
        "src/Hexalith.FrontComposer.Testing/UxAnnouncement.cs",
        "src/Hexalith.FrontComposer.Testing/UxAnnouncementAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxAnnouncementCatalog.cs",
        "src/Hexalith.FrontComposer.Testing/UxAnnouncementChannel.cs",
        "src/Hexalith.FrontComposer.Testing/UxFieldDeclaration.cs",
        "src/Hexalith.FrontComposer.Testing/UxFieldGroupDeclaration.cs",
        "src/Hexalith.FrontComposer.Testing/UxFieldIdentity.cs",
        "src/Hexalith.FrontComposer.Testing/UxFieldSnapshot.cs",
        "src/Hexalith.FrontComposer.Testing/UxFocusAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxFocusTarget.cs",
        "src/Hexalith.FrontComposer.Testing/UxKeyboardKey.cs",
        "src/Hexalith.FrontComposer.Testing/UxRect.cs",
        "src/Hexalith.FrontComposer.Testing/UxStateAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxSurfaceFacts.cs",
        "src/Hexalith.FrontComposer.Testing/UxSurfaceSnapshot.cs",
        "src/Hexalith.FrontComposer.Testing/UxTargetSizeExceptionKind.cs",
        "src/Hexalith.FrontComposer.Testing/UxTargetSizeRationale.cs",
        "src/Hexalith.FrontComposer.Testing/UxTheme.cs",
        "src/Hexalith.FrontComposer.Testing/UxTiming.cs",
        "src/Hexalith.FrontComposer.Testing/UxTimingAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxValidationAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxValidationSummarySnapshot.cs",
        "tests/Hexalith.FrontComposer.Testing.Tests/FrontComposerTestHostTests.cs",
        "tests/Hexalith.FrontComposer.Testing.Tests/PackageBoundaryTests.cs",
        "tests/Hexalith.FrontComposer.Testing.Tests/TestingFailureModeTests.cs",
        "tests/Hexalith.FrontComposer.Testing.Tests/ValidationConsumer.razor",
    }
)
HISTORICAL_OWNED_MIXED_PATHS = frozenset(
    {
        "src/Hexalith.FrontComposer.Testing/TestAccessibilityEvidenceRecorder.cs",
        "src/Hexalith.FrontComposer.Testing/UxAccessibilityAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxAnnouncementAssertions.cs",
        "src/Hexalith.FrontComposer.Testing/UxAnnouncementCatalog.cs",
        "tests/Hexalith.FrontComposer.Testing.Tests/TestingFailureModeTests.cs",
    }
)
HISTORICAL_OWNED_MIXED_UNOWNED_PATHS = frozenset(
    {
        ".github/workflows/quality.yml",
        "Directory.Build.targets",
        "_bmad-output/implementation-artifacts/spec-actions-39123696668-fix-cicd-release.md",
        "_bmad-output/implementation-artifacts/spec-ci-release-publication-2026-10-18.md",
        "docs/diagnostics/README.md",
        "eng/pact_provider_apphost_smoke.py",
        "eng/release_compatibility.py",
        "scripts/pack-release-packages.py",
        "src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj",
        "tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs",
        "tests/eng/test_pack_release_packages.py",
    }
)


# Story 17.2 only. Each entry is paired with its original parent and complete
# pre-migration path inventory. The aliases are never applied outside these rows.
STORY_17_2_ID = "17.2"
STORY_17_2_BASELINE = "66250f89230e1b261b51ce873c83d96176a9d325"
STORY_17_2_PLAN = (
    "_bmad-output/initiative-frontcomposer/tickets/"
    "epic-release-owners-establish-safe-publication-and-trustworthy-release-records/tickets/"
    "story-i-gov-i-publish-and-exercise-the-release-incident-runbook-plan.md"
)
STORY_17_2_LEGACY_SPEC = (
    "_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md"
)
STORY_17_2_LEGACY_TRACKER = "_bmad-output/implementation-artifacts/sprint-status.yaml"
STORY_17_2_LEGACY_CONTEXT = "_bmad-output/implementation-artifacts/epic-17-context.md"
STORY_17_2_LEGACY_LEDGER = "_bmad-output/implementation-artifacts/deferred-work.md"
STORY_17_2_PATH_DESTINATIONS = {
    STORY_17_2_LEGACY_SPEC: STORY_17_2_PLAN,
    STORY_17_2_LEGACY_TRACKER: "_bmad-output/initiative-frontcomposer/archive-v6/sprint-status.yaml",
    STORY_17_2_LEGACY_CONTEXT: "_bmad-output/initiative-frontcomposer/archive-v6/epic-17-context.md",
    STORY_17_2_LEGACY_LEDGER: "_bmad-output/initiative-frontcomposer/deferred-work.md",
}
STORY_17_2_RUNBOOK = "docs/release-incident-response.md"
STORY_17_2_DOCS_VALIDATOR = "eng/validate-docs.ps1"
STORY_17_2_DOCS_TESTS = "tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs"
STORY_17_2_DOCS_NAVIGATION = frozenset({"docs/how-to/index.md", "docs/toc.yml"})
STORY_17_2_OWNED_COMMITS = {
    # SHA: (sole parent, subject matches, full raw path set)
    "b23b4cb91d974b4266a9369a85e6dae32163a893": (
        STORY_17_2_BASELINE, True,
        frozenset({
            STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_LEGACY_CONTEXT,
            STORY_17_2_LEGACY_LEDGER, STORY_17_2_RUNBOOK, STORY_17_2_DOCS_VALIDATOR, "docs/docfx.json",
        }) | STORY_17_2_DOCS_NAVIGATION,
    ),
    "eae2cccfce573837bf238d195c0bf75267a577f5": (
        "b23b4cb91d974b4266a9369a85e6dae32163a893", True,
        frozenset({STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_RUNBOOK, STORY_17_2_DOCS_TESTS}),
    ),
    "36b1775364284cc952e1e8b8c77fe8fc6c7e5148": (
        "2b65259e4ef70e47d0191b7558691a8fa751069c", True,
        frozenset({STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_LEDGER}),
    ),
    "ad278791dbfbeabc70ceb589c2512ac4325c158d": (
        "36b1775364284cc952e1e8b8c77fe8fc6c7e5148", True,
        frozenset({
            STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_LEGACY_LEDGER,
            STORY_17_2_RUNBOOK, STORY_17_2_DOCS_VALIDATOR, STORY_17_2_DOCS_TESTS,
        }),
    ),
    "0b7925e899b340929ba8a03373756b327770d0e2": (
        "500542fbf3e4ba6b2b843284f0b44aa3d91bb715", True,
        frozenset({STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_LEGACY_LEDGER}),
    ),
    "9d1e4f4939b5991bd754b781fd0130f40c0736e0": (
        "f89d82bf5c4bfa8acd7bf12fb363974dcd3d7dea", False,
        frozenset({
            STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_LEGACY_CONTEXT,
            STORY_17_2_LEGACY_LEDGER, STORY_17_2_RUNBOOK, STORY_17_2_DOCS_VALIDATOR, STORY_17_2_DOCS_TESTS,
        }),
    ),
    "7ff569d890afa9ac430981b9acfa115c476cb2f2": (
        "0b7925e899b340929ba8a03373756b327770d0e2", False,
        frozenset({
            STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_RUNBOOK,
            STORY_17_2_DOCS_VALIDATOR, STORY_17_2_DOCS_TESTS,
        }),
    ),
    "fc0bdb93e185bc72ba8b19fee5180085966f9c8e": (
        "7ff569d890afa9ac430981b9acfa115c476cb2f2", False,
        frozenset({STORY_17_2_LEGACY_SPEC, STORY_17_2_LEGACY_TRACKER, STORY_17_2_DOCS_VALIDATOR, STORY_17_2_DOCS_TESTS}),
    ),
}
STORY_17_2_MIGRATION = "5c1740532b112b5a5f3e281cf9fb9ae7073711c7"
STORY_17_2_NON_OWNING_COMMITS = {
    # SHA: (sole parent, exact current File List intersection, raw path count,
    #       SHA-256 of sorted NUL-terminated raw Git paths)
    STORY_17_2_MIGRATION: (
        "0443a274ee95790cba93113542a11a2e9c7d358f",
        frozenset(STORY_17_2_PATH_DESTINATIONS.values()) | {STORY_17_2_DOCS_TESTS},
        1163, "0fa606153d7b92779a1f3a9f449430a6571c85e77b00efa42068b27ab36f8080",
    ),
    "be9b965ab1e7dc2eb144872e746f5143465864a1": (
        "2de5098e4a3a9bfaae5298d56c2a6045b148285e", frozenset({STORY_17_2_DOCS_TESTS}),
        36, "6609c23827192b3166641ba9345bb51581f6088cda2677aebb29889fab973cb8",
    ),
    "ed60b9843f26aa08fd6125ec424b9cf0f20b930e": (
        "eff57abbed555266199866441d9244d951ac9deb", frozenset({STORY_17_2_DOCS_TESTS}),
        3, "7a79539d1d8b5bc26810c7b2d67d11e0b7f960d91aafd58efad56e3fca78900d",
    ),
    "793b956688e40e2770b62d3f2566776229795841": (
        "cb85897a1aa17bba0938e271d3034c1d5668690a", STORY_17_2_DOCS_NAVIGATION | {STORY_17_2_DOCS_TESTS},
        6, "a7d39d86b984bd90f26cf1adf90885da5d1ab98475b16ced6c6c842cfc562d1d",
    ),
    "d5ee9faeca4025a049a038143aac4bcce237c0ef": (
        "951f0fa662d88b1ca13863ceaf1865b662ecccc8", STORY_17_2_DOCS_NAVIGATION,
        4, "6075f064d7f07f2db6b511872e7f8e433b12c3d92720551c3fe5987f5a948485",
    ),
    "7cd673a19f49480ef2674aa2bd85bfbb18bb440a": (
        "eac557092964162af169175ecd90ae3e50b6003c", frozenset({STORY_17_2_DOCS_TESTS}),
        1, "7d216652d6c6d2ac92049e9454a131170c04206ae58c5ab0601e8a80eadb9fb1",
    ),
    "8758f064381939c8a568c206a78fefff21e28804": (
        "959695459231e99c3ad05195c344c418c3bea227", frozenset({STORY_17_2_DOCS_TESTS}),
        1, "7d216652d6c6d2ac92049e9454a131170c04206ae58c5ab0601e8a80eadb9fb1",
    ),
    "8d70061f7ad6b8a3205f2b16d635ca14616b09f4": (
        "80304324eb4c1db46f3278c9fae59ede6d00e454", frozenset({STORY_17_2_DOCS_TESTS}),
        3, "fad7c45e36f865d4d11771294f023c95cf0fca184351d5cdeedfc35015f4003d",
    ),
    "210277a638f7a6fac844840d56c2d1762e442e9d": (
        "f072dcdcd7695dd936442cf8fb4cd92e9aa4c0f7", frozenset({STORY_17_2_DOCS_TESTS}),
        3, "9bf79590dde20627381e7dd32af309c0d513d1eeed899c1c97f60514d511b3ff",
    ),
}
STORY_17_2_BOOKKEEPING_COMMIT = "90bd0f62c12412184299abade0dd91f18d8301fb"
STORY_17_2_BOOKKEEPING_PARENT = "85eaea969d1abeef4defc7a5a5646d0bb935a92a"
STORY_17_2_BOOKKEEPING_SUBJECT = "fix: story 17.2"
STORY_17_2_BOOKKEEPING_PATHS = frozenset({
    "_bmad-output/initiative-frontcomposer/plan-17-2-strict-history-maintenance.md",
    STORY_17_2_PLAN,
    "docs/reference/story-artifact-validation.md",
    "eng/tests/test_validate_story_artifacts.py",
    "eng/validate-story-artifacts.py",
    "references/Hexalith.AI.Tools",
    "references/Hexalith.CiCd",
    "references/Hexalith.Commons",
    "references/Hexalith.EventStore",
    "references/Hexalith.Memories",
    "references/Hexalith.Parties",
    "references/Hexalith.Platform",
    "references/Hexalith.PolymorphicSerializations",
    "references/Hexalith.Tenants",
})


@dataclass(frozen=True)
class StoryMetadata:
    baseline_commit: str
    story_id: str
    metadata_failures: list[str]
    file_list: dict[str, str]
    unrelated: dict[str, str]
    blockers: dict[str, str]
    commit_scope_dispositions: dict[str, tuple[str, str]]
    commit_scope_disposition_failures: list[str]
    checked_tasks: list[tuple[int, str]]
    notices: list[str]
    evidence_text: str
    # Keep both declarations before the v7 compatibility parser chooses a baseline.
    declared_baseline_commit: str | None = None
    declared_baseline_revision: str | None = None


@dataclass(frozen=True)
class ChangedFiles:
    files: list[str]
    source: str
    base: str


@dataclass(frozen=True)
class CommitEvidence:
    sha: str
    subject: str
    paths: list[str]
    story_id_matches: bool
    classification: str
    disposition_reason: str
    # Touched paths an exclusion pattern covers. They stay in `paths` -- the report
    # never hides a path -- but they carry no ownership and no interleaving.
    excluded_paths: tuple[str, ...] = ()
    # A declared non-owning kind that this commit's ownership overrode. Recorded
    # so an ignored declaration is visible rather than silently inert.
    inert_declaration: str = ""
    # Code-authorized reconciliation destinations, keyed by the original Git path.
    # Only historical ownership may populate this field. Paths remain unmodified.
    reconciles_to: dict[str, str] = field(default_factory=dict)


@dataclass(frozen=True)
class WorkspaceEvidence:
    staged: list[str]
    unstaged: list[str]
    untracked: list[str]
    unresolved: list[str]


@dataclass(frozen=True)
class CommitScopeEvidence:
    story_id: str
    baseline: str
    candidate: str
    commits: list[CommitEvidence]
    merges: list[CommitEvidence]
    workspace: WorkspaceEvidence


@dataclass(frozen=True)
class RepositoryStoryArtifact:
    path: Path
    story_id: str
    status: str
    superseded_by: str
    final_revision: str
    unresolved_items: tuple[tuple[int, str], ...]
    delivery_paths: frozenset[str]


@dataclass(frozen=True)
class RetrospectiveAction:
    action_id: str
    fields: dict[str, str]
    evidence_paths: frozenset[str]


def normalize_lifecycle_status(value: str) -> str:
    """Normalize equivalent artifact and sprint lifecycle spellings."""
    normalized = parse_frontmatter_scalar(value).strip().rstrip(".").lower()
    return "review" if normalized == "in-review" else normalized


def parse_sprint_development_status(path: Path) -> tuple[dict[str, str], list[str]]:
    """Parse the maintained development_status mapping without a YAML dependency."""
    failures: list[str] = []
    statuses: dict[str, str] = {}
    try:
        lines = path.read_text(encoding="utf-8").splitlines()
    except (OSError, UnicodeDecodeError) as exc:
        return {}, [f"repository integrity: sprint-status.yaml cannot be read: {exc}"]
    in_mapping = False
    for line_number, line in enumerate(lines, start=1):
        if line.rstrip() == "development_status:":
            if in_mapping:
                failures.append(
                    "repository integrity: duplicate development_status mapping in "
                    f"sprint-status.yaml at line {line_number}"
                )
            in_mapping = True
            continue
        if not in_mapping:
            continue
        if line and not line[0].isspace():
            break
        stripped = line.strip()
        if not stripped or stripped.startswith("#"):
            continue
        match = re.fullmatch(r" {2}([A-Za-z0-9][A-Za-z0-9._-]*):\s*(\S.*?)\s*", line)
        if not match:
            failures.append(
                "repository integrity: malformed development_status row in "
                f"sprint-status.yaml:{line_number}: {format_report_value(stripped)}"
            )
            continue
        key = match.group(1)
        value = normalize_lifecycle_status(match.group(2))
        if key in statuses:
            failures.append(
                f"repository integrity: duplicate development_status key {key!r} "
                f"in sprint-status.yaml:{line_number}"
            )
            continue
        statuses[key] = value
        if value not in SPRINT_LIFECYCLE_STATUSES:
            failures.append(
                f"repository integrity: sprint key {key!r} has unsupported lifecycle "
                f"status {value!r}"
            )
    if not in_mapping:
        failures.append(
            "repository integrity: sprint-status.yaml is missing development_status"
        )
    return statuses, failures


def sprint_candidates_for_story(statuses: dict[str, str], story_id: str) -> list[str]:
    """Return numeric Epic 11 queue rows for one ordinary story identity."""
    match = re.fullmatch(r"11\.(\d+)", story_id)
    if not match:
        return []
    prefix = f"11-{int(match.group(1))}"
    return sorted(
        key for key in statuses if key == prefix or key.startswith(prefix + "-")
    )


def validate_epic_lifecycles(statuses: dict[str, str]) -> list[str]:
    """Reconcile declared epic completion/start state with numeric child rows."""
    failures: list[str] = []
    for epic_key in sorted(statuses):
        epic = re.fullmatch(r"epic-(\d+)", epic_key, re.IGNORECASE)
        if not epic:
            continue
        expected = statuses[epic_key]
        if expected not in {"backlog", "in-progress", "done"}:
            failures.append(
                f"repository integrity: sprint {epic_key} has unsupported epic "
                f"lifecycle status {expected!r}; expected backlog, in-progress, or done"
            )
            continue
        if expected == "in-progress":
            continue
        epic_number = epic.group(1).lstrip("0") or "0"
        has_children = False
        for child_key in sorted(statuses):
            child = re.fullmatch(r"(\d+)[.-]\d+[a-z]*(?:-.*)?", child_key, re.IGNORECASE)
            if not child or (child.group(1).lstrip("0") or "0") != epic_number:
                continue
            has_children = True
            if statuses[child_key] != expected:
                failures.append(
                    f"repository integrity: sprint {epic_key}={expected!r} "
                    f"disagrees with child {child_key}={statuses[child_key]!r}; "
                    f"expected every numeric child to be {expected}"
                )
        if expected == "done" and not has_children:
            failures.append(
                f"repository integrity: sprint {epic_key}='done' has no numeric child rows"
            )
    return failures


def story_identity_from_heading(value: str) -> tuple[str, bool] | None:
    """Return a canonical repository story identity and whether it used a colon."""
    match = REPOSITORY_STORY_HEADING.match(value.strip())
    if not match:
        return None
    epic, story, suffix = match.group(1), match.group(2), match.group(3).lower()
    return f"{int(epic)}.{int(story)}{suffix}", ":" in match.group("delimiter")


def repository_artifact_status(
    frontmatter: dict[str, str], text: str
) -> tuple[str, list[str]]:
    """Read one unambiguous lifecycle status from frontmatter/body status shadows."""
    values: list[str] = []
    if "status" in frontmatter:
        values.append(normalize_lifecycle_status(frontmatter["status"]))
    for _, line in scan_semantic_lines(text)[0]:
        heading = match_structural_heading(line)
        if heading and len(heading.group(1)) == 2:
            break
        if match := re.fullmatch(r"Status:\s*(\S.*?)\s*", line.strip(), re.IGNORECASE):
            values.append(normalize_lifecycle_status(match.group(1)))
    distinct = {value for value in values if value}
    if not distinct:
        return "", ["missing lifecycle status"]
    if len(distinct) > 1:
        return "", ["conflicting lifecycle statuses: " + ", ".join(sorted(distinct))]
    status = next(iter(distinct))
    if status not in REPOSITORY_ARTIFACT_STATUSES:
        return status, [f"unsupported lifecycle status {status!r}"]
    return status, []


def extract_unresolved_repository_items(text: str) -> tuple[tuple[int, str], ...]:
    """Return unchecked items under a Tasks or Review Findings section.

    Review scope closes at a peer heading as well as a parent heading. This keeps an
    unrelated checklist under the next ``###`` section out of the prior review.
    """
    unresolved: list[tuple[int, str]] = []
    section_level = 0
    in_relevant_section = False
    for line_number, line in scan_semantic_lines(text)[0]:
        heading = match_structural_heading(line)
        if heading:
            level = len(heading.group(1))
            heading_text = heading.group(2).strip().lower()
            if in_relevant_section and level <= section_level:
                in_relevant_section = False
            if (
                is_task_heading(heading_text)
                or heading_text.startswith("review findings")
            ):
                in_relevant_section = True
                section_level = level
            continue
        if in_relevant_section and (match := UNCHECKED_TASK.match(line)):
            unresolved.append((line_number, match.group(1).strip()))
    return tuple(unresolved)


def extract_delivery_paths(text: str) -> frozenset[str]:
    """Extract deterministic artifact-owned delivery paths from Code Map/File List."""
    sections = extract_sections(text)
    paths: set[str] = set()
    for section_name in ("code map", "file list"):
        for match in re.finditer(r"`([^`]+)`", sections.get(section_name, "")):
            value = match.group(1).strip().replace("\\", "/")
            value = value.removeprefix("{project-root}/").removeprefix("./")
            value = PATH_COORDINATE.sub("", value)
            if (
                "/" not in value
                or value.startswith(("/", "http://", "https://"))
                or any(character in value for character in "*?{}")
                or " " in value
            ):
                continue
            paths.add(value.rstrip("/"))
    return frozenset(paths)


def filename_story_number(path: Path) -> str:
    stem = path.stem.removeprefix("spec-")
    match = re.match(r"^11-(\d+)(?:-|$)", stem)
    return f"11.{int(match.group(1))}" if match else ""


def filename_matches_queue(path: Path, queue_keys: list[str]) -> bool:
    stem = path.stem.removeprefix("spec-")
    return any(stem.startswith(key) or key.startswith(stem) for key in queue_keys)


def parse_repository_story_artifacts(
    root: Path,
    implementation_root: Path,
    sprint_statuses: dict[str, str],
) -> tuple[list[RepositoryStoryArtifact], list[str]]:
    """Parse active and superseded Epic 11 artifacts, propagating every parse failure."""
    artifacts: list[RepositoryStoryArtifact] = []
    failures: list[str] = []
    child_paths = {
        implementation_root / filename: story_id
        for story_id, filename in EPIC_11_CHILD_ARTIFACTS.items()
    }
    for path in sorted(implementation_root.glob("*.md")):
        try:
            text = path.read_text(encoding="utf-8")
        except (OSError, UnicodeDecodeError) as exc:
            if filename_story_number(path) or path in child_paths:
                failures.append(
                    f"repository integrity: {path.relative_to(root).as_posix()} cannot "
                    f"be read as UTF-8: {exc}"
                )
            continue
        frontmatter, frontmatter_failures, invalid_keys = extract_frontmatter(text)
        semantic_lines, semantic_failures = scan_semantic_lines(text)
        identities: list[tuple[str, bool, str]] = []
        identity_failures: list[str] = []
        title = frontmatter.get("title", "").strip()
        if title:
            if identity := story_identity_from_heading(title):
                identities.append((*identity, "title"))
            elif EPIC_11_STORY_CLAIM.match(title):
                identity_failures.append(
                    f"malformed title Story identity {title!r}"
                )
        h1_text = first_markdown_h1(semantic_lines)
        if identity := story_identity_from_heading(h1_text):
            identities.append((*identity, "H1"))
        elif EPIC_11_STORY_CLAIM.match(h1_text):
            identity_failures.append(f"malformed H1 Story identity {h1_text!r}")
        explicit_present = "story_id" in frontmatter
        explicit = frontmatter.get("story_id", "").strip()
        if explicit_present:
            match = re.fullmatch(r"(\d+)[.-](\d+)([a-z]?)", explicit, re.IGNORECASE)
            if match:
                identities.append(
                    (
                        f"{int(match.group(1))}.{int(match.group(2))}{match.group(3).lower()}",
                        True,
                        "story_id",
                    )
                )
            else:
                identity_failures.append(
                    f"invalid story_id {explicit!r}; expected '<epic>.<story>'"
                )
        document_identities = {identity for identity, _, _ in identities}
        child_identity = child_paths.get(path)
        numeric_identity = filename_story_number(path)
        queue_keys = sprint_candidates_for_story(sprint_statuses, numeric_identity)
        queue_filename_match = filename_matches_queue(path, queue_keys)
        body_status_present = False
        for _, line in semantic_lines:
            heading = match_structural_heading(line)
            if heading and len(heading.group(1)) == 2:
                break
            if re.fullmatch(r"Status:\s*\S.*", line.strip(), re.IGNORECASE):
                body_status_present = True
                break
        artifact_identity_signal = bool(
            title or explicit_present or "status" in frontmatter or body_status_present
        )
        epic_11_identity = any(
            identity.startswith("11.") for identity in document_identities
        )
        candidate = bool(
            child_identity
            or queue_filename_match
            or (epic_11_identity and artifact_identity_signal)
            or explicit_present
            or (
                artifact_identity_signal
                and any(
                    EPIC_11_STORY_CLAIM.match(value)
                    for value in (title, h1_text, explicit)
                    if value
                )
            )
        )
        if not candidate:
            continue
        relative = path.relative_to(root).as_posix()
        for failure in (*frontmatter_failures, *semantic_failures):
            failures.append(f"repository integrity: {relative}: {failure}")
        if invalid_keys & {"status", "superseded_by", "final_revision", "story_id", "title"}:
            failures.append(
                f"repository integrity: {relative} has ambiguous integrity metadata: "
                + ", ".join(sorted(invalid_keys))
            )
        failures.extend(
            f"repository integrity: Story artifact {relative} has {failure}"
            for failure in identity_failures
        )
        if child_identity:
            document_identities.add(child_identity)
        if not document_identities:
            failures.append(
                f"repository integrity: {relative} has no explicit Epic 11 Story identity"
            )
            continue
        if len(document_identities) != 1:
            evidence = ", ".join(
                f"{source}={identity}" for identity, _, source in identities
            )
            failures.append(
                f"repository integrity: {relative} has conflicting Story identities: {evidence}"
            )
            continue
        story_id = next(iter(document_identities))
        if child_identity and story_id != child_identity:
            failures.append(
                f"repository integrity: expected child artifact {relative} to identify "
                f"Story {child_identity}, got Story {story_id}"
            )
            continue
        if not child_identity and numeric_identity and story_id != numeric_identity:
            failures.append(
                f"repository integrity: {relative} filename identifies Story "
                f"{numeric_identity} but document identifies Story {story_id}"
            )
            continue
        if not story_id.startswith("11."):
            continue
        status, status_failures = repository_artifact_status(frontmatter, text)
        failures.extend(
            f"repository integrity: Story {story_id} artifact {relative}: {failure}"
            for failure in status_failures
        )
        artifacts.append(
            RepositoryStoryArtifact(
                path=path,
                story_id=story_id,
                status=status,
                superseded_by=frontmatter.get("superseded_by", "").strip(),
                final_revision=frontmatter.get("final_revision", "").strip(),
                unresolved_items=extract_unresolved_repository_items(text),
                delivery_paths=extract_delivery_paths(text),
            )
        )
    return artifacts, failures


def validate_child_topology(
    root: Path,
    implementation_root: Path,
    artifacts: list[RepositoryStoryArtifact],
    sprint_statuses: dict[str, str],
) -> list[str]:
    failures: list[str] = []
    artifact_by_path = {artifact.path: artifact for artifact in artifacts}
    expected_keys = set(EPIC_11_CHILD_QUEUE_KEYS.values())
    for story_id, filename in EPIC_11_CHILD_ARTIFACTS.items():
        path = implementation_root / filename
        relative = path.relative_to(root).as_posix()
        artifact = artifact_by_path.get(path)
        if artifact is None:
            failures.append(
                f"repository integrity: required materialized child Story {story_id} "
                f"artifact is missing: {relative}"
            )
        key = EPIC_11_CHILD_QUEUE_KEYS[story_id]
        if key not in sprint_statuses:
            failures.append(
                f"repository integrity: required materialized child Story {story_id} "
                f"queue key is missing: {key}"
            )
        if artifact and key in sprint_statuses and artifact.status:
            if normalize_lifecycle_status(artifact.status) != sprint_statuses[key]:
                failures.append(
                    f"repository integrity: child Story {story_id} status mismatch: "
                    f"artifact {artifact.status!r}, queue {key}={sprint_statuses[key]!r}"
                )
    for key in sorted(sprint_statuses):
        if not EPIC_11_QUEUE_FAMILY.fullmatch(key):
            continue
        if key not in expected_keys:
            failures.append(
                f"repository integrity: nonimplementable parent/unknown child queue key "
                f"is not allowed: {key}"
            )
    return failures


def validate_artifact_uniqueness_and_queue(
    root: Path,
    implementation_root: Path,
    artifacts: list[RepositoryStoryArtifact],
    sprint_statuses: dict[str, str],
) -> tuple[dict[str, RepositoryStoryArtifact], list[str]]:
    failures: list[str] = []
    records_by_path = {artifact.path: artifact for artifact in artifacts}
    active_by_story: dict[str, list[RepositoryStoryArtifact]] = {}
    for artifact in artifacts:
        relative = artifact.path.relative_to(root).as_posix()
        if artifact.status != "superseded" and artifact.superseded_by:
            failures.append(
                f"repository integrity: active Story {artifact.story_id} artifact "
                f"{relative} declares superseded_by but status is "
                f"{artifact.status or '(missing)'!r}"
            )
        if artifact.status == "superseded":
            target_text = artifact.superseded_by.replace("\\", "/")
            if not target_text:
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} is missing superseded_by"
                )
                continue
            if Path(target_text).is_absolute():
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} must use a repository-relative superseded_by path: "
                    f"{target_text}"
                )
                continue
            target = (root / target_text).resolve()
            try:
                target.relative_to(implementation_root.resolve())
            except ValueError:
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} targets a file outside implementation-artifacts: {target_text}"
                )
                continue
            if target == artifact.path.resolve():
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} cannot supersede itself"
                )
                continue
            successor = records_by_path.get(target)
            if successor is None:
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} has missing successor {target_text}"
                )
            elif successor.story_id != artifact.story_id:
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} targets different Story {successor.story_id}: {target_text}"
                )
            elif successor.status == "superseded":
                failures.append(
                    f"repository integrity: superseded Story {artifact.story_id} artifact "
                    f"{relative} targets another superseded record: {target_text}"
                )
            continue
        active_by_story.setdefault(artifact.story_id, []).append(artifact)
    active: dict[str, RepositoryStoryArtifact] = {}
    for story_id, records in sorted(active_by_story.items()):
        if len(records) != 1:
            failures.append(
                f"repository integrity: Story {story_id} has duplicate active artifacts: "
                + ", ".join(record.path.relative_to(root).as_posix() for record in records)
            )
            continue
        artifact = records[0]
        active[story_id] = artifact
        if story_id in EPIC_11_CHILD_QUEUE_KEYS:
            candidates = [EPIC_11_CHILD_QUEUE_KEYS[story_id]]
        else:
            candidates = sprint_candidates_for_story(sprint_statuses, story_id)
        if len(candidates) != 1:
            failures.append(
                f"repository integrity: active Story {story_id} artifact "
                f"{artifact.path.relative_to(root).as_posix()} maps to "
                f"{len(candidates)} sprint rows: {', '.join(candidates) or '(none)'}"
            )
            continue
        key = candidates[0]
        if key in sprint_statuses and artifact.status:
            artifact_status = normalize_lifecycle_status(artifact.status)
            if artifact_status != sprint_statuses[key]:
                failures.append(
                    f"repository integrity: Story {story_id} status mismatch: artifact "
                    f"{artifact.status!r}, sprint {key}={sprint_statuses[key]!r}"
                )
    return active, failures


def revision_changed_paths(root: Path, revision: str) -> tuple[list[str], str]:
    result = run_subprocess(
        [
            "git",
            "diff-tree",
            "--root",
            "-m",
            "--no-commit-id",
            "--name-only",
            "-r",
            revision,
            "--",
        ],
        root,
    )
    if result.returncode != 0:
        return [], result.stderr.strip() or result.stdout.strip() or "git diff-tree failed"
    return sorted({line.strip() for line in result.stdout.splitlines() if line.strip()}), ""


def delivery_path_matches(changed_path: str, declared_path: str) -> bool:
    return changed_path == declared_path or changed_path.startswith(declared_path + "/")


def validate_final_revisions(
    root: Path, active: dict[str, RepositoryStoryArtifact]
) -> list[str]:
    failures: list[str] = []
    for story_id, artifact in sorted(active.items()):
        if artifact.status != "done" or not artifact.final_revision:
            continue
        revision = artifact.final_revision
        relative = artifact.path.relative_to(root).as_posix()
        if not re.fullmatch(r"[0-9a-f]{40}", revision):
            failures.append(
                f"repository integrity: Story {story_id} artifact {relative} has "
                f"noncanonical final_revision {revision!r}; expected 40 lowercase hex characters"
            )
            continue
        object_type = run_subprocess(["git", "cat-file", "-t", revision], root)
        if object_type.returncode != 0:
            failures.append(
                f"repository integrity: Story {story_id} artifact {relative} final_revision "
                f"{revision} does not exist"
            )
            continue
        if object_type.stdout.strip() != "commit":
            failures.append(
                f"repository integrity: Story {story_id} artifact {relative} final_revision "
                f"{revision} is a {object_type.stdout.strip() or 'non-commit'} object, "
                "not a commit"
            )
            continue
        ancestry = run_subprocess(
            ["git", "merge-base", "--is-ancestor", revision, "HEAD"], root
        )
        if ancestry.returncode != 0:
            failures.append(
                f"repository integrity: Story {story_id} artifact {relative} final_revision "
                f"{revision} is not an ancestor of HEAD"
            )
            continue
        changed_paths, error = revision_changed_paths(root, revision)
        if error:
            failures.append(
                f"repository integrity: Story {story_id} artifact {relative} "
                f"final_revision {revision} paths cannot be inspected: {error}"
            )
            continue
        relevant = sorted(
            path
            for path in changed_paths
            if not path.startswith("_bmad-output/")
            and any(
                delivery_path_matches(path, declared)
                for declared in artifact.delivery_paths
            )
        )
        if not relevant:
            failures.append(
                f"repository integrity: Story {story_id} artifact {relative} "
                f"final_revision {revision} has no changed non-artifact delivery path declared "
                "by that artifact"
            )
    return failures


def validate_completed_artifact_items(
    root: Path, active: dict[str, RepositoryStoryArtifact]
) -> list[str]:
    failures: list[str] = []
    for story_id, artifact in sorted(active.items()):
        if artifact.status != "done":
            continue
        relative = artifact.path.relative_to(root).as_posix()
        for line_number, item in artifact.unresolved_items:
            failures.append(
                f"repository integrity: done Story {story_id} has unresolved required/review "
                f"item in {relative}:{line_number}: {format_report_value(item)}"
            )
    return failures


def parse_planning_statuses(
    path: Path,
) -> tuple[dict[str, list[str]], dict[str, tuple[str, str]], list[str]]:
    """Parse explicit Story statuses and materialized-child rows from epics.md."""
    failures: list[str] = []
    statuses: dict[str, list[str]] = {}
    children: dict[str, tuple[str, str]] = {}
    try:
        text = path.read_text(encoding="utf-8")
    except (OSError, UnicodeDecodeError) as exc:
        return {}, {}, [f"repository integrity: epics.md cannot be read: {exc}"]
    current_story = ""
    for line_number, line in enumerate(text.splitlines(), start=1):
        heading = re.match(r"^### Story 11\.(\d+):(?:\s|$)", line)
        if heading:
            current_story = f"11.{int(heading.group(1))}"
            continue
        if re.match(r"^###\s+Story\s+0*11(?:[.\-:\s]|$)", line, re.IGNORECASE):
            current_story = ""
            failures.append(
                f"repository integrity: malformed maintained Story 11 heading "
                f"at epics.md:{line_number}: {format_report_value(line.strip())}"
            )
            continue
        if line.startswith("### "):
            current_story = ""
        status = re.search(
            r"\*\*Status:\*\*\s*(.*?)(?=\s+\*\*[^*]+:\*\*|$)", line
        )
        if current_story and status:
            value = normalize_lifecycle_status(status.group(1))
            statuses.setdefault(current_story, []).append(value)
            if value not in SPRINT_LIFECYCLE_STATUSES:
                failures.append(
                    f"repository integrity: planning Story {current_story} has unsupported "
                    f"status {value!r} at epics.md:{line_number}"
                )
        child = re.match(
            r"^- \*\*(11\.(?:17|18|19)[a-z]+)\s+.*?"
            r"\(`([^`]+\.md)`,\s*([A-Za-z-]+)\)\.\*\*",
            line,
            re.IGNORECASE,
        )
        if child:
            story_id = child.group(1).lower()
            if story_id not in EPIC_11_CHILD_ARTIFACTS:
                failures.append(
                    f"repository integrity: unexpected planning child Story {story_id} "
                    f"at epics.md:{line_number}"
                )
                continue
            if story_id in children:
                failures.append(
                    f"repository integrity: duplicate planning child Story {story_id} "
                    f"at epics.md:{line_number}"
                )
            children[story_id] = (
                child.group(2),
                normalize_lifecycle_status(child.group(3)),
            )
    return statuses, children, failures


def validate_planning_statuses(
    planning_path: Path,
    sprint_statuses: dict[str, str],
) -> list[str]:
    planning, children, failures = parse_planning_statuses(planning_path)
    for story_id, values in sorted(planning.items()):
        if len(values) != 1:
            failures.append(
                f"repository integrity: planning Story {story_id} has {len(values)} explicit "
                "statuses; expected exactly one"
            )
            continue
        candidates = sprint_candidates_for_story(sprint_statuses, story_id)
        if len(candidates) != 1:
            failures.append(
                f"repository integrity: planning Story {story_id} maps to {len(candidates)} "
                f"sprint rows: {', '.join(candidates) or '(none)'}"
            )
            continue
        key = candidates[0]
        if sprint_statuses[key] != values[0]:
            failures.append(
                f"repository integrity: planning Story {story_id} status {values[0]!r} "
                f"disagrees with sprint {key}={sprint_statuses[key]!r}"
            )
    for story_id, expected_filename in EPIC_11_CHILD_ARTIFACTS.items():
        if story_id not in children:
            failures.append(
                f"repository integrity: planning entry for materialized child Story "
                f"{story_id} is missing"
            )
            continue
        filename, status = children[story_id]
        key = EPIC_11_CHILD_QUEUE_KEYS[story_id]
        if filename != expected_filename:
            failures.append(
                f"repository integrity: planning child Story {story_id} names {filename!r}; "
                f"expected {expected_filename!r}"
            )
        if key in sprint_statuses and status != sprint_statuses[key]:
            failures.append(
                f"repository integrity: planning child Story {story_id} status {status!r} "
                f"disagrees with sprint {key}={sprint_statuses[key]!r}"
            )
    return failures


def parse_retrospective_actions(path: Path) -> tuple[dict[str, RetrospectiveAction], list[str]]:
    failures: list[str] = []
    actions: dict[str, RetrospectiveAction] = {}
    try:
        lines = path.read_text(encoding="utf-8").splitlines()
    except (OSError, UnicodeDecodeError) as exc:
        return {}, [f"repository integrity: sprint-status.yaml cannot be read: {exc}"]
    id_rows: list[tuple[int, str]] = []
    for index, line in enumerate(lines):
        if match := re.fullmatch(r"  - id:\s*(.*?)\s*", line):
            id_rows.append((index, parse_frontmatter_scalar(match.group(1))))
    for position, (start, action_id) in enumerate(id_rows):
        if not re.fullmatch(r"E11R-AI-[1-8]", action_id):
            continue
        end = id_rows[position + 1][0] if position + 1 < len(id_rows) else len(lines)
        block = lines[start:end]
        if action_id in actions:
            failures.append(
                f"repository integrity: duplicate retrospective action {action_id}"
            )
            continue
        fields: dict[str, str] = {}
        evidence_scalars: list[str] = []
        evidence_parts: list[str] = []
        in_evidence = False

        def finish_evidence_item() -> None:
            if evidence_parts:
                evidence_scalars.append(" ".join(evidence_parts))
                evidence_parts.clear()

        for offset, line in enumerate(block[1:], start=start + 2):
            if in_evidence:
                if re.fullmatch(r"    evidence:\s*", line):
                    finish_evidence_item()
                    failures.append(
                        f"repository integrity: {action_id} has duplicate field 'evidence' "
                        f"at sprint-status.yaml:{offset}"
                    )
                    continue
                if re.match(r"^    [A-Za-z_][A-Za-z0-9_-]*:\s*", line):
                    finish_evidence_item()
                    in_evidence = False
                elif item := re.match(r"^      -\s*(.*?)\s*$", line):
                    finish_evidence_item()
                    evidence_parts.append(item.group(1))
                    continue
                elif evidence_parts and line.startswith("        "):
                    evidence_parts.append(line.strip())
                    continue
                elif not line.strip():
                    continue
                else:
                    finish_evidence_item()
                    in_evidence = False
            scalar = re.match(
                r"^    (epic|status|closed|implementation_story|ref):\s*(.*?)\s*$",
                line,
            )
            if scalar:
                key, raw = scalar.groups()
                if key in fields:
                    failures.append(
                        f"repository integrity: {action_id} has duplicate field {key!r} "
                        f"at sprint-status.yaml:{offset}"
                    )
                else:
                    fields[key] = parse_frontmatter_scalar(raw)
                in_evidence = False
                continue
            if re.match(r"^    evidence:\s*$", line):
                if "evidence" in fields:
                    failures.append(
                        f"repository integrity: {action_id} has duplicate field 'evidence' "
                        f"at sprint-status.yaml:{offset}"
                    )
                fields["evidence"] = "present"
                in_evidence = True
                continue
        finish_evidence_item()
        evidence_paths: set[str] = set()
        for raw_scalar in evidence_scalars:
            scalar = parse_frontmatter_scalar(raw_scalar)
            path_match = re.match(
                r"^(_bmad-output/implementation-artifacts/"
                r"[A-Za-z0-9._/-]+\.md)(?=\s|$)",
                scalar,
            )
            if path_match:
                evidence_paths.add(path_match.group(1))
        actions[action_id] = RetrospectiveAction(
            action_id, fields, frozenset(evidence_paths)
        )
    for action_id in EPIC_11_ACTION_STORIES:
        if action_id not in actions:
            failures.append(
                f"repository integrity: retrospective action {action_id} is missing"
            )
    return actions, failures


def validate_retrospective_actions(
    root: Path,
    sprint_path: Path,
    actions: dict[str, RetrospectiveAction],
    active: dict[str, RepositoryStoryArtifact],
) -> list[str]:
    failures: list[str] = []
    for action_id, expected_story in EPIC_11_ACTION_STORIES.items():
        action = actions.get(action_id)
        if action is None:
            continue
        fields = action.fields
        if fields.get("epic") != "11":
            failures.append(
                f"repository integrity: {action_id} epic must be 11, got "
                f"{fields.get('epic', '(missing)')!r}"
            )
        if fields.get("implementation_story") != expected_story:
            failures.append(
                f"repository integrity: {action_id} implementation_story must be "
                f"{expected_story}, got {fields.get('implementation_story', '(missing)')!r}"
            )
        status = fields.get("status", "")
        if status not in {"open", "done"}:
            failures.append(
                f"repository integrity: {action_id} has unsupported status {status!r}"
            )
        closed = fields.get("closed", "")
        valid_closed_date = False
        if re.fullmatch(r"\d{4}-\d{2}-\d{2}", closed):
            try:
                valid_closed_date = datetime.date.fromisoformat(closed).isoformat() == closed
            except ValueError:
                pass
        if status == "done" and not valid_closed_date:
            failures.append(
                f"repository integrity: {action_id} done status requires an ISO YYYY-MM-DD "
                f"closed date, got {closed or '(missing)'!r}"
            )
        if status == "open" and closed:
            failures.append(
                f"repository integrity: {action_id} is open but declares closed={closed!r}"
            )
        if fields.get("evidence") != "present":
            failures.append(
                f"repository integrity: {action_id} is missing required evidence"
            )
        matching_evidence = False
        for evidence_path in sorted(action.evidence_paths):
            resolved = (root / evidence_path).resolve()
            try:
                resolved.relative_to(root)
            except ValueError:
                failures.append(
                    f"repository integrity: {action_id} evidence path escapes the repository: "
                    f"{evidence_path}"
                )
                continue
            if not resolved.is_file():
                failures.append(
                    f"repository integrity: {action_id} evidence path does not resolve: "
                    f"{evidence_path}"
                )
            artifact = active.get(expected_story)
            if artifact and resolved == artifact.path.resolve():
                matching_evidence = True
        if not matching_evidence:
            failures.append(
                f"repository integrity: {action_id} evidence does not include the active "
                f"Story {expected_story} artifact"
            )
        implementation = active.get(expected_story)
        if action_id not in {"E11R-AI-1", "E11R-AI-8"}:
            if implementation and implementation.status == "done" and status != "done":
                failures.append(
                    f"repository integrity: {action_id} remains {status or '(missing)'} while "
                    f"its active Story {expected_story} artifact is done"
                )
            elif implementation and implementation.status != "done" and status != "open":
                failures.append(
                    f"repository integrity: {action_id} is {status or '(missing)'} while "
                    f"its active Story {expected_story} artifact is "
                    f"{implementation.status or '(missing)'}; expected open"
                )
        if action_id == "E11R-AI-8" and implementation:
            expected_status = "done" if implementation.status == "done" else "open"
            if status != expected_status:
                failures.append(
                    f"repository integrity: E11R-AI-8 must remain open until Story 11.32 "
                    f"is done; story status={implementation.status!r}, action status={status!r}"
                )
    successor = sprint_path.parent / "spec-11-25-eventstore-3-106-evidence-reconciliation.md"
    if not successor.is_file():
        failures.append(
            "repository integrity: required E11R-AI-1 successor evidence is missing: "
            "_bmad-output/implementation-artifacts/"
            "spec-11-25-eventstore-3-106-evidence-reconciliation.md"
        )
    elif "E11R-AI-1" in actions:
        try:
            text = successor.read_text(encoding="utf-8")
            frontmatter = extract_frontmatter(text)[0]
            successor_status = normalize_lifecycle_status(frontmatter.get("status", ""))
        except (OSError, UnicodeDecodeError):
            successor_status = ""
        if successor_status != "done" and actions["E11R-AI-1"].fields.get("status") != "open":
            failures.append(
                "repository integrity: E11R-AI-1 must remain open while the active "
                f"Story 11.25 successor evidence is {successor_status or '(missing)'}"
            )
    return failures


def repository_integrity_is_active(
    root: Path, implementation_root: Path, planning_root: Path
) -> bool:
    """Distinguish the maintained corpus from isolated sentinel/story fixtures."""
    if planning_root.exists() or (implementation_root / "sprint-status.yaml").exists():
        return True
    if implementation_root.is_dir() and (
        any(implementation_root.glob("11-*.md"))
        or any(implementation_root.glob("spec-11-*.md"))
    ):
        return True
    anchors = [
        "_bmad-output/implementation-artifacts/sprint-status.yaml",
        "_bmad-output/planning-artifacts/epics.md",
        *(
            "_bmad-output/implementation-artifacts/" + filename
            for filename in EPIC_11_CHILD_ARTIFACTS.values()
        ),
    ]
    tracked = run_subprocess(["git", "ls-files", "--", *anchors], root)
    return tracked.returncode == 0 and bool(tracked.stdout.strip())


# The v7 store is live, while its immutable cutover inputs retain their original
# v6 identities. Keep the approved source revision independent of mutable plans.
V7_INITIATIVE = Path("_bmad-output/initiative-frontcomposer")
V6_MIGRATION_REVISION = "26e62843352389622b9633a6a79d7fbfcb9ccbfd"
V6_ARCHIVED_LEDGERS = {
    "epics.md": "_bmad-output/planning-artifacts/epics.md",
    "sprint-status.yaml": "_bmad-output/implementation-artifacts/sprint-status.yaml",
}
V6_STORY_PATH = re.compile(
    r"_bmad-output/implementation-artifacts/(?:spec-)?(\d+)-(\d+[a-z]?)-[A-Za-z0-9._-]+\.md"
)


def v7_integrity_is_active(root: Path) -> bool:
    """Retain the v7 gate across both unstaged and staged removal of the corpus."""
    if (root / V7_INITIATIVE).exists():
        return True
    anchor = V7_INITIATIVE.as_posix()
    tracked = run_subprocess(["git", "ls-files", "--", anchor], root)
    return bool(tracked.returncode == 0 and tracked.stdout.strip()) or (
        run_subprocess(["git", "cat-file", "-e", f"HEAD:{anchor}"], root).returncode == 0
    )


def historical_blob(root: Path, path: str) -> bytes | None:
    result = run_subprocess(
        ["git", "show", f"{V6_MIGRATION_REVISION}:{path}"], root, text=False
    )
    return result.stdout if result.returncode == 0 else None


def verify_v6_archive(root: Path, archive: Path) -> list[str]:
    """Verify immutable bytes and resolve historical evidence in its owning tree."""
    failures: list[str] = []
    for name, old_path in V6_ARCHIVED_LEDGERS.items():
        historical = historical_blob(root, old_path)
        current_path = archive / name
        if not current_path.is_file():
            failures.append(f"required v6 archive {name} is missing")
        elif historical is None:
            failures.append(f"approved v6 source {V6_MIGRATION_REVISION}:{old_path} is missing")
        elif current_path.read_bytes().replace(b"\r\n", b"\n") != historical.replace(b"\r\n", b"\n"):
            failures.append(f"v6 archive {name} differs from its approved source blob")
    if failures:
        return failures
    actions, parse_failures = parse_retrospective_actions(archive / "sprint-status.yaml")
    failures.extend(parse_failures)
    for action_id, action in actions.items():
        for path in sorted(action.evidence_paths):
            if historical_blob(root, path) is None:
                failures.append(f"{action_id} archived evidence does not resolve in the v6 source: {path}")
    for child in EPIC_11_CHILD_ARTIFACTS.values():
        path = f"_bmad-output/implementation-artifacts/{child}"
        if historical_blob(root, path) is None:
            failures.append(f"materialized Epic 11 child is missing from the v6 source: {child}")
    successor = "_bmad-output/implementation-artifacts/spec-11-25-eventstore-3-106-evidence-reconciliation.md"
    if historical_blob(root, successor) is None:
        failures.append("E11R-AI-1 successor evidence is missing from the v6 source")
    return failures


def load_v7_status(root: Path, initiative: Path) -> dict:
    """Read the same ticket joins and lifecycle state that BMad Loop consumes."""
    script = root / "_bmad/method/scripts/tickets.py"
    if not script.is_file():
        raise ValueError(f"{script.relative_to(root)} is missing")
    result = run_subprocess(
        [sys.executable, str(script), "--project-root", str(root), "status", str(initiative)], root
    )
    if result.returncode:
        reason = result.stderr.strip() or result.stdout.strip() or f"exit {result.returncode}"
        raise ValueError(f"tickets.py status failed: {reason.replace(str(root), '.')}")
    view = json.loads(result.stdout)
    if not isinstance(view, dict) or not isinstance(view.get("epics"), list) or not isinstance(view.get("tickets"), list):
        raise ValueError("tickets.py status did not return an initiative ticket tree")
    if view.get("problems"):
        problems = "; ".join(view["problems"]).replace(str(root), ".")
        raise ValueError(f"tickets.py status reported problems: {problems}")
    return view


def read_v7_plan(
    root: Path, path: Path, ref: str, expected_source: tuple[str, str] | None
) -> tuple[RepositoryStoryArtifact, list[str]]:
    """Read live plan evidence separately from its frozen v6 source record."""
    text = path.read_text(encoding="utf-8")
    fields, failures, _ = extract_frontmatter(text)
    if fields.get("type") not in {"feature", "bugfix", "refactor", "chore"}:
        failures.append("a v7 plan needs a supported build type")
    old_path = fields.get("v6_source")
    if old_path:
        old_match = V6_STORY_PATH.fullmatch(old_path)
        source = historical_blob(root, old_path) if old_match and old_match.groups() == expected_source else None
        child = EPIC_11_CHILD_ARTIFACTS.get(ref)
        # 11.17d alone includes its later Shell catalog alignment build record.
        child_paths = {child}
        if ref == "11.17d":
            child_paths.add("spec-11-17-align-shell-catalog-policy-with-builds.md")
        if child and Path(old_path).name not in child_paths:
            failures.append("v6_source does not identify the materialized Epic 11 child")
        if source is None:
            failures.append(f"v6_source does not identify this ticket in the approved v6 source: {old_path!r}")
        else:
            old_fm, _, _ = extract_frontmatter(source.decode("utf-8"))
            if normalize_lifecycle_status(old_fm.get("status", "")) == "superseded":
                failures.append("a superseded v6_source cannot supply live plan evidence")
            if old_fm.get("final_revision") and old_fm["final_revision"] != fields.get("final_revision"):
                failures.append("final_revision does not preserve the approved source revision")
    elif ref in EPIC_11_CHILD_ARTIFACTS or ref == "11.32":
        failures.append("required v6_source provenance is missing")
    active = re.split(r"^## Prior builds\s*$", text, maxsplit=1, flags=re.MULTILINE)[0]
    return RepositoryStoryArtifact(
        path=path,
        story_id=ref,
        status=fields.get("status", ""),
        superseded_by="",
        final_revision=fields.get("final_revision", ""),
        unresolved_items=extract_unresolved_repository_items(active),
        delivery_paths=extract_delivery_paths(active),
    ), [f"{path.relative_to(root).as_posix()}: {failure}" for failure in failures]


def validate_v7_repository_integrity(root: Path) -> list[str]:
    """Validate the live ticket tree and its historical v6 provenance independently."""
    initiative = root / V7_INITIATIVE
    archive = initiative / "archive-v6"
    errors: list[str] = []
    live_epic_11: dict[str, RepositoryStoryArtifact] = {}
    try:
        if not initiative.is_dir() or not (initiative / "tickets/tickets.toml").is_file():
            raise ValueError("required initiative tickets/tickets.toml is missing")
        errors.extend(verify_v6_archive(root, archive))
        old_statuses, statuses_failures = parse_sprint_development_status(archive / "sprint-status.yaml")
        errors.extend(statuses_failures)
        view = load_v7_status(root, initiative)
        rows = {(row["epic"], str(row["id"])): row for row in view["tickets"]}
        recorded: set[str] = set()
        old_keys = {key for key in old_statuses if re.match(r"^\d+-\d+[a-z]?-", key)}
        for epic in view["epics"]:
            slug, epic_id = epic["slug"], str(epic["id"])
            if not epic.get("folder"):
                errors.append(f"declared v7 epic {epic_id} has no envelope: {slug}")
                continue
            folder = initiative / "tickets" / slug / "tickets"
            breakdown = folder / "tickets.toml"
            with breakdown.open("rb") as stream:
                entries = tomllib.load(stream).get("entry", [])
            plans: dict[str, Path] = {}
            for plan in sorted(folder.glob("*-plan.md")):
                fields, _, _ = extract_frontmatter(plan.read_text(encoding="utf-8"))
                plans[fields.get("ticket", "")] = plan
            children = [row for (container, _), row in rows.items() if container == slug]
            if epic.get("status") == "done" and (
                not children or any(row["status"] not in {"done", "dropped"} for row in children)
            ):
                errors.append(f"done v7 epic {epic_id} must have children and all must be closed")
            if not epic.get("status") and any(row["status"] for row in children):
                errors.append(f"backlog v7 epic {epic_id} has started children")
            for entry in entries:
                entry_id = str(entry["id"])
                ref = f"{epic_id}.{entry_id}"
                if ref in {"11.17", "11.18", "11.19"}:
                    errors.append(f"nonimplementable Epic 11 parent {ref} cannot be a v7 ticket")
                key = entry.get("v6_key")
                expected_source = None
                if key is not None:
                    if not isinstance(key, str) or key not in old_keys or key in recorded:
                        errors.append(f"v7 ticket {ref} has an unknown or duplicate v6_key: {key!r}")
                        continue
                    recorded.add(key)
                    match = re.match(r"^(\d+)-(\d+[a-z]?)-", key)
                    expected_source = match.groups()
                    expected_ref = f"{expected_source[0]}.{expected_source[1]}"
                    expected_ref = next(
                        (child_ref for child_ref, child_key in EPIC_11_CHILD_QUEUE_KEYS.items() if child_key == key),
                        expected_ref,
                    )
                    if ref != expected_ref:
                        errors.append(f"v7 ticket {ref} reassigns v6_key {key!r}; expected {expected_ref}")
                    if old_statuses[key] != "backlog" and entry_id not in plans:
                        errors.append(f"started v7 ticket {ref} is missing its plan")
                if entry_id in plans and (key is not None or epic_id == "11"):
                    artifact, failures = read_v7_plan(root, plans[entry_id], ref, expected_source)
                    errors.extend(failures)
                    if epic_id == "11":
                        live_epic_11[ref] = artifact
        for key in sorted(old_keys - recorded):
            errors.append(f"v7 ticket tree is missing migrated key {key!r}")
    except (OSError, UnicodeDecodeError, ValueError, KeyError) as exc:
        errors.append(str(exc).replace(str(root), "."))
    return [
        *(f"repository integrity: {error.removeprefix('repository integrity: ')}" for error in errors),
        *validate_completed_artifact_items(root, live_epic_11),
        *validate_final_revisions(root, live_epic_11),
    ]


def validate_repository_integrity(root: Path) -> list[str]:
    """Validate maintained planning/implementation truth as one fail-closed corpus."""
    if v7_integrity_is_active(root):
        return validate_v7_repository_integrity(root)

    output_root = root / "_bmad-output"
    implementation_root = output_root / "implementation-artifacts"
    planning_root = output_root / "planning-artifacts"
    # Sentinel-only fixtures may place quoted examples below
    # implementation-artifacts/tests without materializing the maintained corpus.
    if not repository_integrity_is_active(root, implementation_root, planning_root):
        return []
    failures: list[str] = []
    required_paths = (
        (implementation_root, "implementation-artifacts directory"),
        (implementation_root / "sprint-status.yaml", "sprint-status.yaml"),
        (planning_root, "planning-artifacts directory"),
        (planning_root / "epics.md", "epics.md"),
    )
    for path, label in required_paths:
        if not path.exists():
            failures.append(
                f"repository integrity: required {label} is missing: "
                f"{path.relative_to(root).as_posix()}"
            )
    if failures:
        return failures
    sprint_path = implementation_root / "sprint-status.yaml"
    planning_path = planning_root / "epics.md"
    sprint_statuses, sprint_failures = parse_sprint_development_status(sprint_path)
    failures.extend(sprint_failures)
    failures.extend(validate_epic_lifecycles(sprint_statuses))
    artifacts, artifact_failures = parse_repository_story_artifacts(
        root, implementation_root, sprint_statuses
    )
    failures.extend(artifact_failures)
    failures.extend(
        validate_child_topology(
            root, implementation_root, artifacts, sprint_statuses
        )
    )
    active, uniqueness_failures = validate_artifact_uniqueness_and_queue(
        root, implementation_root, artifacts, sprint_statuses
    )
    failures.extend(uniqueness_failures)
    failures.extend(validate_completed_artifact_items(root, active))
    failures.extend(validate_final_revisions(root, active))
    failures.extend(validate_planning_statuses(planning_path, sprint_statuses))
    actions, action_parse_failures = parse_retrospective_actions(sprint_path)
    failures.extend(action_parse_failures)
    failures.extend(
        validate_retrospective_actions(root, sprint_path, actions, active)
    )
    return failures


def main() -> int:
    args = parse_args()
    try:
        evidence, notices, failures = validate(args)
    except (argparse.ArgumentTypeError, OSError) as exc:
        evidence, notices, failures = None, [], [str(exc)]

    if args.json:
        print(json.dumps({"evidence": evidence, "notices": notices, "failures": failures}, sort_keys=True))
    else:
        for notice in notices:
            print(notice)
        if failures:
            sys.stdout.flush()
            for failure in failures:
                print(failure, file=sys.stderr)
        else:
            print("Story artifact validation passed.")
    return int(bool(failures))


def validate(args: argparse.Namespace) -> tuple[dict | None, list[str], list[str]]:
    root = Path(args.project_root).resolve()
    failures: list[str] = []
    notices: list[str] = []

    candidate_mode = args.candidate is not None
    candidate_ref = args.candidate.strip() if candidate_mode else ""
    candidate_has_value = bool(candidate_ref)
    base_override_valid = args.base is None or bool(args.base.strip())

    invocation_failures: list[str] = []
    if candidate_mode and not args.story:
        invocation_failures.append("--candidate requires --story")
    if candidate_mode and not candidate_has_value:
        invocation_failures.append("--candidate requires a non-empty ref")
    if candidate_mode and args.changed_file:
        invocation_failures.append("--changed-file cannot be combined with --candidate")
    if not base_override_valid:
        invocation_failures.append("--base requires a non-empty ref")
    if args.json and not candidate_mode:
        invocation_failures.append("--json requires --candidate")
    if invocation_failures:
        return None, [], invocation_failures

    if not args.skip_sentinel:
        failures.extend(scan_sentinels(root, args.sentinel_root, args.exclude))

    # Repository integrity is the global blocking pass. Per-story invocations keep
    # their established strict/legacy behavior and remain usable in isolated authoring
    # fixtures that intentionally do not materialize the maintained corpus ledgers.
    if not args.story:
        failures.extend(validate_repository_integrity(root))

    json_evidence = None
    if args.story:
        story = resolve_under_root(root, args.story)
        metadata = parse_story_metadata(story)
        failures.extend(metadata.metadata_failures)
        notices.extend(metadata.notices)
        base = metadata.baseline_commit if args.base is None else args.base.strip()
        failures.extend(cli_unrelated_failures(args.unrelated, args.reason))
        cli_unrelated = parse_cli_unrelated(root, args.unrelated, args.reason)
        unrelated = {**metadata.unrelated, **cli_unrelated}
        commit_evidence: CommitScopeEvidence | None = None
        if candidate_mode:
            commit_evidence, commit_failures = collect_commit_scope_evidence(
                root,
                base,
                candidate_ref,
                metadata,
                story,
                args.exclude,
            )
            failures.extend(
                failure for failure in commit_failures if failure not in failures
            )
        else:
            failures.extend(
                failure
                for failure in metadata.commit_scope_disposition_failures
                if failure not in failures
            )
            # Authorization runs only against canonical range evidence, which legacy
            # mode never collects. A `bootstrap-owned` row therefore passed here
            # entirely unexamined; it grants nothing without commit evidence, but
            # accepting it silently made an unauthorized declaration look validated.
            failures.extend(
                f"bootstrap-owned declaration {sha} cannot be authorized without "
                "--candidate; run the strict gate to validate it"
                for sha, (kind, _) in metadata.commit_scope_dispositions.items()
                if kind == "bootstrap-owned"
            )

        if not candidate_mode:
            if args.base is not None and base and base != "NO_VCS":
                # An operator naming a base asked for that range. Falling back to a
                # workspace-only bare diff would report a narrower change set as if it
                # were the requested one.
                try:
                    canonical_commit(root, base, "base override")
                except RuntimeError as exc:
                    failures.append(f"--base ref cannot be used: {exc}")
            changed_files = collect_changed_files(root, base, args.changed_file, args.exclude)
            if changed_files.source.startswith("git workspace fallback"):
                notices.append(
                    "degraded changed-file discovery: "
                    f"{changed_files.source}; the declared baseline was not used"
                )
        else:
            try:
                changed_files = collect_reconciled_changed_files(
                    root,
                    commit_evidence,
                    metadata.file_list,
                    args.exclude,
                    base,
                )
            except RuntimeError as exc:
                failures.append(str(exc))
                changed_files = ChangedFiles([], "commit scope unavailable", base or "")
        usable_unrelated = usable_classified_paths(root, unrelated, set(changed_files.files))
        bounded_unrelated = {path: unrelated[path] for path in usable_unrelated}
        # The workspace scope bounds classified-directory coverage, and nothing else
        # consults it. Collecting it unconditionally called git even when no
        # classification existed, so the documented no-VCS legacy run died on an
        # uncaught RuntimeError from `git status`.
        workspace_scope: frozenset[str] = frozenset()
        if bounded_unrelated:
            workspace_scope, workspace_scope_failure = workspace_classified_scope(
                root, commit_evidence, respect_submodule_ignore=not candidate_mode,
            )
            if workspace_scope_failure:
                failures.append(workspace_scope_failure)
        excluded_reconciliation_sources = {
            destination: source
            for commit in (*commit_evidence.commits, *commit_evidence.merges)
            for source, destination in commit.reconciles_to.items()
            if source in commit.excluded_paths
        } if commit_evidence is not None else {}
        failures.extend(
            check_file_list(
                root,
                story,
                changed_files,
                metadata.file_list,
                bounded_unrelated,
                workspace_scope,
                declared_non_owning_paths(commit_evidence, metadata.file_list),
                args.exclude,
                unmapped_touched_paths(commit_evidence, metadata.file_list),
                excluded_reconciliation_sources=excluded_reconciliation_sources,
            )
        )
        failures.extend(check_checked_tasks(root, story, changed_files.files, metadata, bounded_unrelated))
        unrelated_changed = [
            path
            for path in changed_files.files
            if path_is_classified_unrelated(path, usable_unrelated)
        ]
        if unrelated_changed:
            notices.append(format_unrelated_notice(
                story.relative_to(root).as_posix(), unrelated_changed, bounded_unrelated,
                bounded=candidate_mode and not args.json,
            ))

        if commit_evidence is not None:
            if args.json:
                json_evidence = commit_scope_json(commit_evidence, metadata.file_list, bounded_unrelated)
            else:
                notices.append(format_commit_scope_evidence(commit_evidence, metadata.file_list, bounded_unrelated))

    return json_evidence, notices, failures


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-root", default=".", help="Repository root. Defaults to current directory.")
    parser.add_argument("--story", help="Story markdown file whose File List should be checked.")
    parser.add_argument("--json", action="store_true", help="Emit strict review evidence and diagnostics as JSON.")
    parser.add_argument("--base", help="Optional git base ref for changed-file discovery.")
    parser.add_argument(
        "--candidate",
        default=None,
        help=(
            "Candidate git ref for strict baseline-to-candidate story commit evidence. "
            "Requires --story and a baseline from --base or story frontmatter."
        ),
    )
    parser.add_argument(
        "--changed-file",
        action="append",
        default=[],
        help=(
            "Changed file path. Can be supplied multiple times; bypasses git discovery and default changed-file "
            "exclusions for File List checks."
        ),
    )
    parser.add_argument(
        "--unrelated",
        action="append",
        default=[],
        help="Dirty path that is explicitly unrelated to the story. Pair repeatably with --reason.",
    )
    parser.add_argument(
        "--reason",
        action="append",
        default=[],
        help="Reason for the matching --unrelated path.",
    )
    parser.add_argument(
        "--sentinel-root",
        action="append",
        default=[],
        help="Root or markdown file to scan for raw authoring sentinels. Defaults to _bmad-output and docs.",
    )
    parser.add_argument(
        "--exclude",
        action="append",
        default=[],
        help="Glob pattern to exclude. Story-automator logs, build output, and docs/_site are excluded by default.",
    )
    parser.add_argument("--skip-sentinel", action="store_true", help="Skip raw authoring sentinel scan.")
    return parser.parse_args()


def resolve_under_root(root: Path, value: str | Path) -> Path:
    raw = Path(value)
    resolved = (root / raw).resolve() if not raw.is_absolute() else raw.resolve()
    try:
        resolved.relative_to(root)
    except ValueError as exc:
        raise argparse.ArgumentTypeError(f"Path escapes project root: {value}") from exc
    return resolved


def merged_excludes(extra: list[str]) -> tuple[str, ...]:
    return (*DEFAULT_EXCLUDE_PATTERNS, *extra)


def exclusion_pattern_forms(pattern: str) -> tuple[str, ...]:
    """Every spelling one exclusion pattern must cover.

    `fnmatch` has no path semantics: `*` matches separators, but it cannot match an
    absent leading segment. `**/bin/**` therefore required a literal `/bin/` and let
    a repository-root `bin/` through, and `docs/_site/**` never matched the tree's
    own directory entry. Both spellings are generated here so one pattern keeps
    meaning the same thing wherever the path sits.
    """
    forms = {pattern}
    for form in (pattern, pattern[3:] if pattern.startswith("**/") else ""):
        if not form:
            continue
        forms.add(form)
        if form.endswith("/**"):
            forms.add(form[: -len("/**")])
    return tuple(sorted(forms))


def is_excluded(path: str, patterns: list[str] | tuple[str, ...]) -> bool:
    normalized = path.replace("\\", "/")
    return any(
        fnmatch.fnmatch(normalized, form)
        for pattern in patterns
        for form in exclusion_pattern_forms(pattern)
    )


def markdown_files(root: Path, roots: list[str], excludes: list[str]) -> list[Path]:
    selected = roots or list(DEFAULT_SENTINEL_ROOTS)
    patterns = merged_excludes(excludes)
    files: list[Path] = []
    for raw in selected:
        path = resolve_under_root(root, raw)
        if path.is_file():
            if path.suffix.lower() == ".md" and not is_excluded(path.relative_to(root).as_posix(), patterns):
                files.append(path)
            continue
        if not path.exists():
            continue
        for candidate in path.rglob("*.md"):
            rel = candidate.relative_to(root).as_posix()
            if not is_excluded(rel, patterns):
                files.append(candidate)
    return sorted(set(files))


def scan_sentinels(root: Path, roots: list[str], excludes: list[str]) -> list[str]:
    failures: list[str] = []
    for path in markdown_files(root, roots, excludes):
        in_fence = False
        fence_marker = ""
        for line_number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), start=1):
            stripped = line.strip()
            if stripped.startswith(("```", "~~~")):
                marker = stripped[:3]
                if in_fence and marker == fence_marker:
                    in_fence = False
                    fence_marker = ""
                elif not in_fence:
                    in_fence = True
                    fence_marker = marker
                continue
            if in_fence or stripped.startswith(">"):
                continue
            if SENTINEL_LINE.match(stripped):
                failures.append(
                    f"raw authoring sentinel: {path.relative_to(root).as_posix()}:{line_number}: {stripped}"
                )
    return failures


def empty_story_metadata(failures: list[str]) -> StoryMetadata:
    """Metadata that carries only failures, for a story artifact that cannot be read."""
    return StoryMetadata(
        baseline_commit="",
        story_id="",
        metadata_failures=failures,
        file_list={},
        unrelated={},
        blockers={},
        commit_scope_dispositions={},
        commit_scope_disposition_failures=[],
        checked_tasks=[],
        notices=[],
        evidence_text="",
    )


def parse_story_metadata(story: Path) -> StoryMetadata:
    try:
        text = story.read_text(encoding="utf-8")
    except (OSError, UnicodeDecodeError) as exc:
        # A story artifact this tool cannot read is a validation result, not a crash:
        # the same boundary already applied to commit subjects and NUL-delimited paths.
        return empty_story_metadata([f"story artifact cannot be read as UTF-8 text: {exc}"])
    return parse_story_text_metadata(text, story.name)


def parse_story_text_metadata(text: str, filename: str) -> StoryMetadata:
    frontmatter, frontmatter_failures, invalid_frontmatter_keys = extract_frontmatter(text)
    semantic_lines, structure_failures = scan_semantic_lines(text)
    body = index_story_body(semantic_lines)
    story_id, story_id_failures = resolve_story_id(frontmatter, body.first_h1, filename)
    if "story_id" in invalid_frontmatter_keys:
        story_id = ""
    checked_tasks, checked_task_failures, checked_task_notices = collect_checked_tasks(body.task_items)
    metadata_failures = [
        *structure_failures,
        *frontmatter_failures,
        *story_id_failures,
        *checked_task_failures,
    ]
    declared_baseline_commit = frontmatter.get("baseline_commit")
    declared_baseline_revision = frontmatter.get("baseline_revision")
    baseline = declared_baseline_commit or ""
    if "ticket" in frontmatter:
        if baseline and declared_baseline_revision and not (
            baseline.startswith(declared_baseline_revision) or declared_baseline_revision.startswith(baseline)
        ):
            metadata_failures.append("conflicting baseline_commit and baseline_revision values")
        baseline = declared_baseline_revision or baseline
    sections = body.sections
    file_list = extract_story_file_list(sections.get("file list", ""))
    unrelated = extract_classified_paths(sections, DOCUMENTED_UNRELATED_HEADINGS)
    blockers = extract_classified_paths(sections, DOCUMENTED_BLOCKER_HEADINGS)
    dispositions, disposition_failures = parse_disposition_lines(body.disposition_lines)
    for occurrence_line, occurrence_level in body.disposition_headings:
        if occurrence_level == COMMIT_SCOPE_DISPOSITIONS_LEVEL:
            continue
        # The reference and the template both pin the exact `## Commit Scope
        # Dispositions` heading. Honouring it at any level widened the authorization
        # grammar; refusing it silently would instead drop real declarations, so the
        # level is reported rather than either. Every occurrence is checked: the
        # section body merges them all, so validating only the first let a later
        # `### Commit Scope Dispositions` smuggle declarations past this guard.
        disposition_failures.append(
            "Commit Scope Dispositions must be a level-"
            f"{COMMIT_SCOPE_DISPOSITIONS_LEVEL} heading; found level "
            f"{occurrence_level} at line {occurrence_line}"
        )
    evidence_text = "\n".join(
        sections.get(name, "")
        for name in (
            "debug log references",
            "completion notes list",
            "completion notes",
            "test evidence",
            "change log",
        )
    )
    return StoryMetadata(
        baseline_commit=(
            "" if invalid_frontmatter_keys & {"baseline_commit", "baseline_revision"} else baseline
        ),
        story_id=story_id,
        metadata_failures=metadata_failures,
        file_list=file_list,
        unrelated=unrelated,
        blockers=blockers,
        commit_scope_dispositions=dispositions,
        commit_scope_disposition_failures=disposition_failures,
        checked_tasks=checked_tasks,
        notices=checked_task_notices,
        evidence_text=evidence_text,
        declared_baseline_commit=declared_baseline_commit,
        declared_baseline_revision=declared_baseline_revision,
    )


def normalize_story_identity(epic: str, story: str) -> str:
    """Canonical `epic.story` identity with zero padding removed.

    A padded `09.7` matched no commit subject at all: subjects are written `fix(9.7)`.
    Both forms now normalize to one identity, and the subject matcher accepts either
    spelling, so padding is a formatting choice rather than a silent no-match.
    """
    return f"{int(epic)}.{int(story)}"


def legacy_story_identities(
    frontmatter: dict[str, str],
    first_h1: str,
    filename: str,
) -> tuple[list[tuple[str, str]], list[str]]:
    """Story identities derivable from the title, the first H1, and the filename."""
    failures: list[str] = []
    detected: list[tuple[str, str]] = []
    malformed_story = re.compile(r"\bStory\s+\d+[.-]\d+[.-]\d+", re.IGNORECASE)
    text_story = re.compile(
        r"\bStory\s+(\d+)[.-](\d+)(?![A-Za-z0-9]|[.-]\d)",
        re.IGNORECASE,
    )

    title = frontmatter.get("title", "").strip()
    if title:
        if malformed_story.search(title):
            failures.append(f"invalid legacy story identity in title: {title!r}")
        elif match := text_story.search(title):
            detected.append(("title", normalize_story_identity(*match.groups())))

    if first_h1:
        if malformed_story.search(first_h1):
            failures.append(f"invalid legacy story identity in H1: {first_h1!r}")
        elif match := text_story.search(first_h1):
            detected.append(("H1", normalize_story_identity(*match.groups())))

    malformed_filename = re.match(
        r"^(?:spec-)?\d+[.-]\d+[.-]\d+(?:-|\.md$)",
        filename,
    )
    if malformed_filename:
        failures.append(f"invalid legacy story identity in filename: {filename!r}")

    dotted_filename_identity = re.match(
        r"^(?:spec-)?(\d+)[.-](\d+)(?!\d|[.-]\d)(?:-|\.md$)",
        filename,
    )
    if dotted_filename_identity:
        detected.append(
            ("filename", normalize_story_identity(*dotted_filename_identity.groups()))
        )
    return detected, failures


def extract_story_id(
    frontmatter: dict[str, str],
    text: str,
    filename: str,
) -> tuple[str, list[str]]:
    lines, _ = scan_semantic_lines(text)
    return resolve_story_id(frontmatter, first_markdown_h1(lines), filename)


def resolve_story_id(
    frontmatter: dict[str, str], first_h1: str, filename: str
) -> tuple[str, list[str]]:
    explicit = frontmatter.get("story_id", "").strip()
    if "story_id" in frontmatter and not explicit:
        # Falling back to inference here would let a blank canonical field select a
        # different identity than the one the author declared they were pinning.
        return "", [
            "empty explicit story_id: expected exactly two numeric segments separated by '.' or '-'"
        ]
    if explicit:
        match = re.fullmatch(r"(\d+)[.-](\d+)", explicit)
        if not match:
            return "", [
                "invalid explicit story_id: expected exactly two numeric segments separated by '.' or '-': "
                f"{explicit!r}"
            ]
        story_id = normalize_story_identity(*match.groups())
        # A stale explicit value silently reclassifies every commit in the range, so it
        # is checked against the identities the document itself carries. Malformed
        # legacy spellings are not raised here: the explicit field is authoritative,
        # and only a well-formed contradiction is evidence that it is stale.
        detected, _ = legacy_story_identities(frontmatter, first_h1, filename)
        conflicting = [
            f"{source}={identity}" for source, identity in detected if identity != story_id
        ]
        if conflicting:
            return "", [
                f"explicit story_id {story_id} conflicts with the story's own identity: "
                + ", ".join(conflicting)
            ]
        return story_id, []

    detected, failures = legacy_story_identities(frontmatter, first_h1, filename)
    identities = {identity for _, identity in detected}
    if len(identities) > 1:
        evidence = ", ".join(f"{source}={identity}" for source, identity in detected)
        failures.append(f"conflicting legacy story identities: {evidence}")
        return "", failures
    if failures:
        return "", failures
    return next(iter(identities), ""), []


def first_markdown_h1(lines: Iterable[tuple[int, str]]) -> str:
    for _, line in lines:
        heading = match_structural_heading(line)
        if heading and len(heading.group(1)) == 1:
            return heading.group(2).strip()
    return ""


@dataclass(frozen=True)
class DocumentLines:
    """One agreed reading of a story artifact's frontmatter and body boundaries.

    `extract_frontmatter` and the semantic-line scanner once split the document
    independently: one on the first three `-` characters anywhere in the text, the
    other on whole `---` lines. A `---` inside a scalar, or a byte-order mark, made
    them disagree with no failure. Both now read the same split.
    """

    lines: list[str]
    frontmatter: list[str]
    body_start: int
    has_frontmatter: bool
    terminated: bool


def split_document_lines(text: str) -> DocumentLines:
    """Split a story artifact into frontmatter lines and body lines."""
    # A byte-order mark is an encoding artifact, not document content: strip it so the
    # opening `---` is recognized exactly as it is in a BOM-free file.
    if text.startswith("\ufeff"):
        text = text[1:]
    # Markdown line endings are CR/LF sequences. Unicode line and paragraph
    # separators remain author-controlled scalar content and must reach the
    # report-quoting boundary intact.
    lines = [line.rstrip("\r") for line in text.split("\n")]
    # A YAML document delimiter sits in column zero. Accepting an indented `---` ended
    # the frontmatter inside a block scalar (`description: |`), silently dropping every
    # key after it -- including `story_id`, whose loss falls back to inference with no
    # failure at all.
    if not lines or lines[0].rstrip() != "---":
        return DocumentLines(lines, [], 0, False, True)
    for index in range(1, len(lines)):
        if lines[index].rstrip() == "---":
            return DocumentLines(lines, lines[1:index], index + 1, True, True)
    return DocumentLines(lines, lines[1:], len(lines), True, False)


def leading_indent_columns(line: str) -> int:
    """Indentation width in columns, expanding tabs to the next four-column stop."""
    columns = 0
    for character in line:
        if character == " ":
            columns += 1
        elif character == "\t":
            columns += INDENTED_CODE_COLUMNS - (columns % INDENTED_CODE_COLUMNS)
        else:
            break
    return columns


def match_structural_heading(line: str) -> re.Match[str] | None:
    """Match an ATX heading only where it can carry document structure.

    `MARKDOWN_HEADING` used to be applied to `line.strip()`, which discarded
    indentation entirely: any heading-looking line became a real section. An
    authoring example indented under an open list item therefore opened a live
    `## File List` and merged its entries into the canonical one, so a path that
    only ever appeared in prose could silently account for a real changed file. A
    canonical section heading is a column-zero line -- the same rule the
    frontmatter delimiters already follow.
    """
    if leading_indent_columns(line) != 0:
        return None
    return MARKDOWN_HEADING.match(line.strip())


@functools.lru_cache(maxsize=8)
def _scan_semantic_lines_cached(text: str) -> tuple[tuple[tuple[int, str], ...], tuple[str, ...]]:
    lines, failures = _scan_semantic_lines_uncached(text)
    return tuple(lines), tuple(failures)


def scan_semantic_lines(text: str) -> tuple[list[tuple[int, str]], list[str]]:
    """Return independent lists of source-numbered semantic lines and scan failures."""
    lines, failures = _scan_semantic_lines_cached(text)
    return list(lines), list(failures)


INLINE_TOKEN = re.compile(r"\\[\\<`]|`+|<!--")
BACKTICK_RUN = re.compile(r"`+")
BLOCK_MARKER = re.compile(r"^\s*(?:#{1,6}(?=\s|$)|[-+*~`]|\d{1,9}[.)])")


def code_span_end(lines: list[str], row: int, start: int, delimiter: str) -> tuple[int, int]:
    """Find the next equally long backtick run in the same Markdown paragraph."""
    for index in range(row, len(lines)):
        line = lines[index]
        if index > row and (
            not line.strip()
            or match_structural_heading(line)
            or LIST_ITEM.match(line)
            or MARKDOWN_FENCE.match(line)
        ):
            break
        for match in BACKTICK_RUN.finditer(line, start if row == index else 0):
            if match.group() == delimiter:
                return index, match.end()
        if match_structural_heading(line):
            break
    return row, start


def visible_markdown_line(
    lines: list[str], row: int, comment_line: int, literal_end: tuple[int, int],
) -> tuple[str, int, tuple[int, int]]:
    """Read visible text while preserving literal comment delimiters in code spans."""
    line = lines[row]
    if row < literal_end[0]:
        return line, comment_line, literal_end
    pos = literal_end[1] if row == literal_end[0] else 0
    pieces = [line[:pos]]
    starts_in_comment = bool(comment_line)
    had_comment = starts_in_comment
    while pos < len(line):
        if comment_line:
            end = line.find("-->", pos)
            if end < 0:
                break
            pos = end + 3
            comment_line = 0
            continue
        token = INLINE_TOKEN.search(line, pos)
        if not token:
            pieces.append(line[pos:])
            break
        pieces.append(line[pos:token.start()])
        pos = token.end()
        if token.group() == "<!--":
            comment_line = row + 1
            had_comment = True
        elif token.group().startswith("`"):
            literal_end = code_span_end(lines, row, pos, token.group())
            pos = literal_end[1] if literal_end[0] == row else len(line)
            pieces.append(line[token.start():pos])
        else:
            pieces.append(token.group())
    visible = "".join(pieces)
    # A template bullet whose only content was a comment supplies no evidence.
    if had_comment:
        if LIST_ITEM.fullmatch(visible.rstrip()):
            visible = ""
        elif marker := BLOCK_MARKER.match(visible):
            # A block marker exposed by removing a leading comment is literal prose.
            # Escape it in the semantic Markdown so it cannot create a heading or row.
            if starts_in_comment or not line.startswith(visible[:marker.end() + 1]):
                visible = "\\" + visible.lstrip()
    return visible, comment_line, literal_end


def _scan_semantic_lines_uncached(
    text: str,
) -> tuple[list[tuple[int, str]], list[str]]:
    """Return source-numbered Markdown lines that can carry document semantics.

    HTML comments, YAML frontmatter, and code examples supply no document structure. A fence closes only with the same marker, at least
    the opening length, and whitespace after it; an info-like suffix inside a fence is
    content. An indented example opens only where Markdown opens one — four columns of
    indentation after a blank line, outside an open list item — so ordinary nested
    bullets and wrapped list continuations keep their meaning.
    """
    document = split_document_lines(text)
    semantic_lines: list[tuple[int, str]] = []
    failures: list[str] = []
    fence_character = ""
    fence_length = 0
    fence_opened_at = 0
    in_indented_code = False
    has_comments = "<!--" in text
    comment_line = 0
    literal_end = (-1, 0)
    previous_blank = True
    list_content_indent = 0
    for line_number, line in enumerate(
        document.lines[document.body_start :], start=document.body_start + 1
    ):
        blank = not line.strip()
        fence = MARKDOWN_FENCE.match(line)
        if fence_character:
            if fence:
                marker = fence.group(1)
                suffix = fence.group(2)
                if (
                    marker[0] == fence_character
                    and len(marker) >= fence_length
                    and not suffix.strip()
                ):
                    fence_character = ""
                    fence_length = 0
            previous_blank = blank
            continue
        # Inside a comment even a fence opener is ordinary hidden text.
        continued_comment = bool(comment_line)
        if continued_comment:
            line, comment_line, literal_end = visible_markdown_line(
                document.lines, line_number - 1, comment_line, literal_end,
            )
            blank = not line.strip()
            fence = MARKDOWN_FENCE.match(line)
        if blank:
            previous_blank = True
            semantic_lines.append((line_number, line))
            continue
        indent = leading_indent_columns(line)
        if in_indented_code:
            if indent >= list_content_indent + INDENTED_CODE_COLUMNS:
                previous_blank = False
                continue
            in_indented_code = False
        elif (
            indent >= list_content_indent + INDENTED_CODE_COLUMNS and previous_blank
        ):
            in_indented_code = True
            previous_blank = False
            continue
        previous_blank = False
        if fence:
            marker = fence.group(1)
            fence_character = marker[0]
            fence_length = len(marker)
            fence_opened_at = line_number
            continue
        if has_comments and not continued_comment and ("`" in line or "<!--" in line):
            line, comment_line, literal_end = visible_markdown_line(
                document.lines, line_number - 1, comment_line, literal_end,
            )
            if not line.strip():
                previous_blank = True
                continue
        if list_marker := LIST_ITEM.match(line):
            # CommonMark measures an indented example from the open list item's
            # content column, not from column zero. Tracking only "a list is open"
            # meant no indent, however deep, ever opened an example inside a list.
            remainder = line[list_marker.end() :]
            list_content_indent = list_marker.end() + (
                len(remainder) - len(remainder.lstrip(" "))
            )
        elif indent == 0:
            list_content_indent = 0
        semantic_lines.append((line_number, line))
    if fence_character:
        # Everything after an unclosed fence is read as example content, so the File
        # List, tasks, and declarations below it disappear. Name the cause.
        failures.append(
            f"unterminated fenced code block opened at line {fence_opened_at}; "
            "every line after it is read as example content"
        )
    if comment_line:
        failures.append(f"unterminated HTML comment opened at line {comment_line}")
    return semantic_lines, failures


def extract_commit_scope_dispositions(
    body: str,
    *,
    line_offset: int = 0,
) -> tuple[dict[str, tuple[str, str]], list[str]]:
    return parse_disposition_lines(enumerate(body.split("\n"), start=line_offset + 1))


def parse_disposition_lines(
    lines: Iterable[tuple[int, str]],
) -> tuple[dict[str, tuple[str, str]], list[str]]:
    dispositions: dict[str, tuple[str, str]] = {}
    failures: list[str] = []
    declaration = re.compile(
        r"^-\s*`([0-9A-Fa-f]{40})`\s*\|\s*`(shared|process|bootstrap-owned)`\s*\|\s*(\S.*)$"
    )
    # A line is a declaration *attempt* when it carries the row delimiter or a full SHA.
    # An attempt must satisfy the grammar exactly, including its bullet marker, rather
    # than being silently dropped. Explanatory prose and thematic breaks carry neither
    # marker, so both stay silent without a rule of their own -- one was written first
    # and removed, because deleting it left the suite green.
    attempt = re.compile(r"`[0-9A-Fa-f]{40}`|\|")
    bootstrap_owned_declarations = 0
    in_html_comment = False
    for line_number, line in lines:
        line = line.rstrip("\r")
        stripped = line.strip()
        if not stripped:
            continue
        # An HTML comment is authoring guidance, not a declaration. The shipped
        # scaffold explains the grammar using the row delimiter itself, so scanning
        # comment lines made the template fail the parser the same change added.
        if in_html_comment:
            if "-->" in stripped:
                in_html_comment = False
                stripped = stripped.split("-->", 1)[1].strip()
                if not stripped:
                    continue
            else:
                continue
        elif stripped.startswith("<!--"):
            remainder = stripped[len("<!--") :]
            if "-->" in remainder:
                stripped = remainder.split("-->", 1)[1].strip()
                if not stripped:
                    continue
            else:
                in_html_comment = True
                continue
        match = declaration.fullmatch(stripped)
        if not match:
            if not attempt.search(stripped):
                continue
            failures.append(
                "malformed Commit Scope Dispositions declaration "
                f"at line {line_number}: {format_report_value(stripped)}"
            )
            continue
        sha = match.group(1).lower()
        kind = match.group(2)
        reason = match.group(3).strip()
        if kind == "bootstrap-owned":
            bootstrap_owned_declarations += 1
        if sha in dispositions:
            failures.append(f"duplicate Commit Scope Dispositions declaration for {sha}")
            continue
        dispositions[sha] = (kind, reason)
    if bootstrap_owned_declarations > 1:
        failures.append(
            "multiple bootstrap-owned Commit Scope Dispositions declarations are not allowed"
        )
    return dispositions, failures


def extract_frontmatter(text: str) -> tuple[dict[str, str], list[str], set[str]]:
    document = split_document_lines(text)
    if not document.has_frontmatter:
        return {}, [], set()
    values: dict[str, str] = {}
    failures: list[str] = []
    invalid_keys: set[str] = set()
    if not document.terminated:
        # Without a closing delimiter the whole document reads as frontmatter, so every
        # section disappears and the first visible symptom is an empty File List. Say
        # what actually happened instead.
        failures.append(
            "unterminated YAML frontmatter: the opening '---' has no closing '---' line"
        )
    for line in document.frontmatter:
        # Only a column-zero key is a top-level scalar. An indented key belongs to a
        # nested mapping or a block scalar, and promoting it let a nested `story_id`
        # become the document identity.
        if line[:1].isspace():
            continue
        match = FRONTMATTER_LINE.match(line.strip())
        if match:
            key = match.group(1).strip()
            if key in invalid_keys:
                continue
            if key in values:
                qualifier = "critical " if key in CRITICAL_FRONTMATTER_SCALAR_KEYS else ""
                failures.append(f"duplicate {qualifier}frontmatter key {key!r}")
                invalid_keys.add(key)
                values.pop(key)
                continue
            values[key] = parse_frontmatter_scalar(match.group(2))
    return values, failures, invalid_keys


def parse_frontmatter_scalar(raw: str) -> str:
    """Return a simple YAML scalar without a trailing, unquoted comment."""
    stripped = raw.lstrip()
    quote = stripped[0] if stripped.startswith(("'", '"')) else ""
    opening_index = len(raw) - len(stripped) if quote else -1
    escaped = False
    comment_start: int | None = None
    for index, character in enumerate(raw):
        if index == opening_index:
            continue
        if escaped:
            escaped = False
            continue
        if quote == '"' and character == "\\":
            escaped = True
            continue
        if quote and character == quote:
            if quote == "'" and index + 1 < len(raw) and raw[index + 1] == "'":
                escaped = True
                continue
            if quote == character:
                quote = ""
            continue
        if character == "#" and not quote and (index == 0 or raw[index - 1].isspace()):
            comment_start = index
            break
    value = raw[:comment_start] if comment_start is not None else raw
    value = value.strip()
    if len(value) >= 2 and value[0] == value[-1] and value[0] in {"'", '"'}:
        unquoted = value[1:-1]
        if value[0] == "'":
            return unquoted.replace("''", "'")
        return unescape_double_quoted(unquoted)
    return value


_DOUBLE_QUOTED_ESCAPES = {
    "0": "\0",
    "a": "\a",
    "b": "\b",
    "t": "\t",
    "\t": "\t",
    "n": "\n",
    "v": "\v",
    "f": "\f",
    "r": "\r",
    "e": "\x1b",
    " ": " ",
    '"': '"',
    "/": "/",
    "\\": "\\",
    "N": "\x85",
    "_": "\xa0",
    "L": "\u2028",
    "P": "\u2029",
}
_DOUBLE_QUOTED_CODEPOINT_WIDTHS = {"x": 2, "u": 4, "U": 8}


def unescape_double_quoted(value: str) -> str:
    """Resolve YAML double-quoted escapes.

    Single-quoted scalars already resolved `''`; a double-quoted scalar kept its
    backslashes verbatim, so `"9\\.7"` and `"a\\"b"` reached identity and report code
    with escape syntax still in them. Unknown escapes resolve to the escaped character,
    which is what YAML does for the ones this map does not name.
    """
    resolved: list[str] = []
    index = 0
    while index < len(value):
        character = value[index]
        if character != "\\" or index + 1 >= len(value):
            resolved.append(character)
            index += 1
            continue
        marker = value[index + 1]
        width = _DOUBLE_QUOTED_CODEPOINT_WIDTHS.get(marker)
        if width is not None:
            digits = value[index + 2 : index + 2 + width]
            codepoint = int(digits, 16) if len(digits) == width and all(
                digit in "0123456789abcdefABCDEF" for digit in digits
            ) else -1
            # `\\U0011FFFF` is syntactically well-formed and outside Unicode; `chr` raises
            # on it, so the range is checked before the character is built. A lone
            # surrogate passes `chr` but cannot be encoded, so it used to reach
            # subprocess arguments and raise `UnicodeEncodeError` instead of a
            # validation failure -- in a gate whose product is actionable diagnostics.
            if 0 <= codepoint <= 0x10FFFF and not 0xD800 <= codepoint <= 0xDFFF:
                resolved.append(chr(codepoint))
                index += 2 + width
                continue
        resolved.append(_DOUBLE_QUOTED_ESCAPES.get(marker, marker))
        index += 2
    return "".join(resolved)


@dataclass(frozen=True)
class StoryBody:
    first_h1: str
    sections: dict[str, str]
    disposition_headings: list[tuple[int, int]]
    disposition_lines: list[tuple[int, str]]
    # (source line, heading level, text). Level zero denotes a checked list item.
    task_items: list[tuple[int, int, str]]


def index_story_body(lines: Iterable[tuple[int, str]]) -> StoryBody:
    sections: dict[str, list[str]] = {}
    disposition_headings: list[tuple[int, int]] = []
    disposition_lines: list[tuple[int, str]] = []
    task_items: list[tuple[int, int, str]] = []
    first_h1 = ""
    current = ""
    for line_number, line in lines:
        heading = match_structural_heading(line)
        if heading:
            level = len(heading.group(1))
            title = heading.group(2).strip()
            name = title.lower()
            task_items.append((line_number, level, name))
            if name == COMMIT_SCOPE_DISPOSITIONS_HEADING:
                disposition_headings.append((line_number, level))
            if level == 1:
                if not first_h1:
                    first_h1 = title
                current = ""
            else:
                current = name
                sections.setdefault(current, [])
            continue
        if checked := CHECKED_TASK.match(line):
            task_items.append((line_number, 0, checked.group(1).strip()))
        if current:
            sections[current].append(line)
            if current == COMMIT_SCOPE_DISPOSITIONS_HEADING:
                disposition_lines.append((line_number, line))
    return StoryBody(
        first_h1=first_h1,
        sections={name: "\n".join(rows) for name, rows in sections.items()},
        disposition_headings=disposition_headings,
        disposition_lines=disposition_lines,
        task_items=task_items,
    )


def extract_sections(text: str) -> dict[str, str]:
    lines, _ = scan_semantic_lines(text)
    return index_story_body(lines).sections


def extract_classified_paths(
    sections: dict[str, str], headings: tuple[str, ...]
) -> dict[str, str]:
    classified: dict[str, str] = {}
    for heading in headings:
        body = sections.get(heading, "")
        for line in body.split("\n"):
            line = line.rstrip("\r")
            stripped = line.strip()
            if not stripped.startswith("-"):
                continue
            path = extract_file_list_entry(stripped)
            if not path:
                continue
            normalized = path.rstrip("/")
            if normalized:
                classified[normalized] = extract_reason(
                    stripped,
                    default="documented exception",
                )
    return classified


def cli_unrelated_failures(paths: list[str], reasons: list[str]) -> list[str]:
    """Reject an `--unrelated`/`--reason` pairing that cannot mean what it looks like.

    A surplus `--reason` used to be dropped and an unpaired `--unrelated` used to take
    a generic default, so a mistyped invocation of the documented escape hatch
    silently classified the wrong path with the wrong reason.
    """
    if len(reasons) > len(paths):
        return [
            f"--reason was given {len(reasons)} times but --unrelated only "
            f"{len(paths)}; each reason must pair with one path"
        ]
    if reasons and len(reasons) < len(paths):
        return [
            f"--unrelated was given {len(paths)} times but --reason only "
            f"{len(reasons)}; give a reason for every path or none at all"
        ]
    return [
        f"--reason {index + 1} is empty; a documented reason must be non-empty"
        for index, reason in enumerate(reasons)
        if not reason.strip()
    ]


def parse_cli_unrelated(root: Path, paths: list[str], reasons: list[str]) -> dict[str, str]:
    unrelated: dict[str, str] = {}
    for index, path in enumerate(paths):
        normalized = normalize_changed_path(root, path).rstrip("/")
        if not normalized:
            continue
        reason = reasons[index].strip() if index < len(reasons) and reasons[index].strip() else "documented unrelated"
        unrelated[normalized] = reason
    return unrelated


def collect_changed_files(root: Path, base: str | None, provided: list[str], excludes: list[str]) -> ChangedFiles:
    patterns = merged_excludes(excludes)
    if provided:
        normalized = {normalize_changed_path(root, path) for path in provided}
        return ChangedFiles(sorted(path for path in normalized if path), "provided --changed-file", "")

    changed: set[str] = set()
    diff_args = ["git", "diff", "--name-only", "--diff-filter=ACMRTD"]
    resolved_base, fallback_reason = resolve_legacy_diff_base(root, base)
    if resolved_base:
        diff_args.append(resolved_base)
    changed.update(run_git_lines(root, diff_args))
    changed.update(run_git_lines(root, ["git", "diff", "--cached", "--name-only", "--diff-filter=ACMRTD"]))
    changed.update(run_git_lines(root, ["git", "ls-files", "--others", "--exclude-standard"]))
    source = "git" if resolved_base else f"git workspace fallback ({fallback_reason})"
    return ChangedFiles(
        sorted(path for path in changed if path and not is_excluded(path, patterns)),
        source,
        base or "",
    )


def resolve_legacy_diff_base(root: Path, base: str | None) -> tuple[str, str]:
    """Resolve a usable legacy baseline or select the explicit bare-diff fallback."""
    requested = (base or "").strip()
    if not requested:
        return "", "missing baseline; bare diff fallback"
    if requested == "NO_VCS":
        return "", "NO_VCS baseline; bare diff fallback"
    try:
        return canonical_commit(root, requested, "legacy baseline"), ""
    except RuntimeError:
        return "", f"unresolvable baseline {requested!r}; bare diff fallback"


def normalize_changed_path(root: Path, value: str) -> str:
    raw = Path(value)
    resolved = (root / raw).resolve() if not raw.is_absolute() else raw.resolve()
    try:
        return resolved.relative_to(root).as_posix()
    except ValueError:
        return ""


def run_subprocess(
    args: list[str],
    cwd: Path | None = None,
    *,
    text: bool = True,
    input_bytes: bytes | None = None,
    timeout: float | None = None,
) -> subprocess.CompletedProcess:
    """The single process boundary every subprocess invocation goes through.

    Two reasons it exists. Tests substitute this module attribute instead of patching
    the stdlib `subprocess` module process-wide, which is unsafe under a parallel
    runner. And text mode decodes with `surrogateescape`, so a non-UTF-8 commit
    subject becomes a reported validation failure instead of an uncaught traceback.
    """
    if text:
        return subprocess.run(
            args,
            cwd=cwd,
            check=False,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="surrogateescape",
            timeout=timeout,
        )
    return subprocess.run(
        args,
        cwd=cwd,
        check=False,
        capture_output=True,
        input=input_bytes,
        timeout=timeout,
    )


def contains_undecodable_bytes(value: str) -> bool:
    """True when `surrogateescape` preserved bytes that are not valid UTF-8."""
    return any(0xD800 <= ord(character) <= 0xDFFF for character in value)


def run_git_lines(root: Path, args: list[str]) -> list[str]:
    try:
        result = run_subprocess(args, root)
    except FileNotFoundError:
        return []
    if result.returncode != 0:
        return []
    return [line.strip().replace("\\", "/") for line in result.stdout.splitlines() if line.strip()]


def run_git_checked(root: Path, args: list[str], operation: str) -> subprocess.CompletedProcess[str]:
    try:
        result = run_subprocess(args, root)
    except (FileNotFoundError, OSError) as exc:
        raise RuntimeError(f"git failure while {operation}: {exc}") from exc
    if result.returncode != 0:
        detail = result.stderr.strip() or result.stdout.strip() or f"git exited {result.returncode}"
        raise RuntimeError(f"git failure while {operation}: {detail}")
    return result


def run_git_checked_bytes(
    root: Path, args: list[str], operation: str, *, input_bytes: bytes | None = None,
) -> subprocess.CompletedProcess[bytes]:
    try:
        result = run_subprocess(args, root, text=False, input_bytes=input_bytes)
    except (FileNotFoundError, OSError) as exc:
        raise RuntimeError(f"git failure while {operation}: {exc}") from exc
    if result.returncode != 0:
        detail = (
            result.stderr.decode("utf-8", errors="surrogateescape").strip()
            or result.stdout.decode("utf-8", errors="surrogateescape").strip()
            or f"git exited {result.returncode}"
        )
        raise RuntimeError(f"git failure while {operation}: {detail}")
    return result


def decode_nul_paths(output: bytes) -> list[str]:
    if output and not output.endswith(b"\0"):
        raise RuntimeError("git failure while parsing NUL-delimited paths: output lacks a trailing NUL")
    return [
        raw.decode("utf-8", errors="surrogateescape")
        for raw in output.split(b"\0")
        if raw
    ]


@lru_cache(maxsize=1)
def require_revision_lookup_git(root: Path) -> None:
    # Before 2.30 rev-parse --verify could silently ignore --end-of-options
    # and still resolve ordinary refs. Check before passing it a caller's ref.
    version = run_git_checked(root, ["git", "--version"], "checking the Git version").stdout.strip()
    match = re.match(r"git version (\d+)\.(\d+)", version)
    if not match or tuple(map(int, match.groups())) < (2, 30):
        raise RuntimeError(
            f"Git 2.30 or newer is required for rev-parse --end-of-options (found {version!r})"
        )


def canonical_commit(root: Path, ref: str, label: str) -> str:
    if not ref.strip():
        raise RuntimeError(f"git failure while resolving {label}: ref is empty")
    require_revision_lookup_git(root)
    result = run_git_checked(
        root,
        ["git", "rev-parse", "--verify", "--end-of-options", f"{ref}^{{commit}}"],
        f"resolving {label} ref {ref!r}",
    )
    sha = result.stdout.strip().lower()
    if not re.fullmatch(r"[0-9a-f]{40}", sha):
        raise RuntimeError(f"git failure while resolving {label}: expected a full 40-character SHA, got {sha!r}")
    return sha


def story_id_pattern(story_id: str) -> re.Pattern[str]:
    match = re.fullmatch(r"(\d+)[.-](\d+)", story_id.strip())
    if not match:
        raise ValueError(
            f"story_id must contain exactly two numeric segments separated by '.' or '-': {story_id!r}"
        )
    epic, story = (segment.lstrip("0") or "0" for segment in match.groups())
    # `0*` accepts the padded spelling of the same identity (`fix(09.07)`), which the
    # canonical form drops. The surrounding guards still reject a different identity
    # that merely contains these digits (`19.7`, `1.09.07`, `9.70`).
    return re.compile(
        rf"(?<![A-Za-z0-9])(?<!\d[.-])0*{re.escape(epic)}[.-]0*{re.escape(story)}"
        r"(?![A-Za-z0-9]|[.-]\d)"
    )


def bootstrap_owned_authorization_failures(
    *,
    story_path: str,
    story_id: str,
    declared_baseline: str,
    resolved_baseline: str,
    sha: str,
    parents: list[str],
    subject_matches: bool,
    paths: set[str] | None,
    file_list: set[str],
    disposition_failures: list[str],
    bootstrap_declaration_count: int,
) -> list[str]:
    """Return every reason the one historical bootstrap authorization is invalid."""
    failures: list[str] = []
    if disposition_failures:
        failures.append("the Commit Scope Dispositions section contains invalid declarations")
    if bootstrap_declaration_count != 1:
        failures.append(
            "the Commit Scope Dispositions section must contain exactly one bootstrap-owned declaration"
        )
    if story_path != BOOTSTRAP_OWNED_STORY_PATH:
        failures.append(
            "the story artifact path must be "
            f"{BOOTSTRAP_OWNED_STORY_PATH}, got {story_path}"
        )
    if story_id != BOOTSTRAP_OWNED_STORY_ID:
        failures.append(
            f"the story ID must be {BOOTSTRAP_OWNED_STORY_ID}, got {story_id or '(missing)'}"
        )
    if declared_baseline != BOOTSTRAP_OWNED_BASELINE:
        failures.append(
            "the declared story baseline_commit must be the exact 40-character SHA "
            f"{BOOTSTRAP_OWNED_BASELINE}, got {declared_baseline}"
        )
    if resolved_baseline != BOOTSTRAP_OWNED_BASELINE:
        failures.append(
            f"the resolved baseline must be {BOOTSTRAP_OWNED_BASELINE}, got {resolved_baseline}"
        )
    if sha != BOOTSTRAP_OWNED_COMMIT:
        failures.append(
            f"the commit must be {BOOTSTRAP_OWNED_COMMIT}, got {sha}"
        )
    if parents != [BOOTSTRAP_OWNED_BASELINE]:
        rendered_parents = " ".join(parents) if parents else "(none)"
        failures.append(
            "the commit must be a non-merge whose sole parent is "
            f"{BOOTSTRAP_OWNED_BASELINE}, got {rendered_parents}"
        )
    if subject_matches:
        failures.append("the historical bootstrap commit subject must not match story 9.7")

    # The File-List guard-path dimension is deliberately absent: both guard paths are
    # members of `BOOTSTRAP_OWNED_PATHS`, so the intersection check below already fails
    # whenever either is missing from the File List. Reverting the separate rule left
    # the suite green, which is the same reason loop 8 deleted a rule rather than
    # shipping one nothing could falsify.
    if paths is not None:
        missing_touched_guards = sorted(BOOTSTRAP_OWNED_GUARD_PATHS - paths)
        if missing_touched_guards:
            failures.append(
                "the bootstrap commit must touch both guard paths; missing: "
                + ", ".join(missing_touched_guards)
            )

        listed_touched_paths = paths & file_list
        if listed_touched_paths != BOOTSTRAP_OWNED_PATHS:
            missing_paths = sorted(BOOTSTRAP_OWNED_PATHS - listed_touched_paths)
            unexpected_paths = sorted(listed_touched_paths - BOOTSTRAP_OWNED_PATHS)
            details: list[str] = []
            if missing_paths:
                details.append("missing " + ", ".join(missing_paths))
            if unexpected_paths:
                details.append("unexpected " + ", ".join(unexpected_paths))
            failures.append(
                "the bootstrap commit/File List intersection must equal the immutable authorized path set: "
                + "; ".join(details)
            )
    return failures


def historical_owned_authorization_failures(
    *,
    story_path: str,
    story_id: str,
    declared_baseline: str,
    resolved_baseline: str,
    sha: str,
    parents: list[str],
    subject_matches: bool,
    paths: set[str],
    file_list: set[str],
) -> list[str]:
    """Authorize only the two maintainer-approved historical Story 13.7 commits."""
    if sha == HISTORICAL_OWNED_DELIVERY_COMMIT:
        parent = HISTORICAL_OWNED_BASELINE
        expected_match = False
        owned = HISTORICAL_OWNED_DELIVERY_PATHS
        touched = owned
    elif sha == HISTORICAL_OWNED_MIXED_COMMIT:
        parent = HISTORICAL_OWNED_MIXED_PARENT
        expected_match = True
        owned = HISTORICAL_OWNED_MIXED_PATHS
        touched = owned | HISTORICAL_OWNED_MIXED_UNOWNED_PATHS
    else:
        return ["the commit is not one of the two authorized historical commits"]

    failures: list[str] = []
    for label, actual, expected in (
        ("story artifact path", story_path, HISTORICAL_OWNED_STORY_PATH),
        ("story ID", story_id, HISTORICAL_OWNED_STORY_ID),
        ("declared baseline_commit", declared_baseline, HISTORICAL_OWNED_BASELINE),
        ("resolved baseline", resolved_baseline, HISTORICAL_OWNED_BASELINE),
        ("sole parent", parents, [parent]),
        ("subject story-ID match", subject_matches, expected_match),
    ):
        if actual != expected:
            failures.append(f"{label} must equal {expected!r}, got {actual!r}")
    # Compare unfiltered paths: exclusions must not reshape either authorization set.
    if paths != touched:
        failures.append(
            "the complete touched-path inventory must equal the immutable authorized set: "
            f"missing {sorted(touched - paths)!r}; unexpected {sorted(paths - touched)!r}"
        )
    if paths & file_list != owned:
        intersection = paths & file_list
        failures.append(
            "the commit/File List intersection must equal the immutable authorized owned-path set: "
            f"missing {sorted(owned - intersection)!r}; unexpected {sorted(intersection - owned)!r}"
        )
    return failures


def story_17_2_history_failures(
    metadata: StoryMetadata,
    baseline: str,
    commit_rows: list[tuple[str, list[str], str]],
    paths_by_commit: dict[str, list[str]],
) -> list[str]:
    """Check all pins before granting any of the Story 17.2 recovery."""
    failures: list[str] = []
    for label, actual, expected in (
        ("story ID", metadata.story_id, STORY_17_2_ID),
        ("declared baseline_commit", metadata.declared_baseline_commit, STORY_17_2_BASELINE),
        ("declared baseline_revision", metadata.declared_baseline_revision, STORY_17_2_BASELINE),
        ("resolved baseline", baseline, STORY_17_2_BASELINE),
    ):
        if actual != expected:
            failures.append(f"{label} must equal {expected!r}, got {actual!r}")
    if metadata.metadata_failures:
        failures.append("the canonical v7 plan must have valid story metadata")

    listed = set(metadata.file_list)
    rows = {sha: (parents, subject) for sha, parents, subject in commit_rows}
    matcher = story_id_pattern(STORY_17_2_ID)
    for sha in (*STORY_17_2_OWNED_COMMITS, *STORY_17_2_NON_OWNING_COMMITS):
        if sha not in rows or sha not in paths_by_commit:
            failures.append(f"required commit {sha} is missing from the collected range")
            continue
        parents, subject = rows[sha]
        raw_paths = paths_by_commit[sha]
        paths = set(raw_paths)
        if sha in STORY_17_2_OWNED_COMMITS:
            parent, expected_match, expected_paths = STORY_17_2_OWNED_COMMITS[sha]
            if len(raw_paths) != len(expected_paths) or paths != expected_paths:
                failures.append(
                    f"{sha}: complete raw path inventory differs: "
                    f"missing {sorted(expected_paths - paths)!r}; unexpected {sorted(paths - expected_paths)!r}"
                )
            expected_intersection = {STORY_17_2_PATH_DESTINATIONS.get(path, path) for path in expected_paths}
            # Check both spellings: listing a legacy source as well as (or instead
            # of) its destination cannot widen the authorized intersection.
            intersection = listed & (paths | {STORY_17_2_PATH_DESTINATIONS.get(path, path) for path in paths})
        else:
            parent, expected_intersection, count, digest = STORY_17_2_NON_OWNING_COMMITS[sha]
            expected_match = False
            actual_digest = hashlib.sha256(b"".join(
                path + b"\0" for path in sorted(path.encode("utf-8", "surrogateescape") for path in raw_paths)
            )).hexdigest()
            if len(raw_paths) != count or actual_digest != digest:
                failures.append(
                    f"{sha}: complete raw path inventory differs: expected {count} paths / {digest}, "
                    f"got {len(raw_paths)} / {actual_digest}"
                )
            intersection = listed & paths
        if parents != [parent]:
            failures.append(f"{sha}: sole parent must equal {parent}, got {parents!r}")
        if (matcher.search(subject) is not None) != expected_match:
            failures.append(f"{sha}: subject story-ID match must be {expected_match}")
        if intersection != expected_intersection:
            failures.append(
                f"{sha}: File List intersection differs from the authorized set: "
                f"missing {sorted(expected_intersection - intersection)!r}; "
                f"unexpected {sorted(intersection - expected_intersection)!r}"
            )

    # Earlier candidates still require exactly the original recovery pins.
    # The published bookkeeping row joins that atomic gate only when collected.
    sha = STORY_17_2_BOOKKEEPING_COMMIT
    if sha in rows:
        parents, subject = rows[sha]
        if parents != [STORY_17_2_BOOKKEEPING_PARENT]:
            failures.append(f"{sha}: sole parent must equal {STORY_17_2_BOOKKEEPING_PARENT}, got {parents!r}")
        if subject != STORY_17_2_BOOKKEEPING_SUBJECT:
            failures.append(f"{sha}: subject must equal {STORY_17_2_BOOKKEEPING_SUBJECT!r}, got {subject!r}")
        raw_paths = paths_by_commit.get(sha, [])
        paths = set(raw_paths)
        expected_paths = STORY_17_2_BOOKKEEPING_PATHS
        if len(raw_paths) != len(expected_paths) or paths != expected_paths:
            failures.append(
                f"{sha}: complete raw path inventory differs: expected {len(expected_paths)} paths, "
                f"got {len(raw_paths)}; missing {sorted(expected_paths - paths)!r}; "
                f"unexpected {sorted(paths - expected_paths)!r}"
            )
        intersection = listed & paths
        expected_intersection = {STORY_17_2_PLAN}
        if intersection != expected_intersection:
            failures.append(
                f"{sha}: File List intersection differs from the authorized set: "
                f"missing {sorted(expected_intersection - intersection)!r}; "
                f"unexpected {sorted(intersection - expected_intersection)!r}"
            )
    return failures


def collect_commit_paths(
    root: Path, shas: list[str], *, no_replace_objects: bool = False,
) -> dict[str, list[str]]:
    if not shas:
        return {}

    # --cc only changes merge diffs. The status field makes record boundaries
    # unambiguous even if a pathname itself is a full SHA. --always is essential:
    # every requested commit must produce a header, including empty diffs.
    result = run_git_checked_bytes(
        root,
        ["git", *(["--no-replace-objects"] if no_replace_objects else []),
         "diff-tree", "--stdin", "--root", "--cc", "--always", "--name-status",
         "-z", "--no-renames", "--no-color", "--ignore-submodules=none", "-r", "--diff-filter=ACMRTD"],
        "listing changed paths for the commit range",
        input_bytes=("\n".join(shas) + "\n").encode("ascii"),
    )
    if not result.stdout.endswith(b"\0"):
        raise RuntimeError("git failure while parsing commit paths: output lacks a trailing NUL")

    expected = iter(sha.encode("ascii") for sha in shas)
    pending = next(expected, None)
    # Iterate fields without making a second copy of the complete batch output.
    fields = (match[1] for match in re.finditer(rb"([^\0]*)\0", result.stdout))
    paths: dict[str, list[str]] = {}
    current: list[str] | None = None
    for field in fields:
        if re.fullmatch(rb"[0-9a-f]{40}", field):
            if field != pending:
                raise RuntimeError("git failure while parsing commit paths: unexpected commit header")
            current = paths[field.decode("ascii")] = []
            pending = next(expected, None)
            continue
        if current is None or not re.fullmatch(rb"[ADMT]+", field):
            raise RuntimeError("git failure while parsing commit paths: unexpected status field")
        # Rename and copy detection are disabled, so each status has one path.
        path = next(fields, b"")
        if not path:
            raise RuntimeError("git failure while parsing commit paths: missing path after status")
        current.append(path.decode("utf-8", errors="surrogateescape"))
    if pending is not None:
        raise RuntimeError(f"git failure while parsing commit paths: missing commit {pending.decode('ascii')}")
    return paths


def load_non_owning_disposition_history(root: Path, story_path: str) -> StoryMetadata | None:
    try:
        archived = run_git_checked_bytes(
            root,
            ["git", "--no-replace-objects", "cat-file", "blob",
             f"{NON_OWNING_DISPOSITION_HISTORY}:{story_path}"],
            "reading the immutable non-owning disposition record",
        )
        return parse_story_text_metadata(archived.stdout.decode("utf-8"), Path(story_path).name)
    except (RuntimeError, UnicodeDecodeError):
        return None


def collect_commit_scope_evidence(
    root: Path,
    base_ref: str,
    candidate_ref: str,
    metadata: StoryMetadata,
    story: Path,
    excludes: list[str] | None = None,
) -> tuple[CommitScopeEvidence | None, list[str]]:
    failures = list(metadata.commit_scope_disposition_failures)
    patterns = merged_excludes(excludes or [])
    story_path = story.relative_to(root).as_posix()
    story_17_2_target = story_path == STORY_17_2_PLAN
    history_git = ["git", "--no-replace-objects"] if story_17_2_target else ["git"]
    if not base_ref.strip():
        failures.append(
            "commit scope evidence requires a non-empty baseline_commit or --base ref"
        )
        return None, failures
    if base_ref.strip() == "NO_VCS":
        failures.append(
            "commit scope evidence cannot use baseline NO_VCS; provide a resolvable commit via baseline_commit or --base"
        )
        return None, failures
    try:
        matcher = story_id_pattern(metadata.story_id)
    except ValueError as exc:
        failures.append(f"commit scope evidence cannot run: {exc}")
        return None, failures

    try:
        baseline = canonical_commit(root, base_ref, "baseline")
        candidate = canonical_commit(root, candidate_ref, "candidate")
        ancestry = run_subprocess(
            [*history_git, "merge-base", "--is-ancestor", baseline, candidate], root
        )
        if ancestry.returncode == 1:
            failures.append(
                f"commit scope evidence requires baseline {baseline} to be an ancestor of candidate {candidate}"
            )
            return None, failures
        if ancestry.returncode != 0:
            detail = ancestry.stderr.strip() or ancestry.stdout.strip() or f"git exited {ancestry.returncode}"
            raise RuntimeError(f"git failure while checking baseline ancestry: {detail}")

        log = run_git_checked(
            root,
            [
                *history_git,
                "log",
                "--reverse",
                "--topo-order",
                "--format=%H%x1f%P%x1f%s",
                f"{baseline}..{candidate}",
                "--",
            ],
            "listing baseline-to-candidate commits",
        )
        commit_rows: list[tuple[str, list[str], str]] = []
        undecodable_subjects: list[str] = []
        # Git records are LF-delimited. Unicode line/paragraph separators are valid
        # subject content and must survive until deterministic report quoting.
        for line in log.stdout.split("\n"):
            line = line.rstrip("\r")
            if not line.strip():
                continue
            parts = line.split("\x1f", 2)
            if len(parts) != 3:
                raise RuntimeError(f"git failure while parsing commit evidence: malformed log row {line!r}")
            sha, parents, subject = parts
            if re.fullmatch(r"[0-9a-f]{40}", sha) is None:
                raise RuntimeError("git failure while parsing commit evidence: invalid commit header")
            parent_list = [parent for parent in parents.split() if parent]
            if contains_undecodable_bytes(subject):
                # Git subjects are bytes; a non-UTF-8 one used to surface as an
                # UnicodeDecodeError traceback. Report it, and let the render boundary
                # escape it exactly once like every other subject -- escaping here as
                # well produced a doubly-quoted rendering no other subject received.
                undecodable_subjects.append(sha.lower())
            commit_rows.append((sha.lower(), parent_list, subject))
    except (FileNotFoundError, OSError, RuntimeError) as exc:
        failures.append(str(exc))
        return None, failures

    failures.extend(
        f"non-UTF-8 commit subject for commit {sha}; the subject is not valid UTF-8 "
        "and cannot be matched against the story ID"
        for sha in undecodable_subjects
    )
    range_shas = {sha for sha, _, _ in commit_rows}
    if len(range_shas) != len(commit_rows):
        failures.append("git failure while parsing commit evidence: duplicate commit header")
        return None, failures

    try:
        paths_by_commit = collect_commit_paths(
            root, [sha for sha, _, _ in commit_rows], no_replace_objects=story_17_2_target,
        )
    except RuntimeError as exc:
        failures.append(str(exc))
        return None, failures

    story_17_2_authorized = False
    if story_17_2_target:
        recovery_failures = story_17_2_history_failures(metadata, baseline, commit_rows, paths_by_commit)
        failures.extend(f"invalid Story 17.2 historical recovery: {failure}" for failure in recovery_failures)
        story_17_2_authorized = not recovery_failures
    elif metadata.story_id == STORY_17_2_ID and STORY_17_2_BOOKKEEPING_COMMIT in range_shas:
        failures.append(
            f"invalid Story 17.2 historical recovery: {STORY_17_2_BOOKKEEPING_COMMIT}: "
            f"canonical plan path must equal {STORY_17_2_PLAN!r}, got {story_path!r}"
        )

    for sha in metadata.commit_scope_dispositions:
        if sha not in range_shas:
            failures.append(
                f"stale Commit Scope Dispositions declaration: {sha} is not in range {baseline}..{candidate}"
            )

    commits: list[CommitEvidence] = []
    merges: list[CommitEvidence] = []
    listed = set(metadata.file_list)

    @lru_cache(maxsize=1)
    def archived_non_owning_dispositions() -> StoryMetadata | None:
        return load_non_owning_disposition_history(root, story_path)

    bootstrap_declaration_count = sum(
        1
        for kind, _ in metadata.commit_scope_dispositions.values()
        if kind == "bootstrap-owned"
    )
    for sha, parents, subject in commit_rows:
        disposition = metadata.commit_scope_dispositions.get(sha)
        historical_target = story_path == HISTORICAL_OWNED_STORY_PATH and sha in (
            HISTORICAL_OWNED_DELIVERY_COMMIT,
            HISTORICAL_OWNED_MIXED_COMMIT,
        )
        is_merge = len(parents) > 1
        paths = sorted(paths_by_commit[sha])
        matches = matcher.search(subject) is not None
        story_17_2_owned = story_17_2_authorized and sha in STORY_17_2_OWNED_COMMITS
        story_17_2_bookkeeping = story_17_2_authorized and sha == STORY_17_2_BOOKKEEPING_COMMIT
        story_17_2_non_owning = story_17_2_bookkeeping or (
            story_17_2_authorized and sha in STORY_17_2_NON_OWNING_COMMITS
        )
        reconciles_to = {
            path: STORY_17_2_PATH_DESTINATIONS[path] for path in paths if path in STORY_17_2_PATH_DESTINATIONS
        } if story_17_2_owned else {}
        inert_declaration = ""
        # Exclusions bound classification too. A `docs/_site` or `obj` path swept into a
        # story commit is not story evidence, and treating it as an unlisted path made a
        # correctly-listed commit fail as `interleaved`.
        excluded_paths = tuple(
            path for path in paths
            if is_excluded(path, patterns) or (path in reconciles_to and is_excluded(reconciles_to[path], patterns))
        )
        excluded_lookup = set(excluded_paths)
        classifiable = [path for path in paths if path not in excluded_lookup]
        owned_paths = [path for path in classifiable if path in listed]
        unowned_paths = [path for path in classifiable if path not in listed]

        if disposition and disposition[0] == "bootstrap-owned":
            authorization_failures = bootstrap_owned_authorization_failures(
                story_path=story_path,
                story_id=metadata.story_id,
                declared_baseline=metadata.baseline_commit,
                resolved_baseline=baseline,
                sha=sha,
                parents=parents,
                subject_matches=matches,
                # Unfiltered on purpose: a CLI flag must not be able to reshape the
                # immutable bootstrap intersection.
                paths=None if is_merge else set(paths),
                file_list=listed,
                disposition_failures=metadata.commit_scope_disposition_failures,
                bootstrap_declaration_count=bootstrap_declaration_count,
            )
            if authorization_failures:
                failures.extend(
                    f"invalid bootstrap-owned disposition for {sha}: {failure}"
                    for failure in authorization_failures
                )
                disposition = None

        historical_authorized = False
        if historical_target:
            authorization_failures = historical_owned_authorization_failures(
                story_path=story_path,
                story_id=metadata.story_id,
                declared_baseline=metadata.baseline_commit,
                resolved_baseline=baseline,
                sha=sha,
                parents=parents,
                subject_matches=matches,
                paths=set(paths),
                file_list=listed,
            )
            failures.extend(
                f"invalid historical-owned authorization for {sha}: {failure}"
                for failure in authorization_failures
            )
            historical_authorized = not authorization_failures

        if (disposition and disposition[0] in NON_OWNING_DECLARED_CLASSIFICATIONS
                and not matches and not (historical_authorized or story_17_2_owned or story_17_2_non_owning)):
            # Exclusions affect reporting and reconciliation, not whether mutable
            # story prose may explain away a listed path in the first place.
            overlap = listed.intersection(paths)
            if overlap:
                archived = archived_non_owning_dispositions()
                if not (
                    archived is not None
                    and not archived.metadata_failures
                    and not archived.commit_scope_disposition_failures
                    and archived.story_id == metadata.story_id
                    and archived.baseline_commit == metadata.baseline_commit == baseline
                    and archived.commit_scope_dispositions.get(sha) == disposition
                    and overlap.issubset(archived.file_list)
                ):
                    failures.append(
                        f"unauthorized {disposition[0]} disposition for {sha}: "
                        "a non-owning declaration touching listed paths requires an exact "
                        "immutable historical declaration with no expanded overlap: "
                        + ", ".join(format_git_path(path) for path in sorted(overlap))
                        + (
                            f"; archived story unavailable at {NON_OWNING_DISPOSITION_HISTORY}"
                            if archived is None else ""
                        )
                    )
                    disposition = None

        if is_merge and not paths:
            classification = "no-resolution"
            reason = ""
            if disposition:
                failures.append(
                    f"{disposition[0]} declaration for merge {sha} has no resolution paths"
                )
                inert_declaration = disposition[0]
        elif story_17_2_owned:
            classification = "historical-owned"
            reason = "maintainer-authorized Story 17.2 delivery or review with pinned v7 reconciliation"
        elif story_17_2_bookkeeping:
            classification = "historical-bookkeeping"
            reason = "maintainer-authorized Story 17.2 bookkeeping; no ownership or reconciliation"
        elif story_17_2_non_owning:
            classification = "historical-overlap"
            reason = "maintainer-authorized Story 17.2 File List overlap; no ownership or reconciliation"
        elif historical_authorized:
            classification = "historical-owned"
            reason = "maintainer-authorized recovery; ownership is limited to the immutable listed-path intersection"
        elif matches and unowned_paths:
            classification = "interleaved"
            reason = ""
            failures.append(
                f"interleaved story commit {sha} matches story {metadata.story_id} but touches unowned paths: "
                + ", ".join(format_git_path(path) for path in unowned_paths)
            )
        elif matches:
            classification = "owned"
            reason = ""
        elif disposition:
            classification = disposition[0]
            reason = disposition[1]
        elif owned_paths:
            classification = "unmapped"
            reason = ""
            failures.append(
                f"unmapped story delivery commit {sha} does not match story {metadata.story_id} but touches listed paths: "
                + ", ".join(format_git_path(path) for path in owned_paths)
            )
        else:
            classification = "unrelated"
            reason = ""

        if (disposition and disposition[0] in NON_OWNING_DECLARED_CLASSIFICATIONS
                and (classification in OWNERSHIP_CONTRIBUTING_CLASSIFICATIONS or story_17_2_non_owning)):
            inert_declaration = disposition[0]

        rows = merges if is_merge else commits
        rows.append(
            CommitEvidence(
                sha=sha,
                subject=subject,
                paths=paths,
                story_id_matches=matches,
                classification=classification,
                disposition_reason=reason,
                excluded_paths=excluded_paths,
                inert_declaration=inert_declaration,
                reconciles_to=reconciles_to,
            )
        )

    try:
        workspace = collect_workspace_evidence(root)
        workspace_snapshot_collected = True
        if workspace.unresolved:
            failures.append(
                "strict review requires resolving index conflicts: "
                + ", ".join(format_git_path(path) for path in workspace.unresolved)
            )
    except RuntimeError as exc:
        failures.append(str(exc))
        workspace = WorkspaceEvidence([], [], [], [])
        workspace_snapshot_collected = False

    try:
        workspace_after_collection = collect_workspace_evidence(root)
        if workspace_snapshot_collected and workspace_after_collection != workspace:
            failures.append(
                "workspace state changed during validation: "
                + format_workspace_snapshot_change(workspace, workspace_after_collection)
            )
    except RuntimeError as exc:
        failures.append(str(exc))

    for label, ref, original in (("baseline", base_ref, baseline), ("candidate", candidate_ref, candidate)):
        try:
            current = canonical_commit(root, ref, f"{label} after evidence collection")
            if current != original:
                failures.append(f"{label} ref moved during validation: {original} -> {current}")
        except RuntimeError as exc:
            failures.append(str(exc))

    return (
        CommitScopeEvidence(
            story_id=metadata.story_id,
            baseline=baseline,
            candidate=candidate,
            commits=commits,
            merges=merges,
            workspace=workspace,
        ),
        failures,
    )


def collect_workspace_evidence(root: Path, *, respect_submodule_ignore: bool = False) -> WorkspaceEvidence:
    result = run_git_checked_bytes(
        root,
        [
            "git",
            "-c",
            "status.renames=false",
            "status",
            "--porcelain=v1",
            "-z",
            "--untracked-files=all",
            # Strict evidence must see gitlink changes even if the repository ignores them.
            *([] if respect_submodule_ignore else ["--ignore-submodules=none"]),
        ],
        "collecting workspace evidence",
    )
    staged: set[str] = set()
    unstaged: set[str] = set()
    untracked: set[str] = set()
    unresolved: set[str] = set()
    unmerged_states = {"DD", "AU", "UD", "UA", "DU", "AA", "UU"}
    for record in decode_nul_paths(result.stdout):
        if len(record) < 3 or record[2] != " ":
            raise RuntimeError(f"git failure while parsing workspace evidence: malformed status row {record!r}")
        state = record[:2]
        path = record[3:]
        if state == "??":
            untracked.add(path)
            continue
        if state in unmerged_states or "U" in state:
            unresolved.add(path)
            continue
        if state[0] not in {" ", "?"}:
            staged.add(path)
        if state[1] not in {" ", "?"}:
            unstaged.add(path)
    return WorkspaceEvidence(
        sorted(staged),
        sorted(unstaged),
        sorted(untracked),
        sorted(unresolved),
    )


def format_workspace_snapshot_change(
    before: WorkspaceEvidence,
    after: WorkspaceEvidence,
) -> str:
    changes: list[str] = []
    for label in ("staged", "unstaged", "untracked", "unresolved"):
        before_paths = getattr(before, label)
        after_paths = getattr(after, label)
        if before_paths == after_paths:
            continue
        before_text = ", ".join(format_git_path(path) for path in before_paths) or "(none)"
        after_text = ", ".join(format_git_path(path) for path in after_paths) or "(none)"
        changes.append(f"{label} [{before_text}] -> [{after_text}]")
    return "; ".join(changes)


def collect_reconciled_changed_files(
    root: Path,
    evidence: CommitScopeEvidence | None,
    file_list: dict[str, str],
    excludes: list[str],
    base: str | None,
) -> ChangedFiles:
    workspace = evidence.workspace if evidence is not None else collect_workspace_evidence(root)
    patterns = merged_excludes(excludes)
    changed = {
        path
        for path in (*workspace.staged, *workspace.unstaged, *workspace.untracked, *workspace.unresolved)
        if path and not is_excluded(path, patterns)
    }
    if evidence is not None:
        listed = set(file_list)
        changed.update(
            destination
            for commit in (*evidence.commits, *evidence.merges)
            if commit.classification in OWNERSHIP_CONTRIBUTING_CLASSIFICATIONS
            for path in commit.paths
            for destination in (commit.reconciles_to.get(path, path),)
            # Exclusions bound the whole gate, not only its workspace half: a default
            # or `--exclude` pattern that filtered a dirty path but kept the same path
            # once committed made the two halves disagree.
            if destination in listed and not is_excluded(path, patterns)
            and (path == destination or not is_excluded(destination, patterns))
        )
    return ChangedFiles(sorted(changed), "story commits plus workspace", base or "")


def labelled_commit_paths(commit: CommitEvidence, file_list: dict[str, str]) -> Iterable[tuple[str, str]]:
    excluded = set(commit.excluded_paths)
    for path in commit.paths:
        if path in excluded:
            label = "excluded"
        elif commit.reconciles_to.get(path, path) not in file_list:
            label = "unowned"
        elif commit.classification in OWNERSHIP_CONTRIBUTING_CLASSIFICATIONS:
            label = "owned"
        else:
            label = "listed-unowned"
        yield path, label


def format_omission(count: int, singular: str) -> str:
    noun = singular if count == 1 else singular + "s"
    return f"({count} {noun} omitted)"


def bound_detail_lines(lines: list[str]) -> int:
    omitted = 0
    for index, line in enumerate(lines):
        if len(line) > COMMIT_SCOPE_TEXT_LINE_LIMIT:
            # Drop the entire detail instead of splitting an escaped Git value.
            commit_header = re.match(
                r"^    - [0-9a-f]{40} \| (?:story-id=(?:match|no-match) \| disposition=[a-z-]+ \| )?", line,
            )
            if commit_header:
                prefix = commit_header[0]
            else:
                prefix = line[:len(line) - len(line.lstrip())] + "- "
            lines[index] = prefix + "(detail line omitted)"
            omitted += 1
    return omitted


def format_unrelated_notice(
    story_path: str, paths: list[str], unrelated: dict[str, str], *, bounded: bool,
) -> str:
    story_label = format_git_path(story_path) if bounded else story_path
    lines = [f"unrelated dirty files documented for {story_label}:"]
    visible = paths[:COMMIT_SCOPE_TEXT_ROW_LIMIT] if bounded else paths
    lines.extend(
        f"  - {format_git_path(path)}: {format_report_value(classified_path_reason(path, unrelated))}"
        for path in visible
    )
    if bounded:
        long_lines = bound_detail_lines(lines)
        omitted = len(paths) - len(visible)
        if omitted:
            lines.append("  - " + format_omission(omitted, "path"))
        if long_lines:
            lines.append("  " + format_omission(long_lines, "oversized detail line"))
        if omitted or long_lines:
            lines.append("  Rerun with --json for complete commit scope evidence.")
    return "\n".join(lines)


def format_commit_row(commit: CommitEvidence, file_list: dict[str, str]) -> list[str]:
    if commit.classification == "no-resolution" and not commit.inert_declaration:
        return [f"    - {commit.sha} | {format_report_value(commit.subject)}"]
    lines = []
    match = "match" if commit.story_id_matches else "no-match"
    disposition = (
        f" | reason={format_report_value(commit.disposition_reason)}"
        if commit.disposition_reason
        else ""
    )
    inert = (
        f" | ignored-declaration={commit.inert_declaration}"
        if commit.inert_declaration
        else ""
    )
    lines.append(
        f"    - {commit.sha} | story-id={match} | disposition={commit.classification}{disposition}{inert} | "
        f"{format_report_value(commit.subject)}"
    )
    if not commit.paths:
        lines.append("      - (no paths)")
    for path, label in islice(labelled_commit_paths(commit, file_list), COMMIT_SCOPE_TEXT_PATH_LIMIT):
        destination = f" | reconciles-to={format_git_path(commit.reconciles_to[path])}" if path in commit.reconciles_to else ""
        lines.append(f"      - {label} | {format_git_path(path)}{destination}")
    if len(commit.paths) > COMMIT_SCOPE_TEXT_PATH_LIMIT:
        lines.append("      - " + format_omission(len(commit.paths) - COMMIT_SCOPE_TEXT_PATH_LIMIT, "path"))
    return lines


def json_git_text(value: str) -> str:
    """Use a reversible byte representation for Git text outside Unicode."""
    if contains_undecodable_bytes(value) or value.startswith("git-bytes:"):
        return "git-bytes:" + value.encode("utf-8", errors="surrogateescape").hex()
    return value


def commit_scope_json(
    evidence: CommitScopeEvidence, file_list: dict[str, str], unrelated: dict[str, str],
) -> dict:
    def row(commit: CommitEvidence) -> dict:
        return {
            "sha": commit.sha,
            "subject": json_git_text(commit.subject),
            "story_id_matches": commit.story_id_matches,
            "classification": commit.classification,
            "disposition_reason": commit.disposition_reason,
            "ignored_declaration": commit.inert_declaration,
            "paths": [
                {
                    "path": json_git_text(path),
                    "label": label,
                    **({"reconciles_to": json_git_text(commit.reconciles_to[path])} if path in commit.reconciles_to else {}),
                }
                for path, label in labelled_commit_paths(commit, file_list)
            ],
        }

    return {
        "story_id": evidence.story_id,
        "baseline": evidence.baseline,
        "candidate": evidence.candidate,
        "commits": [row(commit) for commit in evidence.commits],
        "merges": [row(merge) for merge in evidence.merges],
        "workspace": {
            state: [json_git_text(path) for path in paths]
            for state, paths in asdict(evidence.workspace).items()
        },
        "documented_unrelated": {json_git_text(path): reason for path, reason in unrelated.items()},
    }


def format_commit_scope_evidence(
    evidence: CommitScopeEvidence,
    file_list: dict[str, str],
    unrelated: dict[str, str],
) -> str:
    lines = [
        "Commit scope evidence:",
        f"  story-id: {evidence.story_id}",
        f"  baseline: {evidence.baseline}",
        f"  candidate: {evidence.candidate}",
    ]
    omitted = False
    for label, rows in (("non-merge commit", evidence.commits), ("merge", evidence.merges)):
        lines.append(f"  {label}s:")
        if not rows:
            lines.append("    - (none)")
        for commit in rows[:COMMIT_SCOPE_TEXT_ROW_LIMIT]:
            lines.extend(format_commit_row(commit, file_list))
            omitted |= len(commit.paths) > COMMIT_SCOPE_TEXT_PATH_LIMIT
        if len(rows) > COMMIT_SCOPE_TEXT_ROW_LIMIT:
            lines.append("    - " + format_omission(len(rows) - COMMIT_SCOPE_TEXT_ROW_LIMIT, label))
            omitted = True

    lines.append("  workspace:")
    for label, paths in (
        ("staged", evidence.workspace.staged),
        ("unstaged", evidence.workspace.unstaged),
        ("untracked", evidence.workspace.untracked),
        ("unresolved", evidence.workspace.unresolved),
    ):
        lines.append(f"    {label}:")
        if not paths:
            lines.append("      - (none)")
        for path in paths[:COMMIT_SCOPE_TEXT_ROW_LIMIT]:
            reason = classified_path_reason(path, unrelated)
            suffix = (
                f" | documented-unrelated={format_report_value(reason)}"
                if reason
                else ""
            )
            lines.append(f"      - {format_git_path(path)}{suffix}")
        if len(paths) > COMMIT_SCOPE_TEXT_ROW_LIMIT:
            lines.append("      - " + format_omission(len(paths) - COMMIT_SCOPE_TEXT_ROW_LIMIT, "path"))
            omitted = True

    lines.append("    documented-unrelated:")
    if not unrelated:
        lines.append("      - (none)")
    workspace_states = {
        "staged": evidence.workspace.staged,
        "unstaged": evidence.workspace.unstaged,
        "untracked": evidence.workspace.untracked,
        "unresolved": evidence.workspace.unresolved,
    }
    for entry, reason in sorted(unrelated.items())[:COMMIT_SCOPE_TEXT_ROW_LIMIT]:
        states = [
            label
            for label, paths in workspace_states.items()
            if any(path == entry.rstrip("/") or path.startswith(entry.rstrip("/") + "/") for path in paths)
        ]
        state = ",".join(states) if states else "declared"
        lines.append(
            f"      - {format_git_path(entry)} | state={state} | "
            f"reason={format_report_value(reason)}"
        )
    if len(unrelated) > COMMIT_SCOPE_TEXT_ROW_LIMIT:
        lines.append("      - " + format_omission(len(unrelated) - COMMIT_SCOPE_TEXT_ROW_LIMIT, "declaration"))
        omitted = True

    long_lines = bound_detail_lines(lines)
    if long_lines:
        lines.append("  " + format_omission(long_lines, "oversized detail line"))
    if omitted or long_lines:
        lines.append("  Rerun with --json for complete commit scope evidence.")
    return "\n".join(lines)


def format_git_path(path: str) -> str:
    """Render a Git path through exactly one escaping boundary.

    Two branches once rendered the same path two different ways: one escaped
    non-ASCII, the other did not. A single quoting rule keeps a path's report
    rendering independent of which property triggered the quoting.
    """
    needs_quoting = (
        contains_report_delimiter_or_control(path)
        or path != path.strip()
        or any(character in path for character in ('"', "\\", "\n", "\r", "\t"))
    )
    return json.dumps(path, ensure_ascii=True) if needs_quoting else path


def format_report_value(value: str) -> str:
    """Quote values that contain report delimiters or control characters."""
    if contains_report_delimiter_or_control(value):
        return json.dumps(value, ensure_ascii=True)
    return value


def contains_report_delimiter_or_control(value: str) -> bool:
    """Detect the pipe separating report fields and characters unsafe in a single output line."""
    # `Cs` covers surrogates left by `surrogateescape` on undecodable git output:
    # printing one raw raises, so it must reach the ASCII-escaping branch.
    return any(
        character == "|"
        or ord(character) < 0x20
        or 0x7F <= ord(character) <= 0x9F
        or unicodedata.category(character) in {"Cf", "Cs", "Zl", "Zp"}
        for character in value
    )


def classified_path_reason(path: str, classified: dict[str, str]) -> str:
    """Return the reason for the closest matching directory or the exact path."""
    best_length = -1
    best_reason = ""
    for entry, reason in classified.items():
        normalized = entry.rstrip("/")
        if path == normalized:
            return reason
        if len(normalized) > best_length and path.startswith(normalized + "/"):
            best_length = len(normalized)
            best_reason = reason
    return best_reason


def unmapped_touched_paths(
    evidence: "CommitScopeEvidence | None", file_list: dict[str, str]
) -> frozenset[str]:
    """Listed paths an `unmapped` commit touched, which its own failure already names."""
    if evidence is None:
        return frozenset()
    listed = set(file_list)
    return frozenset(
        path
        for commit in (*evidence.commits, *evidence.merges)
        if commit.classification == "unmapped"
        for path in commit.paths
        if path in listed
    )


def declared_non_owning_paths(
    evidence: "CommitScopeEvidence | None", file_list: dict[str, str]
) -> frozenset[str]:
    """Listed paths a declared `shared`/`process` commit touched.

    These are explained, not owned: they are exempt from the unexplained-extra
    failure and still contribute nothing to reconciliation.
    """
    if evidence is None:
        return frozenset()
    listed = set(file_list)
    return frozenset(
        path
        for commit in (*evidence.commits, *evidence.merges)
        if commit.classification in NON_OWNING_DECLARED_CLASSIFICATIONS
        for path in commit.paths
        if path in listed
    )


def workspace_classified_scope(
    root: Path, evidence: "CommitScopeEvidence | None", *, respect_submodule_ignore: bool = True,
) -> tuple[frozenset[str], str]:
    """Paths whose state is uncommitted, and the reason when that cannot be known.

    A `Documented Unrelated Changes` bullet naming a directory accounts for the paths
    beneath it, which is what keeps a dirty submodule or a bounded scratch tree from
    forcing one bullet per nested file. That coverage is safe only for workspace state:
    a committed path is story history, and letting a directory bullet exempt it would
    hide delivered code from the File List gate. Committed paths therefore require an
    exact classification entry, never a covering parent.

    Without a workspace snapshot -- no repository, or no git at all, which the legacy
    best-effort mode explicitly supports -- no path can be shown to be uncommitted, so
    parent coverage is withheld and the reason is returned rather than raised.
    """
    if evidence is not None:
        workspace = evidence.workspace
    else:
        try:
            workspace = collect_workspace_evidence(root, respect_submodule_ignore=respect_submodule_ignore)
        except RuntimeError as exc:
            return frozenset(), (
                "classified-path coverage cannot be bounded to workspace state: "
                f"{exc}; declare each covered path exactly, or run where the workspace "
                "can be inspected"
            )
    return (
        frozenset(
            path
            for path in (*workspace.staged, *workspace.unstaged, *workspace.untracked, *workspace.unresolved)
            if path
        ),
        "",
    )


def check_file_list(
    root: Path,
    story: Path,
    changed_files: ChangedFiles,
    listed: dict[str, str],
    unrelated: dict[str, str],
    workspace_scope: frozenset[str] = frozenset(),
    declared_non_owning: frozenset[str] = frozenset(),
    excludes: list[str] | tuple[str, ...] = (),
    unmapped_paths: frozenset[str] = frozenset(),
    *,
    excluded_reconciliation_sources: dict[str, str] | None = None,
) -> list[str]:
    classified_paths = set(unrelated)
    if not listed:
        return [
            "story File List not found or empty; changed files missing from story File List in "
            f"{format_git_path(story.relative_to(root).as_posix())}"
        ]
    changed_set = set(changed_files.files)
    missing = [
        path
        for path in changed_files.files
        if path not in listed
        and not path_is_classified_covered(path, classified_paths, workspace_scope)
    ]
    extra = [
        path
        for path, reason in listed.items()
        if path not in changed_set
        # An unmapped commit already names this path in its own failure. Repeating it
        # as an unexplained File List extra reported one cause twice and pointed the
        # author at the wrong edit.
        and path not in unmapped_paths
        # A listed path touched only by a declared `shared`/`process` commit is
        # accounted for: the story explained that commit. Reporting it as an
        # unexplained extra told the author both to list it and not to list it. The
        # declaration still contributes no ownership.
        and path not in declared_non_owning
        and not is_accepted_extra_reason(reason)
    ]
    failures: list[str] = []
    if missing:
        base_note = f" (baseline_commit {changed_files.base})" if changed_files.base else ""
        failures.append(
            "changed files missing from story File List in "
            f"{format_git_path(story.relative_to(root).as_posix())}{base_note}:\n"
            + "\n".join(
                f"  - {format_git_path(path)} "
                f"(reason: story-owned change from {changed_files.source} is not documented)"
                for path in missing
            )
        )
    if extra:
        # An excluded entry fails for a different reason than an unchanged one, and
        # saying "no matching story-owned change" about a path that *was* changed but
        # filtered read as unsatisfiable. Pinned destinations cannot be removed.
        exclude_patterns = merged_excludes(list(excludes))
        excluded_sources = excluded_reconciliation_sources or {}

        def extra_reason(path: str) -> str:
            if path in excluded_sources:
                return (
                    f"historical source {format_git_path(excluded_sources[path])} reconciles here, "
                    "but the source or destination is filtered by an exclusion pattern, "
                    "so it contributes no ownership; narrow the exclusion"
                )
            if is_excluded(path, exclude_patterns):
                return (
                    "the change to this path is filtered by an exclusion pattern, "
                    "so it contributes no ownership; remove the entry or narrow the exclusion"
                )
            return "no matching story-owned change and no accepted classification"

        failures.append(
            "File List entries with no matching story-owned change in "
            f"{format_git_path(story.relative_to(root).as_posix())}:\n"
            + "\n".join(
                f"  - {format_git_path(path)} (reason: {extra_reason(path)})" for path in extra
            )
        )
    return failures


def extract_story_file_list(body: str) -> dict[str, str]:
    entries: dict[str, str] = {}
    for line in body.split("\n"):
        line = line.rstrip("\r")
        stripped = line.strip()
        if not stripped.startswith("-"):
            continue
        entry = extract_file_list_entry(stripped)
        if entry:
            entries[entry] = extract_reason(stripped)
    return entries


def extract_file_list_entry(line: str) -> str:
    backtick = re.search(r"`([^`]+)`", line)
    if backtick:
        candidate = backtick.group(1)
    else:
        candidate = line.lstrip("-").strip().split(" ", 1)[0]
    # rstrip only: leading dots are significant for dotfile/dotdir paths (.agents, .github, …).
    # A trailing separator is a directory spelling, not part of the name: without this
    # an entry written `references/Hexalith.Tenants/` matched nothing, so the same path
    # was reported both missing from the File List and listed without a change.
    candidate = candidate.strip().rstrip(".,;:").rstrip("/")
    if not candidate or "..." in candidate or "{" in candidate:
        return ""
    return candidate.replace("\\", "/")


def extract_reason(line: str, *, default: str = "") -> str:
    backtick = re.search(r"`([^`]+)`", line)
    if backtick:
        reason = line[backtick.end() :].lstrip(" -:").strip()
    else:
        parts = line.lstrip("-").strip().split(" ", 1)
        reason = parts[1].strip() if len(parts) > 1 else ""
    return reason or default


def is_accepted_extra_reason(reason: str) -> bool:
    lowered = reason.lower()
    return any(keyword in lowered for keyword in ACCEPTED_EXTRA_REASONS)


def extract_checked_tasks(
    text: str,
) -> tuple[list[tuple[int, str]], list[str], list[str]]:
    lines, _ = scan_semantic_lines(text)
    return collect_checked_tasks(index_story_body(lines).task_items)


def collect_checked_tasks(
    items: Iterable[tuple[int, int, str]],
) -> tuple[list[tuple[int, str]], list[str], list[str]]:
    in_tasks = False
    task_heading_level = 0
    excluded_subsection_level: int | None = None
    outside_review_level: int | None = None
    recognized_heading_count = 0
    checked_task_count = 0
    tasks: list[tuple[int, str]] = []
    notices: list[str] = []
    for line_number, heading_level, text in items:
        # A recognized task heading is a section heading, so it spans levels 2-6 like
        # every other section. A level-1 `# Tasks` is the document title: opening a task
        # section there closed on nothing, so every later checked item in the document
        # became an execution task demanding path evidence.
        if heading_level >= 2 and is_task_heading(text):
            if in_tasks and heading_level > task_heading_level:
                # A nested recognized heading is a subsection of the open task
                # section. Adopting its level closed the outer section at the next
                # sibling heading and demoted real checked work to a notice.
                if (
                    excluded_subsection_level is not None
                    and heading_level <= excluded_subsection_level
                ):
                    excluded_subsection_level = None
                continue
            in_tasks = True
            task_heading_level = heading_level
            excluded_subsection_level = None
            outside_review_level = None
            recognized_heading_count += 1
            continue
        if heading_level:
            if in_tasks and heading_level <= task_heading_level:
                in_tasks = False
                excluded_subsection_level = None
            if in_tasks and (
                excluded_subsection_level is not None
                and heading_level <= excluded_subsection_level
            ):
                excluded_subsection_level = None
            if in_tasks and any(
                text.startswith(excluded)
                for excluded in EXCLUDED_TASK_SUBSECTION_HEADINGS
            ):
                excluded_subsection_level = heading_level
            if not in_tasks:
                if outside_review_level is not None and heading_level <= outside_review_level:
                    outside_review_level = None
                if any(
                    text.startswith(excluded)
                    for excluded in EXCLUDED_TASK_SUBSECTION_HEADINGS
                ):
                    outside_review_level = heading_level
            continue
        if excluded_subsection_level is not None or outside_review_level is not None:
            continue
        checked_task_count += 1
        if in_tasks:
            tasks.append((line_number, text))
        else:
            notices.append(
                "checked item outside recognized task section at line "
                f"{line_number}: {format_report_value(text)}"
            )
    failures: list[str] = []
    # Checked work must land inside a recognized task section. An empty `## Tasks`
    # heading anywhere once satisfied this guard by merely existing, demoting every real
    # checked task in the document to a stdout notice. Both states still fail, but each
    # says which one it is: claiming no heading matched when one did was itself false.
    if checked_task_count and not tasks:
        if recognized_heading_count:
            failures.append(
                "checked items were found outside every recognized task section:\n"
                + "\n".join(f"  - {notice}" for notice in notices)
            )
        else:
            failures.append(
                "checked tasks found but no recognized task heading matched; expected "
                "a Markdown heading named 'Tasks', 'Tasks / Subtasks', or 'Tasks & Acceptance'"
            )
    return tasks, failures, notices


def is_task_heading(heading_text: str) -> bool:
    """True for a recognized task heading, with or without a trailing suffix."""
    for name in CHECKED_TASK_HEADINGS:
        if heading_text == name:
            return True
        if heading_text.startswith(name) and heading_text[len(name) :].startswith(
            TASK_HEADING_SEPARATORS
        ):
            return True
    return False


def check_checked_tasks(
    root: Path,
    story: Path,
    changed_files: list[str],
    metadata: StoryMetadata,
    unrelated: dict[str, str] | None = None,
) -> list[str]:
    failures: list[str] = []
    changed = set(changed_files)
    listed = set(metadata.file_list)
    # A path the story explicitly classified as unrelated workspace state is accounted
    # for — it is declared, reviewable, and asserted not to be story output. Citing one
    # in review prose is therefore evidenced, exactly as a File List row would be. This
    # consults an existing explicit classification; it does not infer exemption from prose.
    # The classification is bounded so it cannot become a blanket exemption: see
    # usable_classified_paths.
    classified_unrelated = usable_classified_paths(root, unrelated or {}, changed)
    evidence_basenames = {
        path.rsplit("/", 1)[-1] for path in (listed | classified_unrelated)
    }
    story_label = format_git_path(story.relative_to(root).as_posix())
    blocker_text = "\n".join(metadata.blockers.values()).lower()
    evidence_text = metadata.evidence_text.lower()
    for line_number, task in metadata.checked_tasks:
        needs_general_evidence = task_needs_evidence(task)
        if not needs_general_evidence and not TASK_OUTPUT_ACTION.match(task):
            continue
        task_paths = extract_path_mentions(task, root=root)
        if not needs_general_evidence and not task_paths:
            continue
        if task_is_classified_defer(task):
            # Deferred pre-existing work is intentionally absent from the changed set and
            # File List, so it is exempt from output-path evidence reconciliation. But a
            # deferral must still cite a real pre-existing location — verify each fully
            # qualified path exists so a task cannot self-exempt by naming a fabricated one.
            nonexistent_paths = sorted(
                path
                for path in task_paths
                if "/" in path and not (root / path).exists()
            )
            if nonexistent_paths:
                failures.append(
                    "deferred review task cites nonexistent path in "
                    f"{story_label}:{line_number}: "
                    f"{format_report_value(task)}"
                    "\n  - deferred path does not exist: "
                    + ", ".join(format_git_path(path) for path in nonexistent_paths)
                )
            continue
        missing_paths = sorted(
            path
            for path in task_paths
            if path not in changed
            and path not in listed
            and not path_is_classified_unrelated(path, classified_unrelated)
            # Basename shorthand must resolve to a path the author explicitly accounted for.
            and not ("/" not in path and path in evidence_basenames and not is_gitlink(root, path))
        )
        has_path_evidence = bool(task_paths) and not missing_paths
        has_general_evidence = bool(changed or metadata.file_list or metadata.evidence_text.strip())
        has_blocker = "blocker" in task.lower() or "blocked" in task.lower() or "blocker" in evidence_text or blocker_text
        if missing_paths or not (has_path_evidence or has_general_evidence or has_blocker):
            failures.append(
                "checked task lacks evidence in "
                f"{story_label}:{line_number}: "
                f"{format_report_value(task)}"
                + (
                    "\n  - missing evidence path: "
                    + ", ".join(format_git_path(path) for path in missing_paths)
                    if missing_paths
                    else ""
                )
            )
    return failures


def task_needs_evidence(task: str) -> bool:
    lowered = task.lower()
    return any(keyword in lowered for keyword in TASK_EVIDENCE_KEYWORDS)


def task_is_classified_defer(task: str) -> bool:
    lowered = task.lower()
    return (
        lowered.startswith("[review][defer]")
        and "deferred" in lowered
        and ("pre-existing" in lowered or "preexisting" in lowered)
    )


def extract_path_mentions(text: str, *, root: Path | None = None) -> set[str]:
    paths: set[str] = set()
    for match in re.finditer(r"`([^`]+)`", text):
        if path_mention_is_explicitly_non_evidence(text, match.start(), match.end()):
            continue
        normalized = match.group(1).strip().replace("\\", "/")
        if " " in normalized or normalized.startswith("--") or normalized.startswith("<"):
            continue
        if mention_is_not_an_output_path(
            normalized,
            root,
            creation_claimed=mention_claims_creation(text, match.start()),
        ):
            continue
        if any(token in normalized for token in ("*", "?")):
            continue
        if "/" in normalized or (root is not None and is_gitlink(root, normalized)):
            paths.add(normalized)
            continue
        if normalized.startswith("."):
            if normalized.lower() not in TASK_PATH_SUFFIXES:
                paths.add(normalized)
            continue
        if Path(normalized).suffix.lower() in TASK_PATH_SUFFIXES:
            paths.add(normalized)
    return paths


def usable_classified_paths(root: Path, classified: dict[str, str], changed: set[str]) -> set[str]:
    """Bound the classification so it accounts for a path without exempting the tree.

    Two bounds, because this set grants evidence and the story author writes it.
    A top-level directory (`src`, `tests`) covers so much of the repository that one
    bullet would exempt every path beneath it, so it is refused; a classification must
    name a file, or a directory at least one level down such as
    `references/Hexalith.Builds`. And the entry must be real — tracked in the repository
    or present in the changed set — so a story cannot account for a fabricated path by
    inventing a bullet for it. Trailing slashes are stripped: a directory written the
    natural way (`references/Hexalith.Builds/`) must cover the same paths as without.
    """
    usable: set[str] = set()
    tracked = tracked_file_modes(root)
    for entry in classified:
        path = entry.strip().rstrip("/")
        if not path or path == ".":
            continue
        # Bare top-level names that cover nested paths are refused. Do not depend on
        # working-tree is_dir() alone: a deleted checkout of `src` while `src/...` remains
        # tracked must still refuse a bare `src` classification.
        if "/" not in path and not is_gitlink(root, path):
            covers_nested = tracked is not None and path not in tracked and any(
                tracked_path.startswith(path + "/") for tracked_path in tracked
            )
            if covers_nested or (root / path).is_dir():
                continue
            # Without a tracked listing we cannot prove a bare name is not a nested-covering
            # directory that vanished from the worktree; refuse unless it is a real file.
            if tracked is None and not (root / path).is_file():
                continue
        if (
            path in changed
            or any(candidate.startswith(path + "/") for candidate in changed)
            or path_is_tracked(path, root)
        ):
            usable.add(path)
    return usable


def path_is_classified_covered(
    path: str, classified: set[str], workspace_scope: frozenset[str]
) -> bool:
    """Exact classification always accounts for a path; parent coverage only for workspace state.

    Both producers of `classified` -- `usable_classified_paths` and `parse_cli_unrelated` --
    already strip a trailing separator, so no second normalization happens here.
    `path_is_classified_unrelated` keeps its own because it is also called with raw
    classification keys.
    """
    if path in classified:
        return True
    return path in workspace_scope and path_is_classified_unrelated(path, classified)


def path_is_classified_unrelated(path: str, classified: set[str]) -> bool:
    """A classified directory or submodule covers the paths beneath it.

    Classifying `references/Hexalith.Builds` as unrelated workspace state accounts for
    `references/Hexalith.Builds/Props/Directory.Packages.props` too; requiring every
    nested file to be listed separately would push authors toward blanket exemptions.
    Matching is on full path segments, so `references/Hexalith.BuildsExtra` is not
    covered by a `references/Hexalith.Builds` classification.
    """
    entries = _normalized_classified_entries(frozenset(classified))
    if path in entries:
        return True
    return any(path.startswith(entry + "/") for entry in entries)


@functools.lru_cache(maxsize=32)
def _normalized_classified_entries(classified: frozenset[str]) -> frozenset[str]:
    """Trailing-slash-normalized entries. Rebuilding this set on every call put one
    set comprehension per classified entry inside each per-path loop."""
    return frozenset(entry.rstrip("/") for entry in classified)


def mention_is_not_an_output_path(
    normalized: str,
    root: Path | None,
    *,
    creation_claimed: bool = False,
) -> bool:
    """Reject backticked tokens that cannot denote an output path this story produced.

    Review-follow-up prose legitimately cites code the story did not change: bare suffix
    literals, `path:line` coordinates, directories, method tokens, and hypothetical
    filenames used to describe a scenario. Each class is rejected on its own shape.

    The boundary, stated exactly: a *qualified* repository-relative path is never
    exempted. A *bare basename* is exempted when it matches nothing tracked in the tree,
    because that shape is how prose names a hypothetical ("the idiomatic `Foo.cs` +
    `Foo.Handlers.cs` split"). That exemption does not apply when a creation verb governs
    the token — a file the story claims to have created is absent from `git ls-files` by
    construction, so exempting it would make every phantom new-file claim unenforceable.

    Do NOT replace this with a surrounding-prose heuristic for the other classes: an
    action-verb probe was tried and silently exempted past-tense claims ("Updated
    `src/x.cs`"), non-adjacent objects ("update the file `src/x.cs`"), and every path
    after the first in a coordinated list, which is precisely the phantom-fix class this
    gate exists to catch. `creation_claimed` is deliberately the inverse: it only ever
    makes the gate stricter, so a false positive costs a demanded path, not a missed one.
    """
    # NOTE: bare suffix chains (".g.cs", ".AssemblyInfo.cs") need no rule of their own —
    # they carry no directory and match no tracked basename, so the tree-absent-basename
    # rule below rejects them. A dedicated suffix rule was written first and removed: it
    # could not be made load-bearing (deleting it left the suite green), and shipping a
    # guard no test can fail is the defect this review was closing.
    # A "path:line", "path:line-line", or "path:line:column" coordinate cites a location,
    # not an output. The trailing digit run is what makes it a coordinate: a token ending
    # in ":abc" is not one, and stays strict.
    if PATH_COORDINATE.search(normalized):
        return True
    # A method or invocation token (".First()", "Foo.Bar()") is code, not a path.
    if "(" in normalized or ")" in normalized:
        return True
    # An ellipsis-elided citation is not resolvable, wherever the elision falls
    # ("…/CommandAuthorizationResource.cs", "src/.../Widget.cs"). extract_file_list_entry
    # rejects the same notation anywhere in the token; the two parsers must agree.
    if "..." in normalized or "…" in normalized:
        return True
    if root is not None:
        # Git records the pointer itself as a versioned output for a submodule directory.
        if (root / normalized).is_dir():
            return not is_gitlink(root, normalized)
        # A bare basename that matches nothing in the tree is a hypothetical used to
        # describe a scenario ("the idiomatic `Foo.cs` + `Foo.Handlers.cs` split").
        # Qualified paths keep full strictness, so a fabricated `src/NewThing.cs` claim
        # is still reported — and so is a bare basename a creation verb governs.
        if (
            "/" not in normalized
            and not creation_claimed
            and not basename_exists_in_tree(normalized, root)
        ):
            return True
    return False


@lru_cache(maxsize=1)
def tracked_file_modes(root: Path) -> dict[str, str] | None:
    """Index modes by exact path, or None when the index cannot be listed.

    None is distinct from "no files": a missing git binary, a non-repository root, or a
    failed invocation must not read as "nothing is tracked", because every caller treats
    absence as grounds to relax. Callers fail closed on None instead.
    """
    try:
        result = run_subprocess(["git", "ls-files", "--stage", "-z"], root, text=False)
    except (FileNotFoundError, OSError):
        return None
    if result.returncode != 0:
        return None
    modes = {}
    for entry in decode_nul_paths(result.stdout):
        header, path = entry.split("\t", 1)
        modes[path] = header.split(" ", 1)[0]
    return modes


def is_gitlink(root: Path, path: str) -> bool:
    modes = tracked_file_modes(root)
    return modes is not None and modes.get(path) == "160000"


def tracked_basenames(root: Path) -> frozenset[str] | None:
    paths = tracked_file_modes(root)
    if paths is None:
        return None
    return frozenset(path.rsplit("/", 1)[-1] for path in paths)


def basename_exists_in_tree(basename: str, root: Path) -> bool:
    names = tracked_basenames(root)
    # Fail closed: an unlistable tree cannot prove the basename is hypothetical, so the
    # token keeps full strictness rather than being exempted wholesale.
    if names is None:
        return True
    return basename in names


def path_is_tracked(path: str, root: Path) -> bool:
    """True when the path is a tracked file, or a directory containing tracked files."""
    paths = tracked_file_modes(root)
    # Fail closed in the other direction: without a listing no classification can be
    # shown to be real, so none is granted evidence.
    if paths is None:
        return False
    if path in paths:
        return True
    prefix = path + "/"
    return any(tracked.startswith(prefix) for tracked in paths)


def path_mention_is_explicitly_non_evidence(text: str, start: int, end: int) -> bool:
    clause_start = 0
    for boundary in re.finditer(r"[.!?;]\s+", text[:start]):
        clause_start = boundary.end()

    clause_end = len(text)
    boundary = re.search(r"[.!?;](?:\s+|$)", text[end:])
    if boundary:
        clause_end = end + boundary.start()

    before = text[clause_start:start]
    after = text[end:clause_end]
    # Both probes derive from ACTION_VERBS, so the two vocabularies cannot drift apart.
    if NEGATED_ACTION.search(before):
        return True

    return bool(
        re.search(r"\b(?:leave|keep|preserve)\b", before, re.IGNORECASE)
        and re.search(r"\b(?:untouched|unchanged|unmodified)\b", after, re.IGNORECASE)
        # ...but not when a positive action verb directly governs the path
        # (e.g. "Keep behavior and update `x` so output stays unchanged"), which makes
        # the path that verb's object — genuine evidence, not a preservation target.
        and not POSITIVE_ACTION.search(before)
    )


def mention_claims_creation(text: str, start: int) -> bool:
    """True when a creation verb governs the token's clause.

    Scoped to the clause, and matched anywhere within it rather than adjacent to the
    token, so "add a new file `Foo.cs`" counts. Breadth is safe here because the only
    effect is to withhold the tree-absent-basename exemption, which makes the gate
    stricter.
    """
    clause_start = 0
    for boundary in re.finditer(r"[.!?;]\s+", text[:start]):
        clause_start = boundary.end()
    return bool(CREATION_ACTION.search(text[clause_start:start]))


REVIEW_SPRINT_STATUS_RELATIVE_PATH = Path("_bmad-output/implementation-artifacts/sprint-status.yaml")
REVIEW_ARTIFACTS_RELATIVE_DIR = Path("_bmad-output/implementation-artifacts")
REVIEW_VALIDATOR_RELATIVE_PATH = Path("eng/validate-story-artifacts.py")
SAFE_REVIEW_STORY_KEY = re.compile(r"^[A-Za-z0-9][A-Za-z0-9._-]*$")
REVIEW_DONE_STATUSES = frozenset({"done"})
REVIEW_DEFAULT_TIMEOUT_SECONDS = 120.0
_REVIEW_DEV_STATUS_HEADER = re.compile(
    r"^(?:development_status|'development_status'|\"development_status\")[ ]*:(.*)$"
)
_REVIEW_UNQUOTED_KEY_ROW = re.compile(
    r"^([A-Za-z0-9][A-Za-z0-9._-]*)[ ]*:(?:[ \t]+(.*)|[ \t]*)$"
)


def _is_safe_review_story_key(story_key: Any) -> bool:
    return (
        isinstance(story_key, str)
        and bool(SAFE_REVIEW_STORY_KEY.fullmatch(story_key))
        and ".." not in story_key
    )


def _contains_disallowed_yaml_control(text: str) -> bool:
    return any(
        (ord(ch) < 0x20 and ch != "\t")
        or 0x7F <= ord(ch) <= 0x9F
        or unicodedata.category(ch) in {"Zl", "Zp"}
        for ch in text
    )


def _parse_review_yaml_scalar(raw: str) -> tuple[str | None, str | None]:
    """Parse a single-line YAML scalar strictly, rejecting unterminated quotes and trailing junk."""
    stripped = raw.strip(" \t")
    if not stripped:
        return None, "missing status value"
    if stripped[0] == "'":
        index = 1
        closing_index: int | None = None
        while index < len(stripped):
            if stripped[index] == "'":
                if index + 1 < len(stripped) and stripped[index + 1] == "'":
                    index += 2
                    continue
                closing_index = index
                break
            index += 1
        if closing_index is None:
            return None, "unterminated single-quoted value"
        trailing = stripped[closing_index + 1 :]
        if trailing and not (
            trailing[0] in {" ", "\t"}
            and (not trailing.strip(" \t") or trailing.strip(" \t").startswith("#"))
        ):
            return None, "unexpected trailing content after single-quoted value"
        return stripped[1:closing_index].replace("''", "'"), None
    if stripped[0] == '"':
        index = 1
        escaped = False
        closing_index = None
        while index < len(stripped):
            ch = stripped[index]
            if escaped:
                escaped = False
                index += 1
                continue
            if ch == "\\":
                escaped = True
                index += 1
                continue
            if ch == '"':
                closing_index = index
                break
            index += 1
        if closing_index is None:
            return None, "unterminated double-quoted value"
        trailing = stripped[closing_index + 1 :]
        if trailing and not (
            trailing[0] in {" ", "\t"}
            and (not trailing.strip(" \t") or trailing.strip(" \t").startswith("#"))
        ):
            return None, "unexpected trailing content after double-quoted value"
        return unescape_double_quoted(stripped[1:closing_index]), None
    comment_index: int | None = None
    for index, ch in enumerate(stripped):
        if ch == "#" and (index == 0 or stripped[index - 1] in {" ", "\t"}):
            comment_index = index
            break
    value = (
        stripped[:comment_index].strip(" \t")
        if comment_index is not None
        else stripped.strip(" \t")
    )
    if not value:
        return None, "missing status value"
    return value, None


def _parse_review_yaml_key_row(content: str) -> tuple[str | None, str | None, str | None]:
    """Parse one `key: value` row inside `development_status:`."""
    if content.startswith(("'", '"')):
        quote = content[0]
        index = 1
        escaped = False
        closing_index: int | None = None
        while index < len(content):
            ch = content[index]
            if quote == '"':
                if escaped:
                    escaped = False
                    index += 1
                    continue
                if ch == "\\":
                    escaped = True
                    index += 1
                    continue
                if ch == '"':
                    closing_index = index
                    break
            else:
                if ch == "'":
                    if index + 1 < len(content) and content[index + 1] == "'":
                        index += 2
                        continue
                    closing_index = index
                    break
            index += 1
        if closing_index is None:
            return None, None, "unterminated quoted key"
        inner = content[1:closing_index]
        key = inner.replace("''", "'") if quote == "'" else unescape_double_quoted(inner)
        rest = content[closing_index + 1 :].lstrip(" ")
        if not rest.startswith(":"):
            return None, None, "missing colon after quoted key"
        after_colon = rest[1:]
        if after_colon and after_colon[0] not in {" ", "\t"}:
            return None, None, "missing whitespace after colon"
        if not _is_safe_review_story_key(key):
            return None, None, f"invalid development_status key {key!r}"
        return key, after_colon, None

    match = _REVIEW_UNQUOTED_KEY_ROW.fullmatch(content)
    if not match:
        return None, None, "malformed development_status row"
    key = match.group(1)
    if not _is_safe_review_story_key(key):
        return None, None, f"invalid development_status key {key!r}"
    return key, match.group(2) or "", None


def _parse_review_sprint_status(path: Path) -> tuple[dict[str, str], list[str], str | None]:
    """Parse `development_status` from `sprint-status.yaml` without external YAML libraries.

    Returns `(statuses, validation_errors, read_error)` so callers can distinguish
    unreadable files from malformed YAML content while failing closed on both.
    """
    try:
        text = path.read_text(encoding="utf-8")
    except (OSError, UnicodeDecodeError) as exc:
        return {}, [], f"sprint-status.yaml cannot be read: {exc}"
    if "\x00" in text:
        return {}, ["sprint-status.yaml contains NUL byte"], None

    statuses: dict[str, str] = {}
    failures: list[str] = []
    seen_mapping = False
    in_mapping = False
    mapping_indent: int | None = None

    lines = text.replace("\r\n", "\n").replace("\r", "\n").split("\n")
    for line_number, raw_line in enumerate(lines, start=1):
        stripped = raw_line.strip(" \t")
        if not stripped or stripped.startswith("#"):
            continue
        if not raw_line[0].isspace():
            header_match = _REVIEW_DEV_STATUS_HEADER.fullmatch(raw_line)
            if header_match:
                if seen_mapping:
                    failures.append(
                        f"duplicate development_status mapping in sprint-status.yaml:{line_number}"
                    )
                seen_mapping = True
                mapping_indent = None
                remainder = header_match.group(1).strip(" \t")
                if remainder and not remainder.startswith("#"):
                    failures.append(
                        "malformed development_status header in "
                        f"sprint-status.yaml:{line_number}: expected block mapping"
                    )
                    in_mapping = False
                else:
                    in_mapping = True
                continue
            marker = stripped.split("#", 1)[0].strip(" \t")
            if marker in {"---", "..."}:
                in_mapping = False
                continue
            if in_mapping and (raw_line == "-" or raw_line.startswith(("- ", "-\t"))):
                failures.append(
                    "malformed development_status in "
                    f"sprint-status.yaml:{line_number}: expected mapping, got sequence item"
                )
                in_mapping = False
                continue
            if ":" not in raw_line and not (
                not in_mapping and (raw_line == "-" or raw_line.startswith(("- ", "-\t")))
            ):
                failures.append(
                    f"malformed top-level YAML line in sprint-status.yaml:{line_number}: "
                    f"{format_report_value(stripped)}"
                )
            in_mapping = False
            continue

        if not in_mapping:
            continue

        if _contains_disallowed_yaml_control(raw_line):
            failures.append(
                f"disallowed control character in sprint-status.yaml:{line_number}"
            )
            continue

        leading_ws = raw_line[: len(raw_line) - len(raw_line.lstrip(" \t"))]
        if "\t" in leading_ws or not leading_ws:
            failures.append(
                f"tab or invalid indentation in development_status at sprint-status.yaml:{line_number}"
            )
            continue
        indent = len(leading_ws)
        if mapping_indent is None:
            mapping_indent = indent
        elif indent != mapping_indent:
            failures.append(
                "inconsistent indentation in development_status at "
                f"sprint-status.yaml:{line_number}: expected {mapping_indent} spaces, got {indent}"
            )
            continue

        key, raw_value, key_error = _parse_review_yaml_key_row(raw_line[indent:])
        if key_error or key is None or raw_value is None:
            failures.append(
                f"{key_error or 'malformed development_status row'} in "
                f"sprint-status.yaml:{line_number}: {format_report_value(stripped)}"
            )
            continue

        scalar, scalar_error = _parse_review_yaml_scalar(raw_value)
        if scalar_error or scalar is None:
            failures.append(
                f"{scalar_error or 'invalid status value'} for key {key!r} "
                f"in sprint-status.yaml:{line_number}"
            )
            continue

        normalized_status = scalar.strip().lower()
        if normalized_status == "in-review":
            normalized_status = "review"
        if key in statuses:
            failures.append(
                f"duplicate development_status key {key!r} in sprint-status.yaml:{line_number}"
            )
            continue
        if normalized_status not in SPRINT_LIFECYCLE_STATUSES:
            failures.append(
                f"unsupported lifecycle status {normalized_status!r} for key {key!r} "
                f"in sprint-status.yaml:{line_number}"
            )
            continue
        statuses[key] = normalized_status

    if not seen_mapping:
        failures.append("sprint-status.yaml is missing development_status mapping")
    return statuses, failures, None


def _run_review_artifact_validation_gate(
    root: Path,
    story_key: str,
    sprint_status: str,
    *,
    timeout_seconds: float | None,
) -> dict[str, Any]:
    """Run `<project_root>/eng/validate-story-artifacts.py` for a `done` story, failing closed."""
    story_rel = (REVIEW_ARTIFACTS_RELATIVE_DIR / f"{story_key}.md").as_posix()
    validator_rel = REVIEW_VALIDATOR_RELATIVE_PATH.as_posix()

    def _fail(output: str) -> dict[str, Any]:
        return {
            "verified": False,
            "reason": "artifact_validation_failed",
            "story": story_key,
            "sprint_status": sprint_status,
            "source": "sprint-status.yaml",
            "artifactValidationOutput": output,
        }

    try:
        artifacts_dir = resolve_under_root(root, REVIEW_ARTIFACTS_RELATIVE_DIR)
    except argparse.ArgumentTypeError as exc:
        return _fail(str(exc))
    if not artifacts_dir.is_dir():
        return _fail(f"Story artifact not found: {story_rel}")

    raw_story = root / story_rel
    try:
        resolved_story = resolve_under_root(root, raw_story)
        resolved_story.relative_to(artifacts_dir)
    except (argparse.ArgumentTypeError, ValueError):
        return _fail(f"Story artifact path escapes implementation artifacts directory: {story_rel}")
    if not resolved_story.is_file():
        return _fail(f"Story artifact not found: {story_rel}")

    raw_validator = root / REVIEW_VALIDATOR_RELATIVE_PATH
    try:
        resolved_validator = resolve_under_root(root, raw_validator)
    except argparse.ArgumentTypeError:
        return _fail(f"Story artifact validator path escapes project root: {validator_rel}")
    if not resolved_validator.is_file():
        return _fail(f"Story artifact validator not found: {validator_rel}")

    try:
        completed = run_subprocess(
            [
                sys.executable,
                str(resolved_validator),
                "--project-root",
                str(root),
                "--story",
                story_rel,
            ],
            cwd=root,
            text=True,
            timeout=timeout_seconds,
        )
    except subprocess.TimeoutExpired as exc:
        raw_out = (
            exc.stdout
            if isinstance(exc.stdout, str)
            else (exc.stdout or b"").decode("utf-8", errors="replace")
        )
        raw_err = (
            exc.stderr
            if isinstance(exc.stderr, str)
            else (exc.stderr or b"").decode("utf-8", errors="replace")
        )
        partial = "\n".join(part.strip() for part in (raw_out, raw_err) if part and part.strip())
        message = f"Story artifact validator timed out after {timeout_seconds}s"
        return _fail(f"{message}\n{partial}" if partial else message)
    except OSError as exc:
        return _fail(f"Story artifact validator could not be executed: {exc}")

    combined_output = "\n".join(
        part.strip() for part in (completed.stdout, completed.stderr) if part and part.strip()
    )
    if completed.returncode != 0:
        return _fail(
            combined_output
            or f"Story artifact validator exited with status {completed.returncode}"
        )

    return {
        "verified": True,
        "reason": "verified",
        "story": story_key,
        "sprint_status": sprint_status,
        "source": "sprint-status.yaml",
        "artifactValidationOutput": combined_output,
    }


def review_completion(
    project_root: str | Path,
    story_key: str,
    *,
    timeout_seconds: float | None = REVIEW_DEFAULT_TIMEOUT_SECONDS,
) -> dict[str, Any]:
    """Verify whether a story review is complete and passes mechanical artifact validation.

    Fails closed on invalid inputs, missing/unreadable/malformed `sprint-status.yaml`,
    non-`done` story status, missing story/validator artifacts, and non-zero validator
    exits or execution failures.
    """
    if timeout_seconds is not None and (
        isinstance(timeout_seconds, bool)
        or not isinstance(timeout_seconds, (int, float))
        or not math.isfinite(timeout_seconds)
        or timeout_seconds <= 0
    ):
        raise ValueError("timeout_seconds must be a finite positive number")

    if not _is_safe_review_story_key(story_key):
        return {
            "verified": False,
            "reason": "invalid_story_key",
            "story": story_key if isinstance(story_key, str) else "",
            "detail": (
                "story_key must be a non-empty safe identifier without path separators, "
                "'..' sequences, whitespace, or control characters"
            ),
        }

    if not isinstance(project_root, (str, Path)) or not str(project_root).strip():
        return {
            "verified": False,
            "reason": "invalid_project_root",
            "story": story_key,
            "detail": "project_root must be an existing directory",
        }
    root = Path(project_root).resolve()
    if not root.is_dir():
        return {
            "verified": False,
            "reason": "invalid_project_root",
            "story": story_key,
            "detail": f"project_root does not exist or is not a directory: {project_root}",
        }

    raw_sprint_path = root / REVIEW_SPRINT_STATUS_RELATIVE_PATH
    try:
        resolved_sprint_path = resolve_under_root(root, REVIEW_SPRINT_STATUS_RELATIVE_PATH)
    except argparse.ArgumentTypeError as exc:
        return {
            "verified": False,
            "reason": "sprint_status_unreadable",
            "story": story_key,
            "source": "sprint-status.yaml",
            "detail": str(exc),
        }

    if not resolved_sprint_path.exists():
        if raw_sprint_path.is_symlink():
            return {
                "verified": False,
                "reason": "sprint_status_unreadable",
                "story": story_key,
                "source": "sprint-status.yaml",
                "detail": "sprint-status.yaml is a broken symlink",
            }
        return {
            "verified": False,
            "reason": "sprint_status_missing",
            "story": story_key,
            "source": "sprint-status.yaml",
            "detail": f"sprint status file not found: {REVIEW_SPRINT_STATUS_RELATIVE_PATH.as_posix()}",
        }

    if not resolved_sprint_path.is_file():
        return {
            "verified": False,
            "reason": "sprint_status_unreadable",
            "story": story_key,
            "source": "sprint-status.yaml",
            "detail": f"sprint status path is not a regular file: {REVIEW_SPRINT_STATUS_RELATIVE_PATH.as_posix()}",
        }

    statuses, parse_errors, read_error = _parse_review_sprint_status(resolved_sprint_path)
    if read_error is not None:
        return {
            "verified": False,
            "reason": "sprint_status_unreadable",
            "story": story_key,
            "source": "sprint-status.yaml",
            "detail": read_error,
        }
    if parse_errors:
        return {
            "verified": False,
            "reason": "sprint_status_invalid",
            "story": story_key,
            "source": "sprint-status.yaml",
            "errors": parse_errors,
            "detail": "; ".join(parse_errors),
        }

    sprint_status = statuses.get(story_key, "")
    if not sprint_status:
        return {
            "verified": False,
            "reason": "workflow_not_complete",
            "story": story_key,
            "sprint_status": "",
            "source": "sprint-status.yaml",
            "detail": f"story key {story_key!r} is absent from development_status",
        }
    if sprint_status not in REVIEW_DONE_STATUSES:
        return {
            "verified": False,
            "reason": "workflow_not_complete",
            "story": story_key,
            "sprint_status": sprint_status,
            "source": "sprint-status.yaml",
        }

    return _run_review_artifact_validation_gate(
        root,
        story_key,
        sprint_status,
        timeout_seconds=timeout_seconds,
    )


if __name__ == "__main__":
    sys.exit(main())
