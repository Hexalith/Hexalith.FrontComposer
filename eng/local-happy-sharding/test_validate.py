"""Small fail-closed controls for the local Happy-path prototype."""
from collections import Counter
import copy
from decimal import Decimal
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import Mock, patch

import run
import validate

COMPAT = run.source_module(run.REPO, "test_compat", "eng/stryker_compat.py")
FINITE = run.source_module(run.REPO, "test_finite", "eng/check-mutation-triage.py")
PATH_A = run.PROJECT + "/Parsing/A.cs"
PATH_B = run.PROJECT + "/Transforms/B.cs"
ROOT_FILE = run.PROJECT + "/FrontComposerGenerator.cs"
SOURCE_TEXT = "1 + 1\n"
CHECKOUT = Path("/exact/workspace")
SOURCE_MAP = dict.fromkeys((PATH_A, PATH_B, ROOT_FILE), SOURCE_TEXT)
TEST_ID = "a" * 64
TEST_FILE = CHECKOUT / validate.TEST_ROOT / "ExampleTests.cs"


def mutant(ident="1", status="Killed", replacement="0", reason=None, covered=None, killed=None):
    entry = {
        "id": ident, "status": status, "mutatorName": "Arithmetic mutation", "replacement": replacement,
        "static": False, "location": {"start": {"line": 1, "column": 1}, "end": {"line": 1, "column": 2}},
        "coveredBy": [] if covered is None else covered,
        "killedBy": [] if killed is None else killed,
    }
    if reason is not None:
        entry["statusReason"] = reason
    return entry


def profile(files):
    return {"schemaVersion": "2", "thresholds": {"high": 80, "low": 80},
            "projectRoot": str(CHECKOUT / run.PROJECT), "testFiles": {str(TEST_FILE): {
                "language": "cs", "source": SOURCE_TEXT,
                "tests": [{"id": TEST_ID, "name": "ExampleTests.Example", "location": mutant()["location"]}],
            }},
            "files": {str(CHECKOUT / p): {"language": "cs", "source": SOURCE_MAP[p], "mutants": entries}
                      for p, entries in files.items()}}


def inventory(files, owned):
    return validate.inspect_inventory(profile(files), CHECKOUT, set(owned), SOURCE_MAP, FINITE, COMPAT)


class InventoryTests(unittest.TestCase):
    def setUp(self):
        self.baseline = inventory({PATH_A: [mutant()], PATH_B: [mutant("2")]}, (PATH_A, PATH_B))

    def test_exact_parity_uses_source_identity_and_exposes_native_status_change(self):
        a = inventory({PATH_A: [mutant("3", "Timeout")]}, [PATH_A])
        b = inventory({PATH_B: [mutant("4")]}, [PATH_B])
        owned, result = validate.reconcile(self.baseline, [a, b], {PATH_A, PATH_B})
        self.assertTrue(result["passed"])
        self.assertFalse(result["exact_status_parity"])
        self.assertEqual({row["id"] for row in owned.values()}, {"3", "4"})
        self.assertEqual([(r["baseline_id"], r["baseline_status"], r["shard_id"], r["shard_status"])
                          for r in result["status_changes"]], [("1", "Killed", "3", "Timeout")])
        self.assertEqual([(r["baseline_id"], r["shard_id"]) for r in result["native_id_differences_not_rebound"]],
                         [("1", "3"), ("2", "4")])

    def test_missing_owned_mutant_rejected(self):
        _, result = validate.reconcile(self.baseline, [inventory({PATH_A: [mutant()]}, [PATH_A]),
                                                       inventory({PATH_B: []}, [PATH_B])], {PATH_A, PATH_B})
        self.assertFalse(result["passed"])
        self.assertEqual([(e["type"], e["path"]) for e in result["issues"]], [("missing_owned_mutant", PATH_B)])

    def test_additional_mutant_rejected(self):
        a = inventory({PATH_A: [mutant(), mutant("9", replacement="2")]}, [PATH_A])
        b = inventory({PATH_B: [mutant("2")]}, [PATH_B])
        _, result = validate.reconcile(self.baseline, [a, b], {PATH_A, PATH_B})
        self.assertFalse(result["passed"])
        self.assertEqual([e["type"] for e in result["issues"]], ["additional_owned_mutant"])

    def test_duplicate_native_id_across_files_rejected_even_for_metadata(self):
        with self.assertRaisesRegex(ValueError, "duplicate native ID"):
            inventory({PATH_A: [mutant()], ROOT_FILE: [mutant(status="Ignored", reason=validate.FILTERED)]}, [PATH_A])

    def test_duplicate_canonical_key_rejected_even_under_distinct_ids(self):
        with self.assertRaisesRegex(ValueError, "Duplicate canonical"):
            inventory({PATH_A: [mutant(), mutant("2")]}, [PATH_A])

    def test_duplicate_owned_occurrences_across_shards_rejected(self):
        a = inventory({PATH_A: [mutant()]}, [PATH_A])
        b = inventory({PATH_A: [mutant("2")], PATH_B: [mutant("3")]}, (PATH_A, PATH_B))
        _, result = validate.reconcile(self.baseline, [a, b], {PATH_A, PATH_B})
        self.assertFalse(result["passed"])
        self.assertEqual([e["type"] for e in result["issues"]], ["duplicate_owned_occurrence"])

    def test_wrong_owner_execution_and_unfiltered_status_rejected(self):
        for status in ("Killed", "Survived", "Timeout", "NoCoverage", "Ignored"):
            with self.subTest(status=status), self.assertRaisesRegex(ValueError, "Wrong-owner"):
                inventory({PATH_B: [mutant(status=status)]}, [PATH_A])

    def test_observed_only_metadata_preserves_coverage_but_never_enters_aggregate(self):
        known = inventory({PATH_A: [mutant()], PATH_B: [mutant("2")],
                           ROOT_FILE: [mutant("9", "CompileError", reason="Mutant caused compile errors")]},
                          (PATH_A, PATH_B))
        a = inventory({PATH_A: [mutant()], PATH_B: [mutant("2", "Ignored", reason=validate.FILTERED, covered=[TEST_ID])],
                       ROOT_FILE: [mutant("9", "CompileError", reason="Mutant caused compile errors")]}, [PATH_A])
        b = inventory({PATH_B: [mutant("2")],
                       ROOT_FILE: [mutant("9", "CompileError", reason="Mutant caused compile errors")]}, [PATH_B])
        joined, result = validate.reconcile(known, [a, b], {PATH_A, PATH_B})
        self.assertTrue(result["passed"])
        self.assertEqual(Counter(row["status"] for row in a["metadata"].values()), {"Ignored": 1, "CompileError": 1})
        self.assertEqual([row["id"] for row in joined.values()], ["1", "2"])

    def test_additional_nonowner_metadata_is_rejected_if_absent_from_baseline(self):
        a = inventory({PATH_A: [mutant()], ROOT_FILE: [mutant("9", "Ignored", reason=validate.FILTERED)]}, [PATH_A])
        b = inventory({PATH_B: [mutant("2")]}, [PATH_B])
        _, result = validate.reconcile(self.baseline, [a, b], {PATH_A, PATH_B})
        self.assertEqual([e["type"] for e in result["issues"]], ["additional_observed_metadata"])

    def test_out_of_target_metadata_must_be_witnessed_unchanged_in_each_report(self):
        flagged = mutant("9", "CompileError", reason="Mutant caused compile errors")
        known = inventory({PATH_A: [mutant()], PATH_B: [mutant("2")], ROOT_FILE: [flagged]}, (PATH_A, PATH_B))
        a = inventory({PATH_A: [mutant()]}, [PATH_A])
        b = inventory({PATH_B: [mutant("2")], ROOT_FILE: [mutant("9", "Ignored", reason=validate.FILTERED)]}, [PATH_B])
        _, result = validate.reconcile(known, [a, b], {PATH_A, PATH_B})
        self.assertEqual([(e["type"], e["shard"]) for e in result["issues"]],
                         [("missing_out_of_target_metadata", 1), ("changed_out_of_target_metadata_status", 2)])

    def test_compile_metadata_shape_is_strict(self):
        valid = mutant("2", "CompileError", reason="Mutant caused compile errors")
        for changed in ({"coveredBy": ["a"]}, {"killedBy": ["a"]}, {"statusReason": ""}, {"coveredBy": None}):
            with self.subTest(changed=changed), self.assertRaisesRegex(ValueError, "Invalid final|Unqualified"):
                inventory({PATH_B: [{**valid, **changed}]}, [PATH_A])

    def test_unselected_placeholder_is_allowed_but_not_for_owner(self):
        native = profile({PATH_A: [mutant()], PATH_B: []})
        native["files"][str(CHECKOUT / PATH_B)] = validate.PLACEHOLDER
        result = validate.inspect_inventory(native, CHECKOUT, {PATH_A}, SOURCE_MAP, FINITE, COMPAT)
        self.assertEqual(len(result["owned"]), 1)
        with self.assertRaisesRegex(ValueError, "Owned file became"):
            validate.inspect_inventory(native, CHECKOUT, {PATH_A, PATH_B}, SOURCE_MAP, FINITE, COMPAT)

    def test_source_mismatch_fails_even_with_known_native_id(self):
        native = profile({PATH_A: [mutant()]})
        native["files"][str(CHECKOUT / PATH_A)]["source"] = "2"
        with self.assertRaisesRegex(ValueError, "source mismatch"):
            validate.inspect_inventory(native, CHECKOUT, {PATH_A}, SOURCE_MAP, FINITE, COMPAT)

    def test_native_test_inventory_matches_across_different_checkout_roots_and_test_ids(self):
        baseline = profile({PATH_A: [mutant()]})["testFiles"]
        second = Path("/other/checkout")
        shard = {str(second / validate.TEST_ROOT / TEST_FILE.name): copy.deepcopy(baseline[str(TEST_FILE)])}
        shard_rows = next(iter(shard.values()))["tests"]
        shard_rows[0]["id"] = "b" * 64
        expected, baseline_ids = validate.native_test_inventory(baseline, CHECKOUT, FINITE, COMPAT)
        actual, shard_ids = validate.native_test_inventory(shard, second, FINITE, COMPAT)
        self.assertEqual(expected, actual)
        self.assertNotEqual(baseline_ids, shard_ids)
        shard_rows[0]["name"] = "ExampleTests.Different"
        changed, _ = validate.native_test_inventory(shard, second, FINITE, COMPAT)
        self.assertNotEqual(expected, changed)

    def test_rejects_malformed_duplicate_and_missing_discovered_tests(self):
        files = profile({PATH_A: [mutant()]})["testFiles"]
        original = files[str(TEST_FILE)]["tests"][0]
        for rows, reason in (([{"id": TEST_ID}], "Malformed"), ([original, original], "duplicate"),
                             ([], "no discovered")):
            with self.subTest(rows=rows), self.assertRaisesRegex(ValueError, reason):
                files[str(TEST_FILE)]["tests"] = rows
                validate.native_test_inventory(files, CHECKOUT, FINITE, COMPAT)

    def test_coverage_and_kill_ids_must_point_to_discovered_tests(self):
        for covered, killed in ((["b" * 64], []), ([], ["b" * 64]), ([TEST_ID, TEST_ID], [])):
            with self.subTest(covered=covered, killed=killed), self.assertRaisesRegex(ValueError, "native test IDs"):
                inventory({PATH_A: [mutant(covered=covered, killed=killed)]}, [PATH_A])
        self.assertIn(TEST_ID, inventory({PATH_A: [mutant(covered=[TEST_ID], killed=[TEST_ID])]}, [PATH_A])["test_ids"])

    def test_score_uses_count_weighting_and_pinned_status_membership(self):
        arm_a = [mutant("0", "Timeout"), mutant("1", "NoCoverage"), mutant("2", "Ignored")]
        arm_b = [mutant(str(i)) for i in range(3, 10)] + [mutant("10", "Survived"), mutant("11", "CompileError")]
        scores = [validate.scoring(arm) for arm in (arm_a, arm_b)]
        self.assertFalse(scores[0]["passes_floor"])
        self.assertTrue(scores[1]["passes_floor"])
        combined = validate.scoring(arm_a + arm_b)
        self.assertEqual((combined["detected"], combined["valid"], combined["percentage"]), (8, 10, 80))
        self.assertTrue(combined["passes_floor"])

    def test_process_must_finish_and_preserve_exit_independently_of_score(self):
        owned = {("a",): mutant(status="Survived"), ("b",): mutant("2", "NoCoverage")}
        log = {"executed": {"1"}, "score": Decimal(0), "saw_break": True}
        self.assertFalse(validate.verify_process(log, {"exit_code": 2}, owned, 80)["passes_floor"])
        with self.assertRaisesRegex(ValueError, "Process exit"):
            validate.verify_process(log, {"exit_code": 0}, owned, 80)
        with self.assertRaisesRegex(ValueError, "native ID sets"):
            validate.verify_process({**log, "executed": {"1", "3"}}, {"exit_code": 2}, owned, 80)


class ProvenanceTests(unittest.TestCase):
    def test_shard_wall_limit_is_strict(self):
        arms = {arm: {"elapsed_seconds": duration} for arm, duration in
                (("baseline", 20000), ("shard-1", 17999.99), ("shard-2", 18000))}
        self.assertFalse(validate.shard_timing(arms)["passed"])
        arms["shard-2"]["elapsed_seconds"] -= 0.01
        self.assertTrue(validate.shard_timing(arms)["passed"])

    def test_ignored_method_options_require_exact_shape_and_count(self):
        expected = [validate.IGNORED_METHOD_SHAPE] * 3
        validate.verify_ignored_methods(expected, 3)
        for rows in (expected[:2], [*expected[:2], {**expected[0], "RightToLeft": 0}],
                     [*expected[:2], {**expected[0], "Extra": "value"}]):
            with self.subTest(rows=rows), self.assertRaisesRegex(ValueError, "IgnoredMethods"):
                validate.verify_ignored_methods(rows, 3)

    def test_runner_requires_exact_direct_builds_and_no_effective_catalog_override(self):
        source_pin = "a" * 40
        compat = Mock()
        compat.TEST_PROJECT = COMPAT.TEST_PROJECT
        compat.canonical.side_effect = COMPAT.canonical
        with tempfile.TemporaryDirectory() as directory:
            source = Path(directory).resolve()
            builds = source / run.BUILDS
            catalog = builds / run.CATALOG
            catalog.parent.mkdir(parents=True)
            dev_catalog = b"<Project/>"
            effective = {"DirectoryPackagesPropsPath": str(source / "Directory.Packages.props"),
                         "ImportDirectoryPackagesProps": "true", "Hexalith1BuildPackageProps": str(catalog),
                         "HexalithVersionsLoaded": "true", "MSBuildAllProjects": str(catalog)}
            git_values = {
                "ls-tree": f"160000 commit {source_pin}\t{run.BUILDS}\n".encode(),
                "rev-parse": f"{builds}\n{source_pin}\n".encode(),
                "status": b"",
                "show": dev_catalog,
            }
            compat.git.side_effect = lambda _, cmd, *args: git_values[cmd]
            with self.assertRaisesRegex(ValueError, "Missing or incorrect direct Builds"):
                run.runner_catalog_preflight(compat, source)
            catalog.write_bytes(dev_catalog)
            with patch.object(run.subprocess, "check_output") as msbuild:
                msbuild.return_value = json.dumps({"Properties": effective}).encode()
                run.runner_catalog_preflight(compat, source)
                self.assertEqual(msbuild.call_count, 2)
                for key in ("DirectoryPackagesPropsPath", "Hexalith1BuildPackageProps", "MSBuildAllProjects"):
                    bad = {**effective, key: "/other/Directory.Packages.props"}
                    msbuild.return_value = json.dumps({"Properties": bad}).encode()
                    with self.subTest(key=key), self.assertRaisesRegex(ValueError, "catalog override"):
                        run.runner_catalog_preflight(compat, source)
            catalog.write_bytes(b"<Project>changed</Project>")
            with self.assertRaisesRegex(ValueError, "catalog is dirty"):
                run.runner_catalog_preflight(compat, source)

    def test_completion_receipt_detects_every_changed_member(self):
        with tempfile.TemporaryDirectory() as directory:
            scratch = Path(directory).resolve()
            files = {name: scratch / name for name in ("json", "html", "config", "invocation", "log")}
            for path in files.values():
                path.write_bytes(b"original")
            receipt_path = scratch / "completion.json"
            receipt = run.completion(COMPAT, scratch, arm="shard-1", exit_code=0, elapsed=4.2, files=files)
            COMPAT.save_json(receipt_path, receipt)
            self.assertEqual(validate.verify_completion(COMPAT, scratch, "shard-1", receipt_path,
                                                        files)["elapsed_seconds"], 4.2)
            for name, path in files.items():
                with self.subTest(name=name), self.assertRaisesRegex(ValueError, "captured file bytes"):
                    path.write_bytes(b"tampered")
                    validate.verify_completion(COMPAT, scratch, "shard-1", receipt_path, files)
                path.write_bytes(b"original")
            COMPAT.save_json(receipt_path, {**receipt, "exit_code": 7})
            with self.assertRaisesRegex(ValueError, "completion"):
                validate.verify_completion(COMPAT, scratch, "shard-1", receipt_path, files)

    def test_baseline_receipt_disagrees_with_independent_build_source_config_or_binary(self):
        expected = {"source_commit": run.SOURCE, "config_sha256": "a", "invoked_dll_sha256": "b",
                    "build": {"build_digest": "c"}}
        wrapper = Mock()
        wrapper.invocation.return_value = ([], expected)
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory).resolve()
            files = {"invocation": root / "invocation.json", "verified_invocation": root / "verified.json"}
            COMPAT.save_json(files["verified_invocation"], expected)
            COMPAT.save_json(files["invocation"], expected)
            self.assertEqual(validate.verify_baseline_invocation(root, wrapper, root, {}, files), expected)
            for key, value in (("source_commit", "other"), ("config_sha256", "other"),
                               ("invoked_dll_sha256", "other"), ("build", {"build_digest": "other"})):
                with self.subTest(key=key), self.assertRaisesRegex(ValueError, "Original baseline invocation"):
                    COMPAT.save_json(files["invocation"], {**expected, key: value})
                    validate.verify_baseline_invocation(root, wrapper, root, {}, files)

    def test_json_html_pair_fails_on_partial_or_changed_embedding(self):
        with tempfile.TemporaryDirectory() as directory:
            scratch = Path(directory).resolve()
            files = {name: scratch / ("report." + name) for name in ("json", "html")}
            native = profile({PATH_A: [mutant(replacement="<")], PATH_B: []})
            COMPAT.save_json(files["json"], native)

            def html(report):
                payload = json.dumps(report).replace("<", '<" + "')
                return ("<!DOCTYPE html><html><mutation-test-report-app ignored>\n            app.report = " + payload
                        + ";\n\n            function updateTheme(){}</html>")

            files["html"].write_text(html(native), encoding="utf-8")
            self.assertEqual(validate.verified_pair(files), native)
            changed = copy.deepcopy(native)
            changed["files"][str(CHECKOUT / PATH_A)]["mutants"][0]["status"] = "Survived"
            files["html"].write_text(html(changed), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "differs"):
                validate.verified_pair(files)
            files["html"].write_text(html(native).removesuffix("</html>"), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "partial"):
                validate.verified_pair(files)

    def test_historical_pairing_prefers_ordinary_start_allows_zero_and_static_fallback(self):
        durations = run.historical_durations([
            "[23:59:54 DBG] MtpRunner-1: Wrote mutant ID 1 to memory-mapped file path\n",
            "[23:59:57 DBG] MtpRunner-1: Testing mutant(s) [1] with active mutation ID: 1\n",
            "[23:59:59 DBG] Test run for 1: mutation is success \n",
            "[00:00:00 DBG] MtpRunner-0: Wrote mutant ID 2 to memory-mapped file path\n",
            "[00:00:00 DBG] Test run for 2: mutation is failed \n",
        ])
        self.assertEqual(durations, {"1": 2, "2": 0})
        with self.assertRaisesRegex(ValueError, "Unpaired historical"):
            run.historical_durations(["[00:00:00 DBG] Test run for 3: mutation is failed \n"])

    def test_shard_changes_only_positive_selectors_and_cli_break(self):
        config = validate.original_config(run.REPO)
        derived = run.shard_config(config, [PATH_A])
        original_section = config["stryker-config"]
        section = derived["stryker-config"]
        self.assertEqual(section["mutate"], ["Parsing/A.cs", *(m for m in original_section["mutate"] if m.startswith("!"))])
        self.assertEqual(section["thresholds"], {"high": 80, "low": 80, "break": 0})
        self.assertEqual({k: v for k, v in section.items() if k not in {"mutate", "thresholds"}},
                         {k: v for k, v in original_section.items() if k not in {"mutate", "thresholds"}})
        self.assertEqual(original_section["thresholds"]["break"], 80)


if __name__ == "__main__":
    unittest.main()
