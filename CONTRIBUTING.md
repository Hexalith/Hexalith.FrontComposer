# Contributing

Git hooks install with a root `npm ci` (Husky `prepare`); the pre-commit hook rejects files under any `evidence/` folder and files over 1 MiB (PRD §7 evidence policy), and `bash eng/check-committed-files.sh --staged` runs the same check by hand.

## Review analyzer policy exceptions before expiry

The analyzer-policy Governance test reports an advisory for each disposition due within
30 UTC days, including the due date. Check xUnit's local warning output or the
**Upcoming analyzer exception reviews** section of the GitHub Actions run summary.
Each advisory names the disposition, its recorded owner, and the review date.
Ask the owner to renew or retire any active exception with updated evidence. For
a historical `fix` disposition, revalidate the recorded resolution instead of
renewing a suppression. The review date itself remains valid, and malformed or
past dates still fail the test.

## Refresh the CA1707 identifier seal

The Shell governance test checks the declaration inventory for tracked C# test files and the
compatibility constants in `FcDiagnosticIds.cs`. From the repository root, recompute the four
seal fields with the same Roslyn scanner the test uses.

```bash
dotnet run --project eng/analyzer-identifier-inventory -c Release -- .
```

The command prints JSON and does not edit the ledger. Add `--entries` after the dot to print
the sorted declarations alongside the seal. To re-seal, compare with a clean checkout of the
last revision that reproduced the existing seal.

```bash
dotnet run --project eng/analyzer-identifier-inventory -c Release -- . --compare /path/to/previous-sealed-checkout
```

Comparison resolves the baseline's full Git revision and reads its committed ledger,
ignoring local ledger edits and Git replacement objects. It refuses to report a delta
unless the baseline source reproduces both seals from that commit. For each scope, the
JSON gives the before and after counts and hashes plus exact ordinally sorted additions
and removals, including repeated declaration identities. Review and retain the output
with its recorded baseline revision as re-seal evidence. Only then copy
the affected fields from the candidate `identifierInventory` into
`_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` and run the Shell test
`AnalyzerPolicy_IdentifierInventory_MatchesSeal`.

The tool reads working-tree contents for paths tracked by Git, so new test paths must
already be in the index to appear. Resolve missing or unmerged source files in either
scope before running the comparison.

## Source Generator Debugging

This section is contributor-only guidance for debugging the FrontComposer source generator. Adopter onboarding should stay focused on generated application behavior, generated files, diagnostics, and `frontcomposer inspect`.

Use `Debugger.Launch()` only in short-lived local investigation branches. Put it behind a narrow condition such as a specific generated type name or analyzer-config flag, then remove it before review. Source generators run inside the compiler host, so an unconditional launch prompt can block ordinary builds and IDE design-time builds.

Production source under `src/**/*.cs` must not contain `Debugger.Launch()`. The IDE parity regression suite enforces this with a source scan; use local-only patches or temporary investigation branches for debugger launch prompts.

For Visual Studio, use JIT attach or attach to the active compiler server process when the launch prompt appears. If the generator does not hit a breakpoint, run a clean rebuild with shared compilation disabled:

```powershell
dotnet build Hexalith.FrontComposer.slnx -p:UseSharedCompilation=false
```

For Rider and VS Code with C# Dev Kit, generated-code inspection and generator-host attach behavior can differ by vendor version. Treat generator-host attach as a contributor workflow, not an adopter parity promise. The adopter-facing contract is the generated output layout published as `Hexalith.FrontComposer.Contracts.Conformance.GeneratedOutputPathContract.Template` (currently `obj/{Config}/{TFM}/generated/HexalithFrontComposer/{TypeName}.g.razor.cs`), HFC diagnostics, XML docs, and documented fallback inspection through `frontcomposer inspect`.

The compiler server can cache analyzer and generator assemblies. If a change appears stale, close the IDE design-time build, run `dotnet build-server shutdown`, then rebuild. When debugging generated output layout, validate both Debug and Release because Story 9-3 treats `obj/{Config}/{TFM}/generated/HexalithFrontComposer` as a public path contract.

Roslyn package pins are sensitive for IDE loading. `Hexalith.FrontComposer.SourceTools` targets `netstandard2.0` and pins Microsoft.CodeAnalysis.CSharp through central package management. Do not broaden Roslyn upgrades as part of generator debugging unless the story explicitly owns that compatibility work.
