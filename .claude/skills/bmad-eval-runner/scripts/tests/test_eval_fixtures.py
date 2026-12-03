"""Fixture lookup and staging stay inside the evaluation's declared roots."""

import json
import os
import subprocess
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import run_evals  # noqa: E402


def write_file(path, content):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8")
    return path


def symlink(path, target, *, directory=False):
    try:
        path.symlink_to(target, target_is_directory=directory)
    except (NotImplementedError, OSError):
        pytest.skip("symlinks are unavailable")


def test_fixture_lookup_preserves_precedence_and_relative_destination(tmp_path):
    project, cases, skill = (tmp_path / name for name in ("project", "cases", "skill"))
    write_file(project / "notes.md", "project first")
    write_file(cases / "notes.md", "shadowed")
    write_file(cases / "examples" / "case.md", "case fallback")
    write_file(skill / "examples" / "skill.md", "skill fallback")
    cwd = tmp_path / "cwd"

    fixtures = run_evals.resolve_fixtures(
        ["notes.md", "examples/case.md", "examples/skill.md"], project, cases, skill)
    run_evals.stage_fixtures(fixtures, cwd)

    assert (cwd / "notes.md").read_text(encoding="utf-8") == "project first"
    assert (cwd / "examples" / "case.md").read_text(encoding="utf-8") == "case fallback"
    assert (cwd / "examples" / "skill.md").read_text(encoding="utf-8") == "skill fallback"


def test_safe_missing_fixture_warns(tmp_path, capsys):
    assert run_evals.resolve_fixtures(
        ["missing.md"], tmp_path, tmp_path, tmp_path) == []
    assert "fixture not found: missing.md" in capsys.readouterr().err


@pytest.mark.parametrize("entry", ["", ".", "../note.md", "notes/../note.md",
                                  r"..\note.md", "C:note.md", 7])
def test_unsafe_relative_fixture_is_rejected(tmp_path, entry):
    with pytest.raises(ValueError, match="fixture path"):
        run_evals.resolve_fixtures([entry], tmp_path, tmp_path, tmp_path)


def test_absolute_fixture_is_rejected_even_under_an_allowed_root(tmp_path):
    absolute = write_file(tmp_path / "note.md", "fixture")
    with pytest.raises(ValueError, match="fixture path must be relative"):
        run_evals.resolve_fixtures([str(absolute)], tmp_path, tmp_path, tmp_path)


def test_source_symlink_to_another_allowed_root_remains_usable(tmp_path):
    project = tmp_path / "project"
    project.mkdir()
    skill = tmp_path / "skill"
    fixture = write_file(skill / "note.md", "fixture")
    symlink(project / "alias.md", fixture)

    assert run_evals.resolve_fixtures(
        ["alias.md"], project, tmp_path / "cases", skill) == [
            (fixture.resolve(), "alias.md")]


def test_source_symlink_outside_every_allowed_root_is_rejected(tmp_path):
    project = tmp_path / "project"
    project.mkdir()
    fixture = write_file(tmp_path / "outside" / "note.md", "inert fixture")
    symlink(project / "alias.md", fixture)

    with pytest.raises(ValueError, match="source resolves outside"):
        run_evals.resolve_fixtures(
            ["alias.md"], project, tmp_path / "cases", tmp_path / "skill")


@pytest.mark.parametrize("link_directory", [False, True])
def test_destination_symlink_cannot_change_outside_files(tmp_path, link_directory):
    source = write_file(tmp_path / "source.md", "fixture")
    outside = write_file(tmp_path / "outside" / "note.md", "original")
    cwd = tmp_path / "cwd"
    cwd.mkdir()
    if link_directory:
        symlink(cwd / "alias", outside.parent, directory=True)
        destination = "alias/note.md"
    else:
        symlink(cwd / "alias.md", outside)
        destination = "alias.md"

    with pytest.raises(ValueError, match="destination resolves outside"):
        run_evals.stage_fixtures([(source, destination)], cwd)

    assert outside.read_text(encoding="utf-8") == "original"


def test_case_workspace_cannot_redirect_fixture_writes(tmp_path):
    case_dir = tmp_path / "case"
    case_dir.mkdir()
    outside = tmp_path / "outside"
    outside.mkdir()
    symlink(case_dir / "cwd", outside, directory=True)
    fixture = write_file(tmp_path / "note.md", "inert fixture")

    with pytest.raises(ValueError, match="workspace must not redirect"):
        run_evals.stage_fixtures([(fixture, "note.md")], case_dir / "cwd")

    assert not list(outside.iterdir())


@pytest.mark.parametrize("redirect_parent", [False, True])
def test_source_redirection_after_preflight_is_rejected(tmp_path, redirect_parent):
    project = tmp_path / "project"
    source = write_file(project / "notes" / "note.md", "original fixture")
    alternate = write_file(tmp_path / "outside" / "note.md", "alternate fixture")
    fixtures = run_evals.resolve_fixtures(
        ["notes/note.md"], project, tmp_path / "cases", tmp_path / "skill")
    source.unlink()
    if redirect_parent:
        source.parent.rmdir()
        symlink(source.parent, alternate.parent, directory=True)
    else:
        symlink(source, alternate)

    cwd = tmp_path / "cwd"
    with pytest.raises(ValueError, match="source changed after validation"):
        run_evals.stage_fixtures(fixtures, cwd)

    assert not cwd.exists()


@pytest.mark.parametrize("hard_link", [False, True])
def test_fixture_never_overwrites_a_preexisting_file(tmp_path, hard_link):
    source = write_file(tmp_path / "source.md", "inert fixture")
    existing = write_file(tmp_path / "outside" / "note.md", "existing data")
    cwd = tmp_path / "cwd"
    cwd.mkdir()
    destination = cwd / "note.md"
    if hard_link:
        try:
            os.link(existing, destination)
        except (NotImplementedError, OSError):
            pytest.skip("hard links are unavailable")
    else:
        write_file(destination, "existing data")

    with pytest.raises(FileExistsError):
        run_evals.stage_fixtures([(source.resolve(), "note.md")], cwd)

    assert destination.read_text(encoding="utf-8") == "existing data"
    assert existing.read_text(encoding="utf-8") == "existing data"


@pytest.mark.parametrize("entries", [["notes", "notes/memo.md"],
                                     ["notes/memo.md", "notes"],
                                     ["notes", "./notes"]])
def test_conflicting_fixture_destinations_are_rejected_in_preflight(tmp_path, entries):
    project = tmp_path / "project"
    cases = tmp_path / "cases"
    write_file(project / "notes", "file")
    write_file(cases / "notes" / "memo.md", "nested file")

    with pytest.raises(ValueError, match="conflicting fixture destination"):
        run_evals.resolve_fixtures(entries, project, cases, tmp_path / "skill")


def test_manifest_preflight_precedes_outputs_and_adapter_lookup(
        tmp_path, monkeypatch, capsys):
    skill = tmp_path / "skill"
    write_file(skill / "SKILL.md", "# Test skill")
    cases = write_file(tmp_path / "cases.json", json.dumps([
        {"id": "first", "files": []},
        {"id": "invalid", "files": ["../outside.md"]},
    ]))
    output = tmp_path / "results"

    def unexpected_adapter_lookup(*args):
        pytest.fail("adapter lookup started before fixture preflight")

    monkeypatch.setattr(run_evals, "find_adapter", unexpected_adapter_lookup)
    assert run_evals.main(["--cases", str(cases), "--skill-path", str(skill),
                           "--output-dir", str(output)]) == 2
    assert "invalid fixtures for case 'invalid'" in capsys.readouterr().err
    assert not output.exists()


def test_late_job_staging_failure_prevents_all_adapter_jobs(tmp_path, monkeypatch, capsys):
    skill = tmp_path / "skill"
    write_file(skill / "SKILL.md", "# Test skill")
    write_file(tmp_path / "note.md", "inert fixture")
    cases = write_file(tmp_path / "cases.json", json.dumps([
        {"id": "first", "files": ["note.md"]},
        {"id": "last", "files": ["note.md"]},
    ]))
    output = tmp_path / "results"
    run_dir = output / "fixed-run"
    outside = write_file(tmp_path / "outside" / "note.md", "existing data")
    last_cwd = run_dir / "skill" / "last" / "cwd"
    monkeypatch.setattr(run_evals, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_evals, "find_adapter", lambda *_: None)
    write_json = run_evals.write_json

    def plant_redirect(path, data):
        write_json(path, data)
        if path == run_dir / "run.json":
            last_cwd.mkdir(parents=True)
            symlink(last_cwd / "note.md", outside)

    monkeypatch.setattr(run_evals, "write_json", plant_redirect)

    def unexpected_executor(*args, **kwargs):
        pytest.fail("adapter jobs started before staging finished")

    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", unexpected_executor)
    assert run_evals.main(["--cases", str(cases), "--skill-path", str(skill),
                           "--output-dir", str(output)]) == 2
    assert "invalid fixture staging for case 'last'" in capsys.readouterr().err
    assert outside.read_text(encoding="utf-8") == "existing data"


def test_baseline_stages_the_same_skill_root_fixture_in_both_configs(
        tmp_path, monkeypatch):
    skill = tmp_path / "skill"
    write_file(skill / "SKILL.md", "# Test skill")
    write_file(skill / "notes" / "memo.md", "shared fixture")
    cases = write_file(tmp_path / "cases" / "cases.json", json.dumps([
        {"id": "sample", "files": ["notes/memo.md"]},
    ]))
    output = tmp_path / "results"
    monkeypatch.setattr(run_evals, "find_adapter", lambda *_: None)

    assert run_evals.main(["--cases", str(cases), "--skill-path", str(skill),
                           "--output-dir", str(output), "--mode", "baseline"]) == 0
    run_dir, = output.iterdir()
    for config in ("skill", "bare"):
        memo = run_dir / config / "sample" / "cwd" / "notes" / "memo.md"
        assert memo.read_text(encoding="utf-8") == "shared fixture"


def test_filtered_variant_run_stages_all_selected_config_fixtures_before_adapters(
        tmp_path, monkeypatch):
    skill = tmp_path / "skill"
    variant = tmp_path / "variant"
    write_file(skill / "SKILL.md", "# Test skill")
    write_file(variant / "SKILL.md", "# Test variant")
    write_file(skill / "notes" / "memo.md", "shared fixture")
    write_file(variant / "notes" / "memo.md", "variant-specific fixture")
    cases = write_file(tmp_path / "cases" / "cases.json", json.dumps([
        {"id": "wanted", "files": ["notes/memo.md"], "input": "Use the fixture",
         "state_prefix": "Already discovered"},
        {"id": "not-selected", "files": ["../outside.md"]},
    ]))
    adapter = write_file(
        tmp_path / "adapter.json", json.dumps({"invocation": ["test-adapter", "{prompt}"]}))
    output = tmp_path / "results"
    observed = []

    def inspect_adapter(argv, *, cwd, **kwargs):
        run_dir, = output.iterdir()
        for config in ("skill", "variant"):
            config_dir = run_dir / config
            memo = config_dir / "wanted" / "cwd" / "notes" / "memo.md"
            assert memo.read_text(encoding="utf-8") == "shared fixture"
            assert not (config_dir / "not-selected").exists()
        observed.append((Path(cwd).parents[1].name, argv[1]))
        return subprocess.CompletedProcess(argv, 0, stdout=b"", stderr=b"")

    monkeypatch.setattr(run_evals.subprocess, "run", inspect_adapter)
    assert run_evals.main(["--cases", str(cases), "--skill-path", str(skill),
                           "--output-dir", str(output), "--mode", "variant",
                           "--variant-path", str(variant), "--case-ids", "wanted",
                           "--adapter", str(adapter)]) == 0
    assert {config for config, _ in observed} == {"skill", "variant"}
    for _, prompt in observed:
        assert "Already discovered" in prompt
        assert "Use the fixture" in prompt
