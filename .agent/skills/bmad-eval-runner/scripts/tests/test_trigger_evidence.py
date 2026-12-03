"""Trigger scores require complete execution evidence for every repeat."""

import json
import os
import subprocess
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import run_triggers  # noqa: E402


RESULT = b'{"type":"result","subtype":"success","is_error":false}\n'
ANSWER = b'{"type":"assistant","message":{"content":[{"type":"text","text":"Done"}]}}\n'
SUCCESS = ANSWER + RESULT


def setup_trigger(tmp_path, *, queries=None, config=None, repeats=1, with_adapter=True,
                  skill_name="sample"):
    source = tmp_path / "source"
    source.mkdir()
    (source / "SKILL.md").write_text(
        f"---\nname: {skill_name}\ndescription: A sample skill\n---\n", encoding="utf-8")
    manifest = tmp_path / "queries.json"
    manifest.write_text(json.dumps(
        [{"query": "unrelated query", "should_trigger": False}] if queries is None
        else queries), encoding="utf-8")
    output = tmp_path / "out"
    argv = ["--skill-path", str(source), "--queries", str(manifest),
            "--output-dir", str(output), "--runs-per-query", str(repeats), "--quiet"]
    if with_adapter:
        adapter = tmp_path / "adapter.json"
        adapter.write_text(json.dumps(
            {"invocation": ["stub-adapter", "{query}"]} if config is None else config),
            encoding="utf-8")
        argv.extend(("--adapter", str(adapter)))
    return argv, output


def read_result(output, capsys):
    result_file, = output.glob("*/triggers-result.json")
    report = json.loads(result_file.read_text(encoding="utf-8"))
    assert json.loads(capsys.readouterr().out) == report
    return report


@pytest.mark.parametrize("file_mode", [False, True])
def test_complete_real_stdout_and_file_runs_score_loads_and_absent_loads(
        tmp_path, capsys, file_mode):
    program = """
import json
import sys
from pathlib import Path

events = []
skill, = Path(".claude/skills").glob("*/SKILL.md")
assert sys.argv[3] == str(Path.cwd())
literal = " ".join("{" + token + "}" for token in ("prompt", "query", "cwd"))
if sys.argv[1] == "load " + literal:
    content = [{"type": "tool_use", "name": "Skill",
                "input": {"skill": skill.parent.name, "note": "\\u2028"}}]
elif sys.argv[1] == "unrelated query":
    content = [{"type": "tool_use", "name": "Skill",
                "input": {"skill": "different-" + skill.parent.name,
                          "args": skill.parent.name}}]
else:
    content = [{"type": "text", "text": "No load needed."}]
events.append({"type": "assistant", "message": {"content": content}})
events.append({"type": "result", "subtype": "success", "is_error": False})
text = "".join(json.dumps(evt, ensure_ascii=False) + "\\n" for evt in events)
if sys.argv[2] == "file":
    path = Path("nested/events.jsonl")
    path.parent.mkdir()
    path.write_text(text, encoding="utf-8")
else:
    sys.stdout.buffer.write(text.encode("utf-8"))
"""
    config = {"invocation": [sys.executable, "-c", program, "{prompt}",
                             "file" if file_mode else "stdout", "{cwd}"]}
    if file_mode:
        config["transcript"] = {"format": "file", "path": "nested/events.jsonl"}
    argv, output = setup_trigger(tmp_path, config=config, skill_name="échantillon", queries=[
        {"query": "load {prompt} {query} {cwd}"},
        {"query": "unrelated query", "should_trigger": False},
        {"query": "example mismatch without an execution error", "should_trigger": True},
    ])

    assert run_triggers.main(argv) == 0
    report = read_result(output, capsys)
    assert report["summary"] == {"total": 3, "passed": 2, "failed": 1}
    assert [row["trigger_rate"] for row in report["results"]] == [1.0, 0.0, 0.0]
    assert [row["pass"] for row in report["results"]] == [True, True, False]


@pytest.mark.parametrize(("path_kind", "triggered"), [
    ("absolute", True),
    ("relative", True),
    ("relative-dot", True),
    ("sibling", False),
    ("different-parent", False),
    ("filename", False),
    ("other-file", False),
    ("directory", False),
    ("trailing-slash", False),
    ("trailing-dot", False),
    ("parent-traversal", False),
    ("symlink-alias", False),
    ("hard-link-alias", False),
    ("replaced-manifest", False),
    ("redirected-manifest", False),
    ("replaced-cwd", False),
    ("replaced-cwd-absolute", False),
    ("skill-tool-after-cwd-replaced", True),
])
def test_read_trigger_is_bound_to_the_actual_query_manifest(
        tmp_path, monkeypatch, path_kind, triggered):
    stage = tmp_path.resolve() / "query-cwd"
    stage.mkdir()
    skills = Path("nested/skills")

    def adapter(*args, cwd, **kwargs):
        assert Path(cwd) == stage
        manifest, = (stage / skills).glob("*/SKILL.md")
        name = manifest.parent.name
        relative = manifest.relative_to(stage)
        if path_kind == "symlink-alias":
            try:
                (stage / name).symlink_to(manifest.parent, target_is_directory=True)
            except (OSError, NotImplementedError):
                pytest.skip("directory symlinks are unavailable")
        elif path_kind == "hard-link-alias":
            try:
                os.link(manifest, stage / (name + ".md"))
            except (OSError, NotImplementedError):
                pytest.skip("file hard links are unavailable")
        elif path_kind in {"replaced-cwd", "replaced-cwd-absolute", "skill-tool-after-cwd-replaced"}:
            displaced = stage.with_name("displaced-cwd")
            try:
                stage.rename(displaced)
                manifest.parent.parent.mkdir(parents=True)
                (displaced / relative).parent.rename(manifest.parent)
            except PermissionError:
                pytest.skip("platform prohibits moving a directory with an open manifest")
        elif path_kind == "replaced-manifest":
            manifest.unlink()
            manifest.write_text("replacement", encoding="utf-8")
        elif path_kind == "redirected-manifest":
            original = stage / "original.md"
            manifest.rename(original)
            try:
                manifest.symlink_to(original)
            except (OSError, NotImplementedError):
                pytest.skip("file symlinks are unavailable")
        elif path_kind == "other-file":
            (manifest.parent / "notes.md").touch()

        path = {
            "absolute": str(manifest),
            "relative": str(relative),
            "relative-dot": "./" + relative.as_posix(),
            "sibling": str(skills / (name + "-other") / "SKILL.md"),
            "different-parent": str(Path("elsewhere") / name / "SKILL.md"),
            "filename": str(skills / (name + ".md")),
            "other-file": str(relative.with_name("notes.md")),
            "directory": str(relative.parent),
            "trailing-slash": relative.as_posix() + "/",
            "trailing-dot": relative.as_posix() + "/.",
            "parent-traversal": str(relative.parent / ".." / name / "SKILL.md"),
            "symlink-alias": str(Path(name) / "SKILL.md"),
            "hard-link-alias": name + ".md",
            "replaced-manifest": str(manifest),
            "redirected-manifest": str(manifest),
            "replaced-cwd": str(relative),
            "replaced-cwd-absolute": str(manifest),
            "skill-tool-after-cwd-replaced": str(relative),
        }[path_kind]
        content = [{"type": "tool_use", "name": "OpenFile", "input": {"file_path": path}}]
        if path_kind == "skill-tool-after-cwd-replaced":
            content.append({"type": "tool_use", "name": "Skill", "input": {"skill": name}})
        event = {"type": "assistant", "message": {"content": content}}
        return subprocess.CompletedProcess([], 0, stdout=json.dumps(event).encode() + b"\n" + RESULT)

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)
    assert run_triggers.run_query_once(
        "query", "sample", "description",
        {"skill_dir": skills.as_posix(), "invocation": ["stub", "{query}"],
         "load_signal": {"read_tool": "OpenFile"}},
        stage, 1,
    ) is triggered


@pytest.mark.parametrize(("code", "stdout", "reason"), [
    (7, SUCCESS, "adapter exited with code 7"),
    (0, b"", "missing a terminal result"),
    (0, b'{"type":"system"}\n', "missing a terminal result"),
    (0, RESULT, "missing nonempty assistant evidence"),
    (0, b'{"type":"assistant","message":{"content":[]}}\n' + RESULT,
     "missing nonempty assistant evidence"),
    (0, b'{"type":"assistant"\n' + SUCCESS, "invalid trigger JSONL at line 1"),
    (0, b'{"type":"assistant","message":{"content":[null]}}\n' + SUCCESS,
     "invalid assistant evidence at line 1"),
    (0, b'{"type":"result","is_error":true}\n', "unsuccessful result"),
    (0, b'{"type":"result","subtype":"error_during_execution"}\n', "unsuccessful result"),
    (0, SUCCESS + b'{"type":"assistant"}\n', "events after its terminal result"),
    (0, b'{"type":"result","usage":NaN}\n', "invalid trigger JSONL at line 1"),
    (0, b"\xff", "can't decode byte"),
])
def test_bad_stdout_or_exit_is_not_a_negative_observation(
        tmp_path, monkeypatch, capsys, code, stdout, reason):
    argv, output = setup_trigger(tmp_path)
    monkeypatch.setattr(run_triggers.subprocess, "run",
                        lambda *a, **k: subprocess.CompletedProcess([], code, stdout))

    assert run_triggers.main(argv) == 1
    report = read_result(output, capsys)
    assert report["status"] == "error"
    assert report["summary"] == {"total": 1, "passed": 0, "failed": 1, "incomplete": 1}
    row, = report["results"]
    assert row["pass"] is False
    assert row["trigger_rate"] is None
    assert row["runs"] == 0 and row["expected_runs"] == 1
    error, = row["errors"]
    assert error["run"] == 1 and reason in error["reason"]


@pytest.mark.parametrize("expected_trigger", [False, True])
def test_one_missing_repeat_fails_either_label_even_when_other_repeat_succeeded(
        tmp_path, monkeypatch, capsys, expected_trigger):
    argv, output = setup_trigger(tmp_path, repeats=2, queries=[
        {"query": "first query", "should_trigger": expected_trigger},
        {"query": "second query", "should_trigger": False},
    ])

    def adapter(*args, cwd, **kwargs):
        if Path(cwd).name == "q000-r1":
            raise subprocess.TimeoutExpired([], 1, output=SUCCESS)
        name, = (Path(cwd) / ".claude/skills").glob("*/SKILL.md")
        event = {"type": "assistant", "message": {"content": [{
            "type": "tool_use", "name": "Skill", "input": {"skill": name.parent.name}
        }]}}
        triggered = Path(cwd).name == "q000-r0" and expected_trigger
        prefix = json.dumps(event).encode("utf-8") + b"\n" if triggered else b""
        return subprocess.CompletedProcess([], 0, stdout=prefix + SUCCESS)

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)

    assert run_triggers.main(argv) == 1
    incomplete, complete = read_result(output, capsys)["results"]
    assert incomplete["pass"] is False
    assert incomplete["runs"] == 1
    assert incomplete["triggers"] == int(expected_trigger)
    assert incomplete["trigger_rate"] is None
    assert incomplete["errors"][0]["run"] == 2
    assert "timed out" in incomplete["errors"][0]["reason"]
    assert complete["pass"] is True and complete["runs"] == 2


def test_missing_adapter_executable_is_an_execution_failure(tmp_path, capsys):
    argv, output = setup_trigger(tmp_path, config={
        "invocation": [str(tmp_path / "not-installed"), "{query}"],
    })

    assert run_triggers.main(argv) == 1
    row, = read_result(output, capsys)["results"]
    assert row["pass"] is False
    assert "executable" in row["errors"][0]["reason"]


@pytest.mark.parametrize(("mode", "wanted"), [
    ("missing", "did not write"),
    ("symlink", "must not redirect"),
    ("hardlink", "must not have other hard links"),
])
def test_file_mode_requires_its_own_contained_transcript(
        tmp_path, monkeypatch, capsys, mode, wanted):
    argv, output = setup_trigger(tmp_path, config={
        "invocation": ["stub-adapter", "{query}"], "transcript": {"format": "file"},
    })
    outside = tmp_path / "other-transcript.jsonl"
    outside.write_bytes(SUCCESS)

    def adapter(*args, cwd, **kwargs):
        path = Path(cwd) / "transcript.jsonl"
        try:
            if mode == "symlink":
                path.symlink_to(outside)
            elif mode == "hardlink":
                os.link(outside, path)
        except (NotImplementedError, OSError):
            pytest.skip(f"{mode} is not available")
        return subprocess.CompletedProcess([], 0, stdout=SUCCESS)

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)

    assert run_triggers.main(argv) == 1
    row, = read_result(output, capsys)["results"]
    assert row["pass"] is False
    assert wanted in row["errors"][0]["reason"]
    assert outside.read_bytes() == SUCCESS


@pytest.mark.parametrize("file_mode", [False, True])
@pytest.mark.parametrize(("ending", "code"), [(b"\r\n", 0), (b"\r", 1)])
def test_file_and_stdout_use_the_same_jsonl_framing(
        tmp_path, monkeypatch, capsys, file_mode, ending, code):
    config = {"invocation": ["stub-adapter", "{query}"]}
    if file_mode:
        config["transcript"] = {"format": "file"}
    argv, output = setup_trigger(tmp_path, config=config)
    evidence = SUCCESS.replace(b"\n", ending)

    def adapter(*args, cwd, **kwargs):
        if file_mode:
            (Path(cwd) / "transcript.jsonl").write_bytes(evidence)
        return subprocess.CompletedProcess([], 0, stdout=evidence)

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)

    assert run_triggers.main(argv) == code
    row, = read_result(output, capsys)["results"]
    assert row["pass"] is (code == 0)
    if code != 0:
        assert "LF or CRLF" in row["errors"][0]["reason"]


@pytest.mark.parametrize(("tool", "tool_input"), [
    ("Skill", {"args": "not a skill identifier"}),
    ("CustomSkill", {"name": "  "}),
    ("Read", {"file_path": 42}),
    ("OpenFile", {"path": "not the declared field"}),
])
def test_recognized_tool_events_need_inspectable_identifiers(
        tmp_path, monkeypatch, capsys, tool, tool_input):
    signal = {"skill_tool": "CustomSkill"} if tool == "CustomSkill" else {}
    if tool == "OpenFile":
        signal["read_tool"] = tool
    argv, output = setup_trigger(tmp_path, config={
        "invocation": ["stub-adapter", "{query}"], "load_signal": signal,
    })
    event = {"type": "assistant", "message": {"content": [{
        "type": "tool_use", "name": tool, "input": tool_input,
    }]}}
    evidence = json.dumps(event).encode("utf-8") + b"\n" + RESULT
    monkeypatch.setattr(run_triggers.subprocess, "run",
                        lambda *a, **k: subprocess.CompletedProcess([], 0, evidence))

    assert run_triggers.main(argv) == 1
    row, = read_result(output, capsys)["results"]
    assert row["pass"] is False
    assert "invalid assistant evidence" in row["errors"][0]["reason"]


def must_not_start(*args, **kwargs):
    pytest.fail("adapter ran before input validation")


def test_file_mode_does_not_reuse_preexisting_evidence(tmp_path, monkeypatch):
    existing = tmp_path / "transcript.jsonl"
    existing.write_bytes(SUCCESS)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)
    config = {"invocation": ["stub-adapter"], "transcript": {"format": "file"}}

    with pytest.raises(ValueError, match="must not exist before execution"):
        run_triggers.run_query_once("query", "sample", "description", config, tmp_path, 1)

    assert existing.read_bytes() == SUCCESS


@pytest.mark.parametrize("repeats", [0, -1])
def test_at_least_one_repeat_is_required_before_creating_outputs(
        tmp_path, monkeypatch, capsys, repeats):
    argv, output = setup_trigger(tmp_path, repeats=repeats)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)

    assert run_triggers.main(argv) == 2
    assert "--runs-per-query" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize("threshold", [
    "nan", "inf", "-inf", "-0.01", "1.01", "1e999", "not-a-number",
    "-1e-999", "1.0000000000000000001",
])
def test_invalid_threshold_stops_before_discovery_or_outputs(
        tmp_path, monkeypatch, capsys, threshold):
    argv, output = setup_trigger(tmp_path)

    def must_not_discover(*args, **kwargs):
        pytest.fail("input discovery ran before threshold validation")

    monkeypatch.setattr(run_triggers, "parse_skill_md", must_not_discover)
    monkeypatch.setattr(run_triggers, "load_queries", must_not_discover)
    monkeypatch.setattr(run_triggers, "find_adapter", must_not_discover)
    with pytest.raises(SystemExit) as error:
        run_triggers.main([*argv, f"--threshold={threshold}"])
    assert error.value.code == 2
    assert "--threshold: must be a finite number from 0 to 1 inclusive" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize(
    ("threshold", "stored_threshold", "should_trigger", "repeats", "loads", "expected_pass"),
    [
        ("0", 0.0, False, 1, 0, False),
        (None, 0.5, False, 1, 0, True),
        ("1", 1.0, False, 1, 0, True),
        (None, 0.5, True, 2, 1, True),
        ("1", 1.0, True, 1, 1, True),
    ],
)
def test_threshold_endpoints_and_default_preserve_scoring(
        tmp_path, monkeypatch, capsys, threshold, stored_threshold,
        should_trigger, repeats, loads, expected_pass):
    argv, output = setup_trigger(tmp_path, repeats=repeats, queries=[
        {"query": "example query", "should_trigger": should_trigger},
    ])
    if threshold is not None:
        argv.extend(("--threshold", threshold))

    def adapter(*args, cwd, **kwargs):
        run_index = int(Path(cwd).name.rsplit("-r", 1)[1])
        evidence = SUCCESS
        if run_index < loads:
            skill_file, = (Path(cwd) / ".claude/skills").glob("*/SKILL.md")
            hit = {"type": "assistant", "message": {"content": [{
                "type": "tool_use", "name": "Skill", "input": {"skill": skill_file.parent.name},
            }]}}
            evidence = json.dumps(hit).encode("utf-8") + b"\n" + RESULT
        return subprocess.CompletedProcess([], 0, stdout=evidence)

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)

    assert run_triggers.main(argv) == 0
    row, = read_result(output, capsys)["results"]
    assert row["trigger_rate"] == loads / repeats
    assert row["pass"] is expected_pass
    manifest, = output.glob("*/run.json")
    assert json.loads(manifest.read_text(encoding="utf-8"))["threshold"] == stored_threshold


@pytest.mark.parametrize("queries", [[], {}, [None], [{"query": "  "}],
                                     [{"query": "test", "should_trigger": "false"}]])
def test_invalid_query_manifest_is_not_scored(tmp_path, monkeypatch, capsys, queries):
    argv, output = setup_trigger(tmp_path, queries=queries)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)

    assert run_triggers.main(argv) == 2
    assert "invalid trigger queries" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize(("config", "reason"), [
    ({"invocation": []}, "argv list"),
    ({"invocation": ["stub", "{cwd}"]}, "must contain {prompt} or {query}"),
    ({"invocation": ["stub", "{query}"], "transcript": {"format": "text"}},
     "transcript format"),
    ({"invocation": ["stub", "{query}"], "transcript": {
        "format": "file", "path": "../events.jsonl"}}, "adapter transcript path"),
    ({"invocation": ["stub", "{query}"], "load_signal": {"skill_tool": ""}},
     "load_signal skill_tool"),
])
def test_invalid_selected_adapter_is_not_a_skip(
        tmp_path, monkeypatch, capsys, config, reason):
    argv, output = setup_trigger(tmp_path, config=config)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)

    assert run_triggers.main(argv) == 2
    assert reason in capsys.readouterr().err
    assert not output.exists()


def test_absent_adapter_skips_but_explicit_missing_adapter_fails(
        tmp_path, monkeypatch, capsys):
    argv, output = setup_trigger(tmp_path, with_adapter=False)
    monkeypatch.delenv("BMAD_EVAL_ADAPTER", raising=False)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)
    missing = tmp_path / "missing.json"

    assert run_triggers.main([*argv, "--adapter", str(missing)]) == 2
    assert "adapter config invalid" in capsys.readouterr().err
    assert not output.exists()
    assert run_triggers.main(argv) == 0
    report = read_result(output, capsys)
    assert report["status"] == "skipped"
    assert report["results"] == []
    assert report["summary"]["passed"] == 0
