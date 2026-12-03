"""Case IDs are validated before they are used in result and artifact paths."""

import json
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import run_evals  # noqa: E402


def evaluation(tmp_path, contents):
    manifest = tmp_path / "cases.json"
    manifest.write_text(json.dumps(contents), encoding="utf-8")
    skill_dir = tmp_path / "test-skill"
    skill_dir.mkdir()
    (skill_dir / "SKILL.md").write_text("# Test skill", encoding="utf-8")
    output = tmp_path / "results"
    return output, ["--cases", str(manifest), "--skill-path", str(skill_dir),
                    "--output-dir", str(output)]


@pytest.mark.parametrize("invalid", [
    None, [], {}, {"id": None}, {"id": 3}, {"id": True}, {"id": ""},
    {"id": " A1"}, {"id": "A1 "}, {"id": "."}, {"id": ".."},
    {"id": "../sibling"}, {"id": "dir/case"}, {"id": r"dir\case"},
    {"id": "/absolute"}, {"id": "C:drive"}, {"id": "A1\0"},
    {"id": "A1\n"}, {"id": "A1."}, {"id": "évaluation"}, {"id": "A" * 256},
    {"id": "AUX"}, {"id": "nul.txt"}, {"id": "Com1.data"},
])
def test_invalid_unselected_id_fails_before_any_output_or_adapter_lookup(
        tmp_path, monkeypatch, capsys, invalid):
    output, args = evaluation(tmp_path, [{"id": "A1"}, invalid])

    def unexpected_work(*args):
        pytest.fail("fixture planning or adapter lookup started for an invalid manifest")

    monkeypatch.setattr(run_evals, "find_adapter", unexpected_work)
    monkeypatch.setattr(run_evals, "resolve_fixtures", unexpected_work)

    assert run_evals.main(args + ["--case-ids", "A1"]) == 2
    assert "case 2" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize("duplicate", ["build-1", "BUILD-1"])
def test_duplicate_ids_fail_even_when_neither_case_is_selected(
        tmp_path, capsys, duplicate):
    output, args = evaluation(tmp_path, {"cases": [
        {"id": "build-1"}, {"id": duplicate}, {"id": "selected"},
    ]})

    assert run_evals.main(args + ["--case-ids", "selected"]) == 2
    assert "duplicate case id" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize("wrapped", [False, True])
@pytest.mark.parametrize("second_key", ['"id"', r'"\u0069\u0064"'])
def test_duplicate_id_properties_fail_even_in_unselected_case(
        tmp_path, monkeypatch, capsys, wrapped, second_key):
    cases = (
        '[{"id": "selected"}, {"id": "do-not-print-me", ' + second_key + ': "avoid-echoing-the-second-id"}]'
    )
    manifest = '{"cases": ' + cases + '}' if wrapped else cases
    output, args = evaluation(tmp_path, [])
    Path(args[1]).write_text(manifest, encoding="utf-8")

    def unexpected_work(*args):
        pytest.fail("fixture planning or adapter lookup started for an ambiguous manifest")

    monkeypatch.setattr(run_evals, "find_adapter", unexpected_work)
    monkeypatch.setattr(run_evals, "resolve_fixtures", unexpected_work)

    assert run_evals.main(args + ["--case-ids", "selected"]) == 2
    diagnostic = capsys.readouterr().err
    assert "case 2 has duplicate 'id' properties" in diagnostic
    assert "do-not-print-me" not in diagnostic
    assert "avoid-echoing-the-second-id" not in diagnostic
    assert not output.exists()


@pytest.mark.parametrize("second_key", ['"cases"', r'"ca\u0073es"'])
def test_duplicate_wrapper_properties_cannot_hide_earlier_case_list(
        tmp_path, monkeypatch, capsys, second_key):
    output, args = evaluation(tmp_path, [])
    Path(args[1]).write_text(
        '{"cases": [{"id": "one", "id": "two"}], ' + second_key + ': [{"id": "selected"}]}',
        encoding="utf-8",
    )
    def unexpected_work(*args):
        pytest.fail("fixture planning or adapter lookup started for an ambiguous manifest")

    monkeypatch.setattr(run_evals, "find_adapter", unexpected_work)
    monkeypatch.setattr(run_evals, "resolve_fixtures", unexpected_work)

    assert run_evals.main(args + ["--case-ids", "selected"]) == 2
    assert "duplicate 'cases' properties" in capsys.readouterr().err
    assert not output.exists()


def test_single_escaped_identity_keys_are_accepted(tmp_path):
    manifest = tmp_path / "cases.json"
    manifest.write_text(r'{"ca\u0073es": [{"\u0069d": "Only-1"}]}', encoding="utf-8")
    assert run_evals.load_cases(manifest) == [{"id": "Only-1"}]


def test_unrelated_duplicate_properties_retain_existing_decoding(tmp_path):
    manifest = tmp_path / "cases.json"
    manifest.write_text(
        '{"id": "first", "id": "second", "cases": ['
        '{"id": "selected", "input": "first", "input": "last", '
        '"metadata": {"id": "first", "id": "last", "cases": [], "cases": [1]}}]}',
        encoding="utf-8",
    )
    assert run_evals.load_cases(manifest) == [
        {"id": "selected", "input": "last", "metadata": {"id": "last", "cases": [1]}},
    ]


@pytest.mark.parametrize(("invalid", "rule"), [
    ({}, "missing the required id"),
    ({"id": {"nested": ["do-not-print-me"]}}, "must be a string"),
    ({"id": ""}, "must contain 1–255 characters"),
    ({"id": "do-not-print-me" * 100}, "must contain 1–255 characters"),
    ({"id": "do-not-print-me/"}, "only ASCII letters"),
    ({"id": "do-not-print-me."}, "must not end with a dot"),
    ({"id": "NUL.do-not-print-me"}, "must not be a Windows device name"),
])
def test_invalid_id_reports_the_rule_without_echoing_input(
        tmp_path, capsys, invalid, rule):
    output, args = evaluation(tmp_path, [invalid])

    assert run_evals.main(args) == 2
    diagnostic = capsys.readouterr().err
    assert "case 1" in diagnostic
    assert rule in diagnostic
    assert "do-not-print-me" not in diagnostic
    assert not output.exists()


@pytest.mark.parametrize(("selection", "diagnostic"), [
    ("", "entry 1 is empty"),
    ("  ", "entry 1 is empty"),
    ("A1,", "entry 2 is empty"),
    ("A1,,B3", "entry 2 is empty"),
    ("A1,missing", "entry 2 does not match a case id"),
    ("a1", "entry 1 does not match a case id"),
])
def test_bad_selector_fails_before_output_or_adapter_lookup(
        tmp_path, monkeypatch, capsys, selection, diagnostic):
    output, args = evaluation(tmp_path, [{"id": "A1"}, {"id": "B3"}])

    def unexpected_work(*args):
        pytest.fail("fixture planning or adapter lookup started for an invalid selector")

    monkeypatch.setattr(run_evals, "find_adapter", unexpected_work)
    monkeypatch.setattr(run_evals, "resolve_fixtures", unexpected_work)

    assert run_evals.main(args + ["--case-ids", selection]) == 2
    assert f"--case-ids {diagnostic}" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize(("selection", "expected"), [
    (None, {"A1", "B3", "create-1"}),
    ("A1, create-1", {"A1", "create-1"}),
])
def test_exact_multi_selector_and_omitted_selector_run_the_expected_cases(
        tmp_path, monkeypatch, capsys, selection, expected):
    _, args = evaluation(tmp_path, [
        {"id": "A1"}, {"id": "B3"}, {"id": "create-1"},
    ])
    monkeypatch.setattr(run_evals, "find_adapter", lambda *_: None)
    if selection is not None:
        args.extend(["--case-ids", selection])

    assert run_evals.main(args) == 0
    payload = json.loads(capsys.readouterr().out)
    assert {row["case_id"] for row in payload["results"]} == expected


@pytest.mark.parametrize("wrapped", [False, True])
def test_valid_ids_keep_their_spelling_in_repeat_paths_and_results(
        tmp_path, monkeypatch, capsys, wrapped):
    selected = "Build-1.Case_2"
    cases = [{"id": selected, "input": "Selected"}, {"id": "A1"}]
    output, args = evaluation(tmp_path, {"cases": cases} if wrapped else cases)
    monkeypatch.setattr(run_evals, "find_adapter", lambda *_: None)

    assert run_evals.main(args + ["--case-ids", selected, "--runs", "2",
                                  "--mode", "baseline"]) == 0
    payload = json.loads(capsys.readouterr().out)
    assert payload["total"] == 4
    assert payload["skipped"] == 4
    assert {row["case_id"] for row in payload["results"]} == {selected}
    run_dir, = output.iterdir()
    for config in ("skill", "bare"):
        config_dir = run_dir / config
        assert {path.name for path in config_dir.iterdir()} == {selected}
        assert {path.name for path in (config_dir / selected).iterdir()} == {
            "run-1", "run-2",
        }
        for repeat in ("run-1", "run-2"):
            timing = config_dir / selected / repeat / "timing.json"
            assert json.loads(timing.read_text(encoding="utf-8"))["case_id"] == selected


def test_portable_id_length_boundary_is_accepted(tmp_path):
    case_id = "A" * 255
    manifest = tmp_path / "cases.json"
    manifest.write_text(json.dumps([{"id": case_id}]), encoding="utf-8")

    assert run_evals.load_cases(manifest) == [{"id": case_id}]
