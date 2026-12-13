# AI Assistant Instructions

This is a location-independent baseline. Its normalized text is intentionally
shared by Codex, Claude, Cursor, and GitHub Copilot entry points in the
superproject and its root-declared submodules. It contains shared safeguards
only; repository documentation and configuration remain authoritative for
repository-specific rules.

## Required Hexalith LLM Baseline

Before working in a Hexalith repository, locate, read, and follow
`hexalith-llm-instructions.md`.

- If the current repository contains that file at its root, read that copy.
- Otherwise, use `git rev-parse --show-superproject-working-tree` to locate an
  enclosing superproject. When it returns no path, use the current repository
  root as the workspace. Then read
  `<workspace>/references/Hexalith.AI.Tools/hexalith-llm-instructions.md`.
- Before using that workspace copy, confirm its root `.gitmodules` declares
  `references/Hexalith.AI.Tools` as a root submodule.
- Do not initialize or update a nested submodule to locate this file. If no
  permitted location exists, stop and report the missing baseline as a blocker.

## Working in a Repository

- Work from the repository that owns the change.
- Before changing code, configuration, data, or documentation, inspect the
  relevant tracked repository guidance and configuration, including build files,
  `.editorconfig`, `.gitattributes`, tests, and architecture documentation.
- Preserve user changes. Do not revert, overwrite, clean, stage, commit, push,
  branch, or update dependencies unless the task explicitly requires it.
- Validate changes with the narrowest relevant checks and report any blocker
  with the exact command and result.

## Agent Skills

- A repository-local agent skill is a `SKILL.md` manifest and its supporting
  files.
- Never discover, load, or execute an agent skill located in a repository's
  `references/` directory. This restriction does not prevent reading ordinary
  source files or documentation in that directory when the task requires it.
- If a requested skill is available only from `references/`, explain that it is
  unavailable and use an allowed alternative.

## Git and Submodules

- Before Git work, inspect the current repository's branch, working tree,
  remotes, and recent history.
- Any commit message an assistant creates, suggests, or uses, including Claude,
  Codex, Cursor, GitHub Copilot, and supported Visual Studio Copilot commit-message
  generation, must follow Conventional Commits and satisfy both the owning
  repository's effective commitlint policy and its tracked Git guidance.
- Before presenting or using a message, an assistant capable of running repository tooling must validate the exact full candidate with the owning repository's pinned commitlint CLI and preserve successful validation evidence.
  If validation rejects the candidate, report the rule violations, revise the message, and revalidate it; if the validator cannot run, report the exact command and blocker and do not present or use the candidate until validation succeeds. Never bypass commit validation.
- When repository instructions are enabled, Visual Studio 2026 version 18.6 and later reads `.github/copilot-instructions.md`; older, disabled, or unsupported cases are not controlled by this file.
  These instructions guide generation but cannot execute commitlint or guarantee compliance; the installed commit-message hook and blocking CI commitlint gate remain enforcement layers.
- In an umbrella workspace, initialize or update only dependencies declared by
  the top-level workspace `.gitmodules` file.
- Never initialize or update a submodule's nested submodules unless the user
  explicitly requests that nested work. Never use recursive or remote submodule
  updates by default.
- If nested submodules were initialized accidentally, deinitialize them before
  continuing.

## Shared Entry Points

- Keep `AGENTS.md`, `CLAUDE.md`, and `.github/copilot-instructions.md`
  synchronized as normalized text when intentionally updating this shared
  baseline.
- Keep repository-specific agent instructions inside the managed `<!-- bmad:context -->` block below (or in repository documentation/configuration), and keep the three entry-point files synchronized.

<!-- bmad:context -->
<!-- Verified 2026-12-04 against e625ed91. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## Hexalith.FrontComposer

UI composition framework and Roslyn source generator that emits Blazor Fluent UI v5 forms, projection views, Fluxor state, and MCP manifests from annotated .NET domain types. Built on .NET 11 (`net11.0`, plus `netstandard2.0` for `Contracts`, `Schema`, and `SourceTools`), Aspire, Dapr (host/orchestration layer), Fluxor, xUnit v3 (Microsoft.Testing.Platform), and Playwright (`tests/e2e/`). Published DocFX documentation lives in `docs/`; planning artifacts, architecture specs, and generated reference docs live in `_bmad-output/`.

## Policy

- Keep FrontComposer libraries infrastructure-agnostic — never reference Dapr, Redis, or message-broker SDKs in `src/` libraries (keep Dapr in the host/orchestration layer only; `InfrastructureGovernanceTests` enforces this).
- Keep implementations simple and pragmatic; reuse existing capabilities from sibling Hexalith modules (`EventStore`, `Memories`, `Tenants`, `Parties`, `Commons`) rather than re-implementing them here.
- Consult the official Dapr documentation website and Microsoft Learn for Dapr, .NET, Blazor, and Aspire APIs rather than guessing behavior.
- Never use `docs/` as scratch space — it is a CI-gated published DocFX site (`pwsh ./eng/validate-docs.ps1`); write planning and generated artifacts under `_bmad-output/`.
- Never commit `evidence/` directories or files over 1 MiB (`eng/check-committed-files.sh` blocks them); record commands, pass/fail counts, commit SHA, and CI run links in stories/specs instead.
- Never modify `references/Hexalith.*` submodule files or bump submodule gitlinks without explicit approval and a green `python3 eng/dependency_graph.py --root . validate`; never edit `.github/workflows/ci.yml`, `.github/workflows/release.yml`, or Builds execution pins outside the two-phase procedure in `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md#ad-13-builds-pin-activation`.
- Never hand-edit generated code under `obj/{Config}/{TFM}/generated/HexalithFrontComposer/` (a public contract in `GeneratedOutputPathContract.cs`); change the generator or annotated domain types instead.
- Never start `Hexalith.FrontComposer.Mcp` without both fail-closed gates (`IFrontComposerMcpTenantToolGate` and `IFrontComposerMcpResourceVisibilityGate`) registered, and never accept `TenantId`, `UserId`, `MessageId`, `CommandId`, or `CorrelationId` from tool input — inject them server-side.
- Keep `Hexalith.FrontComposer.Cli` (`frontcomposer`) free of project references, agent exposure, and third-party CLI frameworks (retained local compiler exemption only); keep `Hexalith.FrontComposer.Mcp` outside `Hexalith.Platform` composition until its coupled G4 retirement gate.
- Never leave `Debugger.Launch()` in `src/**/*.cs` (use temporary local-only patches; `IdeParityMatrixContractTests` scans for it) and never use `feat:` commits for refactors (`semantic-release` treats `feat` as a minor bump and NuGet publish; use `refactor:` instead).

## Where things are

- Editing `Contracts` or `Contracts.UI`: `Contracts` (`net11.0;netstandard2.0`) must stay UI-clean with zero project references; put Blazor/Fluent rendering contracts in `src/Hexalith.FrontComposer.Contracts.UI/`.
- Editing `SourceTools` (`netstandard2.0`): reference only `Contracts`; see `CONTRIBUTING.md` for compiler-server cache resets (`dotnet build-server shutdown`) and generator debugging.
- Changing public APIs, pacts, or diagnostics: update owned baselines intentionally — `src/Hexalith.FrontComposer.Contracts.UI/PublicAPI.Shipped.txt`, `src/Hexalith.FrontComposer.Testing/PublicAPI.Shipped.txt`, `src/Hexalith.FrontComposer.Shell/PublicAPI.FcTbl.Shipped.txt`, `src/Hexalith.FrontComposer.Shell/PublicAPI.Feedback.Shipped.txt`, `tests/Hexalith.FrontComposer.Shell.Tests/Pact/`, and `docs/diagnostics/HFCxxxx.md` (`FcDiagnosticIds.cs`: `HFC1xxx` build-time, `HFC2xxx` runtime).
- Editing `docs/skills/frontcomposer/**/*.md`: these files are embedded into `Hexalith.FrontComposer.Mcp` and must pass `pwsh ./eng/validate-docs.ps1`.
- Changing `src/Hexalith.FrontComposer.Shell/State/` persistence: adding an `IStorageService.SetAsync` call site requires updating `NFR17ComplianceTripwireTests.cs`.
- Changing UI layout/components: follow `_bmad-output/project-docs/architecture.md` (§4.1–§4.3) for Fluent v5 component, `FluentAccordion` section-grouping, and `FluentStack`/`FluentGrid` layout rules.
- Updating dependency pins or Builds execution SHAs: read `eng/dependency-governance.md` and `_bmad-output/initiative-frontcomposer/architecture-frontcomposer/architecture-frontcomposer.md#ad-13-builds-pin-activation` first.

## Running and verifying

- Required toolchains: .NET SDK `11.0.100` (`global.json`, `rollForward: latestPatch`), Node `>=24.10.0` (`package.json`, `tests/e2e/.nvmrc` = `24`). Debug builds use local submodule `ProjectReference`s (`deps.local.props`); Release builds use published NuGet packages (`deps.nuget.props`).
- Never use `npm run test:dotnet` or bare `dotnet test` — both omit `DiffEngine_Disabled=true` (Verify mismatches hang) and MTP trait exclusions. Run the solution-level Release default lane (opposite of EventStore's per-project rule) using native MTP flags instead of VSTest `--filter`/`--logger`/`--collect`:
  `DiffEngine_Disabled=true dotnet test Hexalith.FrontComposer.slnx --configuration Release --filter-not-trait "Category=GovernanceBuild" --filter-not-trait "Category=Performance" --filter-not-trait "Category=e2e-palette" --filter-not-trait "Category=NightlyProperty" --filter-not-trait "Category=Quarantined" --results-directory ./TestResults/default --report-xunit-trx --coverage --coverage-output-format cobertura --no-artifact-post-processing`
- Run `Category=GovernanceBuild` only on `tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj` (live solution-build proofs), and keep `--no-artifact-post-processing` on SDK 11 so all 8 test modules emit distinct TRX/Cobertura files.
- Never build `AppHost`, `UI`, `CounterFixture`, or `UI.Tests` in Release — `Hexalith.FrontComposer.slnx` excludes them from `Release|*` because they depend on Debug-only submodule source references; exercise them in Debug.
- After adding or renaming tracked C# tests or `FcDiagnosticIds` constants, stage new test files in Git and re-seal the CA1707 inventory via `dotnet run --project eng/analyzer-identifier-inventory -c Release -- .` (see `CONTRIBUTING.md`) before updating `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json`.
- In `tests/e2e/`: use Node 24, `npm ci`, and `npx playwright install --with-deps chromium` (or `npm run test:e2e:a11y` from root); do not upgrade Playwright past `1.64.1` without verifying Firefox ARIA reflection.

## Conventions that differ from defaults

- Never add copyright/license headers to `.cs` files (opposite of `Hexalith.Commons`); never add Sonar/StyleCop/Roslynator analyzer packages (FrontComposer uses built-in .NET `AnalysisMode=Recommended` + `TreatWarningsAsErrors=true` only).
- In `src/Hexalith.FrontComposer.SourceTools/`: never let an `ISymbol` escape the parse stage (use pure equatable IR with `EquatableArray<T>`), never create Roslyn `Diagnostic` objects outside `RegisterSourceOutput` (pass `DiagnosticInfo`), and never couple the drift pipeline (`HfcDriftDetectionEnabled=true`) to `CompilationProvider`.
- Never change `CanonicalSchemaMaterial` (`src/Hexalith.FrontComposer.Contracts/Schema/SchemaFingerprintContracts.cs`: `UnicodeRanges.All`, `<absent>`, `StringComparer.Ordinal`, STJ source-gen) without regenerating every stored fingerprint baseline, and never relax the `SchemaBaselineProvenance` safe-identifier regex.
- In `src/Hexalith.FrontComposer.Shell/`: keep Fluxor reducers pure and single-writer per action (effects own persistence/JS interop), keep storage/auth/tenant accessors scoped (never capture in singletons), keep `FcCustomizationDiagnosticPanel` gated behind both `#if DEBUG` and `IHostEnvironment.IsDevelopment()`, and use `FcFluentIcons` (wraps `Microsoft.FluentUI.AspNetCore.Components.Icons`).
- Use `IUlidFactory` (never `Guid.NewGuid()` / `Guid.TryParse`) for `messageId`/`correlationId`, `Shouldly` assertions (never raw `Assert.*`), `Verify.XunitV3` (never `Verify.Xunit`), plural `{Class}Tests.cs` files with `Subject_Scenario_Expectation` methods, and `CompilationHelper` / `GeneratedComponentTestBase` / `AddFrontComposerTestHost` (`JSInteropMode = Loose`).

## Known pitfalls

- Editing `AGENTS.md`, `CLAUDE.md`, or `.github/copilot-instructions.md` independently — or changing `## Git and Submodules` — breaks `CiGovernanceTests.AgentEntryPoints_CommitMessageGuidance_IsSynchronizedAndFailClosed`; keep all three files identical (LF-normalized).
- Untracked new test files are invisible to `eng/analyzer-identifier-inventory`; `git add` them before recomputing the CA1707 seal, or `AnalyzerPolicy_IdentifierInventory_MatchesSeal` will fail.
- CI evaluates dependency-graph reseals under the *previous* commit's `eng/dependency-graph-policy.json`; a single-commit pointer bump cannot authorize itself.
- Leaving `Shell` JS interop modules undisposed during route/palette teardown, or skipping a smoke boot of `samples/Counter/Counter.Web` after host-composition changes, has repeatedly caused regressions.
- Never emit or commit UTF-8 BOMs in `SourceTools` emitters or schema baselines, and keep stdout/stderr separated when parsing SDK 11 MSBuild JSON output (stderr notices corrupt merged JSON).

<!-- /bmad:context -->
<!-- hexalith-cicd:begin -->
CI/CD is owned by Hexalith.CiCd.

Hexalith.CiCd owns `.github/workflows/**`, `.github/hexalith-ci.json`,
`.github/dependabot.yml`, the `references/Hexalith.Builds` gitlink and its
`.gitmodules` section, the delivered CI/CD instruction blocks in `AGENTS.md`,
`CLAUDE.md` and `.github/copilot-instructions.md`, and the required
`permissions.deny` entries in `.claude/settings.json`. Do not edit those owned
files or portions from a module. Propose policy changes in Hexalith.CiCd.
Preserve instructions, settings and submodule sections outside those portions.

At the repository root, the guard forbids release configuration
(`.releaserc*`, `release.config.*`) and commitlint configuration
(`commitlint.config.*`, `.commitlintrc*`). In the root `package.json` it forbids the
top-level `release` and `commitlint` keys and dependency entries for
`semantic-release`, `@semantic-release/*` and `@commitlint/*` under
`dependencies`, `devDependencies`, `optionalDependencies` and
`peerDependencies`. It also forbids commitlint lines in `.husky/commit-msg`
and files matching `**/Directory.Build.rsp` or `**/bmad-testarch-ci/**`
throughout the repository.

When CI fails, fix the product code, tests or dependencies. If the pipeline is
defective, report the failure and run link to Hexalith.CiCd without working
around it. Before every push, run `python3 references/Hexalith.Builds/check.py`
from the module root and require success. Do not disable or suppress dependency
audits, skip or filter out test projects, weaken checks, or add CI skip markers
(including `[skip ci]` variants) or `skip-checks` commit trailers. Do not write
tests that assert workflow YAML text.

Keep product gates: compilation, tests, security and dependency scans, commit
format and package publishing. Module-specific product checks belong in custom
actions enabled through Hexalith.CiCd. Checks of CI itself, agent tooling, story
evidence or workflow YAML do not belong in module CI. Releases follow the
centrally scheduled nightly process.

Start each product branch from current `main`: fetch `origin main` immediately
before creating the branch from `origin/main`. Do not reuse an older base that
predates delivered CI/CD changes. Use the restricted module credential. Report
permission refusals without switching credentials or broadening access.
GitHub permits PR Update branch with the restricted module credential even
when it imports changed workflows. Do not use it to import owned CI/CD changes.
Fetch current `main`, create a new product branch, and reapply only product
changes instead.

Launch Claude Code from the module root. The project-local `Edit` deny rules
protect the whole-owned workflow/config files and Builds subtree while keeping
reads available. File rules cannot target JSON keys or instruction marker
ranges: these instructions and the shared guard protect the owned portions of
settings, instruction files and `.gitmodules`. Never install these denies in
machine-wide settings or work around them through another tool.
<!-- hexalith-cicd:end -->
