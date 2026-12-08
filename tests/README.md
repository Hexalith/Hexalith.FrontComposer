# Hexalith.FrontComposer — Test Architecture

Top-level guide for every test layer in this repository. Each layer has its own project + tooling; this file is the map.

## Test Layers

| Layer | Location | Framework | Purpose |
|---|---|---|---|
| **Unit — Contracts** | `tests/Hexalith.FrontComposer.Contracts.Tests/` | xUnit | Contract types, options, diagnostics |
| **Unit — Shell** | `tests/Hexalith.FrontComposer.Shell.Tests/` | xUnit + bUnit | Services, lifecycle state machine, components |
| **Unit — SourceTools** | `tests/Hexalith.FrontComposer.SourceTools.Tests/` | xUnit + FsCheck | Roslyn analyzers, source generators, property-based |
| **E2E — Browser** | `tests/e2e/` | Playwright (TS) | Six-state command lifecycle, WCAG 2.1 AA, smoke |
| **E2E — Legacy Story 2.2** | `tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd/` | Playwright (JS) | Story 2.2 result contract, Fluent render modes, return-path safety, and focused Axe scans |

Submodule test suites (`references/Hexalith.Tenants/**`, `references/Hexalith.EventStore/**`) are run from their own roots and are out of scope for this guide.

---

## Quick Start

### .NET (unit + bUnit + FsCheck)

```bash
# From repo root: the blocking MTP default lane, with per-module TRX and Cobertura evidence.
DiffEngine_Disabled=true dotnet test --solution Hexalith.FrontComposer.slnx --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura

# Focused Shell fallback. Preserve the default-lane exclusions when using it as fallback evidence.
DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined"

# Isolated blocking analyzer-build proof. Run only against Shell.Tests so its live solution builds
# never overlap other test modules; CI authenticates the resulting nonzero TRX separately.
DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --no-build --filter-trait "Category=GovernanceBuild" --results-directory ./TestResults/governance-build --report-xunit-trx
```

`global.json` selects Microsoft.Testing.Platform, while `tests/Directory.Build.props` supplies its
coverage extension. Use native `--filter-trait` / `--filter-not-trait`, `--report-xunit-trx`, and
`--coverage` arguments; VSTest `--filter`, `--logger`, and `--collect` forms are not this repository's
runner contract. Quality Gate 3a expects seven distinct default-module TRX files and seven non-empty
Cobertura files (excluding `Category=Governance`, which runs authoritatively in Gate 2b, and
`Shell.Tests.Bench`, which contains only `Performance` and `Governance` tests), with a nonzero
aggregate test total.

### CI Quarantine Governance

```bash
# Main blocking lane: excludes advisory and quarantined tests.
DiffEngine_Disabled=true dotnet test --solution Hexalith.FrontComposer.slnx --configuration Release --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura

# Advisory NightlyProperty lane in quality.yml (high-count nightly runs use mutation-property-nightly.yml).
DiffEngine_Disabled=true dotnet test --solution Hexalith.FrontComposer.slnx --configuration Release --filter-trait "Category=NightlyProperty" --ignore-exit-code 8 --results-directory ./TestResults/nightly-property --report-xunit-trx

# Quarantine lane: runs only quarantined tests and writes TRX evidence.
DiffEngine_Disabled=true dotnet test --solution Hexalith.FrontComposer.slnx --configuration Release --filter-trait "Category=Quarantined" --ignore-exit-code 8 --results-directory ./TestResults/quarantine --report-xunit-trx

# Summarize quarantine evidence without publishing raw logs.
python .github/scripts/ci_governance.py summarize-quarantine --results-dir ./TestResults/quarantine --markdown artifacts/quarantine/quarantine-summary.md --json artifacts/quarantine/quarantine-summary.json

# Validate that every manually quarantined test has issue, owner, reason, and reintroduction metadata.
python .github/scripts/ci_governance.py validate-quarantine-metadata --root .
```

The `e2e-palette`, `Performance`, `NightlyProperty`, and `Quarantined` lanes are advisory (`continue-on-error: true`) in `.github/workflows/quality.yml` and excluded from blocking CI and release default lanes. Authoritative high-count `NightlyProperty` verification runs in `.github/workflows/mutation-property-nightly.yml`. In `.github/workflows/quality.yml`, `Gate 2b` is the authoritative blocking lane for `Category=Governance` and `Category=GovernanceBuild`, and `Gate 3a` excludes `Category=Governance` across the seven default unit/bUnit modules to avoid duplicate Governance execution.

For Shell chrome or visual stories, the verification record must name the Shell Fluent governance lane,
including `FluentConformanceTests.Shell_chrome_styles_never_use_accent_as_surface_background`, so the
accent-as-thread rule remains mandatory evidence rather than an implicit background guard.

A quarantined test must carry both the xUnit trait and a nearby metadata comment:

```csharp
// frontcomposer-quarantine: issue=https://github.com/Hexalith/Hexalith.FrontComposer/issues/123 owner=owner-needed reason=timer-race reintroduction=5-nightly-passes
[Trait("Category", "Quarantined")]
```

The quarantine trait is removed only after the same stable test identity records 5 consecutive valid nightly passes on protected-branch evidence. A valid pass uses the expected `Category=Quarantined` filter, complete bounded artifacts, no cancellation, no partial run, no dynamic skip, no rerun-only evidence, and unchanged identity. Failures, missing or malformed evidence, wrong filters, cancellations, partial runs, and identity drift reset the count to zero.

```bash
# Reintroduction dry run against a sample evidence file.
python .github/scripts/ci_governance.py reintroduction --evidence artifacts/quarantine/reintroduction-evidence.json --state tests/ci-governance/quarantine-reintroduction-state.json --output artifacts/quarantine/reintroduction-decision.json

# CI-diet duration monitor dry run.
python .github/scripts/ci_governance.py duration-monitor --evidence artifacts/ci-duration/full-ci-evidence.json --output artifacts/ci-duration/full-ci-summary.json --markdown artifacts/ci-duration/full-ci-summary.md
```

Duration governance records inner-loop, full-CI, and nightly lane evidence with run id, lane, commit, timestamp, conclusion, and blocking/advisory classification. Full-CI duration authority comes from protected-branch workflow evidence. Reruns, canceled runs, and partial evidence are excluded from the 3-day breach count or recorded as invalid evidence. The budgets are: inner loop under 5 minutes, full CI under 12 minutes, nightly under 45 minutes, and a mandatory `ci-diet` issue after full CI exceeds 15 minutes for 3 consecutive protected-branch days.

Quarantine evidence is published as bounded TRX, JSON, and markdown summaries. Summaries keep only allowlisted fields such as test identity, outcome, attempt number, category, seed when present, and normalized relative paths. Raw dumps, bearer tokens, workflow commands, HTML/script fragments, tenant/user identifiers, command payload bodies, local absolute paths, and unbounded logs are redacted, escaped, truncated, or rejected before publication.

### Evidence Language For Local Blockers

Story records and test summaries use the same evidence vocabulary for local blockers and CI authority.
Use a lane table whenever an exact lane cannot run locally:

| Lane | Required command | Local result | Blocker timing | Fallback evidence | CI authority |
| --- | --- | --- | --- | --- | --- |
| Solution default | `DiffEngine_Disabled=true dotnet test --solution Hexalith.FrontComposer.slnx --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined"` | Passed / Failed / Blocked with exact blocker | Before test execution / before browser assertions / inside test body / N/A | Focused MTP project lane, typecheck, bUnit, or N/A | Required / Advisory / Not applicable |

Use these terms consistently:

- **Local blocker** means the required command could not produce its intended signal in the current machine or sandbox.
- **Fallback evidence** is local advisory evidence unless that fallback is the required lane for the story.
- **CI authority Required** means protected CI must run the exact lane or browser/a11y/visual gate before the evidence gap is closed.
- **CI authority Advisory** means CI is useful confirmation, but local evidence already covers the story acceptance boundary.
- **CI authority Not applicable** means the lane does not apply to the story surface.

Microsoft.Testing.Platform or MSBuild launch failures must record the exact process/transport error
and whether failure occurred before test execution. A focused MTP project run is local fallback
evidence, not proof that a blocked solution lane passed. NuGet/package/network failures must
name the blocked service or URI and any cached, `--no-restore`, or focused fallback. Playwright,
Kestrel, and browser-launch blockers must state whether browser assertions ran; if browser evidence is
still required, name the CI lane, owner, and expected artifact path.

### LLM Benchmark And Release Evidence

```bash
# Validate the embedded v1 benchmark prompt corpus before any provider spend.
python eng/llm_benchmark.py validate-prompt-set --root . --output artifacts/benchmark/prompt-set.json

# Check monthly provider budget metadata. Non-zero exit means no API spend is allowed.
# A missing or fail-closed budget file still writes the artifact with api_spend_allowed=false.
python eng/llm_benchmark.py budget-status --budget .github/benchmark-budget.json --output artifacts/benchmark/budget.json

# Run the repository-maintainer benchmark contract tests from the non-packable Bench executable.
DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj --filter-trait "Category=Performance" --filter-method "*BenchmarkHarnessTests*"

# Dry-run package inventory and release evidence gates.
python eng/release_evidence.py inventory --root . --expected eng/release-package-inventory.json --output artifacts/release/package-inventory.json
# Check the seal and shape of the offline fixture without using it as live evidence.
python eng/release_evidence.py verify-manifest --manifest tests/ci-governance/fixtures/release-manifest-structure-valid.json --no-root
python eng/release_evidence.py release-budget --evidence tests/ci-governance/fixtures/release-budget-three-breaches.json --output artifacts/release/release-budget-summary.json
```

Release verification is intentionally fail-closed: package inventory, lockstep versions, `.snupkg` symbols, CycloneDX SBOM, checksums, attestation or approved unsupported-attestation evidence, benchmark summary hash, commit SHA, tag, run id, and workflow ref must be bound into the sealed manifest before publish. Forks, PRs, local dry runs, and unapproved scheduled runs can emit candidate evidence, but cannot update durable benchmark baselines, release markers, publish state, or package-count-collapse issues.

Author signing is not part of candidate preparation. Post-publication verification runs `dotnet nuget verify <package>.nupkg --all` over NuGet.org-served packages, requires a repository signature for every package, and compares every non-signature ZIP member with the sealed GitHub candidate. Local SBOM review uses the CycloneDX output under `release-evidence/sbom/`. When GitHub artifact attestations are unavailable, preparation records `attestation-unavailable.md` for bounded fallback review; durable attachment of that explanation remains tracked in the deferred-work ledger.

Troubleshooting:

- **Malformed TRX**: treat the decision as invalid evidence, regenerate the run, and do not count it toward quarantine or reintroduction.
- **Zero quarantined tests**: the quarantine lane should emit a clear zero-test summary; this is not the same as silently skipping the lane.
- **Missing labels**: automation should still record the missing `flaky-test`, `ci-governance`, or `codex-automation` labels in the issue or PR body instead of opening duplicate issues.
- **Manual quarantine failure**: add the metadata comment with issue, owner or `owner-needed`, root-cause hypothesis, and `reintroduction=5-nightly-passes`.

### Pinned Builds readiness evidence

Run this manual consumer qualification from the FrontComposer root with a clean
`references/Hexalith.Builds` checkout at the committed root gitlink:

```bash
run-with-temp python3 -m unittest tests/eng/test_builds_readiness_evidence.py -v
```

The test builds the pinned `hexalith-evidence` CLI and uses copies of its complete
passing readiness matrix and run artifact. It verifies that inconsistent test
counts produce `HXE148` even when the artifact's declared hash is correct.

### Dependency Graph Governance (GOV-1)

`eng/dependency_graph.py` is the single canonical semantic-policy implementation for shared-catalog
compatibility (FC-DEP-1/AD-6): it collects the bounded depth-1/depth-2 `hexalith.dependency-graph.v1`
gitlink graph from an explicit FrontComposer commit and validates every Builds-selector edge against
the exact catalog its gitlink actually selects — not a hard-coded commit allowlist. FrontComposer's six
governed `Hexalith*Version` requirements are presence, uniqueness, canonical-condition, and literal-version
constraints rather than duplicated point values. Internal compatibility is decided by those authoritative
catalog structures plus the exact affected-module Release/NuGet restore and build; graph/catalog hashes
remain exact provenance. C# Governance (`InfrastructureGovernanceTests.cs`) invokes the machine-readable
result once rather than reimplementing or rerunning catalog policy.

```bash
# Synthetic committed-object graph, semantic-policy, exact diff, cascade, and bounded
# materialization fixtures (no network, temp git repos).
python3 -m unittest tests/eng/test_dependency_graph.py -v

# Exact-blob conditional/composite workflow closure and active-policy authorization.
python3 -m unittest tests/eng/test_workflow_source_closure.py -v

# Exact CI-to-Release and Release-to-verifier handoff schemas/candidate consistency.
python3 -m unittest tests/eng/test_dependency_handoff.py -v

# Compile-check the governance and release-evidence helpers.
python3 -m py_compile eng/dependency_graph.py eng/dependency_handoff.py eng/workflow_source_closure.py eng/release_evidence.py eng/release_prepublish.py

# Collect and print the canonical v1 graph envelope for the current checkout.
python3 eng/dependency_graph.py --root . graph --commit "$(git rev-parse HEAD)"

# Collect the graph AND evaluate every selector's semantic profile (what the C# Governance
# test actually invokes). By default, validate reads the policy blob from --commit;
# pass global --policy <path> before validate only as an explicit override.
python3 eng/dependency_graph.py --root . validate --commit "$(git rev-parse HEAD)"

# Compare one exact push base/candidate pair. Pull requests use --event pull_request and
# additionally require the computed merge-base to equal --event-base.
python3 eng/dependency_graph.py --root . diff --event push \
  --event-base "$(git rev-parse HEAD^)" --candidate "$(git rev-parse HEAD)"

# The C# Governance lane that consumes the above.
DiffEngine_Disabled=true dotnet test --project tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj --configuration Release --filter-trait "Category=Governance" --filter-not-trait "Category=GovernanceBuild"
```

`eng/dependency-graph-policy.json` (schema `hexalith.dependency-graph-policy.v1`) is the single
FrontComposer-owned source for trusted repository identities/paths, semantic profiles, the
module-build/evidence-only registry, exact standalone Release/NuGet argv, evaluator authorizations,
and AD-7/AD-13 resource ceilings. A gitlink whose normalized identity is not already declared there
fails closed (AD-3) — this is deliberate, not a bug.

**Compatibility vs. provenance (AD-6):** a Builds gitlink advancing to a different, still-compatible
commit must pass — the exact commit/hash only ever appears in diagnostics and provenance, never in an
acceptance list. If `validate` fails on a real pointer advance, that is either a genuine semantic
regression in the selected catalog or a policy gap (missing/incorrect profile), not a stale SHA to
patch back in.

**Offline vs. live provenance (AD-9):** offline verification checks closed member sets, types,
ordering, uniqueness, counts, and canonical digests without consulting a checkout. Live verification
reloads the sealed policy and exact root commit, reconstructs the graph from Git objects, and rejects
edge or raw-catalog drift. Semantic compatibility remains a separate decision from both modes.

**Exact-source release boundary:** FrontComposer-local graph diff, root-subsumed affected-module
proof/materialization, handoff schemas, and manifest verification are implemented. Push CI emits the
closed repository-owned source proof consumed by manual Release; this is the approved replacement for
the unrealized AD-16 evaluator handoff. It does not fabricate an immutable identity for the shared CI
workflow. Release separately pins the reusable Builds workflow and its execution SHA to the same
approved commit. The `references/Hexalith.Builds` catalog gitlink is an independent development
dependency and need not equal that execution SHA.

### Playwright E2E

```bash
# One-time setup (from repo root)
npm --prefix tests/e2e install
npm --prefix tests/e2e run install:browsers

# Start the app under test (in another terminal):
#   • Full platform (counter-web hosted alongside eventstore/tenants/tenants-ui):
dotnet run --project src/Hexalith.FrontComposer.AppHost
#   • Or just the Counter specimen shell (what the e2e webServer auto-launches):
dotnet run --project samples/Counter/Counter.Web

# Copy env template and point BASE_URL at the URL Aspire printed
cp tests/e2e/.env.example tests/e2e/.env.local
# edit tests/e2e/.env.local → BASE_URL=https://localhost:xxxx

# Run the E2E suite
npm --prefix tests/e2e test                 # all browsers, headless
npm --prefix tests/e2e run test:headed      # watch the browser
npm --prefix tests/e2e run test:ui          # time-travel UI
npm --prefix tests/e2e run test:chromium    # single browser
npm --prefix tests/e2e run test:smoke       # smoke specs only
npm --prefix tests/e2e run test:lifecycle   # lifecycle specs only
npm --prefix tests/e2e run report           # open last HTML report
```

The blocking accessibility/visual quality job also runs the legacy Story 2.2 result contract and
live browser harness. Reproduce that lane independently from the maintained workspace:

```bash
cd tests/Hexalith.FrontComposer.Shell.Tests/EndToEnd
npm ci
npx playwright install --with-deps chromium
npm run test:runner
npm run story2.2:e2e
```

Results and screenshots go to the ignored `artifacts/story-2-2-live/` directory; set
`FC_STORY_2_2_OUTPUT_DIR` to another repository-relative directory to isolate a run. They are local
scratch or CI artifacts and are never committed.

---

## E2E Architecture (`tests/e2e/`)

```
tests/e2e/
├── fixtures/                 Playwright fixture composition root
│   ├── index.ts              mergeTests(tenantTest, lifecycleTest)
│   ├── tenant.fixture.ts     TenantContext (tenantId + userId)
│   └── lifecycle.fixture.ts  Six-state command lifecycle assertions
├── factories/                Faker-powered data builders
│   └── counter.factory.ts    buildIncrementCommand + batch helper
├── helpers/                  Test-time utilities
│   ├── api-client.ts         APIRequestContext factory with tenant/user headers
│   ├── auth.ts               seedDemoSession (localStorage + cookie)
│   └── a11y.ts               expectNoAxeViolations (WCAG 2.1 AA)
├── page-objects/             Page Object Models
│   └── counter.page.ts       CounterPage
├── specs/                    Test cases
│   ├── smoke.spec.ts         Render + axe-core zero-violations
│   └── lifecycle.spec.ts     idle → submitting → acknowledged → syncing → terminal transition
├── playwright.config.ts      Timeouts, projects, reporters, artifacts
├── tsconfig.json             Strict TS, ESNext, path aliases
├── package.json              Isolated dependency graph
├── .env.example              Template; copy to .env.local for overrides
└── .nvmrc                    Node 24 LTS pin
```

### Selector Strategy

- **Primary**: `data-testid` attributes (`testIdAttribute` set in `playwright.config.ts`)
- **Lifecycle wrapper**: `data-testid="fc-lifecycle-{commandId}"` + `data-lifecycle-state` on the `FcLifecycleWrapper`
- **Counter controls**: `fc-counter-value`, `fc-counter-increment`, `fc-counter-decrement`
- **Never**: CSS class selectors, raw text (except `getByRole` / `getByLabel` for a11y)

### Fixture Composition

Every spec imports from `fixtures/index.ts`, which calls `mergeTests(tenantTest, lifecycleTest)`. Add new fixtures by creating a file in `fixtures/` and merging it into the root export.

### Data Factories

Factories live in `factories/` and follow the `build{Aggregate}` pattern. Each accepts a `Partial<T>` overrides object so specs declare only what they care about. Randomness comes from `@faker-js/faker`.

### Accessibility

On Linux, the Firefox and WebKit projects launch with the Fontconfig fallbacks in
`e2e/fonts/linux-fontconfig.conf`: DejaVu Sans and DejaVu Sans Mono match the approved
hosted visual baselines. This keeps Ubuntu font-default changes from changing the
measured typography. These fonts must be installed in the Linux environment;
`fc-match 'DejaVu Sans'` and `fc-match 'DejaVu Sans Mono'` identify the selected files.
Chromium and other platforms retain their normal font environment;
an explicit `FONTCONFIG_FILE` overrides this test default. Product Fluent font tokens,
approved images and comparison thresholds are unchanged.

`helpers/a11y.ts` wraps `@axe-core/playwright`. Default tag set: `wcag2a, wcag2aa, wcag21a, wcag21aa`. Violations are asserted with `expect.soft` so one failure does not mask others in the same run.

### Artifacts

- `playwright-report/` — HTML report (git-ignored)
- `test-results/` — per-test artifacts (traces, screenshots, videos) + `junit.xml` for CI
- Video / screenshot / trace retention: on failure and retries only (see `playwright.config.ts`)

---

## Best Practices

1. **Own your state.** Seed data via factories + `auth.ts`; never rely on previous-test leftovers.
2. **Wait for state, not for time.** Use `expect.toHaveAttribute` / `toBeVisible` — never `page.waitForTimeout` in committed specs.
3. **One assertion per behavior.** Use `test.step` for Given/When/Then grouping inside a spec, not a spec per assertion.
4. **data-testid is a contract.** If the generator does not emit the id a spec depends on, the spec must fail — that signals a generator instrumentation gap.
5. **Soft-assert accessibility.** `expectNoAxeViolations` uses `expect.soft` so a11y regressions surface the full violation set.
6. **Tag slow specs.** Prefix `test.describe` names with `@slow` and run them with `--grep` filters in CI when needed.

---

## CI Integration

- **JUnit** report at `tests/e2e/test-results/junit.xml` — ingest into any CI dashboard.
- **HTML** report at `tests/e2e/playwright-report/` — upload as an artifact.
- `CI=true` triggers:
  - `forbidOnly` (fails the run if any `test.only` slips through)
  - 2 retries per failing test
  - 50% worker cap (tuneable via Playwright flags)
- Architecture mandates smoke E2E in v0.1 and full lifecycle assertions in v1 (see `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` rows 2 and 5).
- CI governance keeps Playwright E2E scope to one suite per reference microservice covering happy path, disconnect/reconnect, and rejection rollback. Do not add broader product E2E behavior from quarantine work alone.

---

## Progress & Planning Artifacts

- Setup progress log: `_bmad-output/test-artifacts/framework-setup-progress.md`
- Story 2-4 ATDD checklist: `_bmad-output/test-artifacts/atdd-checklist-2-4.md`
- Architecture reference: `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md` (rows 1, 2, 5 inform E2E fixtures)

---

## Extending the Suite

- **New fixture** → `fixtures/<name>.fixture.ts` + merge into `fixtures/index.ts`
- **New factory** → `factories/<aggregate>.factory.ts`, exporting `build{Aggregate}` and `build{Aggregate}s`
- **New page** → `page-objects/<name>.page.ts` exposing verbs, not DOM chains
- **New spec** → `specs/<feature>.spec.ts`, import from `../fixtures/index.js`

When you need patterns that are not yet wired (network interception, recurse retries, burn-in for flake hunting, pact consumer contracts), the knowledge base under `.claude/skills/bmad-testarch-framework/resources/knowledge/` is the source of truth — browse it before inventing.
