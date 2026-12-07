#!/usr/bin/env python3
"""Unit and CLI tests for eng/release_handoff_v3.py (AD-5/AD-7/AD-15 handoff v3 & publisher artifacts)."""

from __future__ import annotations

import copy
import hashlib
import io
import json
import pathlib
import stat
import struct
import subprocess
import sys
import tempfile
import unittest
import warnings
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "eng"))
sys.path.insert(0, str(pathlib.Path(__file__).parent))

import dependency_graph as dg  # noqa: E402
import dependency_handoff as dh  # noqa: E402
import release_handoff_v3 as hv3  # noqa: E402
import test_dependency_handoff as handoff_fixtures  # noqa: E402


def _write_zip(path: pathlib.Path, entries: list[tuple[str, bytes]], *, compress: int = zipfile.ZIP_STORED) -> str:
    with zipfile.ZipFile(path, "w", compression=compress) as zf:
        for name, raw in entries:
            info = zipfile.ZipInfo(name, date_time=(1980, 1, 1, 0, 0, 0))
            info.create_system = 3
            info.external_attr = (stat.S_IFREG | 0o600) << 16
            zf.writestr(info, raw, compress_type=compress)
    return hashlib.sha256(path.read_bytes()).hexdigest()


def make_release_evaluator(candidate: str, *, reusable_commit: str | None = None) -> dict:
    ev = {
        "caller": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
            "commit": candidate,
            "blob_sha256": "e" * 64,
        },
        "reusable": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_PUBLISH_WORKFLOW_PATH,
            "commit": candidate if reusable_commit is None else reusable_commit,
            "blob_sha256": "d" * 64,
        },
        "actions": [
            {
                "repository": "github.com/hexalith/hexalith.builds",
                "path": "Github/publish-domain-release/action.yml",
                "commit": "5" * 40,
                "blob_sha256": "f" * 64,
            }
        ],
    }
    ev["definition_digest"] = hv3.canonical_digest(ev)
    return ev


def make_policy_for_evaluators(ci_eval: dict, rel_eval: dict, *, prior_reusable_commit: str = "4" * 40) -> dict:
    ci_row = {
        "stage": "ci",
        "caller": {
            "repository": ci_eval["caller"]["repository"],
            "workflow_path": ci_eval["caller"]["workflow_path"],
            "blob_sha256": ci_eval["caller"]["blob_sha256"],
        },
        "reusable": ci_eval["reusable"],
        "actions": ci_eval["actions"],
    }
    ci_row["closure_digest"] = hv3.canonical_digest(ci_row)

    rel_reusable = dict(rel_eval["reusable"])
    rel_reusable["commit"] = prior_reusable_commit
    rel_row = {
        "stage": "release",
        "caller": {
            "repository": rel_eval["caller"]["repository"],
            "workflow_path": rel_eval["caller"]["workflow_path"],
            "blob_sha256": rel_eval["caller"]["blob_sha256"],
        },
        "reusable": rel_reusable,
        "actions": rel_eval["actions"],
    }
    rel_row["closure_digest"] = hv3.canonical_digest(rel_row)
    return {
        "evaluator_authorizations": {
            "ci": [ci_row],
            "release": [rel_row],
            "post_release": [],
            "incident_recovery": [],
        }
    }


def make_handoff_v3(
    *,
    ci_handoff: dict,
    ci_raw: bytes,
    run_id: int = 100,
    run_attempt: int = 1,
    published: bool = True,
    publication_started: bool = True,
    gate: str | None = "true",
    prepublication_denial: str | None = None,
    job_results: dict[str, str] | None = None,
    version: str | None = "1.2.3",
    include_quality: bool = True,
) -> dict:
    candidate = ci_handoff["run"]["candidate"]
    if job_results is None:
        if published:
            job_results = {
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "success",
            }
        else:
            job_results = {
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "skipped",
            }
    conclusion = hv3.project_job_results_conclusion(job_results)
    builder_ok = job_results["build-publication-candidate"] == "success"
    pub_cand = (
        {
            "artifact_name": f"publication-candidate-{run_id}-{run_attempt}",
            "artifact_id": 501,
            "run_id": run_id,
            "run_attempt": run_attempt,
            "archive_sha256": "1" * 64,
            "descriptor_sha256": "2" * 64,
        }
        if builder_ok
        else None
    )
    pub_started_art = (
        {
            "artifact_name": f"publication-started-{run_id}-{run_attempt}",
            "artifact_id": 502,
            "archive_sha256": "3" * 64,
        }
        if publication_started
        else None
    )
    pub_ev = (
        {
            "artifact_name": f"release-publisher-evidence-{run_id}-{run_attempt}",
            "artifact_id": 503,
            "run_id": run_id,
            "run_attempt": run_attempt,
            "archive_sha256": "4" * 64,
            "result_sha256": "5" * 64,
        }
        if job_results["release"] != "skipped"
        else None
    )
    manifest = (
        {
            "schema": hv3.MANIFEST_V4_SCHEMA,
            "path": hv3.MANIFEST_PATH,
            "sha256": "6" * 64,
            "seal": "7" * 64,
        }
        if published
        else None
    )
    attestation = (
        {
            "status": "attested",
            "bundle": {"path": hv3.PROVENANCE_ATTESTATION_PATH, "sha256": "8" * 64},
            "fallback": None,
        }
        if published
        else None
    )
    assets = (
        [
            {"name": "Hexalith.FrontComposer.1.2.3.nupkg", "sha256": "9" * 64, "size": 1024},
            {"name": "release-evidence.json", "sha256": "6" * 64, "size": 512},
        ]
        if published
        else []
    )
    quality_run = (
        {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.QUALITY_WORKFLOW_PATH,
            "run_id": 99,
            "run_attempt": 1,
            "event": "push",
            "branch": "main",
            "head_sha": candidate,
            "conclusion": "success",
        }
        if include_quality
        else None
    )
    return {
        "schema": hv3.HANDOFF_V3_SCHEMA,
        "release_run": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
            "run_id": run_id,
            "run_attempt": run_attempt,
            "job_results": job_results,
            "conclusion": conclusion,
        },
        "quality_run": quality_run,
        "ci_handoff": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.CI_WORKFLOW_PATH,
            "run_id": ci_handoff["run"]["run_id"],
            "run_attempt": ci_handoff["run"]["run_attempt"],
            "evidence_sha256": hashlib.sha256(ci_raw).hexdigest(),
        },
        "candidate": candidate,
        "dependency_policy": copy.deepcopy(ci_handoff["dependency_policy"]),
        "publication_candidate": pub_cand,
        "publication_started_artifact": pub_started_art,
        "publisher_evidence": pub_ev,
        "release": {
            "mode": hv3.RELEASE_MODE,
            "version": version,
            "tag": f"v{version}" if version is not None else None,
            "github_release_id": 777 if published else None,
            "publication_started": publication_started,
            "published": published,
            "publish_gate_variable": gate,
        },
        "prepublication_denial": prepublication_denial,
        "manifest": manifest,
        "attestation": attestation,
        "assets": assets,
        "evaluator": make_release_evaluator(candidate),
    }


def make_deferred_sentinel(
    *,
    run_id: int = 100,
    run_attempt: int = 1,
    candidate: str | None = "a" * 40,
    gate: str | None = "false",
    publication_started: bool = False,
    error: str = "no successful push CI handoff found for head_sha",
) -> dict:
    job_results = {
        "verify-source": "failure",
        "verify-release-policy": "skipped",
        "build-publication-candidate": "skipped",
        "release": "skipped",
    }
    return {
        "schema": hv3.DEFERRED_SCHEMA,
        "release_run": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
            "run_id": run_id,
            "run_attempt": run_attempt,
            "job_results": job_results,
            "conclusion": "failure",
        },
        "deferred": True,
        "reason": hv3.DEFERRED_REASON,
        "candidate": candidate,
        "publish_gate_variable": gate,
        "publication_started": publication_started,
        "error": error,
    }


class ReleaseHandoffV3Tests(unittest.TestCase):
    def setUp(self) -> None:
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.work = pathlib.Path(self.tmp.name)
        fixture = handoff_fixtures.HandoffTests()
        self.ci = fixture._ci_handoff()
        self.ci_raw = hv3.canonical_bytes(self.ci)
        self.candidate = self.ci["run"]["candidate"]
        self.release_run_coord = {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
            "run_id": 100,
            "run_attempt": 1,
        }
        self.handoff = make_handoff_v3(ci_handoff=self.ci, ci_raw=self.ci_raw)
        self.policy = make_policy_for_evaluators(self.ci["evaluator"], self.handoff["evaluator"])

    # ------------------------------------------------------------------
    # Valid v3 archive & deferred sentinel archive
    # ------------------------------------------------------------------

    def test_valid_v3_archive_with_exact_ci_copy_and_non_normative_file(self) -> None:
        archive = self.work / "release-verification-handoff-100-1.zip"
        handoff_raw = hv3.canonical_bytes(self.handoff)
        archive_sha = _write_zip(
            archive,
            [
                (hv3.HANDOFF_MEMBER_NAME, handoff_raw),
                (hv3.CI_HANDOFF_MEMBER_NAME, self.ci_raw),
                ("notes/summary.txt", b"non-normative diagnostic"),
            ],
        )
        res = hv3.validate_handoff_archive(
            archive,
            artifact_name="release-verification-handoff-100-1",
            expected_archive_sha256=archive_sha,
            expected_release_run=self.release_run_coord,
            expected_ci_handoff_sha256=hashlib.sha256(self.ci_raw).hexdigest(),
            policy=self.policy,
        )
        self.assertEqual(res["kind"], "v3")
        self.assertEqual(res["archive_sha256"], archive_sha)
        self.assertEqual(res["ci_handoff_sha256"], hashlib.sha256(self.ci_raw).hexdigest())
        self.assertEqual(res["canonical_digest"], hv3.canonical_digest(self.handoff))

    def test_valid_deferred_sentinel_archive_and_head_sha_rules(self) -> None:
        sentinel = make_deferred_sentinel(candidate=self.candidate)
        archive = self.work / "deferred.zip"
        archive_sha = _write_zip(
            archive,
            [(hv3.DEFERRED_MEMBER_NAME, hv3.canonical_bytes(sentinel))],
        )
        res = hv3.validate_handoff_archive(
            archive,
            artifact_name="release-verification-handoff-100-1",
            expected_archive_sha256=archive_sha,
            expected_release_run=self.release_run_coord,
            expected_head_sha=self.candidate,
        )
        self.assertEqual(res["kind"], "deferred")
        self.assertEqual(res["sentinel"]["candidate"], self.candidate)

        # candidate: null MUST be rejected whenever Release API head_sha is valid 40-hex.
        null_cand = make_deferred_sentinel(candidate=None)
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_deferred_sentinel(null_cand, expected_head_sha=self.candidate)

        # candidate: null IS accepted when Release API head_sha is malformed/absent.
        validated = hv3.validate_deferred_sentinel(null_cand, expected_head_sha="0" * 40)
        self.assertIsNone(validated["candidate"])

    # ------------------------------------------------------------------
    # Archive XOR, hash mismatch, and hostile AD-7 ZIP tests
    # ------------------------------------------------------------------

    def test_mixed_and_incomplete_archives_fail_strict_xor(self) -> None:
        handoff_raw = hv3.canonical_bytes(self.handoff)
        sentinel_raw = hv3.canonical_bytes(make_deferred_sentinel(candidate=self.candidate))
        cases = [
            ("both_v3_and_deferred", [
                (hv3.HANDOFF_MEMBER_NAME, handoff_raw),
                (hv3.CI_HANDOFF_MEMBER_NAME, self.ci_raw),
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
            ]),
            ("v3_without_ci", [(hv3.HANDOFF_MEMBER_NAME, handoff_raw)]),
            ("ci_without_v3", [(hv3.CI_HANDOFF_MEMBER_NAME, self.ci_raw)]),
            ("deferred_with_ci", [
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
                (hv3.CI_HANDOFF_MEMBER_NAME, self.ci_raw),
            ]),
            ("neither", [("README.txt", b"hello")]),
        ]
        for label, members in cases:
            with self.subTest(label=label):
                arch = self.work / f"{label}.zip"
                _write_zip(arch, members)
                with self.assertRaises(hv3.HandoffV3Error):
                    hv3.validate_handoff_archive(arch)

    def test_ci_copy_hash_mismatch_rejected(self) -> None:
        arch = self.work / "ci-mismatch.zip"
        tampered_ci = self.ci_raw + b" "
        _write_zip(
            arch,
            [
                (hv3.HANDOFF_MEMBER_NAME, hv3.canonical_bytes(self.handoff)),
                (hv3.CI_HANDOFF_MEMBER_NAME, tampered_ci),
            ],
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(arch)

    def test_duplicate_zip_members_rejected(self) -> None:
        arch = self.work / "dup.zip"
        sentinel_raw = hv3.canonical_bytes(make_deferred_sentinel(candidate=self.candidate))
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", UserWarning)
            with zipfile.ZipFile(arch, "w") as zf:
                zf.writestr(hv3.DEFERRED_MEMBER_NAME, sentinel_raw)
                zf.writestr(hv3.DEFERRED_MEMBER_NAME, sentinel_raw)
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(arch)

    def test_hostile_zip_polyglot_ratio_members_depth_symlink_lfh_mismatch(self) -> None:
        sentinel_raw = hv3.canonical_bytes(make_deferred_sentinel(candidate=self.candidate))

        # 1. Prepended polyglot bytes
        base = self.work / "base.zip"
        _write_zip(base, [(hv3.DEFERRED_MEMBER_NAME, sentinel_raw)])
        prepended = self.work / "prepended.zip"
        raw = base.read_bytes()
        # Shift central directory offset in EOCD by +4 so EOCD parses, leaving 4-byte prefix.
        pos = raw.rfind(b"PK\x05\x06")
        cd_off = struct.unpack_from("<L", raw, pos + 16)[0]
        patched = bytearray(b"JUNK" + raw)
        # Update CD entry's local header offset (+4) and EOCD cd_offset (+4)
        struct.pack_into("<L", patched, 4 + cd_off + 42, 4)
        struct.pack_into("<L", patched, 4 + pos + 16, cd_off + 4)
        prepended.write_bytes(bytes(patched))
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(prepended)

        # 2. Trailing bytes
        trailing = self.work / "trailing.zip"
        trailing.write_bytes(raw + b"TRAIL")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(trailing)

        # 3. Compression ratio > 100:1
        bomb = self.work / "bomb.zip"
        _write_zip(
            bomb,
            [
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
                ("pad.bin", b"\x00" * (200 * 1024)),
            ],
            compress=zipfile.ZIP_DEFLATED,
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(bomb)

        # 4. > 16 members
        too_many = self.work / "too-many.zip"
        entries = [(hv3.DEFERRED_MEMBER_NAME, sentinel_raw)] + [
            (f"f{i}.txt", b"x") for i in range(16)
        ]
        _write_zip(too_many, entries)
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(too_many)

        # 5. Path depth > 8 segments (9 segments)
        deep = self.work / "deep.zip"
        _write_zip(
            deep,
            [
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
                ("a/b/c/d/e/f/g/h/i.txt", b"x"),
            ],
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(deep)

        # 6. Path > 240 bytes
        long_path = self.work / "long-path.zip"
        _write_zip(
            long_path,
            [
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
                ("x" * 241, b"x"),
            ],
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(long_path)

        # 7. Symlink member
        symlink_zip = self.work / "symlink.zip"
        with zipfile.ZipFile(symlink_zip, "w") as zf:
            zf.writestr(hv3.DEFERRED_MEMBER_NAME, sentinel_raw)
            info = zipfile.ZipInfo("link.txt")
            info.create_system = 3
            info.external_attr = (stat.S_IFLNK | 0o777) << 16
            zf.writestr(info, b"/etc/passwd")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(symlink_zip)

        # 8. LFH filename disagrees with CD filename
        lfh_bad = self.work / "lfh-bad.zip"
        buf = bytearray(raw)
        name_pos = buf.find(hv3.DEFERRED_MEMBER_NAME.encode("ascii"))
        buf[name_pos] = ord("X")
        lfh_bad.write_bytes(bytes(buf))
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(lfh_bad)

    # ------------------------------------------------------------------
    # Hostile AD-5 JSON tests
    # ------------------------------------------------------------------

    def test_ad5_rejects_bom_duplicate_keys_floats_unsafe_ints_zero_commit(self) -> None:
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b"\xef\xbb\xbf{}", "bom")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":1,"a":2}', "dup")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":{"k":1,"k":2}}', "nested-dup")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":1.0}', "float")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":NaN}', "nan")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":Infinity}', "inf")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":-1}', "neg")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(f'{{"a":{hv3.MAX_SAFE_INTEGER + 1}}}'.encode("ascii"), "overflow")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.load_ad5_json(b'{"a":1}\n', "trailing-newline", require_canonical=True)
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.require_commit("0" * 40, "zero-oid")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.require_commit("A" * 40, "uppercase")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.require_publish_gate_variable(True, "bool-gate")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.require_timestamp("2026-12-07T10:00:00+00:00", "offset-ts")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.require_timestamp("2026-12-07T10:00:00.000Z", "frac-ts")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.require_timestamp("2026-12-07T10:00:60Z", "leap-ts")

        # Boundary safe int succeeds
        parsed = hv3.load_ad5_json(
            f'{{"a":{hv3.MAX_SAFE_INTEGER}}}'.encode("ascii"), "max-safe", require_canonical=True
        )
        self.assertEqual(parsed["a"], hv3.MAX_SAFE_INTEGER)

    # ------------------------------------------------------------------
    # AD-13 evaluator wire vs policy-lookup golden vectors
    # ------------------------------------------------------------------

    def test_ad13_golden_vectors_match_architecture_spine(self) -> None:
        # CI vector (architecture-gov-1-2026-07-19.md line 715)
        ci_ev = {
            "caller": {
                "repository": hv3.ROOT_REPOSITORY,
                "workflow_path": hv3.CI_WORKFLOW_PATH,
                "commit": "1" * 40,
                "blob_sha256": "a" * 64,
            },
            "reusable": {
                "repository": "github.com/hexalith/hexalith.builds",
                "workflow_path": ".github/workflows/domain-ci.yml",
                "commit": "2" * 40,
                "blob_sha256": "b" * 64,
            },
            "actions": [
                {
                    "repository": "github.com/actions/checkout",
                    "path": "action.yml",
                    "commit": "3" * 40,
                    "blob_sha256": "c" * 64,
                }
            ],
            "definition_digest": "f4a568e1aca329bd82a8dae447ec8c46d994df07014f9a4cb65b532579f50815",
        }
        hv3.validate_evaluator(ci_ev, "ci")
        ci_row = {
            "stage": "ci",
            "caller": {
                "repository": hv3.ROOT_REPOSITORY,
                "workflow_path": hv3.CI_WORKFLOW_PATH,
                "blob_sha256": "a" * 64,
            },
            "reusable": ci_ev["reusable"],
            "actions": ci_ev["actions"],
            "closure_digest": "5efc337aedd2537979f1ed64ac796313422ff4fa08db4c2e507542cae42aa5c5",
        }

        # Release same-repository vector (line 716)
        rel_ev = {
            "caller": {
                "repository": hv3.ROOT_REPOSITORY,
                "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
                "commit": "1" * 40,
                "blob_sha256": "e" * 64,
            },
            "reusable": {
                "repository": hv3.ROOT_REPOSITORY,
                "workflow_path": hv3.RELEASE_PUBLISH_WORKFLOW_PATH,
                "commit": "1" * 40,
                "blob_sha256": "d" * 64,
            },
            "actions": [
                {
                    "repository": "github.com/hexalith/hexalith.builds",
                    "path": "Github/publish-domain-release/action.yml",
                    "commit": "5" * 40,
                    "blob_sha256": "f" * 64,
                }
            ],
            "definition_digest": "24dce1edb7edfe7b46b9514cff6fb8da92765a5d49f2b369c0cc8d3876006d54",
        }
        hv3.validate_evaluator(rel_ev, "release")
        rel_row = {
            "stage": "release",
            "caller": {
                "repository": hv3.ROOT_REPOSITORY,
                "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
                "blob_sha256": "e" * 64,
            },
            "reusable": {
                "repository": hv3.ROOT_REPOSITORY,
                "workflow_path": hv3.RELEASE_PUBLISH_WORKFLOW_PATH,
                "commit": "4" * 40,
                "blob_sha256": "d" * 64,
            },
            "actions": rel_ev["actions"],
            "closure_digest": "27503380e9efe9dfe026c409e190aa514256e04b8d2f58c2f2a468fd606365b5",
        }
        policy = {"evaluator_authorizations": {"ci": [ci_row], "release": [rel_row]}}
        self.assertEqual(hv3.verify_evaluator_authorized(policy, "ci", ci_ev), ci_row)
        self.assertEqual(
            hv3.verify_evaluator_authorized(policy, "release", rel_ev, candidate="1" * 40),
            rel_row,
        )

    # ------------------------------------------------------------------
    # publication-started.v1 & publisher-result.v1 semantics
    # ------------------------------------------------------------------

    def test_publication_started_and_publisher_result_semantics(self) -> None:
        ps = {
            "schema": hv3.PUBLICATION_STARTED_SCHEMA,
            "release_run": self.release_run_coord,
            "candidate": self.candidate,
            "version": "1.2.3-rc.1",
            "tag": "v1.2.3-rc.1",
            "started_at": "2026-12-07T09:00:00Z",
        }
        hv3.validate_publication_started(
            ps, expected_release_run=self.release_run_coord, expected_candidate=self.candidate
        )
        bad_tag = {**ps, "tag": "1.2.3-rc.1"}
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_publication_started(bad_tag)

        # Pre-mutation denial after attestation minting: publication_started stays False.
        pre_denial = {
            "schema": hv3.PUBLISHER_RESULT_SCHEMA,
            "release_run": self.release_run_coord,
            "candidate": self.candidate,
            "prepublication_denial": "classification-blocked",
            "publication_started": False,
            "published": False,
            "github_release_id": None,
            "manifest": None,
            "attestation": {
                "status": "attested",
                "bundle": {"path": hv3.PROVENANCE_ATTESTATION_PATH, "sha256": "8" * 64},
                "fallback": None,
            },
            "assets": [],
        }
        hv3.validate_publisher_result(pre_denial, publisher_conclusion="failure")

        # published=true requires publication_started=true and publisher conclusion=='success'.
        published_ok = {
            "schema": hv3.PUBLISHER_RESULT_SCHEMA,
            "release_run": self.release_run_coord,
            "candidate": self.candidate,
            "prepublication_denial": None,
            "publication_started": True,
            "published": True,
            "github_release_id": 777,
            "manifest": {
                "schema": hv3.MANIFEST_V4_SCHEMA,
                "path": hv3.MANIFEST_PATH,
                "sha256": "6" * 64,
                "seal": "7" * 64,
            },
            "attestation": {
                "status": "approved-unsupported",
                "bundle": None,
                "fallback": {"path": hv3.FALLBACK_AUTH_PATH, "sha256": "8" * 64},
            },
            "assets": [
                {"name": "Hexalith.FrontComposer.1.2.3.nupkg", "sha256": "9" * 64, "size": 1024}
            ],
        }
        hv3.validate_publisher_result(published_ok, publisher_conclusion="success")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_publisher_result(published_ok, publisher_conclusion="failure")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_publisher_result({**published_ok, "publication_started": False})
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_publisher_result({**pre_denial, "publication_started": True})

        # Archive wrappers: publication-started-* & release-publisher-evidence-*
        ps_arch = self.work / "publication-started-100-1.zip"
        ps_sha = _write_zip(ps_arch, [(hv3.PUBLICATION_STARTED_MEMBER_NAME, hv3.canonical_bytes(ps))])
        ps_res = hv3.validate_publication_started_archive(
            ps_arch,
            expected_archive_sha256=ps_sha,
            expected_release_run=self.release_run_coord,
            expected_candidate=self.candidate,
        )
        self.assertEqual(ps_res["publication_started"]["tag"], "v1.2.3-rc.1")

        manifest_bytes = b'{"manifest_schema":"hexalith.release-evidence.v4"}'
        fallback_bytes = b'{"schema":"hexalith.attestation-fallback-authorization.v3"}'
        pr_with_files = copy.deepcopy(published_ok)
        pr_with_files["manifest"]["sha256"] = hashlib.sha256(manifest_bytes).hexdigest()
        pr_with_files["attestation"]["fallback"]["sha256"] = hashlib.sha256(fallback_bytes).hexdigest()
        pe_arch = self.work / "release-publisher-evidence-100-1.zip"
        pe_sha = _write_zip(
            pe_arch,
            [
                (hv3.PUBLISHER_RESULT_MEMBER_NAME, hv3.canonical_bytes(pr_with_files)),
                (hv3.MANIFEST_PATH, manifest_bytes),
                (hv3.FALLBACK_AUTH_PATH, fallback_bytes),
            ],
        )
        pe_res = hv3.validate_publisher_evidence_archive(
            pe_arch,
            expected_archive_sha256=pe_sha,
            expected_release_run=self.release_run_coord,
            expected_candidate=self.candidate,
            publisher_conclusion="success",
        )
        self.assertTrue(pe_res["publisher_result"]["published"])

        # Missing declared manifest in publisher-evidence archive fails closed.
        pe_missing = self.work / "release-publisher-evidence-missing.zip"
        _write_zip(
            pe_missing,
            [
                (hv3.PUBLISHER_RESULT_MEMBER_NAME, hv3.canonical_bytes(pr_with_files)),
                (hv3.FALLBACK_AUTH_PATH, fallback_bytes),
            ],
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_publisher_evidence_archive(pe_missing, publisher_conclusion="success")

    def test_handoff_v3_cross_field_invariants(self) -> None:
        # Case-insensitive asset collision fails.
        bad_assets = copy.deepcopy(self.handoff)
        bad_assets["assets"] = [
            {"name": "A.nupkg", "sha256": "1" * 64, "size": 10},
            {"name": "a.nupkg", "sha256": "2" * 64, "size": 10},
        ]
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_v3(bad_assets)

        # Builder succeeded with null publication_candidate fails.
        missing_pc = copy.deepcopy(self.handoff)
        missing_pc["publication_candidate"] = None
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_v3(missing_pc)

        # publication_started=true without publication_started_artifact fails.
        missing_psa = copy.deepcopy(self.handoff)
        missing_psa["publication_started_artifact"] = None
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_v3(missing_psa)

        # Wrong reported conclusion vs job_results fails.
        bad_conc = copy.deepcopy(self.handoff)
        bad_conc["release_run"]["conclusion"] = "failure"
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_v3(bad_conc)

        # Publisher prepublication_denial with release=='cancelled' (instead of 'failure') fails.
        cancelled_denial = make_handoff_v3(
            ci_handoff=self.ci,
            ci_raw=self.ci_raw,
            published=False,
            publication_started=False,
            gate="true",
            prepublication_denial="classification-blocked",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "cancelled",
            },
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_v3(cancelled_denial)

    def test_v3_archive_enforces_expected_head_sha_and_nonzero_ci_commits(self) -> None:
        archive = self.work / "v3-head-check.zip"
        handoff_raw = hv3.canonical_bytes(self.handoff)
        _write_zip(
            archive,
            [(hv3.HANDOFF_MEMBER_NAME, handoff_raw), (hv3.CI_HANDOFF_MEMBER_NAME, self.ci_raw)],
        )
        # Matching expected_head_sha succeeds; mismatched fails closed.
        res = hv3.validate_handoff_archive(archive, expected_head_sha=self.candidate)
        self.assertEqual(res["kind"], "v3")
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(archive, expected_head_sha="f" * 40)

        # All-zero OID inside ci_handoff dependency_graph edge fails closed.
        zero_ci = copy.deepcopy(self.ci)
        edge = {
            "owner_repository": hv3.ROOT_REPOSITORY,
            "owner_commit": self.candidate,
            "path": "references/Hexalith.Commons",
            "repository": "github.com/hexalith/hexalith.commons",
            "commit": "0" * 40,
            "depth": 1,
        }
        zero_ci["dependency_graph"] = {
            "schema": dg.SCHEMA,
            "root": {"repository": hv3.ROOT_REPOSITORY, "commit": self.candidate},
            "edge_count": 1,
            "edges": [edge],
        }
        zero_ci["dependency_graph"]["graph_digest"] = hv3.canonical_digest(zero_ci["dependency_graph"])
        zero_ci_raw = hv3.canonical_bytes(zero_ci)
        zero_handoff = make_handoff_v3(ci_handoff=zero_ci, ci_raw=zero_ci_raw)
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_v3(zero_handoff, ci_handoff_raw=zero_ci_raw)

        # verify_evaluator_authorized enforces caller.commit == candidate for non-same-repo stages too.
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.verify_evaluator_authorized(
                self.policy, "ci", self.ci["evaluator"], candidate="f" * 40
            )

    def test_dual_eocd_archive_rejected(self) -> None:
        sentinel_raw = hv3.canonical_bytes(make_deferred_sentinel(candidate=self.candidate))
        # Build a legitimate ZIP whose member payload contains a fake EOCD whose declared
        # comment_len reaches exact EOF (wrapping the real EOCD in its comment).
        base = self.work / "dual-eocd-base.zip"
        placeholder = b"PK\x05\x06" + b"\x00" * 18
        _write_zip(
            base,
            [
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
                ("note.bin", placeholder),
            ],
        )
        raw = base.read_bytes()
        fake_pos = raw.find(placeholder)
        self.assertGreater(fake_pos, 0)
        span_to_eof = len(raw) - (fake_pos + 22)
        dual_payload = b"PK\x05\x06" + b"\x00" * 16 + struct.pack("<H", span_to_eof)
        dual_zip = self.work / "dual-eocd.zip"
        _write_zip(
            dual_zip,
            [
                (hv3.DEFERRED_MEMBER_NAME, sentinel_raw),
                ("note.bin", dual_payload),
            ],
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_handoff_archive(dual_zip)

    def test_off_main_deferred_aggregate_conclusion_checked_against_handoff(self) -> None:
        jobs_cancelled = [
            {"name": "custom-branch-verify", "status": "completed", "conclusion": "cancelled"},
            {"name": hv3.JOB_EMIT_HANDOFF, "status": "completed", "conclusion": "success"},
        ]
        # Matching cancelled aggregate succeeds.
        ok = hv3.validate_release_job_topology(
            jobs_cancelled,
            handoff_job_results={
                "verify-source": "cancelled",
                "verify-release-policy": "skipped",
                "build-publication-candidate": "skipped",
                "release": "skipped",
            },
            off_main_deferred=True,
        )
        self.assertTrue(ok.publisher_verified_skipped)
        # Disagreement (jobs cancelled vs handoff failure) fails closed.
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_release_job_topology(
                jobs_cancelled,
                handoff_job_results={
                    "verify-source": "failure",
                    "verify-release-policy": "skipped",
                    "build-publication-candidate": "skipped",
                    "release": "skipped",
                },
                off_main_deferred=True,
            )

    # ------------------------------------------------------------------
    # Artifact squatting defense & 3 skipped-publisher Jobs API shapes
    # ------------------------------------------------------------------

    def test_artifact_squatting_defense_pre_upload_and_post_release(self) -> None:
        # Pre-upload publisher rejects pre-squatted publication-started-* or unexpected name.
        hv3.validate_pre_upload_artifacts(
            [{"name": "publication-candidate-100-1"}],
            run_id=100,
            run_attempt=1,
            stage="publisher",
        )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_pre_upload_artifacts(
                [{"name": "publication-candidate-100-1"}, {"name": "publication-started-100-1"}],
                run_id=100,
                run_attempt=1,
                stage="publisher",
            )
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_pre_upload_artifacts(
                [{"name": "unexpected-artifact"}],
                run_id=100,
                run_attempt=1,
                stage="emit-handoff",
            )

        # Post-release checks created_at >= producing_job.started_at and closed subset.
        started = {
            hv3.JOB_BUILDER: "2026-12-07T09:00:00Z",
            hv3.JOB_PUBLISHER: "2026-12-07T09:05:00Z",
            hv3.JOB_EMIT_HANDOFF: "2026-12-07T09:10:00Z",
        }
        artifacts = [
            {"name": "publication-candidate-100-1", "created_at": "2026-12-07T09:02:00Z"},
            {"name": "publication-started-100-1", "created_at": "2026-12-07T09:06:00Z"},
            {"name": "release-publisher-evidence-100-1", "created_at": "2026-12-07T09:07:00Z"},
            {"name": "release-verification-handoff-100-1", "created_at": "2026-12-07T09:11:00Z"},
        ]
        hv3.validate_run_artifacts(
            artifacts,
            run_id=100,
            run_attempt=1,
            job_started_at=started,
            emit_handoff_conclusion="success",
            publisher_upload_steps={"publication-started": "success", "release-publisher-evidence": "success"},
        )

        # Pre-squatted artifact created before producing job started fails closed.
        squatted = copy.deepcopy(artifacts)
        squatted[1]["created_at"] = "2026-12-07T09:04:59Z"
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_run_artifacts(
                squatted, run_id=100, run_attempt=1, job_started_at=started
            )

    def test_three_verified_skipped_publisher_jobs_api_shapes(self) -> None:
        job_results = {
            "verify-source": "success",
            "verify-release-policy": "success",
            "build-publication-candidate": "success",
            "release": "skipped",
        }
        common = [
            {"name": hv3.JOB_VERIFY_SOURCE, "status": "completed", "conclusion": "success"},
            {"name": hv3.JOB_VERIFY_RELEASE_POLICY, "status": "completed", "conclusion": "success"},
            {"name": hv3.JOB_BUILDER, "status": "completed", "conclusion": "success"},
            {"name": hv3.JOB_EMIT_HANDOFF, "status": "completed", "conclusion": "success"},
        ]

        # Shape (i): inner publisher skipped
        r1 = hv3.validate_release_job_topology(
            common + [{"name": hv3.JOB_PUBLISHER, "status": "completed", "conclusion": "skipped"}],
            handoff_job_results=job_results,
        )
        self.assertTrue(r1.publisher_verified_skipped)
        self.assertEqual(r1.publisher_skip_shape, "inner-skipped")

        # Shape (ii): caller-level release skipped
        r2 = hv3.validate_release_job_topology(
            common + [{"name": hv3.JOB_RELEASE_CALLER, "status": "completed", "conclusion": "skipped"}],
            handoff_job_results=job_results,
        )
        self.assertTrue(r2.publisher_verified_skipped)
        self.assertEqual(r2.publisher_skip_shape, "caller-skipped")

        # Shape (iii): both omitted while handoff job_results['release'] == 'skipped'
        r3 = hv3.validate_release_job_topology(common, handoff_job_results=job_results)
        self.assertTrue(r3.publisher_verified_skipped)
        self.assertEqual(r3.publisher_skip_shape, "omitted-skipped")

        # Duplicate role (both caller and inner present) fails closed.
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_release_job_topology(
                common
                + [
                    {"name": hv3.JOB_RELEASE_CALLER, "status": "completed", "conclusion": "skipped"},
                    {"name": hv3.JOB_PUBLISHER, "status": "completed", "conclusion": "skipped"},
                ],
                handoff_job_results=job_results,
            )

        # Missing publisher without handoff release=='skipped' fails closed.
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_release_job_topology(
                common,
                handoff_job_results={**job_results, "release": "success"},
            )

        # Extra unknown job fails closed.
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_release_job_topology(
                common + [{"name": "rogue-publisher", "status": "completed", "conclusion": "success"}],
                handoff_job_results=job_results,
            )

        # Off-main deferred dispatch: succeeds with zero publication-capable jobs, fails if publisher ran.
        off_main_ok = hv3.validate_release_job_topology(
            [
                {"name": "custom-branch-verify", "status": "completed", "conclusion": "failure"},
                {"name": hv3.JOB_EMIT_HANDOFF, "status": "completed", "conclusion": "success"},
            ],
            off_main_deferred=True,
        )
        self.assertTrue(off_main_ok.publisher_verified_skipped)
        with self.assertRaises(hv3.HandoffV3Error):
            hv3.validate_release_job_topology(
                [
                    {"name": hv3.JOB_PUBLISHER, "status": "completed", "conclusion": "success"},
                    {"name": hv3.JOB_EMIT_HANDOFF, "status": "completed", "conclusion": "success"},
                ],
                off_main_deferred=True,
            )

    # ------------------------------------------------------------------
    # CLI tests for all 5 subcommands
    # ------------------------------------------------------------------

    def _run_cli(self, *args: str) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(ROOT / "eng/release_handoff_v3.py"), *args],
            capture_output=True,
            text=True,
            check=False,
        )

    def test_cli_all_five_subcommands(self) -> None:
        handoff_file = self.work / "handoff.json"
        ci_file = self.work / "ci.json"
        policy_file = self.work / "policy.json"
        deferred_file = self.work / "deferred.json"
        ps_file = self.work / "ps.json"
        pr_file = self.work / "pr.json"
        arch_file = self.work / "handoff.zip"

        handoff_file.write_bytes(hv3.canonical_bytes(self.handoff))
        ci_file.write_bytes(self.ci_raw)
        policy_file.write_bytes(hv3.canonical_bytes(self.policy))
        deferred_file.write_bytes(hv3.canonical_bytes(make_deferred_sentinel(candidate=self.candidate)))
        ps_file.write_bytes(
            hv3.canonical_bytes(
                {
                    "schema": hv3.PUBLICATION_STARTED_SCHEMA,
                    "release_run": self.release_run_coord,
                    "candidate": self.candidate,
                    "version": "1.2.3",
                    "tag": "v1.2.3",
                    "started_at": "2026-12-07T09:00:00Z",
                }
            )
        )
        pr_file.write_bytes(
            hv3.canonical_bytes(
                {
                    "schema": hv3.PUBLISHER_RESULT_SCHEMA,
                    "release_run": self.release_run_coord,
                    "candidate": self.candidate,
                    "prepublication_denial": None,
                    "publication_started": True,
                    "published": True,
                    "github_release_id": 777,
                    "manifest": self.handoff["manifest"],
                    "attestation": self.handoff["attestation"],
                    "assets": self.handoff["assets"],
                }
            )
        )
        arch_sha = _write_zip(
            arch_file,
            [(hv3.HANDOFF_MEMBER_NAME, handoff_file.read_bytes()), (hv3.CI_HANDOFF_MEMBER_NAME, self.ci_raw)],
        )

        # 1. validate-handoff-archive
        p1 = self._run_cli(
            "validate-handoff-archive",
            "--archive",
            str(arch_file),
            "--artifact-name",
            "release-verification-handoff-100-1",
            "--expected-archive-sha256",
            arch_sha,
            "--expected-run-id",
            "100",
            "--expected-run-attempt",
            "1",
            "--policy",
            str(policy_file),
            "--publisher-result",
            str(pr_file),
        )
        self.assertEqual(p1.returncode, 0, p1.stderr)
        self.assertEqual(json.loads(p1.stdout)["kind"], "v3")

        # 2. validate-handoff
        p2 = self._run_cli(
            "validate-handoff",
            "--file",
            str(handoff_file),
            "--ci-handoff",
            str(ci_file),
            "--policy",
            str(policy_file),
        )
        self.assertEqual(p2.returncode, 0, p2.stderr)

        # 3. validate-deferred (success + failure when candidate=null with valid head_sha)
        p3 = self._run_cli(
            "validate-deferred",
            "--file",
            str(deferred_file),
            "--expected-run-id",
            "100",
            "--expected-run-attempt",
            "1",
            "--expected-head-sha",
            self.candidate,
        )
        self.assertEqual(p3.returncode, 0, p3.stderr)
        p3_bad = self._run_cli(
            "validate-deferred",
            "--file",
            str(deferred_file),
            "--expected-head-sha",
            "f" * 40,
        )
        self.assertEqual(p3_bad.returncode, 1)

        # 4. validate-publication-started
        p4 = self._run_cli(
            "validate-publication-started",
            "--file",
            str(ps_file),
            "--expected-run-id",
            "100",
            "--expected-run-attempt",
            "1",
            "--expected-candidate",
            self.candidate,
        )
        self.assertEqual(p4.returncode, 0, p4.stderr)

        # 5. validate-publisher-result (success + fail on non-success conclusion)
        p5 = self._run_cli(
            "validate-publisher-result",
            "--file",
            str(pr_file),
            "--expected-candidate",
            self.candidate,
            "--publisher-conclusion",
            "success",
        )
        self.assertEqual(p5.returncode, 0, p5.stderr)
        p5_bad = self._run_cli(
            "validate-publisher-result",
            "--file",
            str(pr_file),
            "--publisher-conclusion",
            "failure",
        )
        self.assertEqual(p5_bad.returncode, 1)


if __name__ == "__main__":
    unittest.main()
