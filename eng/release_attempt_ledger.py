#!/usr/bin/env python3
"""Offline AD-15/AD-18 Release attempt classifier, 19-field ledger record, append-only store, and sign-off validators.

Strictly offline (no network or GitHub API calls) and Python 3.12+ standard-library only.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import sys
from collections.abc import Iterable, Sequence
from dataclasses import dataclass
from pathlib import Path
from typing import Any

_ENG_DIR = str(Path(__file__).resolve().parent)
if _ENG_DIR not in sys.path:
    sys.path.insert(0, _ENG_DIR)

import dependency_graph as dg  # noqa: E402
import release_handoff_v3 as hv3  # noqa: E402

LEDGER_RECORD_SCHEMA = "frontcomposer.release-ledger-record.v2"
APPROVAL_SCHEMA = "frontcomposer.release-ledger-approval.v1"
SIGNOFF_SCHEMA = "frontcomposer.release-ledger-signoff.v1"
SOLO_SIGNOFF_SCHEMA = "frontcomposer.release-ledger-solo-signoff.v1"

DISPOSITIONS = frozenset({
    "partial-publish-incident",
    "deferred-no-ci-handoff",
    "missing-artifact",
    "rejected-before-publication",
    "non-compliant",
    "gate-frozen",
    "no-releasable-commits",
    "compliant-candidate",
})
NON_INCIDENT_DISPOSITIONS = frozenset({
    "compliant-candidate",
    "rejected-before-publication",
    "gate-frozen",
    "no-releasable-commits",
})
INCIDENT_DISPOSITIONS = frozenset({
    "partial-publish-incident",
    "deferred-no-ci-handoff",
    "missing-artifact",
    "non-compliant",
})

PHASE_ORDER: tuple[str, ...] = (
    "ci-authentication",
    "quality-authentication",
    "builder",
    "publisher",
    "handoff",
    "github-release",
    "nuget",
    "post-release",
    "ledger",
)
PHASE_RANK: dict[str, int] = {phase: idx for idx, phase in enumerate(PHASE_ORDER)}

ALLOWED_PHASES_BY_DISPOSITION: dict[str, frozenset[str]] = {
    "deferred-no-ci-handoff": frozenset({"ci-authentication"}),
    "missing-artifact": frozenset({"ci-authentication", "builder", "publisher", "handoff"}),
    "partial-publish-incident": frozenset({"publisher", "github-release", "nuget"}),
    "non-compliant": frozenset(PHASE_ORDER),
}

REVIEW_STATES = frozenset({
    "not-requested",
    "approved",
    "missing-approval",
    "unexpected-approval",
})

LEDGER_RECORD_KEYS = frozenset({
    "schema",
    "release_run",
    "reported_conclusion",
    "quality_run",
    "verification_run",
    "candidate",
    "disposition",
    "prepublication_denial",
    "published",
    "tag",
    "manifest_verified",
    "attestation_verified",
    "published_bytes_verified",
    "repository_signatures_verified",
    "incident",
    "evaluator",
    "actors",
    "environment_protection",
    "publish_gate_variable",
})

GITHUB_LOGIN_RE = re.compile(r"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,37}[A-Za-z0-9])?$")
REVIEWER_TYPES = frozenset({"User", "Team"})
BRANCH_POLICY_TYPES = frozenset({"branch", "tag"})


class LedgerError(dg.GraphError):
    """Raised when a ledger record, sign-off, or classification input is invalid."""


class LedgerViolationError(LedgerError):
    """Raised on append-only, duplicate-key, or immutability violations (non-compliant / ledger)."""

    def __init__(
        self,
        message: str,
        *,
        disposition: str = "non-compliant",
        phase: str = "ledger",
    ) -> None:
        super().__init__(message)
        self.disposition = disposition
        self.phase = phase


def select_earliest_phase(phases: Iterable[str], default: str) -> str:
    """Return the earliest phase in the AD-15 total tie-break order."""
    valid = [p for p in phases if p in PHASE_RANK]
    if not valid:
        return default
    return min(valid, key=lambda p: PHASE_RANK[p])


# ---------------------------------------------------------------------------
# AD-18 actor & environment-protection validators
# ---------------------------------------------------------------------------


def validate_github_login(value: Any, context: str = "login") -> str:
    if type(value) is not str or GITHUB_LOGIN_RE.fullmatch(value) is None:
        raise LedgerError(f"{context}: invalid GitHub login {value!r}")
    return value


def validate_release_owner_logins(value: Any, context: str = "release_owner_logins") -> list[str]:
    if not isinstance(value, list) or not value:
        raise LedgerError(f"{context}: must be a nonempty array of lowercase GitHub logins")
    seen: set[str] = set()
    logins: list[str] = []
    for idx, item in enumerate(value):
        login = validate_github_login(item, f"{context}[{idx}]")
        if login != login.lower():
            raise LedgerError(f"{context}[{idx}]: must be ASCII-lowercase, got {login!r}")
        if login in seen:
            raise LedgerError(f"{context}[{idx}]: duplicate release owner login {login!r}")
        seen.add(login)
        logins.append(login)
    if logins != sorted(logins):
        raise LedgerError(f"{context}: must be ordinally sorted")
    return logins


def validate_environment_protection(
    value: Any, context: str = "environment_protection"
) -> dict[str, Any] | None:
    """Validate AD-18 environment_protection object or null."""
    if value is None:
        return None
    hv3.validate_ad5_domain(value, context)
    env = hv3.require_closed(
        value,
        {
            "name",
            "observed_at",
            "required_reviewers",
            "prevent_self_review",
            "can_admins_bypass",
            "deployment_branch_policy",
        },
        context,
    )
    if env["name"] != "production":
        raise LedgerError(f"{context}.name must be 'production'")
    hv3.require_timestamp(env["observed_at"], f"{context}.observed_at")
    hv3.require_bool(env["prevent_self_review"], f"{context}.prevent_self_review")
    hv3.require_bool(env["can_admins_bypass"], f"{context}.can_admins_bypass")

    reviewers = env["required_reviewers"]
    if not isinstance(reviewers, list):
        raise LedgerError(f"{context}.required_reviewers must be an array")
    rev_keys: list[tuple[str, int]] = []
    for idx, item in enumerate(reviewers):
        row = hv3.require_closed(
            item, {"type", "id", "login", "slug"}, f"{context}.required_reviewers[{idx}]"
        )
        rtype = row["type"]
        if type(rtype) is not str or rtype not in REVIEWER_TYPES:
            raise LedgerError(f"{context}.required_reviewers[{idx}].type must be 'User' or 'Team'")
        rid = hv3.require_int(row["id"], f"{context}.required_reviewers[{idx}].id", minimum=1)
        if rtype == "User":
            validate_github_login(row["login"], f"{context}.required_reviewers[{idx}].login")
            if row["slug"] is not None:
                raise LedgerError(f"{context}.required_reviewers[{idx}].slug must be null for User")
        else:
            if row["login"] is not None:
                raise LedgerError(f"{context}.required_reviewers[{idx}].login must be null for Team")
            slug = row["slug"]
            if type(slug) is not str or not slug or not slug.isascii():
                raise LedgerError(f"{context}.required_reviewers[{idx}].slug must be nonempty ASCII")
        rev_keys.append((rtype, rid))
    if rev_keys != sorted(rev_keys) or len(set(rev_keys)) != len(rev_keys):
        raise LedgerError(
            f"{context}.required_reviewers must be unique and sorted ordinally by (type, id)"
        )

    dbp = env["deployment_branch_policy"]
    if dbp is not None:
        dbp_obj = hv3.require_closed(
            dbp,
            {"protected_branches", "custom_branch_policies", "policies"},
            f"{context}.deployment_branch_policy",
        )
        hv3.require_bool(
            dbp_obj["protected_branches"],
            f"{context}.deployment_branch_policy.protected_branches",
        )
        custom = hv3.require_bool(
            dbp_obj["custom_branch_policies"],
            f"{context}.deployment_branch_policy.custom_branch_policies",
        )
        policies = dbp_obj["policies"]
        if not isinstance(policies, list):
            raise LedgerError(f"{context}.deployment_branch_policy.policies must be an array")
        if not custom and policies:
            raise LedgerError(
                f"{context}.deployment_branch_policy.policies must be [] when custom_branch_policies is false"
            )
        pol_keys: list[tuple[str, str]] = []
        for idx, entry in enumerate(policies):
            pol = hv3.require_closed(
                entry, {"name", "type"}, f"{context}.deployment_branch_policy.policies[{idx}]"
            )
            pname = pol["name"]
            ptype = pol["type"]
            if type(pname) is not str or not pname or not pname.isascii():
                raise LedgerError(
                    f"{context}.deployment_branch_policy.policies[{idx}].name must be nonempty ASCII"
                )
            if type(ptype) is not str or ptype not in BRANCH_POLICY_TYPES:
                raise LedgerError(
                    f"{context}.deployment_branch_policy.policies[{idx}].type must be 'branch' or 'tag'"
                )
            pol_keys.append((ptype, pname))
        if pol_keys != sorted(pol_keys) or len(set(pol_keys)) != len(pol_keys):
            raise LedgerError(
                f"{context}.deployment_branch_policy.policies must be unique and sorted ordinally by (type, name)"
            )
    return env


def is_environment_protection_compliant(
    env_protection: dict[str, Any] | None,
    release_owner_logins: Sequence[str],
) -> bool:
    """Evaluate the closed AD-18 environment-protection compliance predicate."""
    if env_protection is None:
        return False
    if env_protection["can_admins_bypass"] is not False:
        return False
    if not env_protection["required_reviewers"]:
        return False
    if len(release_owner_logins) >= 2 and env_protection["prevent_self_review"] is not True:
        return False
    dbp = env_protection["deployment_branch_policy"]
    if dbp is None:
        return False
    if dbp["protected_branches"] is not False or dbp["custom_branch_policies"] is not True:
        return False
    return dbp["policies"] == [{"name": "main", "type": "branch"}]


def compute_review_state(
    *,
    publisher_skipped: bool,
    approvers: Sequence[str],
    release_owner_logins: Sequence[str],
    dispatching_actor: str,
    triggering_actor: str,
) -> str:
    """Compute the deterministic AD-18 review_state enum value."""
    owners = set(validate_release_owner_logins(list(release_owner_logins)))
    validate_github_login(dispatching_actor, "dispatching_actor")
    validate_github_login(triggering_actor, "triggering_actor")
    for idx, approver in enumerate(approvers):
        validate_github_login(approver, f"approvers[{idx}]")

    if publisher_skipped:
        return "not-requested" if len(approvers) == 0 else "unexpected-approval"

    authorized = [login for login in approvers if login.lower() in owners]
    if not authorized:
        return "missing-approval"
    if len(owners) >= 2:
        actor_set = {dispatching_actor.lower(), triggering_actor.lower()}
        if not any(login.lower() not in actor_set for login in authorized):
            return "missing-approval"
    return "approved"


def validate_actors(
    value: Any,
    *,
    environment_protection: dict[str, Any] | None,
    context: str = "actors",
) -> dict[str, Any] | None:
    """Validate AD-18 actors object or null."""
    if value is None:
        return None
    hv3.validate_ad5_domain(value, context)
    actors = hv3.require_closed(
        value, {"dispatching_actor", "triggering_actor", "environment"}, context
    )
    validate_github_login(actors["dispatching_actor"], f"{context}.dispatching_actor")
    validate_github_login(actors["triggering_actor"], f"{context}.triggering_actor")
    env = actors["environment"]
    if env is None:
        return actors
    if environment_protection is None:
        raise LedgerError(
            f"{context}.environment must be null when environment_protection is null"
        )
    env_obj = hv3.require_closed(
        env,
        {"name", "review_state", "approvers", "approval_observed_at"},
        f"{context}.environment",
    )
    if env_obj["name"] != "production":
        raise LedgerError(f"{context}.environment.name must be 'production'")
    state = env_obj["review_state"]
    if type(state) is not str or state not in REVIEW_STATES:
        raise LedgerError(f"{context}.environment.review_state is invalid: {state!r}")
    hv3.require_timestamp(
        env_obj["approval_observed_at"], f"{context}.environment.approval_observed_at"
    )
    if env_obj["approval_observed_at"] != environment_protection["observed_at"]:
        raise LedgerError(
            f"{context}.environment.approval_observed_at must equal environment_protection.observed_at"
        )
    approvers = env_obj["approvers"]
    if not isinstance(approvers, list):
        raise LedgerError(f"{context}.environment.approvers must be an array")
    for idx, login in enumerate(approvers):
        validate_github_login(login, f"{context}.environment.approvers[{idx}]")
    sorted_approvers = sorted(approvers, key=lambda login: (login.lower(), login))
    if approvers != sorted_approvers or len(set(approvers)) != len(approvers):
        raise LedgerError(
            f"{context}.environment.approvers must be unique and sorted by (login.lower(), login)"
        )
    if state == "not-requested" and approvers:
        raise LedgerError(f"{context}.environment.approvers must be [] for 'not-requested'")
    if state in {"approved", "unexpected-approval"} and not approvers:
        raise LedgerError(f"{context}.environment.approvers must be nonempty for {state!r}")
    return actors


# ---------------------------------------------------------------------------
# 19-field frontcomposer.release-ledger-record.v2 validator
# ---------------------------------------------------------------------------


def _validate_run_projection(
    value: Any,
    *,
    expected_workflow_path: str,
    context: str,
) -> dict[str, Any]:
    run = hv3.require_closed(
        value,
        {"repository", "workflow_path", "run_id", "run_attempt", "conclusion"},
        context,
    )
    if run["repository"] != hv3.ROOT_REPOSITORY or run["workflow_path"] != expected_workflow_path:
        raise LedgerError(
            f"{context}: expected ({hv3.ROOT_REPOSITORY!r}, {expected_workflow_path!r})"
        )
    hv3.require_int(run["run_id"], f"{context}.run_id", minimum=1)
    hv3.require_int(run["run_attempt"], f"{context}.run_attempt", minimum=1)
    conc = run["conclusion"]
    if type(conc) is not str or conc not in hv3.GITHUB_CONCLUSIONS:
        raise LedgerError(f"{context}.conclusion is invalid: {conc!r}")
    return run


def validate_ledger_record(
    value: Any,
    *,
    policy: dict[str, Any] | None = None,
    release_owner_logins: Sequence[str] | None = None,
) -> dict[str, Any]:
    """Validate the 19-field closed frontcomposer.release-ledger-record.v2 schema."""
    hv3.validate_ad5_domain(value, "ledger_record")
    rec = hv3.require_closed(value, LEDGER_RECORD_KEYS, "ledger_record")
    if rec["schema"] != LEDGER_RECORD_SCHEMA:
        raise LedgerError(f"ledger_record.schema must be {LEDGER_RECORD_SCHEMA!r}")

    release_run = _validate_run_projection(
        rec["release_run"],
        expected_workflow_path=hv3.RELEASE_WORKFLOW_PATH,
        context="ledger_record.release_run",
    )
    reported = rec["reported_conclusion"]
    if reported is not None and (type(reported) is not str or reported not in hv3.REPORTED_CONCLUSIONS):
        raise LedgerError(f"ledger_record.reported_conclusion is invalid: {reported!r}")

    quality_run = rec["quality_run"]
    if quality_run is not None:
        _validate_run_projection(
            quality_run,
            expected_workflow_path=hv3.QUALITY_WORKFLOW_PATH,
            context="ledger_record.quality_run",
        )

    _validate_run_projection(
        rec["verification_run"],
        expected_workflow_path=hv3.POST_RELEASE_WORKFLOW_PATH,
        context="ledger_record.verification_run",
    )

    candidate = rec["candidate"]
    if candidate is not None:
        hv3.require_commit(candidate, "ledger_record.candidate")

    disposition = rec["disposition"]
    if type(disposition) is not str or disposition not in DISPOSITIONS:
        raise LedgerError(f"ledger_record.disposition is invalid: {disposition!r}")

    denial = rec["prepublication_denial"]
    if disposition == "rejected-before-publication":
        if type(denial) is not str or denial not in hv3.PREPUBLICATION_DENIALS:
            raise LedgerError(
                "ledger_record.prepublication_denial must be a closed AD-15 denial for rejected-before-publication"
            )
    elif denial is not None:
        raise LedgerError(
            f"ledger_record.prepublication_denial must be null for disposition {disposition!r}"
        )

    published = hv3.require_bool(rec["published"], "ledger_record.published")
    tag = rec["tag"]
    if tag is not None:
        if type(tag) is not str or not tag.startswith("v"):
            raise LedgerError(f"ledger_record.tag must start with 'v', got {tag!r}")
        hv3.require_version(tag[1:], "ledger_record.tag")

    manifest_verified = hv3.require_bool(
        rec["manifest_verified"], "ledger_record.manifest_verified"
    )
    attestation_verified = hv3.require_bool(
        rec["attestation_verified"], "ledger_record.attestation_verified"
    )
    published_bytes_verified = hv3.require_bool(
        rec["published_bytes_verified"], "ledger_record.published_bytes_verified"
    )
    repository_signatures_verified = hv3.require_bool(
        rec["repository_signatures_verified"], "ledger_record.repository_signatures_verified"
    )

    incident = rec["incident"]
    if disposition in NON_INCIDENT_DISPOSITIONS:
        if incident is not None:
            raise LedgerError(
                f"ledger_record.incident must be null for non-incident disposition {disposition!r}"
            )
    else:
        inc_obj = hv3.require_closed(incident, {"kind", "phase"}, "ledger_record.incident")
        if inc_obj["kind"] != disposition:
            raise LedgerError(
                f"ledger_record.incident.kind must equal disposition {disposition!r}"
            )
        phase = inc_obj["phase"]
        allowed_phases = ALLOWED_PHASES_BY_DISPOSITION[disposition]
        if type(phase) is not str or phase not in allowed_phases:
            raise LedgerError(
                f"ledger_record.incident.phase {phase!r} is not valid for {disposition!r}"
            )

    evaluator = hv3.validate_evaluator(
        rec["evaluator"],
        "ledger_record.evaluator",
        allow_null_reusable=True,
        require_null_reusable=True,
    )
    if (
        evaluator["caller"]["repository"] != hv3.ROOT_REPOSITORY
        or evaluator["caller"]["workflow_path"] != hv3.POST_RELEASE_WORKFLOW_PATH
    ):
        raise LedgerError(
            "ledger_record.evaluator.caller must name FrontComposer release-evidence.yml"
        )
    if policy is not None:
        hv3.verify_evaluator_authorized(policy, "post_release", evaluator)

    env_prot = validate_environment_protection(
        rec["environment_protection"], "ledger_record.environment_protection"
    )
    actors = validate_actors(
        rec["actors"], environment_protection=env_prot, context="ledger_record.actors"
    )
    gate = hv3.require_publish_gate_variable(
        rec["publish_gate_variable"], "ledger_record.publish_gate_variable"
    )

    # Disposition-specific invariants (AD-15/AD-18).
    if disposition in NON_INCIDENT_DISPOSITIONS:
        if release_run["run_attempt"] != 1:
            raise LedgerError(
                f"ledger_record: non-incident disposition {disposition!r} requires release_run.run_attempt == 1"
            )
        if quality_run is None or quality_run["conclusion"] != "success":
            raise LedgerError(
                f"ledger_record: non-incident disposition {disposition!r} requires non-null quality_run with conclusion == 'success'"
            )
        if actors is None or actors["environment"] is None or env_prot is None:
            raise LedgerError(
                f"ledger_record: non-incident disposition {disposition!r} requires non-null actors, actors.environment, and environment_protection"
            )

    if disposition not in {"compliant-candidate", "partial-publish-incident"} and published:
        raise LedgerError(f"ledger_record: {disposition!r} requires published=false")

    if disposition == "compliant-candidate":
        if gate != "true" or not published or tag is None or candidate is None:
            raise LedgerError(
                "ledger_record: compliant-candidate requires gate=='true', published=true, non-null tag and candidate"
            )
        if not (
            manifest_verified
            and attestation_verified
            and published_bytes_verified
            and repository_signatures_verified
        ):
            raise LedgerError(
                "ledger_record: compliant-candidate requires all four verification booleans to be true"
            )
        assert actors is not None and actors["environment"] is not None
        if actors["environment"]["review_state"] != "approved":
            raise LedgerError("ledger_record: compliant-candidate requires review_state=='approved'")
        if release_owner_logins is not None:
            owners_list = validate_release_owner_logins(list(release_owner_logins))
            if not is_environment_protection_compliant(env_prot, owners_list):
                raise LedgerError(
                    "ledger_record: compliant-candidate requires compliant environment_protection"
                )
            if (
                compute_review_state(
                    publisher_skipped=False,
                    approvers=actors["environment"]["approvers"],
                    release_owner_logins=owners_list,
                    dispatching_actor=actors["dispatching_actor"],
                    triggering_actor=actors["triggering_actor"],
                )
                != "approved"
            ):
                raise LedgerError(
                    "ledger_record: compliant-candidate approvers do not satisfy AD-18 authorization"
                )
    elif disposition == "gate-frozen":
        if gate == "true" or published:
            raise LedgerError(
                "ledger_record: gate-frozen requires publish_gate_variable != 'true' and published=false"
            )
        assert actors is not None and actors["environment"] is not None
        if actors["environment"]["review_state"] != "not-requested":
            raise LedgerError("ledger_record: gate-frozen requires review_state=='not-requested'")
    elif disposition == "no-releasable-commits":
        if gate != "true" or published or tag is not None:
            raise LedgerError(
                "ledger_record: no-releasable-commits requires gate=='true', published=false, tag=null"
            )
        assert actors is not None and actors["environment"] is not None
        if actors["environment"]["review_state"] != "not-requested":
            raise LedgerError(
                "ledger_record: no-releasable-commits requires review_state=='not-requested'"
            )
    elif disposition == "rejected-before-publication":
        if gate != "true" or published:
            raise LedgerError(
                "ledger_record: rejected-before-publication requires gate=='true' and published=false"
            )
        assert actors is not None and actors["environment"] is not None
        if denial == "builder-failed":
            if actors["environment"]["review_state"] != "not-requested":
                raise LedgerError(
                    "ledger_record: builder-failed rejected-before-publication requires review_state=='not-requested'"
                )
        else:
            if actors["environment"]["review_state"] != "approved":
                raise LedgerError(
                    "ledger_record: post-entry rejected-before-publication requires review_state=='approved'"
                )
            if release_owner_logins is not None:
                owners_list = validate_release_owner_logins(list(release_owner_logins))
                if not is_environment_protection_compliant(env_prot, owners_list):
                    raise LedgerError(
                        "ledger_record: post-entry rejected-before-publication requires compliant environment_protection"
                    )
                if (
                    compute_review_state(
                        publisher_skipped=False,
                        approvers=actors["environment"]["approvers"],
                        release_owner_logins=owners_list,
                        dispatching_actor=actors["dispatching_actor"],
                        triggering_actor=actors["triggering_actor"],
                    )
                    != "approved"
                ):
                    raise LedgerError(
                        "ledger_record: post-entry rejected-before-publication approvers do not satisfy AD-18 authorization"
                    )

    return rec


# ---------------------------------------------------------------------------
# AD-15 Total Ordered Classifier (Priorities 1 -> 6)
# ---------------------------------------------------------------------------


@dataclass(frozen=True)
class HandoffArchiveState:
    """Validated or failed state of the release-verification-handoff-<run_id>-<run_attempt> archive."""

    status: str  # "v3" | "deferred" | "missing" | "malformed" | "squatted"
    handoff: dict[str, Any] | None = None
    sentinel: dict[str, Any] | None = None
    error: str | None = None
    phase: str = "handoff"
    publication_started_signal: bool = False
    published_signal: bool = False


@dataclass(frozen=True)
class ExternalInspection:
    """Result of inspecting GitHub Release and NuGet for external mutations."""

    github_found: bool = False
    nuget_found: bool = False
    conclusive: bool = True
    github_verified: bool = False
    nuget_bytes_verified: bool = False
    repository_signatures_verified: bool = False
    github_issue: bool = False
    nuget_issue: bool = False


def inspect_handoff_archive(
    archive: Path | None,
    *,
    artifact_name: str | None = None,
    expected_archive_sha256: str | None = None,
    expected_release_run: dict[str, Any] | None = None,
    expected_head_sha: str | None = None,
    expected_ci_handoff_sha256: str | None = None,
    policy: dict[str, Any] | None = None,
    publisher_result: dict[str, Any] | None = None,
) -> HandoffArchiveState:
    """Inspect a handoff archive into HandoffArchiveState without masking publication_started signals."""
    if archive is None or not archive.is_file():
        return HandoffArchiveState(status="missing", error="handoff archive missing", phase="handoff")
    try:
        res = hv3.validate_handoff_archive(
            archive,
            artifact_name=artifact_name,
            expected_archive_sha256=expected_archive_sha256,
            expected_release_run=expected_release_run,
            expected_head_sha=expected_head_sha,
            expected_ci_handoff_sha256=expected_ci_handoff_sha256,
            policy=policy,
            publisher_result=publisher_result,
        )
        if res["kind"] == "v3":
            handoff = res["handoff"]
            return HandoffArchiveState(
                status="v3",
                handoff=handoff,
                publication_started_signal=bool(handoff["release"]["publication_started"]),
                published_signal=bool(handoff["release"]["published"]),
            )
        sentinel = res["sentinel"]
        return HandoffArchiveState(status="deferred", sentinel=sentinel)
    except hv3.HandoffV3Error as exc:
        # Check bounded raw members for publication_started / published / publication_started_artifact
        # signals so Priority 1 is never shadowed by a malformed deferred sentinel or handoff.
        pub_signal = False
        published_sig = False
        try:
            _, members = hv3.read_governance_archive(
                archive,
                capture_members={hv3.HANDOFF_MEMBER_NAME, hv3.DEFERRED_MEMBER_NAME},
            )
            for mname in (hv3.HANDOFF_MEMBER_NAME, hv3.DEFERRED_MEMBER_NAME):
                if mname in members and members[mname][2] is not None:
                    try:
                        parsed = hv3.load_ad5_json(members[mname][2], mname)
                        if isinstance(parsed, dict):
                            if parsed.get("publication_started") is True:
                                pub_signal = True
                            if parsed.get("publication_started_artifact") is not None:
                                pub_signal = True
                            rel = parsed.get("release")
                            if isinstance(rel, dict):
                                if rel.get("publication_started") is True:
                                    pub_signal = True
                                if rel.get("published") is True:
                                    pub_signal = True
                                    published_sig = True
                    except hv3.HandoffV3Error:
                        pass
        except hv3.HandoffV3Error:
            pass
        return HandoffArchiveState(
            status="malformed",
            error=str(exc),
            phase="handoff",
            publication_started_signal=pub_signal,
            published_signal=published_sig,
        )


def classify_attempt(
    *,
    release_run: dict[str, Any],
    verification_run: dict[str, Any],
    post_release_evaluator: dict[str, Any],
    handoff_state: HandoffArchiveState,
    external_inspection: ExternalInspection,
    publication_started: bool = False,
    published: bool = False,
    publisher_conclusion: str | None = None,
    publisher_verified_skipped: bool | None = None,
    builder_conclusion: str | None = None,
    verify_source_conclusion: str | None = None,
    verify_release_policy_conclusion: str | None = None,
    topology_valid: bool = True,
    release_plan_present: bool | None = None,
    candidate_head_sha: str | None = None,
    quality_run: dict[str, Any] | None = None,
    quality_authenticated: bool = True,
    ci_handoff_exists_for_candidate: bool = False,
    ci_auth_valid: bool = True,
    policy_evaluator_valid: bool = True,
    verifier_closure_valid: bool = True,
    manifest_verified: bool = False,
    attestation_verified: bool = False,
    published_bytes_verified: bool = False,
    repository_signatures_verified: bool = False,
    missing_artifact_phases: Sequence[str] = (),
    non_compliant_phases: Sequence[str] = (),
    actors: dict[str, Any] | None = None,
    environment_protection: dict[str, Any] | None = None,
    release_owner_logins: Sequence[str] = (),
    publish_gate_variable: str | None = None,
    reported_conclusion: str | None = None,
    prepublication_denial: str | None = None,
    tag: str | None = None,
    publisher_rejected_before_runner: bool = False,
) -> dict[str, Any]:
    """Execute AD-15 Priorities 1->6 in strict order and emit a validated 19-field ledger record."""
    _validate_run_projection(
        release_run,
        expected_workflow_path=hv3.RELEASE_WORKFLOW_PATH,
        context="release_run",
    )
    _validate_run_projection(
        verification_run,
        expected_workflow_path=hv3.POST_RELEASE_WORKFLOW_PATH,
        context="verification_run",
    )
    hv3.validate_evaluator(
        post_release_evaluator,
        "post_release_evaluator",
        allow_null_reusable=True,
        require_null_reusable=True,
    )
    if environment_protection is not None:
        validate_environment_protection(environment_protection, "environment_protection")
    if actors is not None:
        validate_actors(actors, environment_protection=environment_protection, context="actors")
    owners = (
        validate_release_owner_logins(list(release_owner_logins))
        if release_owner_logins
        else []
    )
    if handoff_state.status not in {"v3", "deferred", "missing", "malformed", "squatted"}:
        raise LedgerError(f"invalid handoff_state.status: {handoff_state.status!r}")

    handoff_v3 = handoff_state.handoff if handoff_state.status == "v3" else None
    sentinel = handoff_state.sentinel if handoff_state.status == "deferred" else None

    # Verify handoff/sentinel coordinates and candidate against authenticated release_run/head_sha.
    coords_valid = True
    if handoff_v3 is not None:
        hr = handoff_v3["release_run"]
        if (
            hr["repository"] != release_run["repository"]
            or hr["workflow_path"] != release_run["workflow_path"]
            or hr["run_id"] != release_run["run_id"]
            or hr["run_attempt"] != release_run["run_attempt"]
        ):
            coords_valid = False
        if candidate_head_sha is not None:
            if not hv3._is_valid_commit(candidate_head_sha) or handoff_v3["candidate"] != candidate_head_sha:
                coords_valid = False
    elif sentinel is not None:
        sr = sentinel["release_run"]
        if (
            sr["repository"] != release_run["repository"]
            or sr["workflow_path"] != release_run["workflow_path"]
            or sr["run_id"] != release_run["run_id"]
            or sr["run_attempt"] != release_run["run_attempt"]
        ):
            coords_valid = False
        if candidate_head_sha is not None:
            if hv3._is_valid_commit(candidate_head_sha):
                if sentinel["candidate"] != candidate_head_sha:
                    coords_valid = False
            elif sentinel["candidate"] is not None:
                coords_valid = False

    # Derive effective fields from handoff/sentinel when not overridden.
    eff_pub_started = bool(
        publication_started
        or handoff_state.publication_started_signal
        or (handoff_v3 is not None and handoff_v3["release"]["publication_started"])
    )
    eff_published = bool(
        published
        or handoff_state.published_signal
        or (handoff_v3 is not None and handoff_v3["release"]["published"])
    )
    eff_gate = publish_gate_variable
    if eff_gate is None and handoff_v3 is not None:
        eff_gate = handoff_v3["release"]["publish_gate_variable"]
    elif eff_gate is None and sentinel is not None:
        eff_gate = sentinel["publish_gate_variable"]

    eff_denial = prepublication_denial
    if eff_denial is None and handoff_v3 is not None:
        eff_denial = handoff_v3["prepublication_denial"]

    eff_tag = tag
    if eff_tag is None and handoff_v3 is not None:
        eff_tag = handoff_v3["release"]["tag"]

    eff_reported = reported_conclusion
    if eff_reported is None and handoff_v3 is not None:
        eff_reported = handoff_v3["release_run"]["conclusion"]
    elif eff_reported is None and sentinel is not None:
        eff_reported = sentinel["release_run"]["conclusion"]

    eff_candidate: str | None = None
    if handoff_v3 is not None:
        eff_candidate = handoff_v3["candidate"]
    elif sentinel is not None:
        eff_candidate = sentinel["candidate"]
    elif candidate_head_sha is not None and hv3._is_valid_commit(candidate_head_sha):
        eff_candidate = candidate_head_sha

    eff_quality_run = quality_run
    if eff_quality_run is None and handoff_v3 is not None and handoff_v3["quality_run"] is not None:
        qr = handoff_v3["quality_run"]
        eff_quality_run = {
            "repository": qr["repository"],
            "workflow_path": qr["workflow_path"],
            "run_id": qr["run_id"],
            "run_attempt": qr["run_attempt"],
            "conclusion": qr["conclusion"],
        }

    eff_builder_conc = builder_conclusion
    if eff_builder_conc is None and handoff_v3 is not None:
        eff_builder_conc = handoff_v3["release_run"]["job_results"]["build-publication-candidate"]
    elif eff_builder_conc is None and sentinel is not None:
        eff_builder_conc = sentinel["release_run"]["job_results"]["build-publication-candidate"]

    eff_pub_conc = publisher_conclusion
    if eff_pub_conc is None and handoff_v3 is not None:
        eff_pub_conc = handoff_v3["release_run"]["job_results"]["release"]
    elif eff_pub_conc is None and sentinel is not None:
        eff_pub_conc = sentinel["release_run"]["job_results"]["release"]

    eff_vs_conc = verify_source_conclusion
    if eff_vs_conc is None and handoff_v3 is not None:
        eff_vs_conc = handoff_v3["release_run"]["job_results"]["verify-source"]
    elif eff_vs_conc is None and sentinel is not None:
        eff_vs_conc = sentinel["release_run"]["job_results"]["verify-source"]

    eff_vrp_conc = verify_release_policy_conclusion
    if eff_vrp_conc is None and handoff_v3 is not None:
        eff_vrp_conc = handoff_v3["release_run"]["job_results"]["verify-release-policy"]
    elif eff_vrp_conc is None and sentinel is not None:
        eff_vrp_conc = sentinel["release_run"]["job_results"]["verify-release-policy"]

    if publisher_verified_skipped is not None:
        pub_skipped = bool(publisher_verified_skipped)
        pub_ran = not pub_skipped
    else:
        pub_skipped = eff_pub_conc == "skipped"
        pub_ran = not pub_skipped and eff_pub_conc is not None

    eff_plan_present = release_plan_present
    if eff_plan_present is None and handoff_v3 is not None:
        eff_plan_present = handoff_v3["release"]["version"] is not None

    env_review_state = (
        actors["environment"]["review_state"]
        if actors is not None and actors["environment"] is not None
        else None
    )
    recomputed_review_state: str | None = None
    if (
        actors is not None
        and actors["environment"] is not None
        and (publisher_verified_skipped is not None or eff_pub_conc is not None)
    ):
        if pub_skipped:
            recomputed_review_state = (
                "not-requested"
                if len(actors["environment"]["approvers"]) == 0
                else "unexpected-approval"
            )
        elif owners:
            recomputed_review_state = compute_review_state(
                publisher_skipped=False,
                approvers=actors["environment"]["approvers"],
                release_owner_logins=owners,
                dispatching_actor=actors["dispatching_actor"],
                triggering_actor=actors["triggering_actor"],
            )
        else:
            recomputed_review_state = "missing-approval"
    effective_review_state = (
        recomputed_review_state
        if recomputed_review_state is not None and recomputed_review_state != env_review_state
        else env_review_state
    )
    review_state_matches = (
        recomputed_review_state is None or recomputed_review_state == env_review_state
    )
    env_compliant = (
        bool(owners) and is_environment_protection_compliant(environment_protection, owners)
        if environment_protection is not None
        else False
    )

    # ------------------------------------------------------------------
    # PRIORITY 1: partial-publish-incident vs compliant-candidate
    # ------------------------------------------------------------------
    p1_a = eff_pub_started
    p1_b = bool(external_inspection.github_found or external_inspection.nuget_found)
    p1_c = (not external_inspection.conclusive) and (eff_pub_started or pub_ran)
    p1_d = eff_published and ((not eff_pub_started) or (eff_pub_conc != "success"))
    p1_e = (
        eff_pub_conc == "success"
        and eff_plan_present is True
        and eff_gate == "true"
        and ((not eff_pub_started) or (not eff_published))
    )

    disposition: str
    incident: dict[str, str] | None
    record_denial: str | None = None

    if p1_a or p1_b or p1_c or p1_d or p1_e:
        all_compliant = (
            release_run["run_attempt"] == 1
            and handoff_state.status == "v3"
            and coords_valid
            and topology_valid
            and not missing_artifact_phases
            and ci_auth_valid
            and quality_authenticated
            and eff_quality_run is not None
            and eff_quality_run["conclusion"] == "success"
            and policy_evaluator_valid
            and verifier_closure_valid
            and not non_compliant_phases
            and eff_gate == "true"
            and eff_plan_present is True
            and eff_vs_conc == "success"
            and eff_vrp_conc == "success"
            and eff_builder_conc == "success"
            and eff_pub_conc == "success"
            and not pub_skipped
            and eff_pub_started is True
            and eff_published is True
            and eff_denial is None
            and eff_candidate is not None
            and eff_tag is not None
            and actors is not None
            and actors["environment"] is not None
            and env_review_state == "approved"
            and review_state_matches
            and env_compliant
            and manifest_verified is True
            and attestation_verified is True
            and published_bytes_verified is True
            and repository_signatures_verified is True
            and external_inspection.conclusive is True
            and external_inspection.github_found is True
            and external_inspection.nuget_found is True
            and external_inspection.github_verified is True
            and external_inspection.nuget_bytes_verified is True
            and external_inspection.repository_signatures_verified is True
            and not external_inspection.github_issue
            and not external_inspection.nuget_issue
        )
        if all_compliant:
            disposition = "compliant-candidate"
            incident = None
        else:
            p1_phases: list[str] = []
            gh_failed = bool(
                external_inspection.github_issue
                or (external_inspection.github_found and not external_inspection.github_verified)
                or (not external_inspection.github_found and external_inspection.nuget_found)
            )
            nuget_failed = bool(
                external_inspection.nuget_issue
                or (external_inspection.github_found and not external_inspection.nuget_found)
                or (
                    external_inspection.nuget_found
                    and (
                        not external_inspection.nuget_bytes_verified
                        or not external_inspection.repository_signatures_verified
                        or not repository_signatures_verified
                    )
                )
                or (
                    external_inspection.github_verified
                    and not external_inspection.github_issue
                    and (not published_bytes_verified or not repository_signatures_verified)
                )
            )
            has_external_mutation_issue = gh_failed or nuget_failed
            publisher_failed = (
                (eff_pub_started and not external_inspection.github_found and not external_inspection.nuget_found)
                or not external_inspection.conclusive
                or p1_d
                or p1_e
                or (not eff_pub_started and p1_b)
                or handoff_state.status != "v3"
                or not coords_valid
                or not topology_valid
                or bool(missing_artifact_phases)
                or release_run["run_attempt"] != 1
                or eff_gate != "true"
                or eff_plan_present is not True
                or eff_vs_conc != "success"
                or eff_vrp_conc != "success"
                or eff_builder_conc != "success"
                or (eff_pub_conc != "success" and not has_external_mutation_issue)
                or pub_skipped
                or not ci_auth_valid
                or not quality_authenticated
                or eff_quality_run is None
                or eff_quality_run["conclusion"] != "success"
                or not policy_evaluator_valid
                or not verifier_closure_valid
                or not manifest_verified
                or not attestation_verified
                or actors is None
                or actors["environment"] is None
                or env_review_state != "approved"
                or not review_state_matches
                or not env_compliant
                or eff_denial is not None
                or eff_candidate is None
                or eff_tag is None
                or bool(non_compliant_phases)
            )
            if publisher_failed:
                p1_phases.append("publisher")
            if gh_failed:
                p1_phases.append("github-release")
            if nuget_failed:
                p1_phases.append("nuget")
            disposition = "partial-publish-incident"
            incident = {
                "kind": "partial-publish-incident",
                "phase": select_earliest_phase(p1_phases, default="publisher"),
            }
    else:
        # ------------------------------------------------------------------
        # PRIORITY 2: deferred-no-ci-handoff
        # ------------------------------------------------------------------
        deferred_structural_ok = (
            handoff_state.status == "deferred"
            and sentinel is not None
            and coords_valid
            and eff_vs_conc != "success"
            and not ci_handoff_exists_for_candidate
            and pub_skipped
            and topology_valid
        )
        deferred_solely_unexpected_approval = (
            deferred_structural_ok and effective_review_state == "unexpected-approval"
        )

        if deferred_structural_ok and effective_review_state != "unexpected-approval":
            disposition = "deferred-no-ci-handoff"
            incident = {"kind": "deferred-no-ci-handoff", "phase": "ci-authentication"}
        else:
            # ------------------------------------------------------------------
            # PRIORITY 3: missing-artifact
            # ------------------------------------------------------------------
            p3_phases: list[str] = []
            if handoff_state.status in {"missing", "malformed", "squatted"}:
                p3_phases.append(
                    handoff_state.phase
                    if handoff_state.phase in ALLOWED_PHASES_BY_DISPOSITION["missing-artifact"]
                    else "handoff"
                )
            elif handoff_state.status == "deferred" and not deferred_solely_unexpected_approval:
                p3_phases.append("handoff")
            if not coords_valid:
                p3_phases.append("handoff")
            if not topology_valid:
                p3_phases.append("handoff")
            for phase in missing_artifact_phases:
                p3_phases.append(
                    phase
                    if phase in ALLOWED_PHASES_BY_DISPOSITION["missing-artifact"]
                    else "handoff"
                )
            if handoff_v3 is not None:
                if (eff_builder_conc == "success") != (handoff_v3["publication_candidate"] is not None):
                    p3_phases.append("builder")

            if p3_phases:
                disposition = "missing-artifact"
                incident = {
                    "kind": "missing-artifact",
                    "phase": select_earliest_phase(p3_phases, default="handoff"),
                }
            else:
                # --------------------------------------------------------------
                # Collect Priority 5 compliance checks (also gates P4 and P6)
                # --------------------------------------------------------------
                p5_phases: list[str] = list(non_compliant_phases)
                if deferred_solely_unexpected_approval:
                    p5_phases.append("publisher")
                else:
                    if not ci_auth_valid or eff_vs_conc != "success":
                        p5_phases.append("ci-authentication")
                    if (
                        not quality_authenticated
                        or eff_quality_run is None
                        or eff_quality_run["conclusion"] != "success"
                    ):
                        p5_phases.append("quality-authentication")
                    if eff_vrp_conc != "success":
                        p5_phases.append("publisher")
                    if eff_builder_conc == "cancelled":
                        p5_phases.append("builder")
                    if eff_gate != "true" and eff_builder_conc == "failure":
                        p5_phases.append("builder")
                    if release_run["run_attempt"] != 1:
                        p5_phases.append("publisher")
                    if not policy_evaluator_valid:
                        p5_phases.append("publisher")
                    if pub_ran and (eff_gate != "true" or eff_plan_present is not True):
                        p5_phases.append("publisher")
                    if eff_gate != "true" and eff_denial is not None:
                        p5_phases.append("publisher")
                    if publisher_rejected_before_runner:
                        p5_phases.append("publisher")

                    # AD-18 actor/environment checks.
                    if (
                        actors is None
                        or actors["environment"] is None
                        or environment_protection is None
                    ):
                        p5_phases.append("post-release")
                    else:
                        if not review_state_matches:
                            p5_phases.append("publisher")
                        if pub_skipped:
                            if effective_review_state != "not-requested" or actors["environment"]["approvers"]:
                                p5_phases.append("publisher")
                        elif pub_ran:
                            if effective_review_state != "approved" or not env_compliant:
                                p5_phases.append("publisher")

                if not verifier_closure_valid:
                    p5_phases.append("post-release")

                # Check Priority 4 eligibility (rejected-before-publication).
                p4_denial_consistent = False
                if (
                    not p5_phases
                    and handoff_state.status == "v3"
                    and eff_gate == "true"
                    and eff_pub_started is False
                    and eff_published is False
                    and eff_denial in hv3.PREPUBLICATION_DENIALS
                ):
                    if eff_denial == "builder-failed":
                        p4_denial_consistent = (
                            eff_builder_conc == "failure"
                            and pub_skipped
                            and env_review_state == "not-requested"
                        )
                    else:
                        p4_denial_consistent = (
                            eff_builder_conc == "success"
                            and pub_ran
                            and eff_pub_conc == "failure"
                            and env_review_state == "approved"
                            and review_state_matches
                            and env_compliant
                        )

                if p4_denial_consistent:
                    # PRIORITY 4: rejected-before-publication
                    disposition = "rejected-before-publication"
                    incident = None
                    record_denial = eff_denial
                else:
                    # Non-denial failures in builder/publisher under gate == "true" route to P5.
                    if eff_gate == "true" and eff_builder_conc == "failure":
                        p5_phases.append("builder")
                    if pub_ran:
                        p5_phases.append("publisher")
                    if eff_denial is not None:
                        p5_phases.append("publisher")

                    if p5_phases:
                        # PRIORITY 5: non-compliant
                        disposition = "non-compliant"
                        incident = {
                            "kind": "non-compliant",
                            "phase": select_earliest_phase(p5_phases, default="publisher"),
                        }
                    else:
                        # PRIORITY 6: disjoint non-incident states
                        common_p6 = (
                            handoff_state.status == "v3"
                            and release_run["run_attempt"] == 1
                            and pub_skipped
                            and eff_pub_started is False
                            and eff_published is False
                            and eff_denial is None
                            and environment_protection is not None
                            and actors is not None
                            and actors["environment"] is not None
                            and env_review_state == "not-requested"
                            and actors["environment"]["approvers"] == []
                        )
                        is_gate_frozen = (
                            common_p6
                            and eff_gate != "true"
                            and eff_builder_conc in {"success", "skipped"}
                        )
                        is_no_releasable = (
                            common_p6
                            and eff_gate == "true"
                            and eff_builder_conc == "success"
                            and eff_plan_present is False
                            and eff_tag is None
                        )
                        if is_gate_frozen and not is_no_releasable:
                            disposition = "gate-frozen"
                            incident = None
                        elif is_no_releasable and not is_gate_frozen:
                            disposition = "no-releasable-commits"
                            incident = None
                        else:
                            fallback_phase = (
                                "builder"
                                if eff_builder_conc not in {"success", "skipped"}
                                else "publisher"
                            )
                            disposition = "non-compliant"
                            incident = {"kind": "non-compliant", "phase": fallback_phase}

    record = {
        "schema": LEDGER_RECORD_SCHEMA,
        "release_run": dict(release_run),
        "reported_conclusion": eff_reported,
        "quality_run": dict(eff_quality_run) if eff_quality_run is not None else None,
        "verification_run": dict(verification_run),
        "candidate": eff_candidate,
        "disposition": disposition,
        "prepublication_denial": record_denial,
        "published": eff_published,
        "tag": eff_tag,
        "manifest_verified": bool(manifest_verified),
        "attestation_verified": bool(attestation_verified),
        "published_bytes_verified": bool(published_bytes_verified),
        "repository_signatures_verified": bool(repository_signatures_verified),
        "incident": incident,
        "evaluator": post_release_evaluator,
        "actors": actors,
        "environment_protection": environment_protection,
        "publish_gate_variable": eff_gate,
    }
    return validate_ledger_record(record)


# ---------------------------------------------------------------------------
# Append-only ledger keys, directory layout, storage, and incident monotonicity
# ---------------------------------------------------------------------------


def attempt_key_from_record(record: dict[str, Any]) -> tuple[str, str, int, int]:
    rel = record["release_run"]
    return (rel["repository"], rel["workflow_path"], rel["run_id"], rel["run_attempt"])


def observation_key_from_record(record: dict[str, Any]) -> dict[str, dict[str, Any]]:
    rel = record["release_run"]
    ver = record["verification_run"]
    return {
        "release": {
            "repository": rel["repository"],
            "workflow_path": rel["workflow_path"],
            "run_id": rel["run_id"],
            "run_attempt": rel["run_attempt"],
        },
        "verification": {
            "repository": ver["repository"],
            "workflow_path": ver["workflow_path"],
            "run_id": ver["run_id"],
            "run_attempt": ver["run_attempt"],
        },
    }


def validate_observation_key(value: Any, context: str = "observation_key") -> dict[str, dict[str, Any]]:
    key = hv3.require_closed(value, {"release", "verification"}, context)
    rel = hv3.validate_release_run_coordinate(key["release"], f"{context}.release")
    ver = hv3.require_closed(
        key["verification"],
        {"repository", "workflow_path", "run_id", "run_attempt"},
        f"{context}.verification",
    )
    if ver["repository"] != hv3.ROOT_REPOSITORY or ver["workflow_path"] != hv3.POST_RELEASE_WORKFLOW_PATH:
        raise LedgerError(
            f"{context}.verification must name FrontComposer release-evidence.yml"
        )
    hv3.require_int(ver["run_id"], f"{context}.verification.run_id", minimum=1)
    hv3.require_int(ver["run_attempt"], f"{context}.verification.run_attempt", minimum=1)
    return {"release": rel, "verification": ver}


def _obs_prefix(obs_key: dict[str, dict[str, Any]]) -> str:
    rel = obs_key["release"]
    ver = obs_key["verification"]
    return f"{rel['run_id']}-{rel['run_attempt']}-{ver['run_id']}-{ver['run_attempt']}"


def observation_path(ledger_root: Path, obs_key: dict[str, dict[str, Any]]) -> Path:
    validate_observation_key(obs_key)
    return ledger_root / "observations" / f"{_obs_prefix(obs_key)}.json"


def approval_path(ledger_root: Path, obs_key: dict[str, dict[str, Any]], signer: str) -> Path:
    validate_observation_key(obs_key)
    validate_github_login(signer, "signer")
    return ledger_root / "approvals" / f"{_obs_prefix(obs_key)}-{signer.lower()}.json"


def signoff_path(
    ledger_root: Path,
    obs_key: dict[str, dict[str, Any]],
    signer: str,
    *,
    review_id: int | None = None,
) -> Path:
    validate_observation_key(obs_key)
    validate_github_login(signer, "signer")
    if review_id is None:
        return ledger_root / "signoffs" / f"{_obs_prefix(obs_key)}-{signer.lower()}.json"
    hv3.require_int(review_id, "review_id", minimum=1)
    return ledger_root / "signoffs" / f"{_obs_prefix(obs_key)}-{signer.lower()}-{review_id}.json"


def _load_all_observations(ledger_root: Path) -> list[tuple[Path, dict[str, Any], bytes, str]]:
    obs_dir = ledger_root / "observations"
    if not obs_dir.exists():
        return []
    rows: list[tuple[Path, dict[str, Any], bytes, str]] = []
    for path in sorted(obs_dir.iterdir()):
        if not path.is_file() or path.suffix != ".json":
            raise LedgerViolationError(
                f"unexpected non-observation entry in ledger observations/: {path.name!r}"
            )
        raw = path.read_bytes()
        parsed = hv3.load_ad5_json(raw, str(path), require_canonical=True)
        record = validate_ledger_record(parsed)
        expected_path = observation_path(ledger_root, observation_key_from_record(record))
        if path.name != expected_path.name:
            raise LedgerViolationError(
                f"observation filename {path.name!r} disagrees with record key {expected_path.name!r}"
            )
        rows.append((path, record, raw, hashlib.sha256(raw).hexdigest()))
    return rows


def summarize_attempt(
    ledger_root: Path, release_run_id: int, release_run_attempt: int
) -> dict[str, Any]:
    """Summarize one immutable Release attempt, preserving incident_bearing=True monotonically."""
    hv3.require_int(release_run_id, "release_run_id", minimum=1)
    hv3.require_int(release_run_attempt, "release_run_attempt", minimum=1)
    target = (hv3.ROOT_REPOSITORY, hv3.RELEASE_WORKFLOW_PATH, release_run_id, release_run_attempt)
    observations = []
    incidents = []
    for _path, record, _raw, digest in _load_all_observations(ledger_root):
        if attempt_key_from_record(record) != target:
            continue
        ver = record["verification_run"]
        entry = {
            "verification_run_id": ver["run_id"],
            "verification_run_attempt": ver["run_attempt"],
            "disposition": record["disposition"],
            "incident": record["incident"],
            "record_sha256": digest,
        }
        observations.append(entry)
        if record["incident"] is not None:
            incidents.append(entry)
    observations.sort(key=lambda item: (item["verification_run_id"], item["verification_run_attempt"]))
    incidents.sort(key=lambda item: (item["verification_run_id"], item["verification_run_attempt"]))
    return {
        "attempt_key": {
            "repository": hv3.ROOT_REPOSITORY,
            "workflow_path": hv3.RELEASE_WORKFLOW_PATH,
            "run_id": release_run_id,
            "run_attempt": release_run_attempt,
        },
        "observation_count": len(observations),
        "incident_bearing": len(incidents) > 0,
        "incidents": incidents,
        "observations": observations,
    }


def summarize_run(ledger_root: Path, release_run_id: int) -> dict[str, Any]:
    """Summarize all attempts for a Release run_id across retries."""
    hv3.require_int(release_run_id, "release_run_id", minimum=1)
    attempt_numbers: set[int] = set()
    for _path, record, _raw, _digest in _load_all_observations(ledger_root):
        if record["release_run"]["run_id"] == release_run_id:
            attempt_numbers.add(record["release_run"]["run_attempt"])
    attempts = [summarize_attempt(ledger_root, release_run_id, att) for att in sorted(attempt_numbers)]
    return {
        "release_run_id": release_run_id,
        "attempts": attempts,
        "any_attempt_incident_bearing": any(item["incident_bearing"] for item in attempts),
    }


def append_record(ledger_root: Path, record: dict[str, Any]) -> dict[str, Any]:
    """Append a validated 19-field observation idempotently; fail closed on conflicting same-key write."""
    validated = validate_ledger_record(record)
    canonical = hv3.canonical_bytes(validated, "ledger_record")
    digest = hashlib.sha256(canonical).hexdigest()
    obs_key = observation_key_from_record(validated)
    target = observation_path(ledger_root, obs_key)
    target.parent.mkdir(parents=True, exist_ok=True)

    if target.exists():
        existing = target.read_bytes()
        if existing == canonical:
            status = "idempotent"
        else:
            raise LedgerViolationError(
                f"conflicting same-key observation overwrite rejected for {target.name}",
                disposition="non-compliant",
                phase="ledger",
            )
    else:
        try:
            with target.open("xb") as handle:
                handle.write(canonical)
            status = "appended"
        except FileExistsError as exc:
            existing = target.read_bytes()
            if existing == canonical:
                status = "idempotent"
            else:
                raise LedgerViolationError(
                    f"conflicting concurrent same-key observation overwrite rejected for {target.name}",
                    disposition="non-compliant",
                    phase="ledger",
                ) from exc

    rel = validated["release_run"]
    return {
        "status": status,
        "path": str(target),
        "record_sha256": digest,
        "observation_key": obs_key,
        "attempt_summary": summarize_attempt(ledger_root, rel["run_id"], rel["run_attempt"]),
    }


# ---------------------------------------------------------------------------
# Sign-off validators (approval.v1, signoff.v1, solo-signoff.v1) & ledger verification
# ---------------------------------------------------------------------------


def _validate_authority(value: Any, context: str = "authority") -> dict[str, Any]:
    auth = hv3.require_closed(value, {"policy_commit", "policy_sha256"}, context)
    hv3.require_commit(auth["policy_commit"], f"{context}.policy_commit")
    hv3.require_sha256(auth["policy_sha256"], f"{context}.policy_sha256")
    return auth


def _validate_signoff_common(
    doc: dict[str, Any],
    *,
    observation: dict[str, Any],
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None,
    attempt_incident_bearing: bool,
    context: str,
) -> tuple[dict[str, dict[str, Any]], str, list[str]]:
    obs_valid = validate_ledger_record(observation)
    if obs_valid["disposition"] != "compliant-candidate" or obs_valid["incident"] is not None:
        raise LedgerError(
            f"{context}: sign-off is valid only for a compliant-candidate observation, got {obs_valid['disposition']!r}"
        )
    if attempt_incident_bearing:
        raise LedgerError(
            f"{context}: sign-off is forbidden on a permanently incident-bearing Release attempt"
        )
    owners = validate_release_owner_logins(list(release_owner_logins))
    obs_key = validate_observation_key(doc["observation_key"], f"{context}.observation_key")
    expected_key = observation_key_from_record(obs_valid)
    if obs_key != expected_key:
        raise LedgerError(f"{context}.observation_key disagrees with target machine observation")
    expected_sha = hv3.canonical_digest(obs_valid, "observation")
    hv3.require_sha256(doc["ledger_record_sha256"], f"{context}.ledger_record_sha256")
    if doc["ledger_record_sha256"] != expected_sha:
        raise LedgerError(
            f"{context}.ledger_record_sha256 mismatch: expected {expected_sha}"
        )
    if doc["decision"] != "confirmed":
        raise LedgerError(f"{context}.decision must be literal 'confirmed'")
    signer = validate_github_login(doc["signer"], f"{context}.signer")
    if signer.lower() not in set(owners):
        raise LedgerError(f"{context}.signer {signer!r} is not an authorized Release Owner")
    auth = _validate_authority(doc["authority"], f"{context}.authority")
    if authority is not None:
        exp_auth = _validate_authority(authority, "expected authority")
        if auth != exp_auth:
            raise LedgerError(f"{context}.authority disagrees with active policy authority")
    return obs_key, signer, owners


def validate_approval(
    value: Any,
    *,
    observation: dict[str, Any],
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None = None,
    review_body_raw: bytes | None = None,
    attempt_incident_bearing: bool = False,
) -> dict[str, Any]:
    """Validate frontcomposer.release-ledger-approval.v1 (multi-owner approval PR payload)."""
    hv3.validate_ad5_domain(value, "approval")
    doc = hv3.require_closed(
        value,
        {"schema", "observation_key", "ledger_record_sha256", "decision", "signer", "authority"},
        "approval",
    )
    if doc["schema"] != APPROVAL_SCHEMA:
        raise LedgerError(f"approval.schema must be {APPROVAL_SCHEMA!r}")
    _, _, owners = _validate_signoff_common(
        doc,
        observation=observation,
        release_owner_logins=release_owner_logins,
        authority=authority,
        attempt_incident_bearing=attempt_incident_bearing,
        context="approval",
    )
    if len(owners) < 2:
        raise LedgerError(
            "frontcomposer.release-ledger-approval.v1 is valid only when len(release_owner_logins) >= 2"
        )
    if review_body_raw is not None:
        if bytes(review_body_raw) != hv3.canonical_bytes(doc, "approval"):
            raise LedgerError(
                "approval review body must byte-match AD-5 canonical approval JSON with no surrounding text"
            )
    return doc


def validate_signoff(
    value: Any,
    *,
    observation: dict[str, Any],
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None = None,
    approval: dict[str, Any] | None = None,
    review_body_raw: bytes | None = None,
    attempt_incident_bearing: bool = False,
) -> dict[str, Any]:
    """Validate frontcomposer.release-ledger-signoff.v1 (multi-owner projection PR sign-off)."""
    hv3.validate_ad5_domain(value, "signoff")
    doc = hv3.require_closed(
        value,
        {
            "schema",
            "observation_key",
            "ledger_record_sha256",
            "decision",
            "signer",
            "authority",
            "approving_review",
        },
        "signoff",
    )
    if doc["schema"] != SIGNOFF_SCHEMA:
        raise LedgerError(f"signoff.schema must be {SIGNOFF_SCHEMA!r}")
    _, signer, owners = _validate_signoff_common(
        doc,
        observation=observation,
        release_owner_logins=release_owner_logins,
        authority=authority,
        attempt_incident_bearing=attempt_incident_bearing,
        context="signoff",
    )
    if len(owners) < 2:
        raise LedgerError(
            "frontcomposer.release-ledger-signoff.v1 is valid only when len(release_owner_logins) >= 2"
        )
    review = hv3.require_closed(
        doc["approving_review"],
        {"repository", "pull_number", "head_sha", "review_id", "state", "submitted_at"},
        "signoff.approving_review",
    )
    if review["repository"] != hv3.ROOT_REPOSITORY:
        raise LedgerError(f"signoff.approving_review.repository must be {hv3.ROOT_REPOSITORY!r}")
    hv3.require_int(review["pull_number"], "signoff.approving_review.pull_number", minimum=1)
    hv3.require_commit(review["head_sha"], "signoff.approving_review.head_sha")
    hv3.require_int(review["review_id"], "signoff.approving_review.review_id", minimum=1)
    if review["state"] != "APPROVED":
        raise LedgerError("signoff.approving_review.state must be literal 'APPROVED'")
    hv3.require_timestamp(review["submitted_at"], "signoff.approving_review.submitted_at")

    expected_approval = {
        "schema": APPROVAL_SCHEMA,
        "observation_key": doc["observation_key"],
        "ledger_record_sha256": doc["ledger_record_sha256"],
        "decision": doc["decision"],
        "signer": signer,
        "authority": doc["authority"],
    }
    if approval is not None:
        validate_approval(
            approval,
            observation=observation,
            release_owner_logins=owners,
            authority=authority,
            review_body_raw=review_body_raw,
            attempt_incident_bearing=attempt_incident_bearing,
        )
        if approval != expected_approval:
            raise LedgerError("signoff disagrees with companion multi-owner approval payload")
    elif review_body_raw is not None:
        if bytes(review_body_raw) != hv3.canonical_bytes(expected_approval, "approval"):
            raise LedgerError(
                "approving review body must byte-match AD-5 canonical approval JSON with no surrounding text"
            )
    return doc


def validate_solo_signoff(
    value: Any,
    *,
    observation: dict[str, Any],
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None = None,
    attempt_incident_bearing: bool = False,
    merge_commit: dict[str, Any] | None = None,
    pr_commits: list[dict[str, Any]] | None = None,
) -> dict[str, Any]:
    """Validate frontcomposer.release-ledger-solo-signoff.v1 (strictly len(release_owner_logins) == 1)."""
    hv3.validate_ad5_domain(value, "solo_signoff")
    doc = hv3.require_closed(
        value,
        {"schema", "observation_key", "ledger_record_sha256", "decision", "signer", "authority"},
        "solo_signoff",
    )
    if doc["schema"] != SOLO_SIGNOFF_SCHEMA:
        raise LedgerError(f"solo_signoff.schema must be {SOLO_SIGNOFF_SCHEMA!r}")
    _, signer, owners = _validate_signoff_common(
        doc,
        observation=observation,
        release_owner_logins=release_owner_logins,
        authority=authority,
        attempt_incident_bearing=attempt_incident_bearing,
        context="solo_signoff",
    )
    if len(owners) != 1:
        raise LedgerError(
            "frontcomposer.release-ledger-solo-signoff.v1 is valid strictly when len(release_owner_logins) == 1"
        )

    if merge_commit is not None:
        if not isinstance(merge_commit, dict):
            raise LedgerError("solo_signoff merge_commit metadata must be an object")
        parents = merge_commit.get("parents")
        if not isinstance(parents, list) or len(parents) != 2:
            raise LedgerError("solo_signoff requires a non-squashed 2-parent merge commit M")
        for idx, psha in enumerate(parents):
            hv3.require_commit(psha, f"merge_commit.parents[{idx}]")
        pr_head = merge_commit.get("pr_head_sha")
        if pr_head is not None and parents[1] != pr_head:
            raise LedgerError("solo_signoff merge commit M^2 must equal pr.head.sha")
        if merge_commit.get("verified") is not True:
            raise LedgerError("solo_signoff merge commit M must have verification.verified == true")
        m_committer = merge_commit.get("committer_login")
        if not isinstance(m_committer, str) or m_committer.lower() not in {"web-flow", signer.lower()}:
            raise LedgerError(
                f"solo_signoff merge commit committer must be 'web-flow' or {signer!r}, got {m_committer!r}"
            )

    if pr_commits is not None:
        if not isinstance(pr_commits, list) or not pr_commits:
            raise LedgerError("solo_signoff pr_commits must be a nonempty array")
        for idx, commit in enumerate(pr_commits):
            if not isinstance(commit, dict):
                raise LedgerError(f"pr_commits[{idx}] must be an object")
            if commit.get("verified") is not True or commit.get("reason") != "valid":
                raise LedgerError(
                    f"pr_commits[{idx}] must have verification.verified==true and reason=='valid'"
                )
            author = commit.get("author_login")
            committer = commit.get("committer_login")
            if (
                not isinstance(author, str)
                or not isinstance(committer, str)
                or author.lower() == "web-flow"
                or committer.lower() == "web-flow"
                or author.lower() != signer.lower()
                or committer.lower() != signer.lower()
            ):
                raise LedgerError(
                    f"pr_commits[{idx}] must be signed by {signer!r} (web-flow rejected on PR commits)"
                )
    return doc


def validate_any_signoff(
    value: Any,
    *,
    observation: dict[str, Any],
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None = None,
    approval: dict[str, Any] | None = None,
    review_body_raw: bytes | None = None,
    attempt_incident_bearing: bool = False,
    merge_commit: dict[str, Any] | None = None,
    pr_commits: list[dict[str, Any]] | None = None,
) -> dict[str, Any]:
    if not isinstance(value, dict):
        raise LedgerError("sign-off payload must be a JSON object")
    schema = value.get("schema")
    if schema == APPROVAL_SCHEMA:
        return validate_approval(
            value,
            observation=observation,
            release_owner_logins=release_owner_logins,
            authority=authority,
            review_body_raw=review_body_raw,
            attempt_incident_bearing=attempt_incident_bearing,
        )
    if schema == SIGNOFF_SCHEMA:
        return validate_signoff(
            value,
            observation=observation,
            release_owner_logins=release_owner_logins,
            authority=authority,
            approval=approval,
            review_body_raw=review_body_raw,
            attempt_incident_bearing=attempt_incident_bearing,
        )
    if schema == SOLO_SIGNOFF_SCHEMA:
        return validate_solo_signoff(
            value,
            observation=observation,
            release_owner_logins=release_owner_logins,
            authority=authority,
            attempt_incident_bearing=attempt_incident_bearing,
            merge_commit=merge_commit,
            pr_commits=pr_commits,
        )
    raise LedgerError(f"unsupported sign-off schema: {schema!r}")


def _find_observation_in_ledger(
    ledger_root: Path, obs_key: dict[str, dict[str, Any]]
) -> tuple[dict[str, Any], bool]:
    target = observation_path(ledger_root, obs_key)
    if not target.is_file():
        raise LedgerError(f"target observation {target.name!r} does not exist in ledger")
    obs = validate_ledger_record(hv3.load_ad5_json(target.read_bytes(), str(target), require_canonical=True))
    rel = obs["release_run"]
    summary = summarize_attempt(ledger_root, rel["run_id"], rel["run_attempt"])
    return obs, bool(summary["incident_bearing"])


def append_approval(
    ledger_root: Path,
    approval: dict[str, Any],
    *,
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None = None,
    review_body_raw: bytes | None = None,
) -> dict[str, Any]:
    if not isinstance(approval, dict) or "observation_key" not in approval:
        raise LedgerError("approval payload is missing observation_key")
    obs_key = validate_observation_key(approval["observation_key"], "approval.observation_key")
    obs, incident_bearing = _find_observation_in_ledger(ledger_root, obs_key)
    validated = validate_approval(
        approval,
        observation=obs,
        release_owner_logins=release_owner_logins,
        authority=authority,
        review_body_raw=review_body_raw,
        attempt_incident_bearing=incident_bearing,
    )
    canonical = hv3.canonical_bytes(validated, "approval")
    target = approval_path(ledger_root, obs_key, validated["signer"])
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists():
        if target.read_bytes() == canonical:
            status = "idempotent"
        else:
            raise LedgerViolationError(
                f"conflicting approval overwrite rejected for {target.name}",
                disposition="non-compliant",
                phase="ledger",
            )
    else:
        with target.open("xb") as handle:
            handle.write(canonical)
        status = "appended"
    return {
        "status": status,
        "path": str(target),
        "approval_sha256": hashlib.sha256(canonical).hexdigest(),
    }


def append_signoff(
    ledger_root: Path,
    signoff: dict[str, Any],
    *,
    release_owner_logins: Sequence[str],
    authority: dict[str, Any] | None = None,
    approval: dict[str, Any] | None = None,
    review_body_raw: bytes | None = None,
    merge_commit: dict[str, Any] | None = None,
    pr_commits: list[dict[str, Any]] | None = None,
) -> dict[str, Any]:
    if not isinstance(signoff, dict) or "observation_key" not in signoff:
        raise LedgerError("signoff payload is missing observation_key")
    obs_key = validate_observation_key(signoff["observation_key"], "signoff.observation_key")
    obs, incident_bearing = _find_observation_in_ledger(ledger_root, obs_key)
    schema = signoff.get("schema")
    if schema == SIGNOFF_SCHEMA:
        validated = validate_signoff(
            signoff,
            observation=obs,
            release_owner_logins=release_owner_logins,
            authority=authority,
            approval=approval,
            review_body_raw=review_body_raw,
            attempt_incident_bearing=incident_bearing,
        )
        review_id: int | None = validated["approving_review"]["review_id"]
    elif schema == SOLO_SIGNOFF_SCHEMA:
        validated = validate_solo_signoff(
            signoff,
            observation=obs,
            release_owner_logins=release_owner_logins,
            authority=authority,
            attempt_incident_bearing=incident_bearing,
            merge_commit=merge_commit,
            pr_commits=pr_commits,
        )
        review_id = None
    else:
        raise LedgerError(f"unsupported signoff schema for append_signoff: {schema!r}")

    canonical = hv3.canonical_bytes(validated, "signoff")
    target = signoff_path(ledger_root, obs_key, validated["signer"], review_id=review_id)
    target.parent.mkdir(parents=True, exist_ok=True)

    # Reject duplicate/replacement signoff paths for the same (observation_key, lowercase signer).
    prefix = f"{_obs_prefix(obs_key)}-{validated['signer'].lower()}"
    numbered_pattern = re.compile(rf"^{re.escape(prefix)}-[1-9][0-9]*\.json$")
    for existing_file in sorted(target.parent.iterdir()):
        if not existing_file.is_file():
            continue
        if existing_file.name == target.name:
            continue
        if existing_file.name == f"{prefix}.json" or numbered_pattern.fullmatch(existing_file.name) is not None:
            raise LedgerViolationError(
                f"duplicate/replacement signoff rejected for ({_obs_prefix(obs_key)}, {validated['signer'].lower()})",
                disposition="non-compliant",
                phase="ledger",
            )

    if target.exists():
        if target.read_bytes() == canonical:
            status = "idempotent"
        else:
            raise LedgerViolationError(
                f"conflicting signoff overwrite rejected for {target.name}",
                disposition="non-compliant",
                phase="ledger",
            )
    else:
        with target.open("xb") as handle:
            handle.write(canonical)
        status = "appended"
    return {
        "status": status,
        "path": str(target),
        "signoff_sha256": hashlib.sha256(canonical).hexdigest(),
    }


def verify_ledger(
    ledger_root: Path,
    *,
    policies_by_commit: dict[str, dict[str, Any]] | None = None,
) -> dict[str, Any]:
    """Verify full append-only ledger integrity, sign-off eligibility, and incident monotonicity."""
    if policies_by_commit is not None and not isinstance(policies_by_commit, dict):
        raise LedgerError("policies_by_commit must be a JSON object")
    observations = _load_all_observations(ledger_root)
    obs_by_prefix: dict[str, tuple[dict[str, Any], str]] = {}
    attempts: dict[tuple[int, int], list[tuple[dict[str, Any], str]]] = {}

    for _path, record, _raw, digest in observations:
        obs_key = observation_key_from_record(record)
        prefix = _obs_prefix(obs_key)
        if prefix in obs_by_prefix:
            raise LedgerViolationError(f"duplicate observation key {prefix}")
        obs_by_prefix[prefix] = (record, digest)
        rel = record["release_run"]
        attempts.setdefault((rel["run_id"], rel["run_attempt"]), []).append((record, digest))

    incident_bearing_attempts: set[tuple[int, int]] = {
        key
        for key, items in attempts.items()
        if any(rec["incident"] is not None for rec, _ in items)
    }

    def _policy_for_authority(auth: dict[str, Any]) -> tuple[list[str] | None, dict[str, Any] | None]:
        if policies_by_commit is None:
            return None, None
        pol = policies_by_commit.get(auth["policy_commit"])
        if pol is None:
            raise LedgerError(f"missing policy for authority commit {auth['policy_commit']}")
        if "policy_sha256" in pol and pol["policy_sha256"] != auth["policy_sha256"]:
            raise LedgerError("authority.policy_sha256 disagrees with registered policy")
        owners = validate_release_owner_logins(pol["release_owner_logins"])
        return owners, auth

    def _synthetic_peer_owners(signer_login: str) -> list[str]:
        lowered = signer_login.lower()
        peer = "peer-owner" if lowered == "peer" else "peer"
        return sorted([lowered, peer])

    approvals_by_key: dict[tuple[str, str], dict[str, Any]] = {}
    approval_prefixes: set[str] = set()
    authority_modes: dict[tuple[str, str], str] = {}
    authority_solo_signers: dict[tuple[str, str], str] = {}

    def _record_authority_mode(auth_obj: dict[str, Any], mode: str, signer_login: str) -> None:
        auth_key = (auth_obj["policy_commit"], auth_obj["policy_sha256"])
        prev_mode = authority_modes.get(auth_key)
        if prev_mode is not None and prev_mode != mode:
            raise LedgerViolationError(
                f"conflicting solo and multi-owner sign-off records under authority {auth_key[0]}"
            )
        authority_modes[auth_key] = mode
        if mode == "solo":
            prev_signer = authority_solo_signers.get(auth_key)
            if prev_signer is not None and prev_signer != signer_login.lower():
                raise LedgerViolationError(
                    f"multiple distinct solo signers under single-owner authority {auth_key[0]}"
                )
            authority_solo_signers[auth_key] = signer_login.lower()

    approvals_dir = ledger_root / "approvals"
    if approvals_dir.exists():
        for path in sorted(approvals_dir.iterdir()):
            if not path.is_file() or path.suffix != ".json":
                raise LedgerViolationError(f"unexpected entry in approvals/: {path.name!r}")
            raw = path.read_bytes()
            doc = hv3.load_ad5_json(raw, str(path), require_canonical=True)
            if not isinstance(doc, dict):
                raise LedgerError(f"approval {path.name!r} must be a JSON object")
            obs_key = validate_observation_key(doc.get("observation_key"), f"{path.name}.observation_key")
            prefix = _obs_prefix(obs_key)
            if prefix not in obs_by_prefix:
                raise LedgerError(f"approval {path.name!r} targets nonexistent observation {prefix}")
            obs, _ = obs_by_prefix[prefix]
            rel = obs["release_run"]
            is_inc = (rel["run_id"], rel["run_attempt"]) in incident_bearing_attempts
            signer = validate_github_login(doc.get("signer"), f"{path.name}.signer")
            expected = approval_path(ledger_root, obs_key, signer)
            if path.name != expected.name:
                raise LedgerViolationError(
                    f"approval filename {path.name!r} disagrees with expected {expected.name!r}"
                )
            auth_obj = _validate_authority(doc.get("authority"))
            owners, exp_auth = _policy_for_authority(auth_obj)
            if owners is not None:
                validate_approval(
                    doc,
                    observation=obs,
                    release_owner_logins=owners,
                    authority=exp_auth,
                    attempt_incident_bearing=is_inc,
                )
            else:
                validate_approval(
                    doc,
                    observation=obs,
                    release_owner_logins=_synthetic_peer_owners(signer),
                    attempt_incident_bearing=is_inc,
                )
            _record_authority_mode(auth_obj, "multi", signer)
            pair = (prefix, signer.lower())
            if pair in approvals_by_key:
                raise LedgerViolationError(f"duplicate approval for {pair}")
            approvals_by_key[pair] = doc
            approval_prefixes.add(prefix)

    signoffs_by_obs: dict[str, list[dict[str, Any]]] = {}
    obs_signoff_modes: dict[str, str] = {}
    seen_signoff_pairs: set[tuple[str, str]] = set()
    signoffs_dir = ledger_root / "signoffs"
    if signoffs_dir.exists():
        for path in sorted(signoffs_dir.iterdir()):
            if not path.is_file() or path.suffix != ".json":
                raise LedgerViolationError(f"unexpected entry in signoffs/: {path.name!r}")
            raw = path.read_bytes()
            doc = hv3.load_ad5_json(raw, str(path), require_canonical=True)
            if not isinstance(doc, dict):
                raise LedgerError(f"signoff {path.name!r} must be a JSON object")
            obs_key = validate_observation_key(doc.get("observation_key"), f"{path.name}.observation_key")
            prefix = _obs_prefix(obs_key)
            if prefix not in obs_by_prefix:
                raise LedgerError(f"signoff {path.name!r} targets nonexistent observation {prefix}")
            obs, _ = obs_by_prefix[prefix]
            rel = obs["release_run"]
            is_inc = (rel["run_id"], rel["run_attempt"]) in incident_bearing_attempts
            signer = validate_github_login(doc.get("signer"), f"{path.name}.signer")
            pair = (prefix, signer.lower())
            if pair in seen_signoff_pairs:
                raise LedgerViolationError(f"duplicate signoff for ({prefix}, {signer.lower()})")
            seen_signoff_pairs.add(pair)

            schema = doc.get("schema")
            auth_obj = _validate_authority(doc.get("authority"))
            owners, exp_auth = _policy_for_authority(auth_obj)
            if schema == SIGNOFF_SCHEMA:
                eff_owners = owners if owners is not None else _synthetic_peer_owners(signer)
                companion = approvals_by_key.get(pair)
                if companion is None:
                    raise LedgerError(
                        f"multi-owner signoff {path.name!r} lacks companion approval payload"
                    )
                validated = validate_signoff(
                    doc,
                    observation=obs,
                    release_owner_logins=eff_owners,
                    authority=exp_auth,
                    approval=companion,
                    attempt_incident_bearing=is_inc,
                )
                mode = "multi"
                expected = signoff_path(
                    ledger_root,
                    obs_key,
                    signer,
                    review_id=validated["approving_review"]["review_id"],
                )
            elif schema == SOLO_SIGNOFF_SCHEMA:
                if prefix in approval_prefixes:
                    raise LedgerViolationError(
                        f"solo signoff {path.name!r} cannot coexist with multi-owner approval for observation {prefix}"
                    )
                eff_owners = owners if owners is not None else [signer.lower()]
                validated = validate_solo_signoff(
                    doc,
                    observation=obs,
                    release_owner_logins=eff_owners,
                    authority=exp_auth,
                    attempt_incident_bearing=is_inc,
                )
                mode = "solo"
                expected = signoff_path(ledger_root, obs_key, signer)
            else:
                raise LedgerViolationError(f"unexpected signoff schema in signoffs/: {schema!r}")

            prev_obs_mode = obs_signoff_modes.get(prefix)
            if prev_obs_mode is not None:
                if prev_obs_mode != mode:
                    raise LedgerViolationError(
                        f"observation {prefix} mixes solo and multi-owner signoffs"
                    )
                if mode == "solo":
                    raise LedgerViolationError(
                        f"observation {prefix} has more than one solo signoff"
                    )
            obs_signoff_modes[prefix] = mode
            _record_authority_mode(auth_obj, mode, signer)

            if path.name != expected.name:
                raise LedgerViolationError(
                    f"signoff filename {path.name!r} disagrees with expected {expected.name!r}"
                )
            signoffs_by_obs.setdefault(prefix, []).append(validated)

    for prefix, items in signoffs_by_obs.items():
        items.sort(key=lambda item: item["signer"].lower())

    attempt_summaries = [
        summarize_attempt(ledger_root, run_id, run_attempt)
        for run_id, run_attempt in sorted(attempts)
    ]
    return {
        "ok": True,
        "observation_count": len(observations),
        "approval_count": len(approvals_by_key),
        "signoff_count": len(seen_signoff_pairs),
        "attempt_summaries": attempt_summaries,
        "signoffs_by_observation": {
            prefix: [item["signer"] for item in items]
            for prefix, items in sorted(signoffs_by_obs.items())
        },
    }


# ---------------------------------------------------------------------------
# CLI
# ---------------------------------------------------------------------------


def _load_json_file(path: str) -> Any:
    raw = hv3._load_bounded_bytes(path)
    return hv3.load_ad5_json(raw, path)


def _classify_from_input_dict(payload: dict[str, Any]) -> dict[str, Any]:
    hs_raw = payload.get("handoff_state")
    if not isinstance(hs_raw, dict):
        raise LedgerError("classify input requires handoff_state object")
    handoff_state = HandoffArchiveState(
        status=hs_raw["status"],
        handoff=hs_raw.get("handoff"),
        sentinel=hs_raw.get("sentinel"),
        error=hs_raw.get("error"),
        phase=hs_raw.get("phase", "handoff"),
        publication_started_signal=bool(hs_raw.get("publication_started_signal", False)),
        published_signal=bool(hs_raw.get("published_signal", False)),
    )
    ext_raw = payload.get("external_inspection", {})
    if not isinstance(ext_raw, dict):
        raise LedgerError("classify input external_inspection must be an object")
    external_inspection = ExternalInspection(
        github_found=bool(ext_raw.get("github_found", False)),
        nuget_found=bool(ext_raw.get("nuget_found", False)),
        conclusive=bool(ext_raw.get("conclusive", True)),
        github_verified=bool(ext_raw.get("github_verified", False)),
        nuget_bytes_verified=bool(ext_raw.get("nuget_bytes_verified", False)),
        repository_signatures_verified=bool(ext_raw.get("repository_signatures_verified", False)),
        github_issue=bool(ext_raw.get("github_issue", False)),
        nuget_issue=bool(ext_raw.get("nuget_issue", False)),
    )
    return classify_attempt(
        release_run=payload["release_run"],
        verification_run=payload["verification_run"],
        post_release_evaluator=payload["post_release_evaluator"],
        handoff_state=handoff_state,
        external_inspection=external_inspection,
        publication_started=bool(payload.get("publication_started", False)),
        published=bool(payload.get("published", False)),
        publisher_conclusion=payload.get("publisher_conclusion"),
        publisher_verified_skipped=payload.get("publisher_verified_skipped"),
        builder_conclusion=payload.get("builder_conclusion"),
        verify_source_conclusion=payload.get("verify_source_conclusion"),
        verify_release_policy_conclusion=payload.get("verify_release_policy_conclusion"),
        topology_valid=bool(payload.get("topology_valid", True)),
        release_plan_present=payload.get("release_plan_present"),
        candidate_head_sha=payload.get("candidate_head_sha"),
        quality_run=payload.get("quality_run"),
        quality_authenticated=bool(payload.get("quality_authenticated", True)),
        ci_handoff_exists_for_candidate=bool(payload.get("ci_handoff_exists_for_candidate", False)),
        ci_auth_valid=bool(payload.get("ci_auth_valid", True)),
        policy_evaluator_valid=bool(payload.get("policy_evaluator_valid", True)),
        verifier_closure_valid=bool(payload.get("verifier_closure_valid", True)),
        manifest_verified=bool(payload.get("manifest_verified", False)),
        attestation_verified=bool(payload.get("attestation_verified", False)),
        published_bytes_verified=bool(payload.get("published_bytes_verified", False)),
        repository_signatures_verified=bool(payload.get("repository_signatures_verified", False)),
        missing_artifact_phases=tuple(payload.get("missing_artifact_phases", ())),
        non_compliant_phases=tuple(payload.get("non_compliant_phases", ())),
        actors=payload.get("actors"),
        environment_protection=payload.get("environment_protection"),
        release_owner_logins=tuple(payload.get("release_owner_logins", ())),
        publish_gate_variable=payload.get("publish_gate_variable"),
        reported_conclusion=payload.get("reported_conclusion"),
        prepublication_denial=payload.get("prepublication_denial"),
        tag=payload.get("tag"),
        publisher_rejected_before_runner=bool(payload.get("publisher_rejected_before_runner", False)),
    )


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)

    p_cls = sub.add_parser("classify")
    p_cls.add_argument("--input", required=True)
    p_cls.add_argument("--output")

    p_val = sub.add_parser("validate-record")
    p_val.add_argument("--file", required=True)
    p_val.add_argument("--policy")
    p_val.add_argument("--release-owners")

    p_app = sub.add_parser("append-record")
    p_app.add_argument("--ledger-root", required=True)
    p_app.add_argument("--file", required=True)

    p_ver = sub.add_parser("verify-ledger")
    p_ver.add_argument("--ledger-root", required=True)
    p_ver.add_argument("--policies")

    p_so = sub.add_parser("validate-signoff")
    p_so.add_argument("--file", required=True)
    p_so.add_argument("--record")
    p_so.add_argument("--ledger-root")
    p_so.add_argument("--release-owners", required=True)
    p_so.add_argument("--approval")
    p_so.add_argument("--review-body")

    return parser


def main(argv: list[str] | None = None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        if args.command == "classify":
            payload = _load_json_file(args.input)
            if not isinstance(payload, dict):
                raise LedgerError("classify input must be a JSON object")
            record = _classify_from_input_dict(payload)
            canonical = hv3.canonical_bytes(record, "ledger_record")
            if args.output:
                out_path = Path(args.output)
                out_path.parent.mkdir(parents=True, exist_ok=True)
                out_path.write_bytes(canonical)
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": LEDGER_RECORD_SCHEMA,
                        "disposition": record["disposition"],
                        "incident": record["incident"],
                        "record_sha256": hashlib.sha256(canonical).hexdigest(),
                        "record": record,
                    },
                    sort_keys=True,
                )
            )
            return 0

        if args.command == "validate-record":
            raw = hv3._load_bounded_bytes(args.file)
            parsed = hv3.load_ad5_json(raw, args.file)
            policy = _load_json_file(args.policy) if args.policy else None
            owners = _load_json_file(args.release_owners) if args.release_owners else None
            record = validate_ledger_record(parsed, policy=policy, release_owner_logins=owners)
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": LEDGER_RECORD_SCHEMA,
                        "disposition": record["disposition"],
                        "incident": record["incident"],
                        "record_sha256": hv3.canonical_digest(record, "ledger_record"),
                    },
                    sort_keys=True,
                )
            )
            return 0

        if args.command == "append-record":
            parsed = _load_json_file(args.file)
            result = append_record(Path(args.ledger_root), parsed)
            print(json.dumps({"ok": True, **result}, sort_keys=True))
            return 0

        if args.command == "verify-ledger":
            policies = _load_json_file(args.policies) if args.policies else None
            result = verify_ledger(Path(args.ledger_root), policies_by_commit=policies)
            print(json.dumps(result, sort_keys=True))
            return 0

        if args.command == "validate-signoff":
            doc = _load_json_file(args.file)
            if not isinstance(doc, dict):
                raise LedgerError("sign-off input must be a JSON object")
            owners = _load_json_file(args.release_owners)
            approval = _load_json_file(args.approval) if args.approval else None
            review_body = Path(args.review_body).read_bytes() if args.review_body else None
            if args.ledger_root:
                obs_key = validate_observation_key(doc.get("observation_key"), "observation_key")
                obs, incident_bearing = _find_observation_in_ledger(Path(args.ledger_root), obs_key)
            elif args.record:
                obs = _load_json_file(args.record)
                if not isinstance(obs, dict):
                    raise LedgerError("target record input must be a JSON object")
                incident_bearing = obs.get("incident") is not None
            else:
                raise LedgerError("validate-signoff requires either --record or --ledger-root")
            validated = validate_any_signoff(
                doc,
                observation=obs,
                release_owner_logins=owners,
                approval=approval,
                review_body_raw=review_body,
                attempt_incident_bearing=incident_bearing,
            )
            print(
                json.dumps(
                    {
                        "ok": True,
                        "schema": validated["schema"],
                        "signer": validated["signer"],
                        "canonical_digest": hv3.canonical_digest(validated, "signoff"),
                    },
                    sort_keys=True,
                )
            )
            return 0

        raise LedgerError(f"unsupported command: {args.command!r}")
    except LedgerViolationError as exc:
        print(
            json.dumps(
                {
                    "ok": False,
                    "disposition": exc.disposition,
                    "phase": exc.phase,
                    "error": str(exc),
                },
                sort_keys=True,
            ),
            file=sys.stderr,
        )
        return 1
    except (LedgerError, hv3.HandoffV3Error, dg.GraphError, OSError, ValueError, TypeError, KeyError) as exc:
        print(json.dumps({"ok": False, "error": str(exc)}, sort_keys=True), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
