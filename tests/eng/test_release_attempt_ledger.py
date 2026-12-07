#!/usr/bin/env python3
"""Unit, precedence-matrix, and CLI tests for eng/release_attempt_ledger.py (AD-15/AD-18)."""

from __future__ import annotations

import copy
import hashlib
import json
import pathlib
import subprocess
import sys
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "eng"))
sys.path.insert(0, str(pathlib.Path(__file__).parent))

import release_attempt_ledger as ral  # noqa: E402
import release_handoff_v3 as hv3  # noqa: E402
import test_dependency_handoff as handoff_fixtures  # noqa: E402
import test_release_handoff_v3 as hv3_fixtures  # noqa: E402


def make_post_release_evaluator(commit: str = "a" * 40) -> dict:
    ev = {
        "caller": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.POST_RELEASE_WORKFLOW_PATH,
            "commit": commit,
            "blob_sha256": "c" * 64,
        },
        "reusable": None,
        "actions": [
            {
                "repository": "github.com/hexalith/hexalith.builds",
                "path": "Github/verify-release-evidence/action.yml",
                "commit": "6" * 40,
                "blob_sha256": "b" * 64,
            }
        ],
    }
    ev["definition_digest"] = hv3.canonical_digest(ev)
    return ev


def make_env_protection(
    *,
    observed_at: str = "2026-12-07T09:30:00Z",
    can_admins_bypass: bool = False,
    prevent_self_review: bool = True,
    reviewers: list[dict] | None = None,
    dbp: dict | None = None,
    dbp_is_null: bool = False,
) -> dict:
    if reviewers is None:
        reviewers = [{"type": "User", "id": 1001, "login": "Alice", "slug": None}]
    if dbp_is_null:
        branch_policy = None
    elif dbp is None:
        branch_policy = {
            "protected_branches": False,
            "custom_branch_policies": True,
            "policies": [{"name": "main", "type": "branch"}],
        }
    else:
        branch_policy = dbp
    return {
        "name": "production",
        "observed_at": observed_at,
        "required_reviewers": reviewers,
        "prevent_self_review": prevent_self_review,
        "can_admins_bypass": can_admins_bypass,
        "deployment_branch_policy": branch_policy,
    }


def make_actors(
    *,
    dispatching_actor: str = "Alice",
    triggering_actor: str = "Alice",
    review_state: str = "approved",
    approvers: list[str] | None = None,
    observed_at: str = "2026-12-07T09:30:00Z",
    env_is_null: bool = False,
) -> dict:
    if env_is_null:
        env = None
    else:
        if approvers is None:
            approvers = ["Bob"] if review_state in {"approved", "unexpected-approval"} else []
        env = {
            "name": "production",
            "review_state": review_state,
            "approvers": sorted(approvers, key=lambda s: (s.lower(), s)),
            "approval_observed_at": observed_at,
        }
    return {
        "dispatching_actor": dispatching_actor,
        "triggering_actor": triggering_actor,
        "environment": env,
    }


class ReleaseAttemptLedgerTests(unittest.TestCase):
    def setUp(self) -> None:
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.work = pathlib.Path(self.tmp.name)
        fixture = handoff_fixtures.HandoffTests()
        self.ci = fixture._ci_handoff()
        self.ci_raw = hv3.canonical_bytes(self.ci)
        self.candidate = self.ci["run"]["candidate"]
        self.post_eval = make_post_release_evaluator(self.candidate)
        self.release_run = {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
            "run_id": 200,
            "run_attempt": 1,
            "conclusion": "success",
        }
        self.verification_run = {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.POST_RELEASE_WORKFLOW_PATH,
            "run_id": 300,
            "run_attempt": 1,
            "conclusion": "success",
        }
        self.env_prot = make_env_protection()
        self.owners_two = ["alice", "bob"]
        self.owners_one = ["alice"]
        self.authority = {
            "policy_commit": self.ci["dependency_policy"]["commit"],
            "policy_sha256": self.ci["dependency_policy"]["sha256"],
        }

    def _base_v3_handoff(self, **kwargs) -> dict:
        defaults = dict(ci_handoff=self.ci, ci_raw=self.ci_raw, run_id=200, run_attempt=1)
        defaults.update(kwargs)
        return hv3_fixtures.make_handoff_v3(**defaults)

    def _compliant_record(self, *, ver_run_id: int = 300, rel_attempt: int = 1) -> dict:
        handoff = self._base_v3_handoff(run_attempt=rel_attempt, published=True, publication_started=True, gate="true")
        return ral.classify_attempt(
            release_run={**self.release_run, "run_attempt": rel_attempt},
            verification_run={**self.verification_run, "run_id": ver_run_id},
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff),
            external_inspection=ral.ExternalInspection(
                github_found=True,
                nuget_found=True,
                conclusive=True,
                github_verified=True,
                nuget_bytes_verified=True,
                repository_signatures_verified=True,
            ),
            publication_started=True,
            published=True,
            publisher_conclusion="success",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            manifest_verified=True,
            attestation_verified=True,
            published_bytes_verified=True,
            repository_signatures_verified=True,
            actors=make_actors(dispatching_actor="Alice", triggering_actor="Alice", review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )

    # ------------------------------------------------------------------
    # Shared Priority 1 regression fixture (reusable by 17.8)
    # ------------------------------------------------------------------

    def test_shared_priority1_regression_fixture(self) -> None:
        rec = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="missing", error="archive missing"),
            publication_started=True,
            external_inspection=ral.ExternalInspection(
                github_found=False, nuget_found=False, conclusive=True
            ),
            actors=None,
            environment_protection=None,
            candidate_head_sha=self.candidate,
            publish_gate_variable="true",
        )
        self.assertEqual(rec["disposition"], "partial-publish-incident")
        self.assertEqual(rec["incident"], {"kind": "partial-publish-incident", "phase": "publisher"})
        self.assertIsNone(rec["prepublication_denial"])
        self.assertEqual(set(rec.keys()), ral.LEDGER_RECORD_KEYS)
        self.assertEqual(len(rec), 19)

    # ------------------------------------------------------------------
    # Priority 1: compliant-candidate & all 5 partial-publish-incident triggers
    # ------------------------------------------------------------------

    def test_compliant_candidate_and_priority1_triggers_and_phases(self) -> None:
        # Full compliant-candidate
        ok = self._compliant_record()
        self.assertEqual(ok["disposition"], "compliant-candidate")
        self.assertIsNone(ok["incident"])
        self.assertTrue(ok["published"])
        self.assertEqual(ok["tag"], "v1.2.3")

        # Trigger (b): external bytes found even though publication_started=False -> publisher
        handoff_unpub = self._base_v3_handoff(published=False, publication_started=False, gate="true")
        rec_b = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_unpub),
            external_inspection=ral.ExternalInspection(github_found=True, nuget_found=False, conclusive=True),
            publication_started=False,
            published=False,
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_b["disposition"], "partial-publish-incident")
        self.assertEqual(rec_b["incident"], {"kind": "partial-publish-incident", "phase": "publisher"})

        # Trigger (c): inconclusive external inspection after non-skipped publisher -> publisher
        rec_c = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_unpub),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=False),
            publication_started=False,
            published=False,
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_c["disposition"], "partial-publish-incident")
        self.assertEqual(rec_c["incident"]["phase"], "publisher")

        # Trigger (d): published=True while publication_started=False -> publisher
        rec_d = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="missing", error="missing"),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            publication_started=False,
            published=True,
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
        )
        self.assertEqual(rec_d["disposition"], "partial-publish-incident")
        self.assertEqual(rec_d["incident"]["phase"], "publisher")

        # Trigger (e): publisher success + non-null plan + gate=='true' while published=False -> publisher
        rec_e = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_unpub),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            publication_started=False,
            published=False,
            publisher_conclusion="success",
            publisher_verified_skipped=False,
            release_plan_present=True,
            publish_gate_variable="true",
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_e["disposition"], "partial-publish-incident")
        self.assertEqual(rec_e["incident"]["phase"], "publisher")

        # P1 github-release phase vs nuget phase (and tie-break: github-release < nuget)
        handoff_pub = self._base_v3_handoff(published=True, publication_started=True, gate="true")
        rec_gh = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_pub),
            external_inspection=ral.ExternalInspection(
                github_found=True,
                nuget_found=True,
                conclusive=True,
                github_verified=False,
                github_issue=True,
                nuget_issue=True,
            ),
            publication_started=True,
            published=True,
            publisher_conclusion="success",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            manifest_verified=True,
            attestation_verified=True,
            published_bytes_verified=False,
            repository_signatures_verified=False,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_gh["disposition"], "partial-publish-incident")
        self.assertEqual(rec_gh["incident"]["phase"], "github-release")

        rec_nuget = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_pub),
            external_inspection=ral.ExternalInspection(
                github_found=True,
                nuget_found=True,
                conclusive=True,
                github_verified=True,
                github_issue=False,
                nuget_issue=True,
            ),
            publication_started=True,
            published=True,
            publisher_conclusion="success",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            manifest_verified=True,
            attestation_verified=True,
            published_bytes_verified=True,
            repository_signatures_verified=False,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_nuget["disposition"], "partial-publish-incident")
        self.assertEqual(rec_nuget["incident"]["phase"], "nuget")

    # ------------------------------------------------------------------
    # Priority 2 (deferred) & Deferred + unexpected-approval (P5)
    # ------------------------------------------------------------------

    def test_deferred_sentinel_priority2_and_unexpected_approval_priority5(self) -> None:
        sentinel = hv3_fixtures.make_deferred_sentinel(run_id=200, run_attempt=1, candidate=self.candidate)

        # Valid deferred sentinel -> P2 deferred-no-ci-handoff (even with transient actors:None outage)
        rec = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="deferred", sentinel=sentinel),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            verify_source_conclusion="failure",
            ci_handoff_exists_for_candidate=False,
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=None,
            environment_protection=None,
        )
        self.assertEqual(rec["disposition"], "deferred-no-ci-handoff")
        self.assertEqual(rec["incident"], {"kind": "deferred-no-ci-handoff", "phase": "ci-authentication"})
        self.assertEqual(rec["candidate"], self.candidate)

        # Valid coordinate-matched deferred sentinel with unexpected-approval -> P5 non-compliant (publisher), NOT P3
        rec_unexp = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="deferred", sentinel=sentinel),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            verify_source_conclusion="failure",
            ci_handoff_exists_for_candidate=False,
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="unexpected-approval", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_unexp["disposition"], "non-compliant")
        self.assertEqual(rec_unexp["incident"], {"kind": "non-compliant", "phase": "publisher"})

        # Deferred sentinel when CI handoff actually exists -> P3 missing-artifact (handoff)
        rec_fake_def = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="deferred", sentinel=sentinel),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            verify_source_conclusion="failure",
            ci_handoff_exists_for_candidate=True,
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
        )
        self.assertEqual(rec_fake_def["disposition"], "missing-artifact")
        self.assertEqual(rec_fake_def["incident"], {"kind": "missing-artifact", "phase": "handoff"})

        # Malformed deferred sentinel with raw publication_started=true -> P1 via inspect_handoff_archive
        bad_sentinel = {**sentinel, "publication_started": True}
        bad_zip = self.work / "bad-deferred.zip"
        hv3_fixtures._write_zip(bad_zip, [(hv3.DEFERRED_MEMBER_NAME, hv3.canonical_bytes(bad_sentinel))])
        inspected = ral.inspect_handoff_archive(bad_zip)
        self.assertEqual(inspected.status, "malformed")
        self.assertTrue(inspected.publication_started_signal)
        rec_p1 = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=inspected,
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
        )
        self.assertEqual(rec_p1["disposition"], "partial-publish-incident")
        self.assertEqual(rec_p1["incident"]["phase"], "publisher")

    # ------------------------------------------------------------------
    # Priority 3 (missing-artifact) & phase tie-break
    # ------------------------------------------------------------------

    def test_priority3_missing_artifact_and_phase_tie_break(self) -> None:
        handoff = self._base_v3_handoff(published=False, publication_started=False, gate="false")
        # Multiple missing phases -> earliest in tie-break wins (ci-authentication < builder < publisher < handoff)
        rec = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff),
            external_inspection=ral.ExternalInspection(),
            missing_artifact_phases=("handoff", "builder", "ci-authentication"),
            actors=None,
            environment_protection=None,
        )
        self.assertEqual(rec["disposition"], "missing-artifact")
        self.assertEqual(rec["incident"], {"kind": "missing-artifact", "phase": "ci-authentication"})

        # Invalid topology -> missing-artifact (handoff)
        rec_topo = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff),
            external_inspection=ral.ExternalInspection(),
            topology_valid=False,
        )
        self.assertEqual(rec_topo["disposition"], "missing-artifact")
        self.assertEqual(rec_topo["incident"], {"kind": "missing-artifact", "phase": "handoff"})

    # ------------------------------------------------------------------
    # Priority 4: Pre-mutation denial (rejected-before-publication)
    # ------------------------------------------------------------------

    def test_priority4_pre_mutation_denial_and_builder_failed(self) -> None:
        # Protected job starts & mints attestation, fails before mutation (publication_started=False)
        handoff = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            prepublication_denial="classification-blocked",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "failure",
            },
        )
        handoff["attestation"] = {
            "status": "attested",
            "bundle": {"path": hv3.PROVENANCE_ATTESTATION_PATH, "sha256": "8" * 64},
            "fallback": None,
        }
        rec = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            publication_started=False,
            published=False,
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            attestation_verified=True,
            actors=make_actors(dispatching_actor="Alice", triggering_actor="Alice", review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec["disposition"], "rejected-before-publication")
        self.assertIsNone(rec["incident"])
        self.assertEqual(rec["prepublication_denial"], "classification-blocked")

        # Same failure if publication_started=True -> Priority 1 partial-publish-incident
        rec_started = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            publication_started=True,
            published=False,
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_started["disposition"], "partial-publish-incident")
        self.assertEqual(rec_started["incident"]["phase"], "publisher")

        # Pre-publisher builder-failed denial with review_state=='not-requested'
        handoff_bf = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            version=None,
            prepublication_denial="builder-failed",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "failure",
                "release": "skipped",
            },
        )
        rec_bf = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_bf),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            builder_conclusion="failure",
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_bf["disposition"], "rejected-before-publication")
        self.assertIsNone(rec_bf["incident"])
        self.assertEqual(rec_bf["prepublication_denial"], "builder-failed")

    # ------------------------------------------------------------------
    # Priority 5 (non-compliant) & AD-18 actor/environment checks
    # ------------------------------------------------------------------

    def test_priority5_non_compliant_ad18_and_tie_breaks(self) -> None:
        # Multi-owner self-approval yields missing-approval -> non-compliant (publisher)
        self.assertEqual(
            ral.compute_review_state(
                publisher_skipped=False,
                approvers=["Alice"],
                release_owner_logins=["alice", "bob"],
                dispatching_actor="alice",
                triggering_actor="alice",
            ),
            "missing-approval",
        )
        # Single-owner self-approval IS approved
        self.assertEqual(
            ral.compute_review_state(
                publisher_skipped=False,
                approvers=["Alice"],
                release_owner_logins=["alice"],
                dispatching_actor="alice",
                triggering_actor="alice",
            ),
            "approved",
        )
        # Non-compliant environment_protection checks
        self.assertFalse(
            ral.is_environment_protection_compliant(
                make_env_protection(can_admins_bypass=True), ["alice"]
            )
        )
        self.assertFalse(
            ral.is_environment_protection_compliant(
                make_env_protection(prevent_self_review=False), ["alice", "bob"]
            )
        )
        self.assertTrue(
            ral.is_environment_protection_compliant(
                make_env_protection(prevent_self_review=False), ["alice"]
            )
        )
        self.assertFalse(
            ral.is_environment_protection_compliant(
                make_env_protection(
                    dbp={
                        "protected_branches": False,
                        "custom_branch_policies": True,
                        "policies": [{"name": "v*", "type": "tag"}],
                    }
                ),
                ["alice"],
            )
        )

        # quality_run: None -> non-compliant (quality-authentication)
        handoff_no_q = self._base_v3_handoff(
            published=False, publication_started=False, gate="false", include_quality=False
        )
        rec_q = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_no_q),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_q["disposition"], "non-compliant")
        self.assertEqual(rec_q["incident"], {"kind": "non-compliant", "phase": "quality-authentication"})

        # Builder failure under gate=="false" -> non-compliant (builder)
        handoff_bf_frozen = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="false",
            version=None,
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "failure",
                "release": "skipped",
            },
        )
        rec_bf_frozen = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_bf_frozen),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_bf_frozen["disposition"], "non-compliant")
        self.assertEqual(rec_bf_frozen["incident"], {"kind": "non-compliant", "phase": "builder"})

        # run_attempt > 1 -> non-compliant (publisher)
        handoff_att2 = self._base_v3_handoff(
            run_attempt=2, published=False, publication_started=False, gate="false"
        )
        rec_att2 = ral.classify_attempt(
            release_run={**self.release_run, "run_attempt": 2},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_att2),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_att2["disposition"], "non-compliant")
        self.assertEqual(rec_att2["incident"], {"kind": "non-compliant", "phase": "publisher"})

        # Unavailable API (actors.environment: None) -> non-compliant (post-release)
        handoff_gf = self._base_v3_handoff(published=False, publication_started=False, gate="false")
        rec_api = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_gf),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(env_is_null=True),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_api["disposition"], "non-compliant")
        self.assertEqual(rec_api["incident"], {"kind": "non-compliant", "phase": "post-release"})

        # verify-release-policy failure after CI auth -> non-compliant (publisher)
        handoff_vrp = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            version=None,
            job_results={
                "verify-source": "success",
                "verify-release-policy": "failure",
                "build-publication-candidate": "skipped",
                "release": "skipped",
            },
        )
        rec_vrp = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_vrp),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_vrp["disposition"], "non-compliant")
        self.assertEqual(rec_vrp["incident"], {"kind": "non-compliant", "phase": "publisher"})

        # Builder cancelled under gate=='true' -> non-compliant (builder), prepublication_denial=None
        handoff_bc = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            version=None,
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "cancelled",
                "release": "skipped",
            },
        )
        rec_bc = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "cancelled"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_bc),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_bc["disposition"], "non-compliant")
        self.assertEqual(rec_bc["incident"], {"kind": "non-compliant", "phase": "builder"})
        self.assertIsNone(rec_bc["prepublication_denial"])

        # Human production rejection before runner entry -> P5 non-compliant (publisher), NOT P3
        handoff_rej = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "failure",
            },
        )
        handoff_rej["publisher_evidence"] = None
        rec_rej = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_rej),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
            publisher_rejected_before_runner=True,
            actors=make_actors(review_state="missing-approval", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_rej["disposition"], "non-compliant")
        self.assertEqual(rec_rej["incident"], {"kind": "non-compliant", "phase": "publisher"})

        # Non-skipped publisher under gate=='false' with verified zero external bytes -> P5 (publisher)
        handoff_pub_frozen = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="false",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "failure",
            },
        )
        rec_pf = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_pub_frozen),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=True),
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_pf["disposition"], "non-compliant")
        self.assertEqual(rec_pf["incident"], {"kind": "non-compliant", "phase": "publisher"})

        # Verify total 9-phase tie-break order explicitly
        for idx, phase in enumerate(ral.PHASE_ORDER):
            self.assertEqual(ral.select_earliest_phase(ral.PHASE_ORDER[idx:], "ledger"), phase)

    def test_validate_ledger_record_rejects_hostile_shapes(self) -> None:
        rec = self._compliant_record()
        # Missing/extra field
        bad_missing = {k: v for k, v in rec.items() if k != "publish_gate_variable"}
        with self.assertRaises(hv3.HandoffV3Error):
            ral.validate_ledger_record(bad_missing)
        # Boolean publish_gate_variable
        with self.assertRaises(hv3.HandoffV3Error):
            ral.validate_ledger_record({**rec, "publish_gate_variable": True})
        # Non-null prepublication_denial outside rejected-before-publication
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record({**rec, "prepublication_denial": "builder-failed"})
        # Non-null incident on compliant-candidate
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record({**rec, "incident": {"kind": "compliant-candidate", "phase": "publisher"}})
        # Null incident on non-compliant
        with self.assertRaises(hv3.HandoffV3Error):
            ral.validate_ledger_record({**rec, "disposition": "non-compliant", "incident": None})
        # Non-null reusable on post_release evaluator
        bad_eval = copy.deepcopy(self.post_eval)
        bad_eval["reusable"] = {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_PUBLISH_WORKFLOW_PATH,
            "commit": self.candidate,
            "blob_sha256": "1" * 64,
        }
        bad_eval["definition_digest"] = hv3.canonical_digest(
            {k: v for k, v in bad_eval.items() if k != "definition_digest"}
        )
        with self.assertRaises(hv3.HandoffV3Error):
            ral.validate_ledger_record({**rec, "evaluator": bad_eval})
        # Sign-off targeting non-compliant-candidate (gate-frozen) fails closed
        handoff_gf = self._base_v3_handoff(published=False, publication_started=False, gate="false")
        gf = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_gf),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_one,
        )
        solo_on_gf = {
            "schema": ral.SOLO_SIGNOFF_SCHEMA,
            "observation_key": ral.observation_key_from_record(gf),
            "ledger_record_sha256": hv3.canonical_digest(gf),
            "decision": "confirmed",
            "signer": "Alice",
            "authority": self.authority,
        }
        with self.assertRaises(ral.LedgerError):
            ral.validate_solo_signoff(solo_on_gf, observation=gf, release_owner_logins=self.owners_one)

    # ------------------------------------------------------------------
    # Priority 6: Disjoint gate-frozen & no-releasable-commits across 3 skip shapes
    # ------------------------------------------------------------------

    def test_priority6_gate_frozen_and_no_releasable_commits_all_three_skip_shapes(self) -> None:
        handoff_gf = self._base_v3_handoff(published=False, publication_started=False, gate="false")
        handoff_nr = self._base_v3_handoff(
            published=False, publication_started=False, gate="true", version=None
        )
        common_jobs = [
            {"name": hv3.JOB_VERIFY_SOURCE, "status": "completed", "conclusion": "success"},
            {"name": hv3.JOB_VERIFY_RELEASE_POLICY, "status": "completed", "conclusion": "success"},
            {"name": hv3.JOB_BUILDER, "status": "completed", "conclusion": "success"},
            {"name": hv3.JOB_EMIT_HANDOFF, "status": "completed", "conclusion": "success"},
        ]
        shapes = [
            common_jobs + [{"name": hv3.JOB_PUBLISHER, "status": "completed", "conclusion": "skipped"}],
            common_jobs + [{"name": hv3.JOB_RELEASE_CALLER, "status": "completed", "conclusion": "skipped"}],
            common_jobs,
        ]
        for idx, jobs in enumerate(shapes):
            with self.subTest(shape=idx + 1):
                topo = hv3.validate_release_job_topology(
                    jobs, handoff_job_results=handoff_gf["release_run"]["job_results"]
                )
                rec_gf = ral.classify_attempt(
                    release_run=self.release_run,
                    verification_run=self.verification_run,
                    post_release_evaluator=self.post_eval,
                    handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_gf),
                    external_inspection=ral.ExternalInspection(),
                    publisher_conclusion=topo.publisher_conclusion,
                    publisher_verified_skipped=topo.publisher_verified_skipped,
                    builder_conclusion=topo.builder_conclusion,
                    actors=make_actors(review_state="not-requested", approvers=[]),
                    environment_protection=self.env_prot,
                    release_owner_logins=self.owners_two,
                )
                self.assertEqual(rec_gf["disposition"], "gate-frozen")
                self.assertIsNone(rec_gf["incident"])

                rec_nr = ral.classify_attempt(
                    release_run=self.release_run,
                    verification_run=self.verification_run,
                    post_release_evaluator=self.post_eval,
                    handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_nr),
                    external_inspection=ral.ExternalInspection(),
                    publisher_conclusion=topo.publisher_conclusion,
                    publisher_verified_skipped=topo.publisher_verified_skipped,
                    builder_conclusion=topo.builder_conclusion,
                    release_plan_present=False,
                    actors=make_actors(review_state="not-requested", approvers=[]),
                    environment_protection=self.env_prot,
                    release_owner_logins=self.owners_two,
                )
                self.assertEqual(rec_nr["disposition"], "no-releasable-commits")
                self.assertIsNone(rec_nr["incident"])

        # Zero P6 match (gate=='true', plan present, publisher skipped, no denial) -> fallback non-compliant
        handoff_weird = self._base_v3_handoff(
            published=False, publication_started=False, gate="true", version="1.2.3"
        )
        rec_fallback = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_weird),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            builder_conclusion="success",
            release_plan_present=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_fallback["disposition"], "non-compliant")
        self.assertEqual(rec_fallback["incident"], {"kind": "non-compliant", "phase": "publisher"})

    # ------------------------------------------------------------------
    # Append-only ledger, idempotency, conflict rejection, retry monotonicity & sign-offs
    # ------------------------------------------------------------------

    def test_append_only_incident_monotonicity_retries_and_conflict_rejection(self) -> None:
        ledger = self.work / "ledger"
        incident_rec = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="missing", error="missing"),
            publication_started=True,
            external_inspection=ral.ExternalInspection(),
            candidate_head_sha=self.candidate,
            publish_gate_variable="true",
        )

        # 1. Append incident observation
        r1 = ral.append_record(ledger, incident_rec)
        self.assertEqual(r1["status"], "appended")
        self.assertTrue(r1["attempt_summary"]["incident_bearing"])
        obs_file = pathlib.Path(r1["path"])
        original_bytes = obs_file.read_bytes()

        # 2. Byte-identical re-append is idempotent
        r2 = ral.append_record(ledger, copy.deepcopy(incident_rec))
        self.assertEqual(r2["status"], "idempotent")
        self.assertEqual(obs_file.read_bytes(), original_bytes)

        # 3. Conflicting same-key overwrite fails closed (non-compliant / ledger) and preserves original bytes
        conflicting = self._compliant_record(ver_run_id=300)
        with self.assertRaises(ral.LedgerViolationError) as ctx:
            ral.append_record(ledger, conflicting)
        self.assertEqual(ctx.exception.disposition, "non-compliant")
        self.assertEqual(ctx.exception.phase, "ledger")
        self.assertEqual(obs_file.read_bytes(), original_bytes)

        # 4. Later green observation from verification run 301 for SAME attempt (200, 1)
        #    cannot delete, replace, weaken, or clear incident_bearing on attempt (200, 1).
        later_green = self._compliant_record(ver_run_id=301)
        r3 = ral.append_record(ledger, later_green)
        self.assertEqual(r3["status"], "appended")
        self.assertTrue(r3["attempt_summary"]["incident_bearing"])
        self.assertEqual(len(r3["attempt_summary"]["incidents"]), 1)
        self.assertEqual(
            r3["attempt_summary"]["incidents"][0]["disposition"], "partial-publish-incident"
        )
        self.assertEqual(obs_file.read_bytes(), original_bytes)

        # 5. Sign-off targeting that later green observation on an incident-bearing attempt MUST FAIL!
        obs_key_green = ral.observation_key_from_record(later_green)
        green_sha = hv3.canonical_digest(later_green)
        solo_bad = {
            "schema": ral.SOLO_SIGNOFF_SCHEMA,
            "observation_key": obs_key_green,
            "ledger_record_sha256": green_sha,
            "decision": "confirmed",
            "signer": "Alice",
            "authority": self.authority,
        }
        with self.assertRaises(ral.LedgerError):
            ral.append_signoff(ledger, solo_bad, release_owner_logins=self.owners_one)

        # 6. Retry attempt (200, 2) preserves attempt (200, 1) incident unmodified
        handoff_att2 = self._base_v3_handoff(
            run_attempt=2, published=False, publication_started=False, gate="false"
        )
        retry_rec = ral.classify_attempt(
            release_run={**self.release_run, "run_attempt": 2},
            verification_run={**self.verification_run, "run_id": 302},
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_att2),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        ral.append_record(ledger, retry_rec)
        run_summary = ral.summarize_run(ledger, 200)
        self.assertTrue(run_summary["any_attempt_incident_bearing"])
        self.assertEqual(len(run_summary["attempts"]), 2)
        self.assertTrue(run_summary["attempts"][0]["incident_bearing"])
        self.assertEqual(obs_file.read_bytes(), original_bytes)

    def test_multi_owner_and_solo_signoff_rules_and_verify_ledger(self) -> None:
        # Clean ledger A: multi-owner (len == 2)
        ledger_multi = self.work / "ledger-multi"
        rec = self._compliant_record(ver_run_id=400)
        ral.append_record(ledger_multi, rec)
        obs_key = ral.observation_key_from_record(rec)
        rec_sha = hv3.canonical_digest(rec)

        approval = {
            "schema": ral.APPROVAL_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": "Alice",
            "authority": self.authority,
        }
        review_body = hv3.canonical_bytes(approval)
        # Surrounding text in review body fails closed.
        with self.assertRaises(ral.LedgerError):
            ral.validate_approval(
                approval,
                observation=rec,
                release_owner_logins=self.owners_two,
                review_body_raw=review_body + b"\n",
            )
        ral.append_approval(
            ledger_multi, approval, release_owner_logins=self.owners_two, review_body_raw=review_body
        )

        signoff = {
            "schema": ral.SIGNOFF_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": "Alice",
            "authority": self.authority,
            "approving_review": {
                "repository": hv3.ROOT_REPOSITORY,
                "pull_number": 42,
                "head_sha": "7" * 40,
                "review_id": 9001,
                "state": "APPROVED",
                "submitted_at": "2026-12-07T09:40:00Z",
            },
        }
        ral.append_signoff(
            ledger_multi,
            signoff,
            release_owner_logins=self.owners_two,
            approval=approval,
            review_body_raw=review_body,
        )

        # Duplicate/replacement signoff with different review_id for same (obs_key, alice) fails closed!
        dup_signoff = copy.deepcopy(signoff)
        dup_signoff["approving_review"]["review_id"] = 9002
        with self.assertRaises(ral.LedgerViolationError) as ctx:
            ral.append_signoff(
                ledger_multi, dup_signoff, release_owner_logins=self.owners_two, approval=approval
            )
        self.assertEqual(ctx.exception.phase, "ledger")

        # solo-signoff.v1 MUST be rejected whenever len(release_owner_logins) >= 2!
        solo = {
            "schema": ral.SOLO_SIGNOFF_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": "Alice",
            "authority": self.authority,
        }
        with self.assertRaises(ral.LedgerError):
            ral.validate_solo_signoff(solo, observation=rec, release_owner_logins=self.owners_two)

        policies_multi = {
            self.authority["policy_commit"]: {
                "policy_sha256": self.authority["policy_sha256"],
                "release_owner_logins": self.owners_two,
            }
        }
        verified = ral.verify_ledger(ledger_multi, policies_by_commit=policies_multi)
        self.assertTrue(verified["ok"])
        self.assertEqual(verified["signoff_count"], 1)

        # Clean ledger B: single-owner (len == 1)
        ledger_solo = self.work / "ledger-solo"
        ral.append_record(ledger_solo, rec)
        # Multi-owner approval/signoff rejected when len == 1
        with self.assertRaises(ral.LedgerError):
            ral.validate_approval(approval, observation=rec, release_owner_logins=self.owners_one)
        with self.assertRaises(ral.LedgerError):
            ral.validate_signoff(signoff, observation=rec, release_owner_logins=self.owners_one)

        # Valid solo-signoff with 2-parent merge commit + valid PR commits (non-web-flow)
        ral.append_signoff(
            ledger_solo,
            solo,
            release_owner_logins=self.owners_one,
            merge_commit={
                "parents": ["1" * 40, "2" * 40],
                "pr_head_sha": "2" * 40,
                "verified": True,
                "committer_login": "web-flow",
            },
            pr_commits=[
                {
                    "verified": True,
                    "reason": "valid",
                    "author_login": "Alice",
                    "committer_login": "Alice",
                }
            ],
        )
        # web-flow auto-signed PR commit rejected
        with self.assertRaises(ral.LedgerError):
            ral.validate_solo_signoff(
                solo,
                observation=rec,
                release_owner_logins=self.owners_one,
                pr_commits=[
                    {
                        "verified": True,
                        "reason": "valid",
                        "author_login": "Alice",
                        "committer_login": "web-flow",
                    }
                ],
            )
        policies_solo = {
            self.authority["policy_commit"]: {
                "policy_sha256": self.authority["policy_sha256"],
                "release_owner_logins": self.owners_one,
            }
        }
        verified_solo = ral.verify_ledger(ledger_solo, policies_by_commit=policies_solo)
        self.assertTrue(verified_solo["ok"])
        self.assertEqual(verified_solo["signoff_count"], 1)

    # ------------------------------------------------------------------
    # CLI tests for all 5 subcommands
    # ------------------------------------------------------------------

    def _run_cli(self, *args: str) -> subprocess.CompletedProcess[str]:
        return subprocess.run(
            [sys.executable, str(ROOT / "eng/release_attempt_ledger.py"), *args],
            capture_output=True,
            text=True,
            check=False,
        )

    def test_cli_classify_validate_append_verify_signoff(self) -> None:
        ledger = self.work / "cli-ledger"
        classify_in = self.work / "classify-in.json"
        record_out = self.work / "record.json"
        handoff = self._base_v3_handoff(published=True, publication_started=True, gate="true")

        classify_payload = {
            "release_run": self.release_run,
            "verification_run": self.verification_run,
            "post_release_evaluator": self.post_eval,
            "handoff_state": {"status": "v3", "handoff": handoff},
            "external_inspection": {
                "github_found": True,
                "nuget_found": True,
                "conclusive": True,
                "github_verified": True,
                "nuget_bytes_verified": True,
                "repository_signatures_verified": True,
            },
            "publication_started": True,
            "published": True,
            "publisher_conclusion": "success",
            "publisher_verified_skipped": False,
            "builder_conclusion": "success",
            "release_plan_present": True,
            "manifest_verified": True,
            "attestation_verified": True,
            "published_bytes_verified": True,
            "repository_signatures_verified": True,
            "actors": make_actors(review_state="approved", approvers=["Bob"]),
            "environment_protection": self.env_prot,
            "release_owner_logins": self.owners_two,
        }
        classify_in.write_bytes(hv3.canonical_bytes(classify_payload))

        # 1. classify
        p1 = self._run_cli("classify", "--input", str(classify_in), "--output", str(record_out))
        self.assertEqual(p1.returncode, 0, p1.stderr)
        self.assertEqual(json.loads(p1.stdout)["disposition"], "compliant-candidate")

        # 2. validate-record
        owners_file = self.work / "owners.json"
        owners_file.write_bytes(hv3.canonical_bytes(self.owners_two))
        p2 = self._run_cli(
            "validate-record", "--file", str(record_out), "--release-owners", str(owners_file)
        )
        self.assertEqual(p2.returncode, 0, p2.stderr)

        # 3. append-record (initial + idempotent + conflicting same-key fails closed with phase='ledger')
        p3a = self._run_cli("append-record", "--ledger-root", str(ledger), "--file", str(record_out))
        self.assertEqual(p3a.returncode, 0, p3a.stderr)
        self.assertEqual(json.loads(p3a.stdout)["status"], "appended")

        p3b = self._run_cli("append-record", "--ledger-root", str(ledger), "--file", str(record_out))
        self.assertEqual(p3b.returncode, 0, p3b.stderr)
        self.assertEqual(json.loads(p3b.stdout)["status"], "idempotent")

        bad_rec = json.loads(record_out.read_text(encoding="utf-8"))
        bad_rec["disposition"] = "partial-publish-incident"
        bad_rec["incident"] = {"kind": "partial-publish-incident", "phase": "publisher"}
        bad_rec_file = self.work / "bad-rec.json"
        bad_rec_file.write_bytes(hv3.canonical_bytes(bad_rec))
        p3c = self._run_cli("append-record", "--ledger-root", str(ledger), "--file", str(bad_rec_file))
        self.assertEqual(p3c.returncode, 1)
        err_payload = json.loads(p3c.stderr)
        self.assertEqual(err_payload["disposition"], "non-compliant")
        self.assertEqual(err_payload["phase"], "ledger")

        # 4. verify-ledger
        p4 = self._run_cli("verify-ledger", "--ledger-root", str(ledger))
        self.assertEqual(p4.returncode, 0, p4.stderr)
        self.assertEqual(json.loads(p4.stdout)["observation_count"], 1)

        # 5. validate-signoff (valid solo on 1-owner list, rejected on 2-owner list)
        rec_obj = json.loads(record_out.read_text(encoding="utf-8"))
        solo_file = self.work / "solo.json"
        solo_file.write_bytes(
            hv3.canonical_bytes(
                {
                    "schema": ral.SOLO_SIGNOFF_SCHEMA,
                    "observation_key": ral.observation_key_from_record(rec_obj),
                    "ledger_record_sha256": hv3.canonical_digest(rec_obj),
                    "decision": "confirmed",
                    "signer": "Alice",
                    "authority": self.authority,
                }
            )
        )
        owners_one_file = self.work / "owners-one.json"
        owners_one_file.write_bytes(hv3.canonical_bytes(self.owners_one))

        p5_ok = self._run_cli(
            "validate-signoff",
            "--file",
            str(solo_file),
            "--ledger-root",
            str(ledger),
            "--release-owners",
            str(owners_one_file),
        )
        self.assertEqual(p5_ok.returncode, 0, p5_ok.stderr)

        p5_bad = self._run_cli(
            "validate-signoff",
            "--file",
            str(solo_file),
            "--ledger-root",
            str(ledger),
            "--release-owners",
            str(owners_file),
        )
        self.assertEqual(p5_bad.returncode, 1)

        # Non-object JSON input to validate-signoff fails closed cleanly (exit 1, JSON error).
        bad_arr = self.work / "bad-array.json"
        bad_arr.write_bytes(b"[]")
        p5_arr = self._run_cli(
            "validate-signoff",
            "--file",
            str(bad_arr),
            "--ledger-root",
            str(ledger),
            "--release-owners",
            str(owners_one_file),
        )
        self.assertEqual(p5_arr.returncode, 1)
        self.assertFalse(json.loads(p5_arr.stderr)["ok"])

    # ------------------------------------------------------------------
    # Review regression tests (Findings 1-8)
    # ------------------------------------------------------------------

    def test_malformed_v3_published_or_started_artifact_triggers_priority1(self) -> None:
        # Case A: malformed v3 handoff with release.published=True and publication_started=False
        malformed_pub = self._base_v3_handoff(published=False, publication_started=False, gate="true")
        malformed_pub["release"]["published"] = True
        arch_a = self.work / "malformed-pub.zip"
        hv3_fixtures._write_zip(
            arch_a,
            [(hv3.HANDOFF_MEMBER_NAME, hv3.canonical_bytes(malformed_pub))],
        )
        state_a = ral.inspect_handoff_archive(arch_a)
        self.assertEqual(state_a.status, "malformed")
        self.assertTrue(state_a.publication_started_signal)
        self.assertTrue(state_a.published_signal)
        rec_a = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=state_a,
            external_inspection=ral.ExternalInspection(),
        )
        self.assertEqual(rec_a["disposition"], "partial-publish-incident")
        self.assertEqual(rec_a["incident"]["phase"], "publisher")

        # Case B: malformed v3 handoff with non-null publication_started_artifact and publication_started=False
        malformed_art = self._base_v3_handoff(published=False, publication_started=False, gate="true")
        malformed_art["publication_started_artifact"] = {
            "artifact_name": "publication-started-200-1",
            "artifact_id": 502,
            "archive_sha256": "3" * 64,
        }
        arch_b = self.work / "malformed-art.zip"
        hv3_fixtures._write_zip(
            arch_b,
            [(hv3.HANDOFF_MEMBER_NAME, hv3.canonical_bytes(malformed_art))],
        )
        state_b = ral.inspect_handoff_archive(arch_b)
        self.assertTrue(state_b.publication_started_signal)
        rec_b = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=state_b,
            external_inspection=ral.ExternalInspection(),
        )
        self.assertEqual(rec_b["disposition"], "partial-publish-incident")
        self.assertEqual(rec_b["incident"]["phase"], "publisher")

    def test_all_compliant_requires_all_five_external_inspection_booleans(self) -> None:
        handoff = self._base_v3_handoff(published=True, publication_started=True, gate="true")
        base_kwargs = dict(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff),
            publication_started=True,
            published=True,
            publisher_conclusion="success",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            manifest_verified=True,
            attestation_verified=True,
            published_bytes_verified=True,
            repository_signatures_verified=True,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        cases = [
            ("github_verified_false", dict(github_found=True, nuget_found=True, conclusive=True, github_verified=False, nuget_bytes_verified=True, repository_signatures_verified=True), "github-release"),
            ("nuget_bytes_verified_false", dict(github_found=True, nuget_found=True, conclusive=True, github_verified=True, nuget_bytes_verified=False, repository_signatures_verified=True), "nuget"),
            ("ext_repo_sigs_false", dict(github_found=True, nuget_found=True, conclusive=True, github_verified=True, nuget_bytes_verified=True, repository_signatures_verified=False), "nuget"),
            ("github_found_false", dict(github_found=False, nuget_found=True, conclusive=True, github_verified=False, nuget_bytes_verified=True, repository_signatures_verified=True), "github-release"),
            ("nuget_found_false", dict(github_found=True, nuget_found=False, conclusive=True, github_verified=True, nuget_bytes_verified=False, repository_signatures_verified=False), "nuget"),
            ("both_found_false", dict(github_found=False, nuget_found=False, conclusive=True, github_verified=False, nuget_bytes_verified=False, repository_signatures_verified=False), "publisher"),
        ]
        for label, ext_args, expected_phase in cases:
            with self.subTest(label=label):
                rec = ral.classify_attempt(
                    external_inspection=ral.ExternalInspection(**ext_args),
                    **base_kwargs,
                )
                self.assertEqual(rec["disposition"], "partial-publish-incident")
                self.assertEqual(rec["incident"]["phase"], expected_phase)

    def test_empty_release_owner_logins_fails_closed_on_pub_ran_and_detects_unexpected_approval(self) -> None:
        # Empty owners on compliant-shaped run -> partial-publish-incident (never compliant-candidate)
        handoff_pub = self._base_v3_handoff(published=True, publication_started=True, gate="true")
        rec_pub = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_pub),
            external_inspection=ral.ExternalInspection(
                github_found=True,
                nuget_found=True,
                conclusive=True,
                github_verified=True,
                nuget_bytes_verified=True,
                repository_signatures_verified=True,
            ),
            publication_started=True,
            published=True,
            publisher_conclusion="success",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            manifest_verified=True,
            attestation_verified=True,
            published_bytes_verified=True,
            repository_signatures_verified=True,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=(),
        )
        self.assertEqual(rec_pub["disposition"], "partial-publish-incident")

        # Empty owners on post-entry pre-mutation denial -> non-compliant (never rejected-before-publication)
        handoff_denial = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            prepublication_denial="classification-blocked",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "failure",
            },
        )
        rec_den = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_denial),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="failure",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=(),
        )
        self.assertEqual(rec_den["disposition"], "non-compliant")
        self.assertEqual(rec_den["incident"]["phase"], "publisher")

        # Empty owners on deferred run with approvers present -> unexpected-approval -> P5 non-compliant (publisher)
        sentinel = hv3_fixtures.make_deferred_sentinel(run_id=200, run_attempt=1, candidate=self.candidate)
        rec_def = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="deferred", sentinel=sentinel),
            external_inspection=ral.ExternalInspection(),
            verify_source_conclusion="failure",
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="missing-approval", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=(),
        )
        self.assertEqual(rec_def["disposition"], "non-compliant")
        self.assertEqual(rec_def["incident"], {"kind": "non-compliant", "phase": "publisher"})

    def test_job_conclusions_pub_ran_coords_and_no_releasable_tag_regressions(self) -> None:
        # 1. verify-source != 'success' in v3 -> P5 ci-authentication
        handoff_vs = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="false",
            job_results={
                "verify-source": "failure",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "skipped",
            },
        )
        rec_vs = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_vs),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_vs["disposition"], "non-compliant")
        self.assertEqual(rec_vs["incident"], {"kind": "non-compliant", "phase": "ci-authentication"})

        # 2. verify-release-policy == 'skipped' in v3 -> P5 publisher
        handoff_vrp_skip = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="false",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "skipped",
                "build-publication-candidate": "success",
                "release": "skipped",
            },
        )
        rec_vrp_skip = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_vrp_skip),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_vrp_skip["disposition"], "non-compliant")
        self.assertEqual(rec_vrp_skip["incident"], {"kind": "non-compliant", "phase": "publisher"})

        # 3. Publisher denial with publisher_conclusion=='cancelled' -> P5 non-compliant (not P4)
        handoff_den_cancel = self._base_v3_handoff(
            published=False,
            publication_started=False,
            gate="true",
            prepublication_denial="classification-blocked",
            job_results={
                "verify-source": "success",
                "verify-release-policy": "success",
                "build-publication-candidate": "success",
                "release": "failure",
            },
        )
        rec_cancel = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "cancelled"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_den_cancel),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="cancelled",
            publisher_verified_skipped=False,
            builder_conclusion="success",
            release_plan_present=True,
            actors=make_actors(review_state="approved", approvers=["Bob"]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_cancel["disposition"], "non-compliant")
        self.assertEqual(rec_cancel["incident"]["phase"], "publisher")

        # 4. publisher_verified_skipped=False with publisher_conclusion=None sets pub_ran=True -> inconclusive triggers P1
        rec_pubran = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="missing", error="missing"),
            external_inspection=ral.ExternalInspection(github_found=False, nuget_found=False, conclusive=False),
            publisher_verified_skipped=False,
            publisher_conclusion=None,
        )
        self.assertEqual(rec_pubran["disposition"], "partial-publish-incident")
        self.assertEqual(rec_pubran["incident"]["phase"], "publisher")

        # 5. Sentinel coordinate / candidate mismatch against release_run / candidate_head_sha -> P3 missing-artifact
        sentinel_null = hv3_fixtures.make_deferred_sentinel(run_id=200, run_attempt=1, candidate=None)
        rec_null_cand = ral.classify_attempt(
            release_run={**self.release_run, "conclusion": "failure"},
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="deferred", sentinel=sentinel_null),
            external_inspection=ral.ExternalInspection(),
            candidate_head_sha=self.candidate,
            verify_source_conclusion="failure",
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
        )
        self.assertEqual(rec_null_cand["disposition"], "missing-artifact")
        self.assertEqual(rec_null_cand["incident"], {"kind": "missing-artifact", "phase": "handoff"})

        handoff_wrong_run = self._base_v3_handoff(
            run_id=999, published=False, publication_started=False, gate="false"
        )
        rec_wrong_run = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_wrong_run),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_wrong_run["disposition"], "missing-artifact")
        self.assertEqual(rec_wrong_run["incident"], {"kind": "missing-artifact", "phase": "handoff"})

        # 6. is_no_releasable with release_plan_present=False but non-null tag -> P5 fallback (no LedgerError crash)
        handoff_tag_conflict = self._base_v3_handoff(
            published=False, publication_started=False, gate="true", version="1.2.3"
        )
        rec_tag_conflict = ral.classify_attempt(
            release_run=self.release_run,
            verification_run=self.verification_run,
            post_release_evaluator=self.post_eval,
            handoff_state=ral.HandoffArchiveState(status="v3", handoff=handoff_tag_conflict),
            external_inspection=ral.ExternalInspection(),
            publisher_conclusion="skipped",
            publisher_verified_skipped=True,
            builder_conclusion="success",
            release_plan_present=False,
            actors=make_actors(review_state="not-requested", approvers=[]),
            environment_protection=self.env_prot,
            release_owner_logins=self.owners_two,
        )
        self.assertEqual(rec_tag_conflict["disposition"], "non-compliant")
        self.assertEqual(rec_tag_conflict["incident"], {"kind": "non-compliant", "phase": "publisher"})

    def test_validate_ledger_record_strict_invariants(self) -> None:
        base_ok = self._compliant_record()

        # published=True rejected for missing-artifact and non-compliant
        for disp in ("missing-artifact", "non-compliant"):
            bad = {
                **base_ok,
                "disposition": disp,
                "incident": {"kind": disp, "phase": "handoff"},
                "published": True,
            }
            with self.assertRaises(ral.LedgerError):
                ral.validate_ledger_record(bad)

        # quality_run=None or conclusion!='success' rejected for non-incident dispositions
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record({**base_ok, "quality_run": None})
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record({**base_ok, "quality_run": {**base_ok["quality_run"], "conclusion": "failure"}})

        # compliant-candidate with self-only approval fails when release_owner_logins has 2 owners
        self_approved = {
            **base_ok,
            "actors": make_actors(dispatching_actor="Alice", triggering_actor="Alice", review_state="approved", approvers=["Alice"]),
        }
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record(self_approved, release_owner_logins=self.owners_two)

        # rejected-before-publication binds builder-failed -> not-requested and publisher denial -> approved (+ AD-18)
        rbp_builder = {
            **base_ok,
            "disposition": "rejected-before-publication",
            "prepublication_denial": "builder-failed",
            "published": False,
            "tag": None,
            "incident": None,
            "actors": make_actors(review_state="approved", approvers=["Bob"]),
        }
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record(rbp_builder, release_owner_logins=self.owners_two)

        rbp_pub_not_req = {
            **rbp_builder,
            "prepublication_denial": "classification-blocked",
            "actors": make_actors(review_state="not-requested", approvers=[]),
        }
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record(rbp_pub_not_req, release_owner_logins=self.owners_two)

        rbp_pub_bad_env = {
            **rbp_builder,
            "prepublication_denial": "classification-blocked",
            "actors": make_actors(review_state="approved", approvers=["Bob"]),
            "environment_protection": make_env_protection(can_admins_bypass=True),
        }
        with self.assertRaises(ral.LedgerError):
            ral.validate_ledger_record(rbp_pub_bad_env, release_owner_logins=self.owners_two)

    def test_append_signoff_hyphenated_logins_and_verify_ledger_hardening(self) -> None:
        # 1. alice and alice-ops do not collide in append_signoff
        ledger_hyph = self.work / "ledger-hyph"
        rec = self._compliant_record(ver_run_id=500)
        ral.append_record(ledger_hyph, rec)
        obs_key = ral.observation_key_from_record(rec)
        rec_sha = hv3.canonical_digest(rec)
        owners_hyph = ["alice", "alice-ops"]

        for signer, rev_id in (("alice", 101), ("alice-ops", 102)):
            app = {
                "schema": ral.APPROVAL_SCHEMA,
                "observation_key": obs_key,
                "ledger_record_sha256": rec_sha,
                "decision": "confirmed",
                "signer": signer,
                "authority": self.authority,
            }
            so = {
                "schema": ral.SIGNOFF_SCHEMA,
                "observation_key": obs_key,
                "ledger_record_sha256": rec_sha,
                "decision": "confirmed",
                "signer": signer,
                "authority": self.authority,
                "approving_review": {
                    "repository": hv3.ROOT_REPOSITORY,
                    "pull_number": 50,
                    "head_sha": "7" * 40,
                    "review_id": rev_id,
                    "state": "APPROVED",
                    "submitted_at": "2026-12-07T09:40:00Z",
                },
            }
            ral.append_approval(ledger_hyph, app, release_owner_logins=owners_hyph)
            ral.append_signoff(ledger_hyph, so, release_owner_logins=owners_hyph, approval=app)
        res_hyph = ral.verify_ledger(ledger_hyph)
        self.assertEqual(res_hyph["signoff_count"], 2)

        # 2. 39-character GitHub login works with policies_by_commit=None
        long_login = "a" * 39
        ledger_long = self.work / "ledger-long"
        ral.append_record(ledger_long, rec)
        owners_long = sorted([long_login, "bob"])
        app_long = {
            "schema": ral.APPROVAL_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": long_login,
            "authority": self.authority,
        }
        so_long = {
            "schema": ral.SIGNOFF_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": long_login,
            "authority": self.authority,
            "approving_review": {
                "repository": hv3.ROOT_REPOSITORY,
                "pull_number": 51,
                "head_sha": "7" * 40,
                "review_id": 201,
                "state": "APPROVED",
                "submitted_at": "2026-12-07T09:40:00Z",
            },
        }
        ral.append_approval(ledger_long, app_long, release_owner_logins=owners_long)
        ral.append_signoff(ledger_long, so_long, release_owner_logins=owners_long, approval=app_long)
        self.assertTrue(ral.verify_ledger(ledger_long)["ok"])

        # 3. Missing companion approval rejected even when policies_by_commit=None
        ral.approval_path(ledger_long, obs_key, long_login).unlink()
        with self.assertRaises(ral.LedgerError):
            ral.verify_ledger(ledger_long)

        # 4. Mixing solo-signoff.v1 with approval.v1 or >1 solo-signoff.v1 rejected when policies_by_commit=None
        ledger_mix = self.work / "ledger-mix"
        ral.append_record(ledger_mix, rec)
        solo_a = {
            "schema": ral.SOLO_SIGNOFF_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": "alice",
            "authority": self.authority,
        }
        solo_b = {**solo_a, "signer": "bob"}
        ral.append_signoff(ledger_mix, solo_a, release_owner_logins=["alice"])
        # Manually write second solo signoff for bob to test verify_ledger cross-file rejection
        p_b = ral.signoff_path(ledger_mix, obs_key, "bob")
        p_b.write_bytes(hv3.canonical_bytes(solo_b))
        with self.assertRaises(ral.LedgerViolationError):
            ral.verify_ledger(ledger_mix)
        p_b.unlink()

        # Coexisting approval + solo signoff rejected
        app_a = {
            "schema": ral.APPROVAL_SCHEMA,
            "observation_key": obs_key,
            "ledger_record_sha256": rec_sha,
            "decision": "confirmed",
            "signer": "alice",
            "authority": self.authority,
        }
        ral.append_approval(ledger_mix, app_a, release_owner_logins=["alice", "bob"])
        with self.assertRaises(ral.LedgerViolationError):
            ral.verify_ledger(ledger_mix)

        # 5. Non-dict JSON in approvals/ fails cleanly with LedgerError (no AttributeError)
        ledger_badjson = self.work / "ledger-badjson"
        ral.append_record(ledger_badjson, rec)
        (ledger_badjson / "approvals").mkdir(parents=True, exist_ok=True)
        (ledger_badjson / "approvals" / "200-1-500-1-alice.json").write_bytes(b"[]")
        with self.assertRaises(ral.LedgerError):
            ral.verify_ledger(ledger_badjson)


if __name__ == "__main__":
    unittest.main()
