"""The adapter discovers only a fresh skill copy inside the case workspace."""

import json
import subprocess
import sys
from datetime import datetime
from pathlib import Path
from uuid import UUID

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import run_evals  # noqa: E402


def write_file(path, content):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8")
    return path


def make_evaluation(tmp_path, *, cases=None):
    manifest = write_file(tmp_path / "cases" / "cases.json", json.dumps(
        [{"id": "sample"}] if cases is None else cases))
    skill = tmp_path / "test-skill"
    write_file(skill / "SKILL.md", "# selected skill")
    output = tmp_path / "results"
    arguments = ["--cases", str(manifest), "--skill-path", str(skill),
                 "--output-dir", str(output)]
    return skill, output, arguments


def use_adapter(tmp_path, arguments, value):
    adapter = write_file(tmp_path / "adapter.json", json.dumps(
        {"invocation": ["test-adapter", "{prompt}"], "skill_dir": value}))
    arguments.extend(["--adapter", str(adapter)])


def no_adapter_jobs(*args, **kwargs):
    pytest.fail("adapter jobs started before staging was verified")


def make_symlink(path, target, *, directory=True):
    path.parent.mkdir(parents=True, exist_ok=True)
    try:
        path.symlink_to(target, target_is_directory=directory)
    except (NotImplementedError, OSError):
        pytest.skip("symlinks are unavailable")


def after_manifest(monkeypatch, callback):
    write_json = run_evals.write_json

    def write_then_prepare(path, data):
        write_json(path, data)
        if path.name == "run.json":
            callback()

    monkeypatch.setattr(run_evals, "write_json", write_then_prepare)


@pytest.mark.parametrize("value", [
    None, 12, [], "", ".", "  ", "../discovery", "runtime/../discovery",
    r"runtime\..\discovery", "/discovery", r"C:\discovery", "C:discovery",
    "discovery\0suffix", ". ", "./", r"\.", "runtime/. /skills", "runtime/./skills",
    "runtime//skills", r"runtime\skills", "runtime/AUX", "runtime/data.",
    "runtime/foo:bar",
])
def test_invalid_adapter_directory_rejects_all_baseline_jobs(
        tmp_path, monkeypatch, capsys, value):
    _, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, value)
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments + ["--mode", "baseline"]) == 2
    assert "adapter skill_dir" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize("linked", [".", ".runtime", ".runtime/discovery"])
def test_late_bare_staging_symlink_rejects_all_adapter_jobs(
        tmp_path, monkeypatch, capsys, linked):
    _, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, ".runtime/discovery")
    outside = tmp_path / "outside"
    outside.mkdir()
    cwd = output / "fixed-run" / "bare" / "sample" / "cwd"
    after_manifest(monkeypatch, lambda: make_symlink(cwd / linked, outside))
    monkeypatch.setattr(run_evals, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments + ["--mode", "baseline"]) == 2
    assert "invalid skill staging for case 'sample'" in capsys.readouterr().err
    assert not list(outside.iterdir())


@pytest.mark.parametrize("blocking", ["runtime", "runtime/discovery"])
def test_bare_non_directory_staging_ancestor_rejects_all_adapter_jobs(
        tmp_path, monkeypatch, capsys, blocking):
    _, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, "runtime/discovery")
    cwd = output / "fixed-run" / "bare" / "sample" / "cwd"
    after_manifest(monkeypatch, lambda: write_file(cwd / blocking, "existing data"))
    monkeypatch.setattr(run_evals, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments + ["--mode", "baseline"]) == 2
    assert "adapter skill_dir requires a directory" in capsys.readouterr().err
    assert (cwd / blocking).read_text(encoding="utf-8") == "existing data"
    assert not (output / "fixed-run" / "skill" / "sample" / "cwd").exists()


def test_run_ids_differ_within_the_same_second(monkeypatch):
    class FixedClock:
        @staticmethod
        def now():
            return datetime(2026, 12, 3, 10, 11, 12)

    suffixes = iter([UUID(int=1 << 96), UUID(int=2 << 96)])
    monkeypatch.setattr(run_evals, "datetime", FixedClock)
    monkeypatch.setattr(run_evals.uuid, "uuid4", lambda: next(suffixes))

    assert run_evals.new_run_id("evals") == "20261203-101112-evals-00000001"
    assert run_evals.new_run_id("evals") == "20261203-101112-evals-00000002"


def test_existing_run_root_link_is_not_treated_as_the_workspace(
        tmp_path, monkeypatch, capsys):
    _, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, ".runtime/discovery")
    outside = tmp_path / "outside"
    outside.mkdir()
    make_symlink(output / "fixed-run", outside)
    monkeypatch.setattr(run_evals, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments) == 2
    assert "run workspace must not redirect" in capsys.readouterr().err
    assert not list(outside.iterdir())


def test_existing_run_directory_is_not_adopted(tmp_path, monkeypatch, capsys):
    _, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, ".runtime/discovery")
    prior = write_file(output / "fixed-run" / "run.json", "prior run manifest")
    monkeypatch.setattr(run_evals, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments) == 2
    assert "run workspace already exists" in capsys.readouterr().err
    assert prior.read_text(encoding="utf-8") == "prior run manifest"


def test_fixture_cannot_shadow_the_selected_skill(tmp_path, monkeypatch, capsys):
    fixture_path = ".claude/skills/test-skill/SKILL.md"
    _, _, arguments = make_evaluation(tmp_path, cases=[
        {"id": "first"}, {"id": "second", "files": [fixture_path]},
    ])
    write_file(tmp_path / "cases" / fixture_path, "# unrelated fixture")
    use_adapter(tmp_path, arguments, ".claude/skills")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments) == 2
    assert "skill staging entry already exists" in capsys.readouterr().err


def test_stale_selected_skill_in_bare_case_rejects_all_adapter_jobs(
        tmp_path, monkeypatch, capsys):
    skill, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, "discovery")
    bare = output / "fixed-run" / "bare" / "sample" / "cwd" / "discovery"
    after_manifest(monkeypatch,
                   lambda: write_file(bare / skill.name / "SKILL.md", "# stale skill"))
    monkeypatch.setattr(run_evals, "new_run_id", lambda _: "fixed-run")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments + ["--mode", "baseline"]) == 2
    assert "skill staging entry already exists" in capsys.readouterr().err
    assert not (output / "fixed-run" / "skill" / "sample" / "cwd").exists()


def test_dangling_staged_skill_link_is_rejected(tmp_path):
    skill, _, _ = make_evaluation(tmp_path)
    cwd = tmp_path / "cwd"
    outside = tmp_path / "missing"
    make_symlink(cwd / "discovery" / skill.name, outside)

    with pytest.raises(FileExistsError, match="skill staging entry already exists"):
        run_evals.stage_skill(skill, cwd, "discovery")
    assert not outside.exists()


@pytest.mark.parametrize(("target_kind", "message"), [
    ("external", "resolves outside the selected skill"),
    ("dangling", "cannot resolve skill source entry"),
    ("ancestor", "creates a directory cycle"),
])
def test_unusable_source_links_fail_before_invocation(
        tmp_path, monkeypatch, capsys, target_kind, message):
    skill, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, "discovery")
    target = tmp_path / "external"
    if target_kind == "external":
        write_file(target / "memo.md", "external fixture")
    elif target_kind == "ancestor":
        target = skill
    make_symlink(skill / "assets" / "link", target)
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments) == 2
    assert message in capsys.readouterr().err
    assert not list(output.rglob("memo.md"))


def test_internal_source_links_become_local_contents(tmp_path):
    skill, _, _ = make_evaluation(tmp_path)
    source_memo = write_file(skill / "assets" / "memo.md", "fixture")
    make_symlink(skill / "file-link.md", source_memo, directory=False)
    make_symlink(skill / "dir-link", source_memo.parent)

    staged = run_evals.stage_skill(skill, tmp_path / "cwd", "discovery")
    for copied in (staged / "file-link.md", staged / "dir-link" / "memo.md"):
        assert copied.resolve() == copied
        assert copied.read_text(encoding="utf-8") == "fixture"
        write_file(copied, "in-workspace edit")
    assert source_memo.read_text(encoding="utf-8") == "fixture"


def test_skill_copy_cannot_recurse_into_its_destination(tmp_path):
    skill, _, _ = make_evaluation(tmp_path)
    cwd = skill / "output" / "cwd"

    with pytest.raises(ValueError, match="must not be inside the source skill"):
        run_evals.stage_skill(skill, cwd, "discovery")
    assert not cwd.exists()


@pytest.mark.parametrize("overlap", ["primary", "variant"])
def test_run_cannot_write_into_either_selected_skill(
        tmp_path, monkeypatch, capsys, overlap):
    skill, _, arguments = make_evaluation(tmp_path)
    variant = tmp_path / "variant"
    write_file(variant / "SKILL.md", "# variant skill")
    source = skill if overlap == "primary" else variant
    output = source / "results"
    arguments[-1] = str(output)
    arguments.extend(["--mode", "variant", "--variant-path", str(variant)])
    use_adapter(tmp_path, arguments, "runtime/discovery")
    monkeypatch.setattr(run_evals, "ThreadPoolExecutor", no_adapter_jobs)

    assert run_evals.main(arguments) == 2
    assert "run workspace must be outside the selected skill sources" in capsys.readouterr().err
    assert not output.exists()


def test_custom_baseline_stages_copy_before_invocation(tmp_path, monkeypatch):
    skill, output, arguments = make_evaluation(tmp_path)
    use_adapter(tmp_path, arguments, "runtime/discovery")
    observed = []

    def inspect_adapter(argv, *, cwd, **kwargs):
        run_dir, = output.iterdir()
        for config in ("skill", "bare"):
            assert (run_dir / config / "sample" / "cwd").is_dir()
        cwd = Path(cwd)
        config = cwd.parents[1].name
        staged = cwd / "runtime" / "discovery" / skill.name
        observed.append(config)
        if config == "skill":
            assert staged.resolve() == staged
            assert (staged / "SKILL.md").read_text(encoding="utf-8") == "# selected skill"
            write_file(staged / "SKILL.md", "# changed in case")
        else:
            assert not staged.exists()
        return subprocess.CompletedProcess(argv, 0, stdout=b"", stderr=b"")

    monkeypatch.setattr(run_evals.subprocess, "run", inspect_adapter)
    assert run_evals.main(arguments + ["--mode", "baseline"]) == 0
    assert sorted(observed) == ["bare", "skill"]
    assert (skill / "SKILL.md").read_text(encoding="utf-8") == "# selected skill"


def test_same_named_variant_and_primary_stage_separate_contents(tmp_path, monkeypatch):
    skill, output, arguments = make_evaluation(tmp_path)
    variant = tmp_path / "alternate" / skill.name
    write_file(variant / "SKILL.md", "# variant skill")
    use_adapter(tmp_path, arguments, "runtime/discovery")
    observed = {}

    def inspect_adapter(argv, *, cwd, **kwargs):
        run_dir, = output.iterdir()
        for config in ("skill", "variant"):
            assert (run_dir / config / "sample" / "cwd" / "runtime"
                    / "discovery" / skill.name / "SKILL.md").is_file()
        cwd = Path(cwd)
        staged = cwd / "runtime" / "discovery" / skill.name / "SKILL.md"
        assert staged.resolve() == staged
        observed[cwd.parents[1].name] = staged.read_text(encoding="utf-8")
        write_file(staged, "# changed in case")
        return subprocess.CompletedProcess(argv, 0, stdout=b"", stderr=b"")

    monkeypatch.setattr(run_evals.subprocess, "run", inspect_adapter)
    assert run_evals.main(arguments + ["--mode", "variant",
                                      "--variant-path", str(variant)]) == 0
    assert observed == {"skill": "# selected skill", "variant": "# variant skill"}
    assert (skill / "SKILL.md").read_text(encoding="utf-8") == "# selected skill"
    assert (variant / "SKILL.md").read_text(encoding="utf-8") == "# variant skill"


def test_default_staging_still_works_without_adapter(tmp_path, monkeypatch):
    skill, output, arguments = make_evaluation(tmp_path)
    monkeypatch.setattr(run_evals, "find_adapter", lambda *_: None)

    assert run_evals.main(arguments) == 0
    run_dir, = output.iterdir()
    staged = run_dir / "skill" / "sample" / "cwd" / ".claude" / "skills" / skill.name
    assert staged.resolve() == staged
    assert (staged / "SKILL.md").read_text(encoding="utf-8") == "# selected skill"
