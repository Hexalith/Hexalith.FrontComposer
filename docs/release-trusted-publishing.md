# NuGet trusted publishing for FrontComposer

The current production publisher is the repository-owned
`.github/workflows/release-publish.yml` reusable workflow. Its protected job
uses `NuGet/login` to exchange a GitHub OIDC token immediately before Semantic
Release publishes the prepared packages. The temporary key is passed only to
that step; no stored `NUGET_API_KEY` secret is used.

## Publication must stay halted

This caller-owned path is **legacy and not conformant** with the GOV-1
publication-safety boundary (gate G-8). Its protected job checks out and runs
candidate-controlled code while it holds publication authority. The target
architecture is a secretless candidate builder plus a separate protected
publisher that runs only pinned owner code and treats the packages as data.
The selected design keeps the protected job in FrontComposer and pins the
Builds actions it executes. Formal acceptance and conformance are pending.
Production releases must stay halted until an owner-accepted Hexalith.Builds
action revision (EXT-BUILDS-1) enters the approved
Builds lineage (AD-16) through delayed activation, the split boundary is
accepted and implemented, incident readiness is established with
an approved runbook and response target, required owner decisions are recorded,
and the GOV-1 split implementation gate passes with its required conformance
evidence. [GOV-1 amendment](../_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md#frontcomposer-trusted-publishing-amendment--2026-11-19)

`HEXALITH_RELEASE_PUBLISH_ENABLED` is a deny-only stop. Only the exact value
`true` turns publication on mechanically: once its source checks pass, the
prepare step reports `publish-enabled=true`, and the NuGet credential exchange
and Semantic Release run. With any other value the prepare step reports `publish-enabled=false`, and
neither the credential exchange nor publication runs. `true` never authorizes a
release, and neither does a green run nor a production-environment approval.
No bounded risk exception is approved. Keep the variable at literal `false`
while the halt applies.

On 2026-11-19 GitHub confirmed the variable was set to literal `false`.
The [nonconformance register](../_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/nonconformance-register-2026-09-08.md#nc-35-stop-observation-on-2026-11-19)
preserves that receipt and the earlier post-halt publication observations.

## Local package version checks

To inspect NuGet's filename behavior without any release authority, run
`dotnet pack` on a disposable SDK project with
`-p:PackageVersion=6.4.0-fixture+build.7 --include-symbols -p:SymbolPackageFormat=snupkg`.
The archive filenames end in `6.4.0-fixture.nupkg` and `6.4.0-fixture.snupkg`,
but both nuspecs retain the full version.

The legacy `eng/release_prepublish.py prepare --non-publishing` orchestrator
uses those filenames and keeps the full version in the verified package metadata
and sealed manifest. The orchestrator still requires authenticated exact-source
inputs, including CI handoff and Release evaluator evidence (or the supported
exact-source proof) and the Builds execution revision. The flag does not
supply that proof or grant publish authority. Production preparation and
publication reject versions containing `+`, as required by AD-19.

## Legacy attestation fallback records

The legacy release-evidence helper requires explicit timezone offsets (or `Z`)
on the fallback approval and expiry. Set the expiry no more than 365 days
after its approval instant. The record is invalid on and after the expiry
instant. The helper also rejects approvals that are 365 days old or older
and verifies the recorded fingerprint. The fallback fingerprint includes
the helper version. A helper upgrade, including 4.4.0, requires evidence
prepared and sealed with the new helper and fresh owner approval for the new
fingerprint. Classification never rewrites an earlier approval to match.
An invalid or expired record does not authorize publishing. These limits do
not lift the release halt or replace the separate rules for GOV-1.

In `release-readiness.json`, the `approval_matrix` row for
`attestation-fallback` lists the required `fallback_record` member names
in `evidence_fields`. The existing `evidence` prose remains available for
display. The `fallback_record.evidence` member points to the required file,
which defaults to `attestation-unavailable.md`. The field list is descriptive
metadata, not an approval or proof that evidence exists. It does not change
earlier readiness decisions or confer publishing permission.

## Trusted publishing policy

An active member of the `Hexalith` NuGet organization must sign in to
[nuget.org Trusted Publishing](https://www.nuget.org/account/TrustedPublishing)
and add a GitHub Actions policy with these values:

| Field | Value |
| --- | --- |
| Policy owner | `Hexalith` organization |
| Repository owner | `Hexalith` |
| Repository | `Hexalith.FrontComposer` |
| Workflow file | `release-publish.yml` |
| Environment | `production` |
| Scope | Publish new versions matching `Hexalith.FrontComposer.*` |

The dependency release evaluator uses the policy from the push base commit.
A new `eng/dependency-graph-policy.json` authorization row becomes active for
the following source commit, after that policy commit has landed on `main`.
Before dispatching a release after a policy change, confirm the successful
push CI handoff names the policy commit containing the new row.

The eight existing package IDs are declared in `tools/release-packages.json`.
There is no need to grant publication of new package IDs for this release.
Record the individual **NuGet username that created the policy**, then set the
FrontComposer repository variable `NUGET_USER` to that exact username. It is
not the GitHub actor, an email address, or the `Hexalith` organization name.

A configured policy, a set `NUGET_USER`, successful exact-source push CI and
a successful push Quality run (`quality.yml`) for that same commit are
prerequisites only. They do not lift the halt, and turning the variable to
`true` does not authorize a release. Dispatch `release.yml` only from the
current `main` commit; the workflow rejects a source once `main` has advanced.
When it runs, the workflow rechecks the commit and its successful CI and Quality
runs, prepares and seals the candidate, obtains the temporary NuGet credential when
the variable is exactly `true`, publishes, and checks the GitHub Release.
`release-evidence.yml` independently verifies the published NuGet bytes and
repository signatures. None of these checks makes the legacy path conformant.

See [NuGet's trusted publishing documentation](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)
for policy ownership, scopes, and token exchange details.
