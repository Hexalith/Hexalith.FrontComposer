"""Trigger discovery and cleanup stay inside the query's owned workspace."""

import json
import subprocess
import sys
from pathlib import Path
from uuid import UUID

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import run_triggers  # noqa: E402


def completed_run():
    events = [
        {"type": "assistant", "message": {"content": [{"type": "text", "text": "Hi"}]}},
        {"type": "result", "subtype": "success", "is_error": False},
    ]
    return subprocess.CompletedProcess(
        [], 0, stdout="\n".join(map(json.dumps, events)).encode("utf-8"))


def make_trigger(tmp_path, *, name="sample-skill", adapter_options=None):
    skill = tmp_path / "source-skill"
    skill.mkdir()
    (skill / "SKILL.md").write_text(
        f"---\nname: {name}\ndescription: Sample skill.\n---\n", encoding="utf-8")
    queries = tmp_path / "queries.json"
    queries.write_text(json.dumps(
        [{"query": "not for the skill", "should_trigger": False}]), encoding="utf-8")
    adapter = tmp_path / "adapter.json"
    adapter.write_text(json.dumps(
        {"invocation": ["test-adapter", "{query}"], **(adapter_options or {})}),
        encoding="utf-8")
    output = tmp_path / "results"
    arguments = ["--skill-path", str(skill), "--queries", str(queries),
                 "--adapter", str(adapter), "--output-dir", str(output),
                 "--runs-per-query", "1", "--workers", "1", "--quiet"]
    return skill, output, arguments


def must_not_start(*args, **kwargs):
    pytest.fail("adapter started before staging was verified")


def symlink_directory(path, target):
    try:
        path.symlink_to(target, target_is_directory=True)
    except (NotImplementedError, OSError):
        pytest.skip("directory symlinks are unavailable")


@pytest.mark.parametrize("value", [
    None, 7, [], "", "  ", ".", "../discovery", "runtime/../discovery",
    "runtime/./discovery", "/discovery", r"C:\discovery", "C:discovery",
    r"runtime\discovery", "runtime//discovery", "runtime/AUX", "runtime/leaf.",
    "runtime/leaf ", "runtime/leaf\0",
])
def test_invalid_adapter_directory_is_rejected_before_outputs_or_invocation(
        tmp_path, monkeypatch, capsys, value):
    _, output, arguments = make_trigger(tmp_path, adapter_options={"skill_dir": value})
    monkeypatch.setattr(run_triggers, "ThreadPoolExecutor", must_not_start)

    assert run_triggers.main(arguments) == 2
    assert "adapter skill_dir" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize("name", [
    "../sample", "parent/sample", r"parent\sample", "C:sample",
    "'../sample'", r'"parent\u002Fsample"',
])
def test_frontmatter_name_cannot_address_an_output_or_synthetic_subpath(
        tmp_path, monkeypatch, capsys, name):
    _, output, arguments = make_trigger(tmp_path, name=name)
    monkeypatch.setattr(run_triggers, "ThreadPoolExecutor", must_not_start)

    assert run_triggers.main(arguments) == 2
    assert "skill name" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize(("name", "expected"), [
    ("plain-skill # trailing comment", "plain-skill"),
    ('"quoted-skill" # trailing comment', "quoted-skill"),
    ("'Owner''s # tool' # trailing comment", "Owner's # tool"),
    (r'"escaped\x2Dskill"', "escaped-skill"),
])
def test_plain_and_quoted_names_round_trip_in_the_generated_manifest(
        tmp_path, monkeypatch, name, expected):
    _, output, arguments = make_trigger(tmp_path, name=name)

    def adapter(*args, cwd, **kwargs):
        manifest, = (Path(cwd) / ".claude/skills").glob("*/SKILL.md")
        generated_name, _ = run_triggers.parse_skill_md(manifest.parent)
        assert manifest.parent.name == generated_name
        assert generated_name.startswith(expected + "-trig-")
        if "#" in expected:
            assert f"name: {json.dumps(generated_name)}" in manifest.read_text(encoding="utf-8")
        return completed_run()

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)

    assert run_triggers.main(arguments) == 0
    run_dir, = output.iterdir()
    assert f"-{expected}-triggers-" in run_dir.name


@pytest.mark.parametrize(("name", "field"), [
    ("a" * 243, "synthetic skill directory name"),
    ("é" * 120, "trigger run directory name"),
])
def test_generated_component_limits_are_checked_before_writing(
        tmp_path, monkeypatch, capsys, name, field):
    _, output, arguments = make_trigger(tmp_path, name=name)
    monkeypatch.setattr(run_triggers, "ThreadPoolExecutor", must_not_start)

    assert run_triggers.main(arguments) == 2
    assert f"{field} exceeds the portable 255-byte component limit" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize("configured", [None, "runtime/discovery"])
def test_runtime_sees_synthetic_skill_and_cleanup_preserves_other_contents(
        tmp_path, monkeypatch, configured):
    options = {"skill_dir": configured} if configured is not None else {}
    source, output, arguments = make_trigger(tmp_path, adapter_options=options)
    observed = []

    def adapter(*args, cwd, **kwargs):
        discovery = Path(cwd) / (configured or ".claude/skills")
        generated, = discovery.glob("sample-skill-trig-*/SKILL.md")
        assert f"name: {generated.parent.name}" in generated.read_text(encoding="utf-8")
        sibling = discovery / "adapter-note.txt"
        nested_note = generated.parent / "adapter-note.txt"
        for note in (sibling, nested_note):
            note.write_text("keep", encoding="utf-8")
        observed.append((generated, sibling, nested_note))
        return completed_run()

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)

    assert run_triggers.main(arguments) == 0
    generated, sibling, nested_note = observed[0]
    assert generated.is_relative_to(output)
    assert not generated.exists()
    assert sibling.read_text(encoding="utf-8") == "keep"
    assert nested_note.read_text(encoding="utf-8") == "keep"
    assert {p.name for p in source.iterdir()} == {"SKILL.md"}


@pytest.mark.parametrize("linked", [".", "runtime", "runtime/discovery"])
def test_redirected_stage_is_rejected_without_writing_or_invoking(
        tmp_path, monkeypatch, linked):
    stage = tmp_path / "stage"
    outside = tmp_path / "outside"
    outside.mkdir()
    link = stage / linked
    link.parent.mkdir(parents=True, exist_ok=True)
    symlink_directory(link, outside)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)

    with pytest.raises(ValueError, match="must not redirect"):
        run_triggers.run_query_once("query", "sample", "description",
                                   {"skill_dir": "runtime/discovery"}, stage, 1)

    assert not list(outside.iterdir())
    assert link.is_symlink()


@pytest.mark.parametrize("link", [False, True])
def test_existing_run_root_is_not_reused(tmp_path, monkeypatch, capsys, link):
    _, output, arguments = make_trigger(tmp_path)
    prior = output / "fixed-run"
    if link:
        outside = tmp_path / "outside"
        outside.mkdir()
        output.mkdir()
        symlink_directory(prior, outside)
    else:
        prior.mkdir(parents=True)
    sentinel = prior / "run.json"
    sentinel.write_text("prior run", encoding="utf-8")
    monkeypatch.setattr(run_triggers, "new_run_id", lambda _: prior.name)
    monkeypatch.setattr(run_triggers, "ThreadPoolExecutor", must_not_start)

    assert run_triggers.main(arguments) == 2
    assert "run workspace" in capsys.readouterr().err
    assert sentinel.read_text(encoding="utf-8") == "prior run"
    assert not (prior / "queries").exists()


def test_existing_query_directory_is_not_reused(tmp_path, monkeypatch):
    _, output, arguments = make_trigger(tmp_path)
    query = output / "fixed-run/queries/q000-r0"
    write_json = run_triggers.write_json

    def write_then_create_query(path, data):
        write_json(path, data)
        if path.name == "run.json":
            query.mkdir()
            (query / "sentinel.txt").write_text("prior query", encoding="utf-8")

    monkeypatch.setattr(run_triggers, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_triggers, "write_json", write_then_create_query)
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)

    run_triggers.main(arguments)

    assert {path.name for path in query.iterdir()} == {"sentinel.txt"}
    assert (query / "sentinel.txt").read_text(encoding="utf-8") == "prior query"


def test_output_directory_must_be_outside_the_selected_skill(
        tmp_path, monkeypatch, capsys):
    source, _, arguments = make_trigger(tmp_path)
    output = source / "results"
    arguments[arguments.index("--output-dir") + 1] = str(output)
    monkeypatch.setattr(run_triggers, "ThreadPoolExecutor", must_not_start)

    assert run_triggers.main(arguments) == 2
    assert "outside the selected skill source" in capsys.readouterr().err
    assert not output.exists()


def test_synthetic_entry_must_be_vacant(tmp_path, monkeypatch):
    stage = tmp_path / "stage"
    prior = stage / ".claude/skills/sample-trig-abc01234"
    prior.mkdir(parents=True)
    existing = prior / "SKILL.md"
    existing.write_text("prior skill", encoding="utf-8")
    monkeypatch.setattr(run_triggers.uuid, "uuid4",
                        lambda: UUID("abc01234000000000000000000000000"))
    monkeypatch.setattr(run_triggers.subprocess, "run", must_not_start)

    with pytest.raises(FileExistsError):
        run_triggers.run_query_once("query", "sample", "description", {}, stage, 1)

    assert existing.read_text(encoding="utf-8") == "prior skill"


def test_cleanup_removes_an_empty_synthetic_directory_after_adapter_failure(
        tmp_path, monkeypatch):
    def unavailable(*args, **kwargs):
        raise FileNotFoundError("test adapter")

    monkeypatch.setattr(run_triggers.subprocess, "run", unavailable)

    with pytest.raises(FileNotFoundError):
        run_triggers.run_query_once("query", "sample", "description",
                                   {"invocation": ["test-adapter"]}, tmp_path, 1)

    assert not list((tmp_path / ".claude/skills").iterdir())


def test_cleanup_leaves_a_replaced_manifest(tmp_path, monkeypatch):
    def adapter(*args, cwd, **kwargs):
        manifest, = (Path(cwd) / ".claude/skills").glob("*/SKILL.md")
        try:
            manifest.rename(manifest.with_name("original.md"))
        except PermissionError:
            pytest.skip("this host does not rename an open file")
        manifest.write_text("replacement", encoding="utf-8")
        return completed_run()

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)
    assert not run_triggers.run_query_once("query", "sample", "description",
                                          {"invocation": ["test-adapter"]}, tmp_path, 1)
    manifest, = (tmp_path / ".claude/skills").glob("*/SKILL.md")
    assert manifest.read_text(encoding="utf-8") == "replacement"


@pytest.mark.parametrize("mode", ["update", "append"])
def test_cleanup_preserves_in_place_manifest_edits(tmp_path, monkeypatch, mode):
    observed = []

    def adapter(*args, cwd, **kwargs):
        manifest, = (Path(cwd) / ".claude/skills").glob("*/SKILL.md")
        original = manifest.read_bytes()
        replacement = (b"\x00" + original[1:] if mode == "update"
                       else original + b"\nRuntime note.")
        manifest.write_bytes(replacement)
        observed.append((manifest, replacement))
        return completed_run()

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)
    assert not run_triggers.run_query_once("query", "sample", "description",
                                          {"invocation": ["test-adapter"]}, tmp_path, 1)
    manifest, replacement = observed[0]
    assert manifest.read_bytes() == replacement


def test_cleanup_leaves_a_redirected_skill_root(tmp_path, monkeypatch):
    outside = tmp_path / "other-skill"
    outside.mkdir()
    (outside / "SKILL.md").write_text("outside skill", encoding="utf-8")
    stage = tmp_path / "stage"
    stage.mkdir()

    def adapter(*args, cwd, **kwargs):
        root, = (Path(cwd) / ".claude/skills").iterdir()
        try:
            root.rename(root.with_name("moved-skill"))
        except PermissionError:
            pytest.skip("this host does not rename a directory with an open file")
        symlink_directory(root, outside)
        return completed_run()

    monkeypatch.setattr(run_triggers.subprocess, "run", adapter)
    assert not run_triggers.run_query_once("query", "sample", "description",
                                          {"invocation": ["test-adapter"]}, stage, 1)
    root, = (stage / ".claude/skills").glob("sample-trig-*")
    assert root.is_symlink()
    assert (outside / "SKILL.md").read_text(encoding="utf-8") == "outside skill"
