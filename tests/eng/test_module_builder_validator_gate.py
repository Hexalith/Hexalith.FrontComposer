#!/usr/bin/env python3
"""Blocking Gate 2b governance tests for the shipped module-builder validator (DW-1845).

Uses a deterministic, zero-dependency, pure-stdlib structural YAML parser so
assertions remain invariant to legal YAML reformatting (flow-style triggers,
reordered top-level keys, quoting, comments, and indentation) while failing
closed on missing/bypassed gates or mirror drift between `.agents/` and
`.agent/`.
"""

from __future__ import annotations

import re
import tempfile
import unittest
from dataclasses import dataclass
from pathlib import Path
from typing import Any


ROOT = Path(__file__).resolve().parents[2]
QUALITY_WORKFLOW = ROOT / ".github" / "workflows" / "quality.yml"

STEP_NAME = "Gate 2b: Module-builder validator tests"
BLOCKING_JOB_ID = "build-and-test"

AGENTS_VALIDATOR = ".agents/skills/bmad-module-builder/scripts/validate-module.py"
AGENT_VALIDATOR = ".agent/skills/bmad-module-builder/scripts/validate-module.py"
AGENTS_TESTS = ".agents/skills/bmad-module-builder/scripts/tests/test-validate-module.py"
AGENT_TESTS = ".agent/skills/bmad-module-builder/scripts/tests/test-validate-module.py"
GATE_TEST_MODULE = "tests/eng/test_module_builder_validator_gate.py"

EXPECTED_COMMANDS = [
    "set -euo pipefail",
    f"diff -u {AGENTS_VALIDATOR} {AGENT_VALIDATOR}",
    f"diff -u {AGENTS_TESTS} {AGENT_TESTS}",
    f"python3 {AGENTS_TESTS}",
    f"python3 {AGENT_TESTS}",
    f"python3 -m unittest {GATE_TEST_MODULE}",
]

_BLOCK_SCALAR_HEADER_RE = re.compile(r"^([>|])([+-]?)([1-9]?)([+-]?)$")


@dataclass(frozen=True)
class YamlScalar:
    """Scalar value preserving whether it was written as an unquoted plain scalar."""

    value: str
    is_plain: bool


class YamlParseError(ValueError):
    """Raised when a workflow YAML document is malformed or ambiguous."""


def _strip_inline_comment(text: str) -> str:
    """Remove a trailing `# ...` comment outside single/double quotes."""
    in_single = False
    in_double = False
    escaped = False
    for index, ch in enumerate(text):
        if in_single:
            if ch == "'":
                in_single = False
        elif in_double:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == '"':
                in_double = False
        else:
            if ch == "'":
                in_single = True
            elif ch == '"':
                in_double = True
            elif ch == "#" and (index == 0 or text[index - 1] in (" ", "\t")):
                return text[:index].rstrip()
    return text.rstrip()


def _split_mapping_line(content: str) -> tuple[str, str] | None:
    """Split `key: value` outside quotes/flow collections, or return None."""
    in_single = False
    in_double = False
    escaped = False
    flow_depth = 0
    length = len(content)
    index = 0
    while index < length:
        ch = content[index]
        if in_single:
            if ch == "'":
                if index + 1 < length and content[index + 1] == "'":
                    index += 2
                    continue
                in_single = False
        elif in_double:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == '"':
                in_double = False
        else:
            if ch == "'" and (index == 0 or content[index - 1] in (" ", "\t", "{", "[", ",", ":")):
                in_single = True
            elif ch == '"' and (index == 0 or content[index - 1] in (" ", "\t", "{", "[", ",", ":")):
                in_double = True
            elif ch in ("{", "["):
                flow_depth += 1
            elif ch in ("}", "]"):
                flow_depth = max(0, flow_depth - 1)
            elif ch == "#" and (index == 0 or content[index - 1] in (" ", "\t")):
                return None
            elif ch == ":" and flow_depth == 0:
                if index + 1 == length or content[index + 1] in (" ", "\t"):
                    raw_key = content[:index].strip()
                    raw_val = content[index + 1 :].lstrip(" \t")
                    if not raw_key:
                        raise YamlParseError(f"Empty mapping key in line: {content!r}")
                    return _parse_scalar_token(raw_key).value, raw_val
        index += 1
    return None


def _parse_scalar_token(raw: str) -> YamlScalar:
    """Parse a single-line scalar token (quoted or plain)."""
    stripped = _strip_inline_comment(raw).strip()
    if not stripped:
        return YamlScalar("", True)
    if stripped[0] == "'":
        if len(stripped) < 2 or not stripped.endswith("'"):
            raise YamlParseError(f"Unterminated single-quoted scalar: {raw!r}")
        return YamlScalar(stripped[1:-1].replace("''", "'"), False)
    if stripped[0] == '"':
        if len(stripped) < 2 or not stripped.endswith('"'):
            raise YamlParseError(f"Unterminated double-quoted scalar: {raw!r}")
        inner = stripped[1:-1]
        out: list[str] = []
        idx = 0
        while idx < len(inner):
            ch = inner[idx]
            if ch == "\\" and idx + 1 < len(inner):
                nxt = inner[idx + 1]
                escapes = {"n": "\n", "r": "\r", "t": "\t", '"': '"', "\\": "\\", "/": "/"}
                out.append(escapes.get(nxt, nxt))
                idx += 2
            else:
                out.append(ch)
                idx += 1
        return YamlScalar("".join(out), False)
    return YamlScalar(stripped, True)


class _FlowParser:
    """Recursive-descent parser for YAML flow mappings `{...}` and sequences `[...]`."""

    def __init__(self, text: str) -> None:
        self.text = text
        self.pos = 0
        self.length = len(text)

    def _skip_ws_and_comments(self) -> None:
        while self.pos < self.length:
            ch = self.text[self.pos]
            if ch in (" ", "\t", "\n", "\r"):
                self.pos += 1
            elif ch == "#":
                while self.pos < self.length and self.text[self.pos] != "\n":
                    self.pos += 1
            else:
                break

    def parse(self) -> Any:
        self._skip_ws_and_comments()
        value = self._parse_value()
        self._skip_ws_and_comments()
        if self.pos != self.length:
            raise YamlParseError(f"Unexpected trailing flow content: {self.text[self.pos:]!r}")
        return value

    def _parse_value(self) -> Any:
        self._skip_ws_and_comments()
        if self.pos >= self.length:
            return None
        ch = self.text[self.pos]
        if ch == "[":
            return self._parse_sequence()
        if ch == "{":
            return self._parse_mapping()
        if ch == "'":
            return self._parse_single_quoted()
        if ch == '"':
            return self._parse_double_quoted()
        return self._parse_plain_flow_scalar()

    def _parse_sequence(self) -> list[Any]:
        self.pos += 1  # '['
        items: list[Any] = []
        self._skip_ws_and_comments()
        while self.pos < self.length and self.text[self.pos] != "]":
            items.append(self._parse_value())
            self._skip_ws_and_comments()
            if self.pos < self.length and self.text[self.pos] == ",":
                self.pos += 1
                self._skip_ws_and_comments()
                continue
            break
        if self.pos >= self.length or self.text[self.pos] != "]":
            raise YamlParseError(f"Unterminated flow sequence: {self.text!r}")
        self.pos += 1  # ']'
        return items

    def _parse_mapping(self) -> dict[str, Any]:
        self.pos += 1  # '{'
        mapping: dict[str, Any] = {}
        self._skip_ws_and_comments()
        while self.pos < self.length and self.text[self.pos] != "}":
            key_node = self._parse_flow_key()
            key = key_node.value
            if key in mapping:
                raise YamlParseError(f"Duplicate flow mapping key: {key!r}")
            self._skip_ws_and_comments()
            if self.pos < self.length and self.text[self.pos] == ":":
                self.pos += 1
                self._skip_ws_and_comments()
                if self.pos < self.length and self.text[self.pos] in (",", "}"):
                    val: Any = None
                else:
                    val = self._parse_value()
            else:
                val = None
            mapping[key] = val
            self._skip_ws_and_comments()
            if self.pos < self.length and self.text[self.pos] == ",":
                self.pos += 1
                self._skip_ws_and_comments()
                continue
            break
        if self.pos >= self.length or self.text[self.pos] != "}":
            raise YamlParseError(f"Unterminated flow mapping: {self.text!r}")
        self.pos += 1  # '}'
        return mapping

    def _parse_flow_key(self) -> YamlScalar:
        self._skip_ws_and_comments()
        if self.pos >= self.length:
            raise YamlParseError("Expected flow mapping key")
        if self.text[self.pos] == "'":
            return self._parse_single_quoted()
        if self.text[self.pos] == '"':
            return self._parse_double_quoted()
        start = self.pos
        while self.pos < self.length and self.text[self.pos] not in (":", ",", "}", "]", "\n"):
            self.pos += 1
        key_text = self.text[start : self.pos].strip()
        if not key_text:
            raise YamlParseError(f"Empty flow mapping key near: {self.text[start:]!r}")
        return YamlScalar(key_text, True)

    def _parse_single_quoted(self) -> YamlScalar:
        self.pos += 1  # "'"
        chars: list[str] = []
        while self.pos < self.length:
            ch = self.text[self.pos]
            if ch == "'":
                if self.pos + 1 < self.length and self.text[self.pos + 1] == "'":
                    chars.append("'")
                    self.pos += 2
                    continue
                self.pos += 1
                return YamlScalar("".join(chars), False)
            chars.append(ch)
            self.pos += 1
        raise YamlParseError("Unterminated single-quoted flow scalar")

    def _parse_double_quoted(self) -> YamlScalar:
        self.pos += 1  # '"'
        chars: list[str] = []
        escapes = {"n": "\n", "r": "\r", "t": "\t", '"': '"', "\\": "\\", "/": "/"}
        while self.pos < self.length:
            ch = self.text[self.pos]
            if ch == "\\" and self.pos + 1 < self.length:
                nxt = self.text[self.pos + 1]
                chars.append(escapes.get(nxt, nxt))
                self.pos += 2
                continue
            if ch == '"':
                self.pos += 1
                return YamlScalar("".join(chars), False)
            chars.append(ch)
            self.pos += 1
        raise YamlParseError("Unterminated double-quoted flow scalar")

    def _parse_plain_flow_scalar(self) -> YamlScalar:
        start = self.pos
        expr_depth = 0
        while self.pos < self.length:
            if self.text.startswith("${{", self.pos):
                expr_depth += 1
                self.pos += 3
                continue
            if expr_depth > 0 and self.text.startswith("}}", self.pos):
                expr_depth -= 1
                self.pos += 2
                continue
            ch = self.text[self.pos]
            if expr_depth == 0 and ch in (",", "]", "}"):
                break
            if expr_depth == 0 and ch == "#" and self.pos > start and self.text[self.pos - 1] in (" ", "\t"):
                break
            self.pos += 1
        raw = self.text[start : self.pos].strip()
        if raw in ("null", "~"):
            return YamlScalar("", True)
        return YamlScalar(raw, True)


class _BlockYamlParser:
    """Minimal structural YAML 1.2 block/flow parser for GitHub Actions workflows."""

    def __init__(self, text: str) -> None:
        normalized = text.lstrip("\ufeff").replace("\r\n", "\n").replace("\r", "\n")
        self.lines = normalized.split("\n")
        self.index = 0
        self.total = len(self.lines)

    def _skip_ignorable(self) -> None:
        while self.index < self.total:
            raw = self.lines[self.index]
            stripped = raw.strip()
            if not stripped or stripped.startswith("#") or stripped in ("---", "..."):
                self.index += 1
                continue
            break

    def _peek_indent(self) -> int:
        line = self.lines[self.index]
        return len(line) - len(line.lstrip(" "))

    def parse(self) -> dict[str, Any]:
        self._skip_ignorable()
        if self.index >= self.total:
            raise YamlParseError("Workflow YAML document is empty.")
        root = self._parse_node(self._peek_indent())
        if not isinstance(root, dict):
            raise YamlParseError(f"Expected workflow root mapping, got {type(root).__name__}.")
        return root

    def _parse_node(self, indent: int) -> Any:
        self._skip_ignorable()
        if self.index >= self.total:
            return None
        current_indent = self._peek_indent()
        if current_indent < indent:
            return None
        content = self.lines[self.index][current_indent:]
        if content == "-" or content.startswith("- "):
            return self._parse_sequence(current_indent)
        if content.startswith(("{", "[")):
            return self._parse_multiline_flow(content)
        if _split_mapping_line(content) is not None:
            return self._parse_mapping(current_indent)
        self.index += 1
        return _parse_scalar_token(content)

    def _parse_multiline_flow(self, initial: str) -> Any:
        chunks = [initial]
        self.index += 1
        while True:
            joined = "\n".join(chunks)
            if _flow_is_balanced(joined):
                return _FlowParser(joined).parse()
            if self.index >= self.total:
                raise YamlParseError(f"Unterminated flow collection: {joined!r}")
            chunks.append(self.lines[self.index])
            self.index += 1

    def _parse_mapping(self, indent: int) -> dict[str, Any]:
        result: dict[str, Any] = {}
        while True:
            self._skip_ignorable()
            if self.index >= self.total:
                break
            current_indent = self._peek_indent()
            if current_indent < indent:
                break
            if current_indent > indent:
                raise YamlParseError(
                    f"Unexpected indentation {current_indent} (expected {indent}) at line {self.index + 1}: "
                    f"{self.lines[self.index]!r}"
                )
            content = self.lines[self.index][current_indent:]
            if content == "-" or content.startswith("- "):
                break
            parsed = _split_mapping_line(content)
            if parsed is None:
                raise YamlParseError(
                    f"Expected mapping entry at line {self.index + 1}: {self.lines[self.index]!r}"
                )
            key, raw_value = parsed
            if key in result:
                raise YamlParseError(f"Duplicate mapping key {key!r} at line {self.index + 1}.")
            result[key] = self._parse_mapping_value(raw_value, current_indent)
        return result

    def _parse_mapping_value(self, raw_value: str, parent_indent: int) -> Any:
        val_stripped = _strip_inline_comment(raw_value).strip()
        if not val_stripped:
            self.index += 1
            self._skip_ignorable()
            if self.index >= self.total:
                return None
            next_indent = self._peek_indent()
            next_content = self.lines[self.index][next_indent:]
            # YAML allows block sequences indented at the same column as the parent key.
            if next_indent == parent_indent and (next_content == "-" or next_content.startswith("- ")):
                return self._parse_sequence(next_indent)
            if next_indent > parent_indent:
                return self._parse_node(next_indent)
            return None

        block_match = _BLOCK_SCALAR_HEADER_RE.match(val_stripped)
        if block_match:
            style = block_match.group(1)
            chomp = block_match.group(2) or block_match.group(4) or ""
            explicit_indent_str = block_match.group(3)
            explicit_indent = int(explicit_indent_str) if explicit_indent_str else None
            self.index += 1
            return self._parse_block_scalar(style, chomp, parent_indent, explicit_indent)

        if val_stripped.startswith(("{", "[")):
            return self._parse_multiline_flow(raw_value)

        # Single-line or wrapped plain/quoted scalar.
        self.index += 1
        scalar = _parse_scalar_token(raw_value)
        if not scalar.is_plain:
            return scalar
        # Consume indented plain-scalar continuation lines.
        parts = [scalar.value]
        while self.index < self.total:
            raw_next = self.lines[self.index]
            if not raw_next.strip():
                break
            next_indent = len(raw_next) - len(raw_next.lstrip(" "))
            next_content = raw_next[next_indent:]
            if next_content.startswith("#"):
                self.index += 1
                continue
            if next_indent <= parent_indent:
                break
            if next_content == "-" or next_content.startswith("- ") or _split_mapping_line(next_content) is not None:
                break
            parts.append(_strip_inline_comment(next_content).strip())
            self.index += 1
        return YamlScalar(" ".join(parts), True)

    def _parse_block_scalar(
        self,
        style: str,
        chomp: str,
        parent_indent: int,
        explicit_indent: int | None,
    ) -> YamlScalar:
        content_indent = (parent_indent + explicit_indent) if explicit_indent is not None else None
        raw_lines: list[str] = []
        while self.index < self.total:
            line = self.lines[self.index]
            if not line.strip():
                raw_lines.append("")
                self.index += 1
                continue
            line_indent = len(line) - len(line.lstrip(" "))
            if content_indent is None:
                if line_indent <= parent_indent:
                    break
                content_indent = line_indent
            if line_indent < content_indent:
                break
            raw_lines.append(line[content_indent:])
            self.index += 1

        if style == ">":
            folded_paragraphs: list[str] = []
            current: list[str] = []
            for entry in raw_lines:
                if entry == "":
                    if current:
                        folded_paragraphs.append(" ".join(current))
                        current = []
                    folded_paragraphs.append("")
                else:
                    current.append(entry)
            if current:
                folded_paragraphs.append(" ".join(current))
            text = "\n".join(folded_paragraphs)
        else:
            text = "\n".join(raw_lines)

        if chomp == "-":
            text = text.rstrip("\n")
        elif chomp == "+":
            text = text + "\n"
        else:
            text = text.rstrip("\n") + ("\n" if text.strip() else "")
        return YamlScalar(text, False)

    def _parse_sequence(self, indent: int) -> list[Any]:
        items: list[Any] = []
        while True:
            self._skip_ignorable()
            if self.index >= self.total:
                break
            current_indent = self._peek_indent()
            if current_indent < indent:
                break
            if current_indent > indent:
                raise YamlParseError(
                    f"Unexpected sequence indentation {current_indent} (expected {indent}) at line {self.index + 1}."
                )
            content = self.lines[self.index][current_indent:]
            if not (content == "-" or content.startswith("- ")):
                break
            rest = content[1:]
            if not rest.strip():
                self.index += 1
                self._skip_ignorable()
                if self.index < self.total and self._peek_indent() > current_indent:
                    items.append(self._parse_node(self._peek_indent()))
                else:
                    items.append(None)
                continue

            leading_spaces = len(rest) - len(rest.lstrip(" "))
            item_indent = current_indent + 1 + leading_spaces
            item_content = rest.lstrip(" ")
            parsed_pair = _split_mapping_line(item_content)
            if parsed_pair is not None:
                key, raw_value = parsed_pair
                mapping: dict[str, Any] = {key: self._parse_mapping_value(raw_value, item_indent)}
                # Parse additional sibling keys aligned at `item_indent`.
                while True:
                    self._skip_ignorable()
                    if self.index >= self.total:
                        break
                    sib_indent = self._peek_indent()
                    if sib_indent < item_indent:
                        break
                    if sib_indent > item_indent:
                        raise YamlParseError(
                            f"Unexpected indentation {sib_indent} inside sequence mapping at line {self.index + 1}."
                        )
                    sib_content = self.lines[self.index][sib_indent:]
                    if sib_content == "-" or sib_content.startswith("- "):
                        break
                    sib_pair = _split_mapping_line(sib_content)
                    if sib_pair is None:
                        raise YamlParseError(
                            f"Expected mapping entry at line {self.index + 1}: {self.lines[self.index]!r}"
                        )
                    sib_key, sib_raw_val = sib_pair
                    if sib_key in mapping:
                        raise YamlParseError(f"Duplicate mapping key {sib_key!r} at line {self.index + 1}.")
                    mapping[sib_key] = self._parse_mapping_value(sib_raw_val, sib_indent)
                items.append(mapping)
            elif item_content.startswith(("{", "[")):
                items.append(self._parse_multiline_flow(item_content))
            else:
                self.index += 1
                items.append(_parse_scalar_token(item_content))
        return items


def _flow_is_balanced(text: str) -> bool:
    depth = 0
    in_single = False
    in_double = False
    escaped = False
    idx = 0
    length = len(text)
    while idx < length:
        ch = text[idx]
        if in_single:
            if ch == "'":
                if idx + 1 < length and text[idx + 1] == "'":
                    idx += 2
                    continue
                in_single = False
        elif in_double:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == '"':
                in_double = False
        else:
            if ch == "'":
                in_single = True
            elif ch == '"':
                in_double = True
            elif ch == "#" and (idx == 0 or text[idx - 1] in (" ", "\t", "\n")):
                while idx < length and text[idx] != "\n":
                    idx += 1
                continue
            elif ch in ("{", "["):
                depth += 1
            elif ch in ("}", "]"):
                depth -= 1
                if depth < 0:
                    raise YamlParseError(f"Unbalanced flow closing bracket in: {text!r}")
        idx += 1
    return depth == 0 and not in_single and not in_double


def parse_workflow_yaml(text: str) -> dict[str, Any]:
    """Parse a GitHub Actions workflow YAML string into a structured dict."""
    return _BlockYamlParser(text).parse()


def _scalar_text(node: Any) -> str | None:
    if isinstance(node, YamlScalar):
        return node.value
    return None


def _may_continue_on_error(mapping: dict[str, Any]) -> bool:
    """Fail-closed check: only an absent directive or explicit plain `false` is non-continuing."""
    if "continue-on-error" not in mapping:
        return False
    directive = mapping["continue-on-error"]
    return not (
        isinstance(directive, YamlScalar)
        and directive.is_plain
        and directive.value.lower() == "false"
    )


def _contains_mapping_key_recursive(node: Any, key: str) -> bool:
    if isinstance(node, dict):
        if key in node:
            return True
        return any(_contains_mapping_key_recursive(v, key) for v in node.values())
    if isinstance(node, list):
        return any(_contains_mapping_key_recursive(item, key) for item in node)
    return False


def _trigger_covers_branch(on_node: Any, trigger: str, branch: str) -> bool:
    if isinstance(on_node, YamlScalar):
        return on_node.value == trigger
    if isinstance(on_node, list):
        return any(_scalar_text(item) == trigger for item in on_node)
    if not isinstance(on_node, dict) or trigger not in on_node:
        return False

    config = on_node[trigger]
    if config is None:
        return True
    if not isinstance(config, dict):
        return False

    if "branches-ignore" in config:
        ignored = config["branches-ignore"]
        if not isinstance(ignored, list):
            return False
        ignored_values = [_scalar_text(item) for item in ignored]
        if any(value in (branch, "*", "**") for value in ignored_values):
            return False

    if "branches" in config:
        branches = config["branches"]
        if not isinstance(branches, list):
            return False
        branch_values = [_scalar_text(item) for item in branches]
        return branch in branch_values and f"!{branch}" not in branch_values

    if "tags" in config or "tags-ignore" in config:
        return False

    return True


def validate_module_builder_gate(workflow_text: str) -> None:
    """Assert that a workflow YAML defines the blocking Gate 2b module-builder validator step."""
    doc = parse_workflow_yaml(workflow_text)
    if "on" not in doc:
        raise AssertionError("quality.yml must declare top-level 'on' triggers.")
    on_node = doc["on"]

    for trigger in ("pull_request", "push"):
        if not _trigger_covers_branch(on_node, trigger, "main"):
            raise AssertionError(
                f"quality.yml must trigger on '{trigger}' covering branch 'main'."
            )
    for forbidden_filter in ("paths", "paths-ignore"):
        if _contains_mapping_key_recursive(on_node, forbidden_filter):
            raise AssertionError(
                f"quality.yml must not declare '{forbidden_filter}' filters that can bypass Gate 2b."
            )

    jobs = doc.get("jobs")
    if not isinstance(jobs, dict) or BLOCKING_JOB_ID not in jobs:
        raise AssertionError(f"quality.yml must define blocking job '{BLOCKING_JOB_ID}'.")

    blocking_job = jobs[BLOCKING_JOB_ID]
    if not isinstance(blocking_job, dict):
        raise AssertionError(f"Job '{BLOCKING_JOB_ID}' must be a YAML mapping.")
    if _may_continue_on_error(blocking_job):
        raise AssertionError(f"Job '{BLOCKING_JOB_ID}' must not continue on error.")
    if "if" in blocking_job:
        raise AssertionError(f"Job '{BLOCKING_JOB_ID}' must run unconditionally (no 'if:').")

    all_matching_steps: list[tuple[str, dict[str, Any]]] = []
    for job_id, job in jobs.items():
        if not isinstance(job, dict):
            continue
        steps = job.get("steps")
        if not isinstance(steps, list):
            continue
        for step in steps:
            if isinstance(step, dict) and _scalar_text(step.get("name")) == STEP_NAME:
                all_matching_steps.append((job_id, step))

    if len(all_matching_steps) != 1:
        raise AssertionError(
            f"Expected exactly 1 '{STEP_NAME}' step across quality.yml, found {len(all_matching_steps)}."
        )

    matched_job_id, step = all_matching_steps[0]
    if matched_job_id != BLOCKING_JOB_ID:
        raise AssertionError(
            f"'{STEP_NAME}' must live in '{BLOCKING_JOB_ID}', found in '{matched_job_id}'."
        )
    if _may_continue_on_error(step):
        raise AssertionError(f"Step '{STEP_NAME}' must not continue on error.")
    if "if" in step:
        raise AssertionError(f"Step '{STEP_NAME}' must run unconditionally (no 'if:').")

    shell = _scalar_text(step.get("shell"))
    if shell != "bash":
        raise AssertionError(f"Step '{STEP_NAME}' must pin 'shell: bash', got {shell!r}.")

    run_script = _scalar_text(step.get("run"))
    if not run_script:
        raise AssertionError(f"Step '{STEP_NAME}' must define a non-empty scalar 'run' command.")

    commands = [line.strip() for line in run_script.splitlines() if line.strip()]
    if commands != EXPECTED_COMMANDS:
        raise AssertionError(
            f"Step '{STEP_NAME}' command list mismatch.\nExpected: {EXPECTED_COMMANDS}\nActual:   {commands}"
        )


def validate_shipped_validator_files(repo_root: Path) -> None:
    """Assert that both tracked `.agents/` and `.agent/` copies exist and are byte-identical."""
    pairs = (
        (repo_root / AGENTS_VALIDATOR, repo_root / AGENT_VALIDATOR),
        (repo_root / AGENTS_TESTS, repo_root / AGENT_TESTS),
    )
    for primary, mirror in pairs:
        if not primary.is_file():
            raise AssertionError(f"Required shipped validator file is missing: {primary}")
        if not mirror.is_file():
            raise AssertionError(f"Required mirrored validator file is missing: {mirror}")
        if primary.read_bytes() != mirror.read_bytes():
            raise AssertionError(f"Mirror drift detected between {primary} and {mirror}.")


class ModuleBuilderValidatorGateTests(unittest.TestCase):
    """Verify DW-1845 blocking Gate 2b wiring and fail-closed structural YAML checks."""

    def test_live_quality_workflow_pins_blocking_module_builder_validator_gate(self) -> None:
        workflow_text = QUALITY_WORKFLOW.read_text(encoding="utf-8")
        validate_module_builder_gate(workflow_text)

    def test_shipped_and_mirrored_validator_files_exist_and_match_bytes(self) -> None:
        validate_shipped_validator_files(ROOT)

    def test_flow_style_and_reordered_top_level_keys_are_accepted(self) -> None:
        reformatted = (
            "jobs:\n"
            "  build-and-test:\n"
            "    runs-on: ubuntu-latest\n"
            "    continue-on-error: false\n"
            "    steps:\n"
            f"      - name: '{STEP_NAME}'\n"
            "        shell: bash\n"
            "        run: |\n"
            + "".join(f"          {cmd}\n" for cmd in EXPECTED_COMMANDS)
            + "name: Quality\n"
            "on: { pull_request: { branches: [main] }, push: { branches: [main] } }\n"
        )
        validate_module_builder_gate(reformatted)

    def test_negative_controls_fail_closed(self) -> None:
        valid_workflow = (
            "name: Quality\n"
            "on:\n"
            "  push:\n"
            "    branches: [main]\n"
            "  pull_request:\n"
            "    branches: [main]\n"
            "jobs:\n"
            "  build-and-test:\n"
            "    runs-on: ubuntu-latest\n"
            "    steps:\n"
            f"      - name: '{STEP_NAME}'\n"
            "        shell: bash\n"
            "        run: |\n"
            + "".join(f"          {cmd}\n" for cmd in EXPECTED_COMMANDS)
        )
        validate_module_builder_gate(valid_workflow)

        cases = [
            (
                "missing_pull_request",
                valid_workflow.replace("  pull_request:\n    branches: [main]\n", ""),
                "pull_request",
            ),
            (
                "flow_paths_filter",
                valid_workflow.replace("    branches: [main]\n  pull_request:", "    branches: [main]\n    paths: ['src/**']\n  pull_request:"),
                "paths",
            ),
            (
                "job_continue_on_error_true",
                valid_workflow.replace("    runs-on: ubuntu-latest\n", "    runs-on: ubuntu-latest\n    continue-on-error: true\n"),
                "continue on error",
            ),
            (
                "step_continue_on_error_quoted_false",
                valid_workflow.replace("        shell: bash\n", "        continue-on-error: 'false'\n        shell: bash\n"),
                "continue on error",
            ),
            (
                "step_conditional_if",
                valid_workflow.replace("        shell: bash\n", "        if: always()\n        shell: bash\n"),
                "unconditionally",
            ),
            (
                "swallowed_exit_code",
                valid_workflow.replace(f"python3 {AGENTS_TESTS}", f"python3 {AGENTS_TESTS} || true"),
                "command list mismatch",
            ),
            (
                "missing_mirror_diff",
                valid_workflow.replace(f"          diff -u {AGENTS_TESTS} {AGENT_TESTS}\n", ""),
                "command list mismatch",
            ),
            (
                "negated_main_branch",
                valid_workflow.replace("branches: [main]", "branches: [main, '!main']", 1),
                "push",
            ),
            (
                "wrong_shell",
                valid_workflow.replace("shell: bash", "shell: pwsh"),
                "shell: bash",
            ),
            (
                "duplicate_step_in_other_job",
                valid_workflow
                + "  advisory:\n"
                + "    runs-on: ubuntu-latest\n"
                + "    steps:\n"
                + f"      - name: '{STEP_NAME}'\n"
                + "        run: echo fake\n",
                "Expected exactly 1",
            ),
        ]
        for label, mutated, expected_fragment in cases:
            with self.subTest(case=label):
                with self.assertRaisesRegex(AssertionError, expected_fragment):
                    validate_module_builder_gate(mutated)

    def test_shipped_validator_files_negative_controls_fail_closed(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            repo = Path(tmp)
            for rel in (AGENTS_VALIDATOR, AGENT_VALIDATOR, AGENTS_TESTS, AGENT_TESTS):
                target = repo / rel
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_text("# identical\n", encoding="utf-8")
            validate_shipped_validator_files(repo)

            # Mirror drift must fail closed.
            (repo / AGENT_VALIDATOR).write_text("# drifted\n", encoding="utf-8")
            with self.assertRaisesRegex(AssertionError, "Mirror drift"):
                validate_shipped_validator_files(repo)

            # Missing file must fail closed.
            (repo / AGENT_VALIDATOR).unlink()
            with self.assertRaisesRegex(AssertionError, "missing"):
                validate_shipped_validator_files(repo)


if __name__ == "__main__":
    unittest.main()
