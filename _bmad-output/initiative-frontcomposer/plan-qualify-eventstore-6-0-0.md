---
title: 'Qualify EventStore 6.0.0'
type: chore
ticket: ''
created: '2026-12-08'
status: built
baseline_revision: '3e57ca0f435f7f086f27c5ac4a378859ac5ff9ad'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran:
  - quick
review_loop_iteration: 0
context:
  - Directory.Packages.props
  - Directory.Build.targets
  - eng/dependency-governance.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `references/Hexalith.Builds` (`e4c75d97`) and `references/Hexalith.EventStore` (`11b8e559`, `v6.0.0-10`) already target EventStore `6.0.0`, while FrontComposer's MSBuild guard (`Directory.Build.targets`), standalone cohort (`Directory.Packages.props`), dependency mode tests, and `eng/dependency-graph-policy.json` remain on `5.8.0` / `7891ec12`. This rejects `6.0.0` catalogs, breaks `CiGovernanceTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` and `eng/dependency_graph.py validate`, and leaves EventStore `6.0.0` command-status explicit-scope/message-ID and non-retryable `503` ProblemDetails contracts unaddressed.

**Approach:**
- Advance standalone and umbrella EventStore qualification to `6.0.0` and sync standalone companion pins in `Directory.Packages.props` (`Commons 3.0.6`, `Conversations 2.4.2`, `PolymorphicSerializations 2.0.6`, `Tenants 8.1.3`) to pinned `references/Hexalith.Builds` (`e4c75d97`).
- Adapt FrontComposer to EventStore `6.0.0` runtime breaking changes: send `X-Hexalith-Tenant` from `EventStorePendingCommandStatusQuery`, poll `record["messageId"]` with `X-Hexalith-Scope: platform:global-administrators` in `eng/verify-isolated-readiness.py`, and classify HTTP `503` ProblemDetails with `"retryable": false` as non-retryable `CommandRejectedException` in `EventStoreResponseClassifier`.
- Reseal `eng/dependency-graph-policy.json` and document the transition in `eng/dependency-governance.md` for the updated `consumer_configuration_sha256` and current `df004a32` submodule pins (noting the two-push CI activation requirement).

**Success signal:** `test_apphost_dependency_modes.py`, `verify-isolated-readiness.test.py`, `test_dependency_graph.py`, `eng/dependency_graph.py validate`, the Release default test lane (including `CiGovernanceTests`, `EventStorePendingCommandStatusQueryTests`, `EventStoreResponseClassifierTests`, `EventStoreCommandClientTests`), and Gate 2c live EventStore Pact provider verification all pass.

## Boundaries & Constraints

**Always:**
- Preserve umbrella catalog authority: `Directory.Packages.props` standalone pins apply only when `references/Hexalith.Builds/Props/Directory.Packages.props` is the active catalog.
- Keep `src/` libraries free of direct `Hexalith.EventStore.*` package/project references (`InfrastructureGovernanceTests`) and introduce no public API breaking changes in `Contracts`.
- Keep `ValidateFrontComposerEventStoreVersion` fail-closed against unqualified or mismatched EventStore versions and explicit downgrades.
- Keep transient HTTP `503` responses (missing body, non-JSON, omitted `retryable`, or `retryable: true`) classified as `HttpRequestException` so existing pre-accept retry/warning semantics remain intact.
- Preserve existing unrelated files and never initialize nested submodules.

**Never:**
- Modify files inside `references/Hexalith.*` or move submodule gitlinks.
- Edit `.github/workflows/ci.yml`, `.github/workflows/release.yml`, or Builds execution SHAs outside AD-13's two-phase activation procedure.
- Mutate historical Epic 16 (`16.1`, `16.3`) records or claim G-3 release-owner migration sign-off (owned by Story `16.3`).
- Claim single-push CI self-authorization for `eng/dependency-graph-policy.json`; document the required second activation push in `eng/dependency-governance.md`.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| ES6-01 | Umbrella catalog selects `6.0.0` | Sibling `Hexalith.Builds` sets `HexalithEventStoreVersion=6.0.0`; forwarded version is `6.0.0` | `ValidateFrontComposerEventStoreVersion` succeeds | Mismatched forwarded version or unqualified catalog (e.g. `6.0.1`) fails MSBuild with exact diagnostic |
| ES6-02 | Standalone checkout enforces `6.0.0` | Repo `references/Hexalith.Builds` exists; standalone pins aligned to `e4c75d97` | Accepts `6.0.0`; Release AppHost resolves `Hexalith.EventStore.Aspire` `6.0.0` matching Builds catalog | Rejects `5.4.0`–`5.8.0` and explicit downgrade (`4.2.0`) |
| ES6-03 | Status query explicit tenant header | `EventStorePendingCommandStatusQuery.QueryAsync` with valid `TenantContextSnapshot` | Sends `GET /api/v1/commands/status/{messageId}` with `X-Hexalith-Tenant: <scope.TenantId>` and no `X-Hexalith-Scope` | Stale/missing tenant still throws `TenantContextException` before HTTP send |
| ES6-04 | Readiness bootstrap status poll | `eng/verify-isolated-readiness.py` polls bootstrap command status (normal & failure capture) | Requests `/api/v1/commands/status/{record["messageId"]}` with `X-Hexalith-Scope: platform:global-administrators` | Retains attempt IDs and captures diagnostics without redispatch on failure |
| ES6-05 | Non-retryable `503` ProblemDetails | Command POST returns HTTP `503` with `application/problem+json` containing `"retryable": false` (e.g. `owner-command-refused`) | `ClassifyCommandAsync` returns `CommandRejectedException` carrying title/detail/`code`/`category`; `EventStoreCommandClient` surfaces it without wrapping as `RetryableDispatchFailed` | Transient `503` (empty body, invalid JSON, omitted `retryable`, or `"retryable": true`) still returns `HttpRequestException` (`503`) |
| ES6-06 | Dependency policy seal | `eng/dependency-graph-policy.json` updated to match post-edit `.props`/`.targets` and current `df004a32` submodule pins | `eng/dependency_graph.py validate --commit <sha>` (or working-tree digest check) and `test_dependency_graph.py` succeed | Reports exact digest mismatch if any tracked MSBuild/submodule input drifts |

</frozen-after-approval>

## Code Map

- `Directory.Build.targets` (lines 68–92) -- `ValidateFrontComposerEventStoreVersion`: `_FrontComposerRequiredEventStore` (`5.8.0`) and allow-list (`5.4.0`–`5.8.0`). Keep lines 99–118 transitive forwarding untouched.
- `Directory.Packages.props` (lines 12–21) -- Standalone-only cohort pins (`Commons 3.0.5`, `Conversations 2.2.1`, `PolymorphicSerializations 2.0.3`, `Memories 4.1.5`, `Tenants 8.1.1`, `Parties 4.0.3`, `EventStore 5.8.0`, `CatalogEventStore 5.8.0`). Keep the standalone `Condition` intact.
- `references/Hexalith.Builds/Props/Directory.Packages.props` (lines 18–40, read-only) -- Pinned Builds catalog (`e4c75d97`): `Commons 3.0.6`, `Conversations 2.4.2`, `PolymorphicSerializations 2.0.6`, `Memories 4.1.5`, `Tenants 8.1.3`, `Parties 4.0.3`, `EventStore 6.0.0`.
- `tests/eng/test_apphost_dependency_modes.py` (lines 175–310) -- Standalone cohort tuple (lines 184–192) and `ValidateFrontComposerEventStoreVersion` guard matrix (lines 243–287).
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStorePendingCommandStatusQuery.cs` (lines 45–68) -- Sends `GET /api/v1/commands/status/{messageId}` without `X-Hexalith-Tenant`.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/EventStorePendingCommandStatusQueryTests.cs` (lines 74–103) -- Asserts HTTP request method, URI, and headers.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreResponseClassifier.cs` (lines 62–120, 232–337) -- `ClassifyCommandAsync` currently falls through `503` to `default: HttpRequestException`; `ParseProblemDetails` / `TryGetCommandRejectionDetails` decode bounded JSON ProblemDetails.
- `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreCommandClient.cs` (lines 144–171, 346–356, read-only check) -- `IsRetryablePreAcceptFailure` only matches `HttpRequestException`, so returning `CommandRejectedException` for `503` `retryable: false` prevents pre-accept retry/unknown-outcome wrapping automatically.
- `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/EventStoreResponseClassifierTests.cs` -- Command/query response matrix tests.
- `eng/verify-isolated-readiness.py` (lines 249–269, 764–766, 805–829) -- `request()` helper and bootstrap status polling (`ensure_administrator_membership` / `capture_bootstrap_failure`).
- `tests/e2e/scripts/verify-isolated-readiness.test.py` -- Unit tests for `eng/verify-isolated-readiness.py`.
- `eng/dependency-graph-policy.json` (lines 3521–3551) & `eng/dependency-governance.md` -- `consumer_source_projections["github.com/hexalith/hexalith.platform"]` seal and dated governance entry.

## Tasks & Acceptance

**Execution:**
- [x] `Directory.Build.targets` -- Update comment, `_FrontComposerRequiredEventStore` to `6.0.0`, and append `'6.0.0'` to `ValidateFrontComposerEventStoreVersion` allow-list -- admits EventStore `6.0.0` for standalone and umbrella catalogs while remaining fail-closed.
- [x] `Directory.Packages.props` -- Update standalone cohort pins to match pinned Builds `e4c75d97` (`Commons 3.0.6`, `Conversations 2.4.2`, `PolymorphicSerializations 2.0.6`, `Tenants 8.1.3`, `EventStore 6.0.0`, `CatalogEventStore 6.0.0`) -- aligns Release AppHost with `AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog`.
- [x] `tests/eng/test_apphost_dependency_modes.py` -- Update standalone cohort tuple and guard matrix (`6.0.0` accepted in umbrella & standalone & nested probe; `6.0.1` rejected in umbrella; `5.8.0` rejected in standalone) -- covers ES6-01 and ES6-02.
- [x] `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStorePendingCommandStatusQuery.cs` & `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/EventStorePendingCommandStatusQueryTests.cs` -- Attach `X-Hexalith-Tenant: <scope.TenantId>` on the status `GET` request and verify header presence (and absence of `X-Hexalith-Scope`) in unit tests -- satisfies EventStore `6.0.0` explicit status scope (ES6-03).
- [x] `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreResponseClassifier.cs` & `tests/Hexalith.FrontComposer.Shell.Tests/Infrastructure/EventStore/EventStoreResponseClassifierTests.cs` (plus command-client verification test if needed) -- Handle `HttpStatusCode.ServiceUnavailable` in `ClassifyCommandAsync`: parse bounded ProblemDetails, inspect boolean `"retryable": false`, map to `CommandRejectedException.FromProblem` (falling back to `code`/`reasonCode` and `category` when `errorCode`/`reasonCategory` are absent), and preserve `HttpRequestException(503)` for all other `503` responses; add unit tests for both branches -- covers ES6-05.
- [x] `eng/verify-isolated-readiness.py` & `tests/e2e/scripts/verify-isolated-readiness.test.py` -- Add optional `extra_headers=None` to `request()`, poll `/api/v1/commands/status/{record["messageId"]}` with `{"X-Hexalith-Scope": "platform:global-administrators"}` in both `ensure_administrator_membership` and `capture_bootstrap_failure`, and update/add unit tests -- covers ES6-04.
- [x] `eng/dependency-graph-policy.json` & `eng/dependency-governance.md` -- Recompute and update `consumer_source_projections["github.com/hexalith/hexalith.platform"]` (`owner_commit`, `builds_commit`, `gitmodules_sha256`, `inventory_sha256`, `source_files`, `root_selectors_sha256`, `consumer_configuration_sha256`) after all `.props`/`.targets` edits settle, and add a dated entry in `eng/dependency-governance.md` documenting EventStore `6.0.0` qualification and the required second activation push -- covers ES6-06.

**Acceptance Criteria:**
- ES6-01: WHEN `ValidateFrontComposerEventStoreVersion` evaluates an umbrella or standalone catalog selecting EventStore `6.0.0` with matching `HexalithEventStoreVersion=6.0.0`, MSBuild shall succeed; WHEN the catalog selects `6.0.1` or forwarded version mismatches, MSBuild shall fail.
- ES6-02: WHEN `CiGovernanceTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog` and `tests/eng/test_apphost_dependency_modes.py` run, Release AppHost shall resolve `Hexalith.EventStore.Aspire` `6.0.0` from `references/Hexalith.Builds` and restore only EventStore `6.0.0` NuGet packages.
- ES6-03: WHEN `EventStorePendingCommandStatusQuery.QueryAsync` dispatches a status request, the outgoing HTTP request shall carry `X-Hexalith-Tenant: <scope.TenantId>` and no `X-Hexalith-Scope` header.
- ES6-04: WHEN `eng/verify-isolated-readiness.py` polls bootstrap status or captures bootstrap failure diagnostics, it shall target `/api/v1/commands/status/{record["messageId"]}` with `X-Hexalith-Scope: platform:global-administrators`.
- ES6-05: WHEN EventStore returns HTTP `503` with `application/problem+json` carrying `"retryable": false`, `ClassifyCommandAsync` shall return `CommandRejectedException` (bypassing `IsRetryablePreAcceptFailure` in `EventStoreCommandClient`); WHEN HTTP `503` omits `"retryable": false`, `ClassifyCommandAsync` shall continue returning `HttpRequestException` with status `503`.
- ES6-06: WHEN `eng/dependency_graph.py` validates the updated repository inputs against `eng/dependency-graph-policy.json` and `tests/eng/test_dependency_graph.py` runs, all checks shall pass; CA1707 identifier inventory seal shall remain green if any new C# test files/methods are added.

## Implementation Notes

- Kept `FrontComposerWarningLog.ProblemDetails*` calls inside `ReadProblemDetailsAsync` (returning `(ProblemDetailsPayload Problem, bool? Retryable)`) to satisfy `SecurityLoggingGovernanceTests.ResidualWarningAndAboveLedger_DirectCalls_AreFullyMigrated`.
- Re-sealed CA1707 test identifier inventory in `../contracts/analyzer-policy-exception-ledger-v1.json` (`3773` -> `3779`, `testInventorySha256: 7ac22681e24cef63d669956c86fee802791a8a3b6c9786ebac17f54a69aa5473`) for the 6 new test methods in `EventStoreResponseClassifierTests` and `EventStoreCommandClassifierIntegrationTests`.
- Verification summary: `verify-isolated-readiness.test.py` 79/79 passed; `test_apphost_dependency_modes.py` 18/20 passed (all EventStore 6.0.0 guard/restore tests green; 2 pre-existing `Hexalith.Parties` `Hexalith.McpCli.Abstractions 5.0.3 vs 5.0.2` Debug restore failures from `df004a32`); `test_dependency_graph.py` 215/216 passed (1 pre-existing `AnalyzerIdentifierInventory` inventory mismatch from `07e487fc`); working-tree `dependency_graph.py` validation `ok: true` (76 edges); Release default test lane 8,812/8,816 passed (7 modules 100% green; in `Shell.Tests`, `LifecycleStateServiceTests` passed on focused re-run, `CentralPackageVersions` is commit-dependent on `HEAD`, and 2 failures in `CiGovernanceTests`/`AnalyzerPolicyGovernanceTests` are pre-existing on `HEAD`); Gate 2c Pact verification 83/83 passed + `validate-contract-artifacts.ps1 -RequireProviderVerification` succeeded.
- Matrix test audit: all 6 rows (`ES6-01`..`ES6-06`) are covered by passing executed tests.
- Post-review patch verification: applied all 5 surgical patches from Quick review (committed-blob `consumer_configuration_sha256` `80cef5f26967ab50e78527efbfa3bc632e187cbee6d466bfe99b0a005daffdb6`, `application/problem+json` gating + `IOException`/`HttpRequestException` catch on `503`, `request.Headers.Add` for `X-Hexalith-Tenant`, case-insensitive header stripping in `verify-isolated-readiness.py`, and CA1707 re-seal `3782` / `92b32a09b8e1d96e1e0225fb1f0c6e3698e2c0a9ec5d6a09597b5b841b2d9515`). Re-ran verification: `verify-isolated-readiness.test.py` 79/79 passed; temp-index `eng/dependency_graph.py validate` `{"ok": true}`; `test_apphost_dependency_modes.py` 18/20 passed; `test_dependency_graph.py` 215/216 passed; Release default lane 8,820/8,823 passed (all 7 other modules 100% green; only commit-dependent `CentralPackageVersions` and 2 pre-existing `HEAD` governance failures remained). Deferred pre-existing EventStore 6.0.0 AD-27 `"system"` tenant / Keycloak realm mismatch to `deferred-work.md`.

## Plan Change Log

## Review Triage Log

### Pass 1 (`quick`) — 3 high, 3 medium, 0 low, 0 false, 0 maybe-false

| # | Location | Verdict | Route | Evidence |
|---|----------|---------|-------|----------|
| 1 | `eng/dependency-graph-policy.json:3549`, `eng/dependency-governance.md:21-23` | high | patch | Verified with temporary index copy + `git add`: `Directory.Build.targets` commits as LF (`403d55fd...`) and `Directory.Packages.props` as CRLF (`f3f5f9f5...`), yielding committed-blob `consumer_configuration_sha256` `80cef5f26967ab50e78527efbfa3bc632e187cbee6d466bfe99b0a005daffdb6`, not working-tree CRLF digest `0b445d0c...`. Patching both files to the exact committed-blob digest. |
| 2 | `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreResponseClassifier.cs:113-126, 195-251` | high | patch | Verified: `EventStoreCommandClient.cs:137` sends with `ResponseHeadersRead`, and `ReadProblemDetailsAsync` only caught `JsonException`, so mid-body `IOException`/`HttpIOException` on a transient `503` escaped `ClassifyCommandAsync` instead of returning `HttpRequestException(503)`. Patching the `503` branch to catch `IOException`/`HttpRequestException` (propagating `OperationCanceledException`) and degrade to `HttpRequestException(503)`. |
| 3 | `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreResponseClassifier.cs:113-126` | medium | patch | Verified: `503` branch parsed any content type instead of requiring `application/problem+json` per `ES6-05`, risking proxy-JSON misclassification and spurious parse warnings on HTML/text `503` pages. Patching the `503` branch to check `application/problem+json` media type before reading ProblemDetails. |
| 4 | `eng/verify-isolated-readiness.py:811, 857`, `src/Hexalith.FrontComposer.AppHost/KeycloakRealms/hexalith-realm.json:357-363` | high | defer | Verified against EventStore 6.0.0 `TenantCanonicalizer.cs`: pre-existing `"tenant": "system"` bootstrap/admin-query payloads and Keycloak `admin-user` attributes (`"tenants": ["system", ...]`, missing `global-administrators:bootstrap`/`global-administrators:read`/`tenants:read`) fail AD-27 validation in live Aspire/Dapr readiness runs. Pre-existing and outside this change's scoped status-poll fix and non-live-E2E verification decision; deferred to `deferred-work.md`. |
| 5 | `eng/verify-isolated-readiness.py:253-258` | medium | patch | Verified in Python: `urllib.request.Request` iterates `headers.items()` normalizing keys via `.capitalize()`, so lowercase `"authorization"` or `"content-type"` in `extra_headers` overrode the protected header after `headers["Authorization"] = ...`. Patching `request()` to strip case-insensitive `authorization`/`content-type` keys before setting protected headers. |
| 6 | `src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStorePendingCommandStatusQuery.cs:64` | medium | patch | Verified: `TenantContextSnapshot` only rejects whitespace `TenantId`, not CR/LF/control chars, and `IFrontComposerTenantContextAccessor` is public; `TryAddWithoutValidation` bypassed header validation unlike `EventStoreQueryClient.cs:142-146`. Patching to use `request.Headers.Add` (rejecting CR/LF/control chars before HTTP send) + unit test. |

## Design Notes

- Keep `ValidateFrontComposerEventStoreVersion`'s explicit allow-list (matching `d1a6f9f7` / `c9da9b17`) so each EventStore version requires deliberate qualification.
- In `EventStoreResponseClassifier`, inspect `"retryable"` strictly as `JsonValueKind.False` while reading the bounded 64 KiB body so hostile/oversized/non-JSON `503` bodies degrade safely to transient `HttpRequestException(503)` without throwing `JsonException`. Update the class `<remarks>` XML doc (lines 28–31) to reflect non-retryable `503` ProblemDetails.
- Map EventStore `code`/`reasonCode` → `errorCode` and `category` → `reasonCategory` as fallbacks inside `TryGetCommandRejectionDetails` so `owner-command-refused` payloads surface structured `ErrorCode`/`ReasonCategory` without altering `Contracts` public APIs.
- For `eng/dependency-graph-policy.json`, compute every hash via `eng/dependency_graph.py` helpers against the exact post-edit files so there is zero manual hash drift; note in `eng/dependency-governance.md` that pushing the reseal requires a subsequent doc-only activation commit per CI's previous-commit evaluation rule.

## Verification

**Commands:**
- `python3 -m unittest discover -s tests/eng -p test_apphost_dependency_modes.py -v` -- expected: all tests pass (including `6.0.0` guard and Release NuGet restore).
- `python3 tests/e2e/scripts/verify-isolated-readiness.test.py` -- expected: all readiness script tests pass.
- `python3 -m unittest tests/eng/test_dependency_graph.py` -- expected: all dependency-graph tests pass.
- `DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing` -- expected: all 8 test modules pass (including `AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog`, `EventStorePendingCommandStatusQueryTests`, `EventStoreResponseClassifierTests`, `EventStoreCommandClientTests`, `AnalyzerPolicy_IdentifierInventory_MatchesSeal`).
- Gate 2c live EventStore Pact verification: run `Category=Contract` pacts, then build & run `references/Hexalith.EventStore/tests/Hexalith.EventStore.ProviderVerification.Tests` and `Hexalith.EventStore.ProviderVerification --verification-mode live-compatibility`, then `pwsh ./eng/validate-contract-artifacts.ps1 -RequireProviderVerification` -- expected: all Pact interactions pass against EventStore `6.0.0`.
