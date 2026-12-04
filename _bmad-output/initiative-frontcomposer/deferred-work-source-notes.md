# Deferred-work source notes

Unnumbered project notes from the original ledger, retained separately from its machine-readable entry list. Their wording and order are unchanged. IDs below identify the preceding ledger record in the original file.

<!-- Originally after DW-1954 -->

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-render-tree-generator-hardening.md`
  summary: The packaged and test-helper postfix `++` regex remains a weaker second gate than the Roslyn walk.
  evidence: PackagedAnalyzerConsumerTests and RuntimeSequenceArgumentPattern still require identifier-then-++ after `(`, so comment-trivia, prefix, and decrement leftovers miss that net; AssignLiteralsOrFail already fails those shapes and this copy predates the change.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-render-tree-generator-hardening.md`
  summary: Non-increment runtime sequence arguments still pass the fail-closed inspection.
  evidence: FindRuntimeSequenceArgument only flags ++/-- in argument 0, so seq, n + 1, or a method call leave ShouldUseLiteralRenderTreeSequences green; emitters use seq++ and AssignLiterals already refuses other references.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-33237411829-33237411614-fix-cicd.md`
  summary: No guard caps tracked path length, so the next content-addressed evidence tree can re-break the Windows accessibility checkout.
  evidence: The longest tracked path is 212 chars (`_bmad-output/implementation-artifacts/evidence/frontcomposer-story-11-24/<40-hex>/acceptances/<64-hex>/eventstore-owner.json`), which with the `D:\a\<repo>\<repo>\` runner prefix lands ~3 chars over MAX_PATH. `core.longpaths` on the checkout treats the symptom; the `Initialize build submodules` step still sets `GIT_CONFIG_COUNT: 1` for `core.symlinks` only and deliberately skips EventStore for the same reason. A path-length assertion would fail fast in any lane instead of only on `windows-latest`.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: A catalog selector bump and its regenerated governed audit were committed separately, and the superproject pinned the intermediate commit whose audit fails its own validator.
  evidence: Commit 45967719 moved the references/Hexalith.Builds gitlink to 569a6e95, which changes only Props/Directory.Packages.props; at that tree the catalog canonically hashes to 1a153573 while the committed audit still records catalogSha256 3659212b and 13 EventStore rows at 3.98.0, which validate-package-version-audit.ps1:1267,1432 rejects. Main carried that state for 13 commits until 61c05256 advanced the gitlink to the audit commit 9aca670a. Already remediated on HEAD (validator passes, 286 packages, exit 0); deferred as a recurrence risk because nothing prevents the same two-commit split from being pinned again.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: FrontComposer never runs the Builds catalog or audit validators, so a Builds pin that its own owner's gates reject lands green here.
  evidence: grep -rn "validate-package-version-audit|validate-central-package-versions" over .github/workflows/ and eng/ returns nothing, while Builds' own ci.yml runs both. This is exactly what allowed the inconsistent pin above to land. Fix adds a governance-lane step, which this spec's frozen Boundaries place under Ask First.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: No CI lane restores or builds anything in package mode, so an unresolvable or yanked EventStore selector ships with every gate green.
  evidence: Hexalith.FrontComposer.slnx:36-38 sets the AppHost Build Solution="Release|*" Project="false", and the AppHost holds the repository's only Hexalith.EventStore.* PackageReference. All CI builds Release, and the one Debug lane (eng/run-epic9-live-proof.sh) resolves the EventStore source project instead. Setting the selector to a nonexistent version would leave every lane green. This is the NU1102 class the repo has already been bitten by.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: The "13 rows on one selector" invariant that the EventStore bumps depend on is only partly gated.
  evidence: test-authoritative-package-catalog.ps1:71-72,91-92 binds only Hexalith.EventStore.Contracts and .Gateway to HexalithEventStoreVersion; the other eleven rows, including the Hexalith.EventStore.Aspire that FrontComposer actually consumes, are unbound. In eng/dependency-graph-policy.json the selector appears only under selected_catalog_required_property_names, which asserts shape and never value, and no EventStore package id appears in the policy's package lists.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: Package-mode acceptance evaluates only the AppHost's single direct EventStore edge and never the transitive closure the selector also pins.
  evidence: Directory.Packages.props:4 enables CentralPackageTransitivePinningEnabled, and src/Hexalith.FrontComposer.UI resolves Hexalith.EventStore.Client, .Contracts and .SignalR with no direct reference of its own, arriving via the Tenants and Parties packages. The spec's acceptance criteria evaluate only the AppHost, so the project whose EventStore closure is actually up-levelled is never restored.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: The Builds audit binds evidence to a whole-catalog hash, so any one-line selector edit restamps all 140 families and appends a full history snapshot for all 285 packages.
  evidence: Get-CatalogSha256 in audit-central-package-versions.ps1 hashes the entire catalog after BOM/CRLF canonicalization, so a single selector change marks every family "tracked catalog declaration bytes changed" — 702 KB of churn for one line here, and roughly 65 percent of the appended historicalContext entries are byte-identical to an earlier entry for the same package. Binding per-family declaration bytes would confine the churn to the family that moved. Pre-existing generator design, in the Builds submodule.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: Tools/package-version-audit.json has no line-ending policy though the catalog it audits does.
  evidence: references/Hexalith.Builds/.gitattributes declares Props/Directory.Packages.props text eol=crlf and test/fixtures/**/*.json text eol=lf but nothing for the audit artifact, while the generator writes [Environment]::NewLine. A Windows regeneration would rewrite every line of a multi-megabyte hash-governed file. Pre-existing.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: Family consumer evidence is the SHA-256 of the empty string for 130 of 140 families, yet the record asserts that direct-consumer discovery was performed.
  evidence: hexalith-eventstore carries representativeConsumers: [] and consumerEvidenceSha256 e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855 while stating "Current NuGet metadata and owned direct-consumer discovery are recorded". Discovery is git-ls-files scoped to the Builds repository, so no EventStore consumer can ever appear. consumerEvidence.repositoryRevision also restamps on every regeneration even when the evidence bytes are unchanged, so it cannot signal staleness. Pre-existing.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-eventstore-package-to-3-99-0.md`
  summary: Builds commit 9aca670a, which carries the governed audit refresh, has a commit message that violates the repository's Conventional Commits policy.
  evidence: The message is "Implement code changes to enhance functionality and improve performance" — no type and no scope, rejected by the pinned commitlint config — and it is substantively wrong, since the commit changes only generated audit evidence. It was authored externally; correcting it would require rewriting shared submodule history.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Gate 2c writes SHA-bound Pact/AppHost receipts into tracked `_bmad-output` evidence files.
  evidence: quality.yml and eng/pact_provider_apphost_smoke.py write `_bmad-output/implementation-artifacts/evidence/pact-provider-reconciliation/**`, which is already git-tracked. Later pact work, not this SDK bump.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: DropPublished FrontComposer targets match a `.nuget/packages/hexalith.frontcomposer` path substring instead of package identity.
  evidence: DropPublishedFrontComposerAssemblies.targets:17-30 uses Contains on the identity path; restores whose global-packages root is not that substring keep published assemblies on the compile/runtime/static-web lists.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: AttributeParser treats only rank-1 non-SZ arrays as unsafe for static assignment.
  evidence: ContainsNonSzArray in AttributeParser.cs:611-613 does not flag T[,] / T[,,], so generated TrySetPropertyValue can still call Convert.ChangeType on multidimensional arrays.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: EventStore query envelopes allow a missing success flag while throwing on a bad totalCount.
  evidence: EnsureSuccessfulEnvelope returns when success is absent; ReadTotalCountValue throws on non-integer or negative totalCount. Callers can accept an incomplete envelope and then fail closed only on paging.

<!-- Originally after DW-1997 -->

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: SourceTypeNameFormatter falls back to global:: when the assembly is unreferenced or has no aliases.
  evidence: GetRootQualifier in SourceTypeNameFormatter.cs:179-180 returns global:: in those cases, so generated names can bind the wrong assembly.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Pointer and function-pointer types nested in generic arguments are not treated as unsafe for static assignment.
  evidence: ContainsPointerSyntax walks arrays only and does not recurse INamedTypeSymbol.TypeArguments, so List<int*> can still be marked SupportsStaticAssignment.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Obsolete Error=true supplied as a named argument does not disable static assignment.
  evidence: HasErrorObsoleteAttribute only reads ConstructorArguments[1], so [Obsolete(Error = true)] named-argument form still emits assignment source.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Command-target resolution can report target-failed instead of cancellation when Target is null.
  evidence: ResolveCommandTargetAsync throws if canceled only after a non-null Target; a canceled submit that resolved to null returns a failure snapshot.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Command-target timeout disposes the deadline CTS while the provider worker is still running.
  evidence: The using-bound deadline in CommandFormEmitter.cs is disposed on TimeoutException; the Task.Run worker still captures deadlineToken and can throw ObjectDisposedException.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Empty EventStore query criteria serialize payload:null instead of omitting the payload member.
  evidence: SerializeQueryPayload returns null and FcJson.PlainWeb is JsonSerializerOptions.Web without WhenWritingNull, so the wire body includes payload:null.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Projection fallback polling can drop a process-fatal loop exception after dispose times out.
  evidence: ProjectionFallbackPollingDriver.cs:158-186 sets loopCompleted false on WaitAsync timeout and ContinueWith only disposes the CTS, so a later fatal loop exception is not rethrown.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: Unverified TLS in AppHost smoke json_request may apply to non-loopback URLs.
  evidence: json_request always uses ssl._create_unverified_context. Settle by checking whether aspire describe can pass a non-loopback URL into that helper; if it cannot, the claim is false.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: AppHost smoke HTTPError responses skip the success-path 1MiB size guard.
  evidence: eng/pact_provider_apphost_smoke.py:111-117 reads error bodies without the success-path len>1MiB raise, so an oversized error response can still be parsed.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-bump-dotnet-sdk-packages-and-submodules.md`
  summary: AppHost smoke topology parse may accept the first JSON object in describe stdout.
  evidence: _json_from_output returns the first successful raw_decode. Settle by feeding stdout that contains an earlier JSON fragment before the describe document.

<!-- Originally after DW-1999 -->

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Provider-mode command forms still dispatch when command-target resolution fails with provider-missing.
  evidence: CommandFormEmitter FailCommandTargetResolution returns null and Submit still calls DispatchWithLifecycleObservationsAsync with that null snapshot.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Shell skip links preventDefault and focus only via JS, while accessibility tests never click them or assert the JS interop.
  evidence: FrontComposerShell.razor uses @onclick:preventDefault; FocusElementAsync/FocusNavigationAsync no-op when the keyboard module is null; Story13AccessibilityPrimitivesTests only suffix-matches href.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: AuthorizingCommandServiceDecorator allocates a lifecycle adapter per dispatch and can ignore configured FcShellOptions on that path.
  evidence: When inner is ICommandServiceWithLifecycle only, the decorator news LegacyLifecycleObservationCommandServiceAdapter with Options.Create(new FcShellOptions()) if shellOptions is null.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: EventStore query envelopes without a success property are treated as success.
  evidence: EventStoreQueryClient.EnsureSuccessfulEnvelope returns when TryGetProperty("success") fails instead of failing closed.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: BMAD skill trees are copied across .agent, .agents, and .claude with no single generated source of truth.
  evidence: The baseline-to-HEAD diff adds thousands of duplicated skill files; fixing it means editing agent-context trees, not this story's catalog/CI work.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Descending-only EventStore sorts without SortColumn omit the query payload.
  evidence: HasMeaningfulQueryPayload checks SortColumn but not SortDescending, so SortDescending=true alone drops the payload.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Unverified medium: Quality may fail when the quarantined lane matches zero tests and writes no TRX.
  evidence: summarize_quarantine returns 1 when missing TRX. Settle by running the Gate 3d filter with zero matches and checking whether MTP writes a TRX file.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: AppHost smoke capture can start while a prior host is still present after aspire stop times out.
  evidence: _wait_until_host_absent_or_ports_closed returns after the deadline without failing, then _capture proceeds to aspire start.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Projection groups subscribed while the hub is Connecting may never join.
  evidence: SubscribeAsync returns on Connecting after retaining a pending group; Connected does not rejoin, only Reconnected does.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Unverified medium: MTP TRX Counters.total that includes tests without UnitTestResult nodes would be rejected as malformed.
  evidence: parse_trx raises when recorded_total != len(UnitTestResult). Settle with a real MTP TRX whose Counters.total exceeds UnitTestResult count.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Dependency-graph remote acquisition does not retry HTTP 429.
  evidence: _TRANSIENT_NETWORK_MARKERS includes "the requested url returned error: 5" but not 429, and "error: 429" does not contain "error: 5".

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: Epic 9 live Quality lane fails if rollForward selects a 10.0.4xx SDK newer than 10.0.400.
  evidence: global.json rollForward is latestPatch while quality.yml requires test "$(dotnet --version)" = "10.0.400".

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: pack-release-packages.py does not fail when a required .snupkg is missing after a successful pack.
  evidence: After glob-deleting prior snupkgs and running pack commands, main() returns 0 with no existence check.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-align-latest-hexalith-modules-and-simplify-ci.md`
  summary: The cryptographic ULID test no longer observes NewUlid().
  evidence: UlidFactoryTests.NewUlid_EntropyIsCryptographic_NotPredictableFromPriorOutputs only asserts EntropySource is CSUlidRng; NewUlid() can stop using that source and still pass.
  status: resolved (duplicate of DW-2002, 2026-12-04)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: No test ever executes the release packer live; every case appends --plan and returns before any pack runs.
  evidence: tests/eng/test_pack_release_packages.py:40 appends --plan to every invocation and main() returns at the plan branch before mkdir, the unlink globs, and subprocess.run. This is the hole that let the missing package-validation baseline reach CI.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: Emptying the suppression ledger made the C# row-level policy assertions unreachable.
  evidence: DiagnosticRegistryTests asserts suppressions.ShouldBeEmpty before the foreach, so the diagnostic-id allowlist, rationale bounds, target/expiry ordering and uniqueness checks never execute; the XML loops are dead for the same reason. Drive them from a fixture ledger.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: Python release-policy fixtures hardcode version literals instead of deriving them from the ledger.
  evidence: The retired suite computed the candidate via current_release_version(payload); tests/eng/test_pack_release_packages.py pins VERSION and v4.2/v4.3 literals, so the v4.3 bump required a manual fixture sweep.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: eng/verify-candidate-packages.cs checks nuspec identity and assembly versions but never the nuspec dependencies or the .snupkg contents.
  evidence: A candidate whose Shell package still declared a previous-version dependency on Contracts would pass verification, and symbol packages are never opened; both are cheap additions to the existing ZipArchive pass.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: VerifyAssembly's informational-version StartsWith arms are never exercised by any test.
  evidence: The CandidatePackageVersionVerifierTests fixture builds outside a git repo, so the informational version equals the candidate exactly and only the string.Equals arm runs; the 4.x+<sha> shape a real ContinuousIntegrationBuild release produces is untested.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: Quality Gate 2b silently became SDK-dependent while still named a pure suppression-lifecycle test step.
  evidence: Adding tests/eng/test_release_prepublish.py pulls CandidatePackageVersionVerifierTests, which runs a real dotnet build and dotnet run --file with no skip guard when the SDK is unavailable.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: The compatibility-gate commit also advanced the Hexalith.Builds and Hexalith.Tenants gitlinks, which its own Never list excluded.
  evidence: 2dcc43fe moves references/Hexalith.Builds 4eb33928->2f46aaee and references/Hexalith.Tenants d3527c84->09c746b3, named in no task; consistent with the known workspace auto-commit behavior rather than deliberate scope creep.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-fix-current-release-compatibility-gates.md`
  summary: Unverified medium: release policy never rejects a candidate at or below the last published version.
  evidence: validate_release_policy compares only the major.minor line against currentRelease, never the full triple against PUBLISHED_BASELINE_VERSION. Settle by tracing whether cmd_prepare can be driven with a non-advancing version past the semantic-release contract and evidence gates.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-make-release-compatibility-gates-enforcing.md`
  summary: Bump HexalithEventStoreVersion from 3.102.0 to 3.103.0 in the shared Hexalith.Builds package catalog.
  evidence: User asked for EventStore 3.103.0 during planning of the compatibility-gate spec; it is an independently shippable dependency bump excluded by that spec's Never list, and the file it touches (references/Hexalith.Builds/Props/Directory.Packages.props:8) is owned by the Hexalith.Builds repository. 3.103.0 is published on nuget.org and the references/Hexalith.EventStore gitlink is already at tag v3.103.0, so only the package pin lags; a restore is needed after the bump because 3.103.0 is not in the local NuGet cache.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-make-release-compatibility-gates-enforcing.md`
  summary: Commit 7e0e6cc6 also advanced the Hexalith.EventStore and Hexalith.Memories gitlinks, which this spec's Never list excluded.
  evidence: The workspace auto-commit actor staged and committed the whole tree mid-session, sweeping references/Hexalith.EventStore 059f6a89->d45206f7 and references/Hexalith.Memories 7e9c2c38->e5168bd6 into the compatibility-gate commit; an unstage of both raced the commit and lost. Same pattern already recorded for 2dcc43fe. Not reverted because a concurrent session appears to own those moves; confirm ownership before correcting.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-make-release-compatibility-gates-enforcing.md`
  summary: Synthetic-CI packs rebuild shared bin/Release with no output isolation, unlike the Gate 4 rule introduced alongside them.
  evidence: 9f09416c (concurrent session) dropped --no-build and injected -p:Version=4.3.0-ci in scripts/pack-release-packages.py::pack_commands for 0.0.0-ci* versions, so shared domain-ci restamps src/*/bin/Release/net10.0/*.dll between the solution build and the Tier-1/Tier-2 `dotnet test --no-build` steps - the known Gate 3a missing-assembly flake shape. Gate 4 in quality.yml solves the identical problem with an isolated -p:BaseOutputPath and pins it in CiGovernanceTests; the packer adopts neither half. Fix: add -p:BaseOutputPath to the synthetic branch and assert it in test_synthetic_ci_positional_contract_skips_only_release_line_matching. Not fixed here because the file is owned by a concurrent session.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-make-release-compatibility-gates-enforcing.md`
  summary: The package-validation baseline is still anchored only to an in-repo constant and a hand-edited ledger, never to what is actually published.
  evidence: release_properties hardcodes PUBLISHED_BASELINE_VERSION into the pack property and _validate_baseline then requires the checked-in XML to equal that same constant; the release-line rule derives from the candidate version or the ledger's hand-edited currentRelease. The gate now catches drift between checked-in sites and the ledger (a real gain over a constant compared with itself), but cannot catch a ledger that is wrong about reality. Closing it needs a published-version source CI can read without calling a live package feed, which docs/diagnostics/README.md forbids.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Add mutation-resistant coverage for dependency generated-output classification.
  evidence: The preserved Story 11.25 tests do not distinguish a real project output root from a nested source path merely named `bin`; replacing the narrow classifier with broad any-segment filtering leaves the cited tests green. Add a dependency fixture with a tracked project, reject `src/Library/wwwroot/bin/config.json`, and retain explicit allowance only for the real project `bin`/`obj` outputs.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Do not trust every untracked file under a project output root.
  evidence: Story 11.25 excludes every untracked file beneath a project-adjacent `bin`/`obj` root before the clean/build/no-build lane. Arbitrary stale assemblies, plug-ins, props, or explicitly consumed inputs can therefore escape the sealed pre-run manifest; classify only proven regenerated outputs or validate the rebuilt output inventory.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Reject symlinked dependency output roots before generated-output filtering.
  evidence: The Story 11.25 dependency scan filters ignored project `bin`/`obj` entries before checking untracked symlinks. A symlinked output root can therefore redirect the later clean/build outputs outside the checkout without appearing in manifest issues; enumerate and reject output-root symlinks before exclusions and verify again after restore/build.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Bind AppHost smoke validation to one supplied-manifest byte snapshot.
  evidence: The Story 11.25 smoke reads the supplied manifest bytes and independently rereads the path for validation. A replace-between-reads race can validate different bytes and restore the first bytes before the final equality check; parse and validate the single bounded byte snapshot or bind every read to one opened handle.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Keep EventStore readiness distinct from liveness in AppHost evidence.
  evidence: The Story 11.25 readiness loop falls back from `/health` to `/alive` and records `health.readiness.succeeded` without preserving which endpoint passed. Later authenticated operations still protect the final result, but the readiness observation itself can be false; require the readiness endpoint or record the two facts separately.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Prove anonymous rejection separately from invalid-bearer rejection.
  evidence: All four Story 11.25 authorization controls send only a malformed bearer. An anonymous surface can reject malformed authorization syntax while still accepting a request with no credentials; add independent anonymous negative probes for command submit, command status, query execution, and projection SignalR.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Make the documented live reconciliation lane fail fast.
  evidence: The documented Story 11.25 Bash sequence has no fail-fast guard or short-circuiting, so failed manifest creation can be followed by report deletion and subsequent lane commands. Add explicit shell failure handling and bounded temporary-file cleanup before presenting the block as an exact run order.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Refresh the Pact-contract documentation review date.
  evidence: The page retains `reviewed: 2026-09-12` although its current-lane behavior and captured outcome were rewritten on 2026-09-14. Refresh the metadata when the separately owned Story 11.25 documentation is next amended.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Close Story 8.3 payload-protection scope and verification contradictions.
  evidence: The moved EventStore story requires sections 5-8 and 14-15 exactly while forbidding public registration and later public/admin/export/provider surfaces; it also assigns V046-V048 conditional reservation behavior while excluding durable/provider wiring. Its assigned vectors total 51 although the prescribed minimum count is 48. Re-scope the normative sections/vectors and add an exact vector-completeness gate before implementation.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Make the Story 8.2 reviewed patch reproducible outside one host.
  evidence: The moved EventStore approval treats a scoped patch digest as authoritative but locates the only named bytes at an absolute `/tmp/...` path. The file exists on this host but the approval packet does not give another checkout a repository-portable command and exact path scope from which to reproduce it.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Define parser semantics for corrected Memories memlog questions.
  evidence: The moved Memories memlog retains a malformed open question immediately followed by an explicit correction and replacement. No parser contract was found proving the correction marker suppresses the malformed predecessor; either define that contract or make the superseded state machine-readable without erasing append-only history.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Strengthen AD-16 erasure proof beyond one sample per target.
  evidence: AD-16 claims complete physical erasure but requires only one sampled pre-deletion record per target to be absent afterwards. That demonstrates the sampled record, not that all other records or copies were purged; define an exhaustive, count-bound, range-bound, or otherwise complete proof for each backend and copy class.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Prevent already-admitted writes after credential-revocation fencing.
  evidence: AD-16 allows confirmed credential revocation instead of a target-local generation comparison, but rejection of new authentication does not by itself cancel a write already admitted on an established session. Define a provider-specific barrier proving all superseded sessions and in-flight writes are drained or fenced before purge.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Atomically bind Memories erasure completion evidence and tombstone.
  evidence: AD-16 describes completion evidence and the irreversible tombstone as distinct appends linked by reference and guarded by a prior CAS, but it does not require one atomic write. A crash between the appends can leave the register and completion evidence inconsistent; define a single-stream atomic event shape or an explicit recoverable commit protocol.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-actions-34817507610-fix-cicd-release.md`
  summary: Eliminate the regenerated-assets symlink check/read race.
  evidence: Story 11.25 checks `project.assets.json` for symlink components and later reads it by path in a separate operation. A local replace-between-check-and-read race can redirect source-graph traversal; open the validated file safely and bind parsing to that handle or revalidate identity around the read.

<!-- Originally after DW-1957 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: The governance test now asserts Gate 2c's active lane must fail, and that assertion must be inverted when the genuine v4/v3 recapture lands.
  evidence: CiGovernanceTests.cs:4041 pins `ExitCode.ShouldNotBe(0)` plus three exact error strings. It is correct today under the human-ratified loop-9 decision 1, but the prescribed remedy (a real `run-evidence.v4`/`apphost-smoke.v3` recapture) will make it fail. Recorded so it is not mistaken for a regression.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: `_nuget_package_content_sha512` reimplements NuGet signed-package hashing with only a synthetic test fixture.
  evidence: ~130 lines re-derive the EOCD, strip `.signature.p7s` and rehash; the committed fixture is a synthetic `zipfile` archive. The implementation agent reports a 200/200 match against real signed packages, and every unhandled shape returns `None` and fails closed. Settled by committing a real-package fixture or a CI cross-check against `project.assets.json` `sha512`.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: `-p:NuGetAudit=false` was added to the provider clean/restore/build with no rationale comment.
  evidence: The AppHost twin documents the same pin as intentional and Story 11.19b owns the value; the provider side has no comment. Settled by either adding the rationale or removing the flag once 11.19b lands.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: Package versions moved inside this story's reviewed range, against its frozen Never list.
  evidence: Commit 2cd0496a changed `eng/dependency-graph-policy.json` and `tests/Hexalith.FrontComposer.Testing.Tests/PackageBoundaryTests.cs` (Localization/Immutable 10.0.11->10.0.12, TimeProvider.Testing 10.9.0->10.10.0, Verify 32.0.0->32.0.1, Test.Sdk 18.9.0->18.10.0, xunit v3 4.0.0->4.0.1). Same class as the ratified gitlink drift, which DW-1955 records only for the six gitlinks.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: An unparsable or unavailable `aspire ps` during the cold-stop wait loops to the deadline instead of failing fast.
  evidence: Outcome is a deterministic `apphost.cold-stop.not-confirmed` failure, so it is fail-closed, but it burns the whole phase budget. Settled by forcing an unparsable `aspire ps` in a capture run and observing the elapsed time.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: The AppHost smoke calls runtime-snapshot helpers outside `_snapshot_cache_scope`, re-hashing seven checkouts several times.
  evidence: Performance only; the capture currently completes in 125-187 s against a 45-minute budget. Settled by measuring the capture after the dependency set grows, or by wrapping `_capture` in the scope.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: The package-root cleanup step is `always()`-guarded and can fail the job after every gate has passed.
  evidence: quality.yml:279-291 runs `find -delete`/`rmdir` over the fresh NuGet root; a read-only or locked cache entry would red an otherwise green run. Not observed. Settled by a run whose package root contains a read-only file.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: The live receipt writer does not bind the assets-graph paths that the next gate requires to be exact.
  evidence: eng/eventstore_runtime_evidence.py:3696-3699 writes without the assertion `_validate_live_provider` applies at :4048-4060, so a receipt can be written successfully and then rejected. Strictly fail-closed — no path admits wrong evidence — but the two halves should agree.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-25-current-eventstore-release-identity-and-evidence.md`
  summary: `signalr_negotiate_status` is a public method that no capture or validator calls.
  evidence: eng/pact_provider_apphost_smoke.py:1531-1545. Dead surface implying a negotiate-stage negative control that is not executed; the executed control is the WebSocket-upgrade one. Settled by removing it or wiring it to the control the handoff document describes.

<!-- Originally after DW-1970 -->

## Deferred from: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18)

Reconfirmed existing open items without new ids: DW-1960 (projection heading focus), DW-1964 (Linux visual baselines unused in CI), DW-1965 (Gate 2b `ReferencePath`), DW-1968 (`test:route-contract` still operator-invoked).

<!-- Originally after DW-1974 -->

## Deferred from: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18, chunk 1 product runtime)

Reconfirmed existing open items without new ids: DW-1964 (Windows visual lane does not pin the banner retag), DW-1971 (no generated-command visual snapshot).

<!-- Originally after DW-1981 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
  summary: Add a canonical File List to Story 11.27.
  evidence: The focused `validate-story-artifacts.py` invocation fails because the spec has no File List and therefore cannot reconcile the six changed story paths; the review workflow defers fixes whose target is the spec under review.
- source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
  summary: Correct the product-runtime review tally and resolved-patch summary.
  evidence: The recorded `1 decision-needed + 3 patch + 3 defer + 9 rejected` totals 16 rather than 15, and the summary still says three patches remain after all three entries were checked; the review workflow defers fixes whose target is the spec under review.
- source_spec: `_bmad-output/implementation-artifacts/spec-11-27-generated-command-route-acceptance-locator.md`
  summary: Separate the appended product-runtime review headings from preceding Markdown content.
  evidence: The spec's product-runtime review heading and the deferred-work product-runtime heading immediately follow list or record content without blank lines; the spec half of the formatting correction is deferred because the review workflow excludes fixes to the spec under review.

## Deferred from: code review of spec-11-27-generated-command-route-acceptance-locator.md (2026-09-18, groups 1-2)

Reconfirmed existing open items without new ids: DW-1980 (generated `FcPageHeader` does not name `#fc-main-content`), DW-1981 (field `DisplayName` still uses `IsNullOrEmpty`), DW-1964 (Linux visual baselines unused in CI), DW-1959/DW-1968 (`test:route-contract` remains operator-invoked), DW-1962 (fourteen page-wide `Counter` locators).

<!-- Originally after DW-1982 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-repair-builds-governance-prerequisites-blocking-11-29.md`
  summary: Make `dependency_graph.py graph --commit` load its default policy from the selected commit instead of the worktree.
  evidence: The graph command still resolves the default policy from `eng/dependency-graph-policy.json` in the worktree, so identical commit input can yield different envelopes across checkouts; this behavior predates the current validation repair and is not exercised by its acceptance facts.

## Deferred from: code review of spec-11-29-fallback-refresh-and-view-registration-correctness.md (2026-09-20)

- In-flight replay is not bounded to depth 1 (`ProjectionFallbackRefreshScheduler.cs:259`). Pre-existing P1/P24 retry orchestration: `_inFlight` is cleared before the recursive replay, so a nudge during replay can recurse again. Already carried in this story's prior triage as EC-02/RBH-02.
- `HasReducerPage` can go stale before dispatch (`ProjectionFallbackRefreshScheduler.cs:320`). Unverified: would be medium if a concurrent eviction between the unsynchronized sample and `TryDispatch*` were shown. Settled by a fixture that evicts `(ViewKey, Skip)` after `HasReducerPage` returns and before dispatch, or by re-reading presence under `DispatchGate`.
- Fallback success completes in-flight grid TCS (`ProjectionFallbackRefreshScheduler.cs:594`). Pre-existing: `LoadPageSucceededAction` is dispatched with null `Completion`, so the reducer `TrySetResult`s any pending TCS for that key. Changing that requires the LoadedPage reducer contract, which this story must not alter.

## Deferred from: code review of spec-11-29-fallback-refresh-and-view-registration-correctness.md (2026-09-20, round 2)

<!-- Originally after DW-1983 -->

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Bind every pending and observed lifecycle transition message ID to its owning lifecycle entry.
  evidence: The pre-existing lifecycle store accepts any canonical transition message ID, so a buggy lifecycle producer can associate another command's handle with the current history; equality against `LifecycleEntry.MessageId` would settle both callback and observed-transition paths.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Enforce a one-to-one correlation/message identity mapping in the MCP lifecycle store.
  evidence: The pre-existing two-dictionary store returns entries solely by correlation ID and does not reject cross-map collisions, allowing a reused or ambiguous handle to describe the wrong stored command; entry creation must verify both identifiers and descriptor ownership atomically.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Observe cancellation before MCP lifecycle tracking mutates storage or emits transitions.
  evidence: The pre-existing `TrackAcknowledged` flow creates an entry, subscribes, and emits initial transitions before checking the token, and never checks it when pending transitions are empty; a pre-canceled focused regression would settle the required ordering.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Bound lifecycle callback accumulation before materializing transition arrays.
  evidence: The pre-existing invoker uses an unbounded callback queue and materializes its full contents before history limits apply, so a misbehaving dispatcher can create unbounded memory pressure; an ingress cap and overflow policy are required.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Bound diagnostic evidence memory while serialization is still in progress.
  evidence: The pre-existing formatter constructs a complete `JsonNode` and JSON string before truncating output, so large payloads can exhaust memory despite the output character cap; a streaming, depth, or input-size policy is needed.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Define and validate invalid FrontComposer test evidence option values.
  evidence: Empty tenant/user identifiers and negative payload limits can throw after serialization and replace configured outcomes; this predates Story 11.30, and a policy must decide whether host setup rejects, defaults, or clamps invalid public options.

## Deferred from: code review of spec-11-30-testing-and-mcp-boundary-hardening.md (2026-09-21)

Reconfirmed existing open items without new ids: bind transition message IDs to the owning entry, enforce one-to-one correlation/message mapping, observe cancellation before `TrackAcknowledged` mutates, bound diagnostic evidence memory during serialization, and validate invalid FrontComposer test evidence options (already appended under the prior 11.30 review).

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: RESOLVED 2026-09-21 — AggregateException wrapping cancellation or fatal serializer errors preserves propagation.
  evidence: `RedactedEvidenceFormatter.MustPropagate` recursively inspects flattened aggregate inner exceptions; `RedactedEvidenceFormatter_FatalSerializationFailure_Propagates` covers all four fatal types directly and through an aggregate, and `RedactedEvidenceFormatter_OperationCanceledSerializationFailure_Propagates` covers direct and aggregate-wrapped cancellation.
  status: done 2026-09-21

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Separate release evaluator-policy authorization from workflow activation before the release change is pushed.
  evidence: Concurrent commit `81bae1a6a92314e8390db698a7fdbbea716199f8` contains both the new dependency-graph policy row and the workflow activation even though the release spec requires a policy-only push first; this release-governance work is outside Story 11.30.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Reconcile the EventStore and Tenants gitlink advances embedded in the Story 11.30 status-only commit.
  evidence: Commit `b2a007f8d5e1f307f3a5b0a5ec286d73420b127b` changes both gitlinks without Story 11.30 ownership or dependency-governance evidence; the Release build passes, but the commit-scope and compatibility provenance remain unresolved.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Preserve process-fatal exceptions thrown by the MCP ULID factory.
  evidence: `NewCanonicalUlid` catches every non-cancellation exception and converts it to `UnsupportedSchema`, including process-fatal exceptions; this behavior existed at the Story 11.30 baseline and needs a separately owned exception-policy change.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Make TryRecordObservedTransition report whether the transition was actually recorded.
  evidence: The internal wrapper returns `true` after `LifecycleEntry.Observe`, even when terminal-state guards discard the transition; the mismatch predates Story 11.30 and currently has no production caller.

## Deferred from: code review of spec-11-30-testing-and-mcp-boundary-hardening.md (2026-09-21, round 3)

Reconfirmed existing open items without new ids: bind transition message IDs to the owning entry, enforce one-to-one correlation/message mapping, observe cancellation before `TrackAcknowledged` mutates, bound diagnostic evidence memory during serialization, validate invalid FrontComposer test evidence options, separate release-policy authorization from workflow activation, and reconcile the EventStore/Tenants gitlink advances in the status-only commit.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Keep the 4.5.1 release spec in-progress until publication verification is actually complete.
  evidence: Concurrent commit `6529d77e0b0388c72e789e3b42ad5362278b1034` claims to complete the 4.5.1 release process, but `_bmad-output/implementation-artifacts/spec-actions-35569823840-fix-cicd-release.md` remains `in-progress` with publication verification unchecked; this is release work outside Story 11.30.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Redact configured tenant and user identifiers structurally before JSON escaping.
  evidence: `RedactedEvidenceFormatter` replaces configured identifiers only after JSON encoding, so identifiers containing quotes, backslashes, or control characters can survive in escaped form; this behavior predates Story 11.30 and requires a structural configured-value redaction policy.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Enforce the selected publication-authority posture at the shared NuGet push boundary.
  evidence: The FrontComposer release caller exports the authority posture through the pinned reusable workflow, but `eng/release_prepublish.py` never consumes it before `dotnet nuget push`; shared Hexalith.Builds enforcement plus an integration regression must prove required authority fails closed while the explicit opt-out proceeds.

## Deferred from: code review of spec-11-30-testing-and-mcp-boundary-hardening.md (2026-09-21, round 4)

Reconfirmed existing open items without new ids: bind transition message IDs to the owning entry, enforce one-to-one correlation/message mapping, observe cancellation before `TrackAcknowledged` mutates, validate invalid FrontComposer test evidence options, redact configured identifiers before JSON escaping, preserve process-fatal MCP ULID-factory exceptions, separate release-policy authorization from workflow activation, reconcile the EventStore/Tenants gitlink advances in the status-only commit, keep the 4.5.1 release spec in-progress until publication verification is complete, and enforce the selected publication-authority posture at the shared NuGet push boundary.

## Deferred from: code review of spec-11-30-testing-and-mcp-boundary-hardening.md (2026-09-21, round 5)

Reconfirmed existing open items without new ids: bind transition message IDs to the owning entry, enforce one-to-one correlation/message mapping, observe cancellation before `TrackAcknowledged` mutates, make TryRecordObservedTransition report whether the transition was actually recorded, validate invalid FrontComposer test evidence options, redact configured identifiers before JSON escaping, separate release-policy authorization from workflow activation, reconcile the EventStore/Tenants gitlink advances in the status-only commit, keep the 4.5.1 release spec in-progress until publication verification is complete, and enforce the selected publication-authority posture at the shared NuGet push boundary.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Bind every pending and observed lifecycle transition message ID to its owning lifecycle entry.
  evidence: carried: `TrackAcknowledged` and `LifecycleEntry.Observe` still accept any canonical transition message ID; equality against `LifecycleEntry.MessageId` would settle both callback and observed-transition paths.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Enforce a one-to-one correlation/message identity mapping in the MCP lifecycle store.
  evidence: carried: `GetOrCreateEntry` still returns an existing entry solely by correlation ID and does not reject cross-map collisions, allowing a reused or ambiguous handle to describe the wrong stored command.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Observe cancellation before MCP lifecycle tracking mutates storage or emits transitions.
  evidence: carried: With no pending transitions, `TrackAcknowledged` still creates an entry, subscribes, and emits Submitting/Acknowledged before observing the token.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Make TryRecordObservedTransition report whether the transition was actually recorded.
  evidence: carried: The internal wrapper still returns `true` after `LifecycleEntry.Observe`, even when terminal-state guards discard the transition; no production caller exists.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Define and validate invalid FrontComposer test evidence option values.
  evidence: carried: Empty tenant/user identifiers and negative payload limits can throw after serialization and replace configured outcomes; a policy must decide whether host setup rejects, defaults, or clamps invalid public options.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Redact configured tenant and user identifiers structurally before JSON escaping.
  evidence: carried: `RedactConfiguredValues` still runs after JSON encoding, so identifiers containing quotes, backslashes, or control characters can survive as escaped text.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Reconcile concurrent 4.5.1 release-policy, workflow, spec-status, and EventStore/Tenants gitlink work outside Story 11.30.
  evidence: carried: The baseline-to-HEAD range still contains `require-publication-authority: false`, the delayed-activation policy row, gitlink moves, and `spec-actions-35569823840-fix-cicd-release.md` remaining `in-progress` after commit `6529d77e`.

- source_spec: `_bmad-output/implementation-artifacts/spec-11-30-testing-and-mcp-boundary-hardening.md`
  summary: Enforce the selected publication-authority posture at the shared NuGet push boundary.
  evidence: carried: VG4-1 — the caller exports `require-publication-authority` through the pinned reusable workflow, but `eng/release_prepublish.py` never consumes `HEXALITH_RELEASE_REQUIRE_AUTHORITY` before `dotnet nuget push`.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Run the live two-tenant EventStore adapter proof in a blocking CI lane backed by a maintained two-tenant fixture.
  evidence: The test intentionally skips without seven environment values, the blocking quality lane excludes its Performance trait, and the Performance lane is advisory; a later adapter regression would not fail normal CI.

## Deferred from: code review of spec-12-1-i-adopter-proof-kit.md (2026-09-24, round 2)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Add an XML summary for `FcScopeBlocked` (or baseline it) so docs validation passes.
  evidence: `pwsh eng/validate-docs.ps1` on 2026-09-24 fails with 1 issue: API reference item `Hexalith.FrontComposer.Shell.Components.Rendering.FcScopeBlocked` is missing a summary and is not in `docs/validation/api-summary-baseline.txt`; the component was introduced by `fc680685` (Story 13.1).

- source_spec: `_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Document that Quickstart hosts must supply a tenant and user through `IUserContextAccessor` or the authentication bridge, or every page shows the scope-blocked state.
  evidence: Since `fc680685`, `FrontComposerShell.razor` renders `@ChildContent` only while `ScopeBoundary.IsCurrent`; the default `NullUserContextAccessor` blocks all Shell content, including the empty-registry home. The Story 12.1 adopter kit needed `ProofUserContextAccessor` to pass; the Shell reference docs still present bare `AddHexalithFrontComposerQuickstart()` as sufficient.

## Deferred from: code review of spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md (2026-09-26, round 2)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Give `ScopeBoundaryService` a recovery path when `Start()` captures a null scope or the scope changes without an `AuthenticationStateChanged` event; today `IsCurrent` stays false and the shell renders only `fc-scope-blocked` until reload.
  evidence: unverified (medium if true). `ScopeBoundaryService.cs:55` snapshots once in `Start()` and re-syncs only from the auth event. Round 1 rejected the auth-event variant for `ServerCircuitUserContextAccessor`. Settle it by checking whether the interactive circuit's first `OnInitialized` can see an unresolved principal (unset `CircuitServicesAccessor.Services` or a pending auth task) in a real Blazor Server host.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Stop the `BadgeCountService.Counts`/`TotalActionableItems` getters from disposing fallback lanes on a transient null scope read, or re-arm `InitializeAsync` when the same scope returns.
  evidence: unverified (medium if true). `BadgeCountService.cs:134` calls `ResetScope()` from `CurrentScope()` on any null read, and nothing re-registers lanes afterwards. Settle it by showing a production path where `TryGetContext` returns null transiently while the circuit scope is unchanged (for example a read outside the circuit AsyncLocal flow).

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Generated adopter load provenance remains producer-owned after a scope change.
  evidence: Current in-repository direct producers revalidate captured scope; a future generated adopter that dispatches a delayed prior-scope LoadRequested/Loaded pair after B resets would establish whether the generic action needs an origin token.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Verify whether a queued theme user action can cross an in-circuit scope switch.
  evidence: Theme toggle dispatch is synchronous and current actions have no origin version; reproduce an A browser event processed after B transitions to determine whether it applies or persists A choice under B.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Counter MCP sample Test host uses gates rejected by MCP endpoint mapping.
  evidence: The Test host enables MCP with allow-all gates, while MapFrontComposerMcp rejects those gates outside Development; this is intervening MCP work excluded from Story 13.1.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Counter MCP sample authorization may reject its API-key-only requests.
  evidence: MapFrontComposerMcp requires ASP.NET authorization, while the Development sample configures an MCP API key without an ASP.NET authentication scheme; this is intervening MCP work excluded from Story 13.1.

## Deferred from: code review of spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md (2026-09-26, pass 6)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Confirm whether the Light theme applied on `ScopeChangedAction` can finish after the new scope's hydrated theme apply and override it on screen.
  evidence: unverified (medium if true). `ThemeEffects.HandleScopeChanged` (`ThemeEffects.cs:46`) and the hydrated `HandleThemeChanged` both call `IThemeService.SetThemeAsync` without ordering, so overlapping calls could leave Light on screen while B's state and stored preference are Dark. Carried from pass-4 Edge 4. Settle it with a controlled out-of-order `SetThemeAsync` completion against the production Fluent theme service.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Unverified medium: queued prior-scope visit actions could restore route or capability preferences after the new-scope reset.
  evidence: The in-repository UI producers dispatch synchronously and remount on scope change; a reproducible queued event that processes after the reset would settle the exposure.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Unverified medium: a Counter SubmittedAction first processed after an A-to-B switch could capture B as its origin.
  evidence: The generated form checks scope before transport and association, so a confirmed A submission reaching the B effect must be demonstrated.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Unverified high: a generated projection view mounted outside FrontComposerShell could retain prior rows through a live identity switch.
  evidence: The production Counter view is owned by the Shell boundary; a concrete direct-view adopter with a live auth transition would settle whether state remains visible.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-1-ten-scope-1-prove-tenant-safe-operator-state-end-to-end.md`
  summary: Unverified medium: a generated form could remain pending after ScopeUnavailable if the accessor recovers without remount.
  evidence: Boundary-driven scope loss remounts the form; a production transient unavailable accessor returning to the same mounted form would settle the stuck-state claim.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Supply a working sign-in challenge route for the Counter sample when its account menu is visible.
  evidence: Counter.Web has no authentication challenge endpoint, so the existing account menu sign-in link to `/authentication/challenge` fails in that sample; the link and sample authentication setup predate Story 13.2.

<!-- Originally after DW-2033 -->

- source_spec: `spec-dw-2033.md`
  summary: Verify whether independently delayed child authorization can momentarily expose an empty navigation flyout.
  evidence: The shared any-policy gate and item-level AuthorizeViews evaluate separately. A deliberately delayed nested policy handler in a real navigation host would settle whether the trigger is actionable before any allowed item is ready.

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-12-2-select-a-substitute-adopter.md`
  summary: Restate PRD section 8.2 (Readiness Program Status) from `sprint-status.yaml`, including Epic 12 and the later epics it omits.
  evidence: The PRD section 10 risk mitigation says section 8.2 "is restated from `sprint-status.yaml` on every update", but section 8.2 still carries its 2026-09-22 snapshot and has no Epic 12 line. The 2026-09-26 and 2026-09-27 PRD updates did not restate it.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-12-2-select-a-substitute-adopter.md`
  summary: Decide whether to move `epic-12` to `done` or run its optional retrospective, now that Stories 12.1 and 12.2 are both `done`.
  evidence: The sprint-status legend moves an epic to `done` manually once all of its stories are `done`. `epic-12` stays `in-progress`, with no owner or date for closing it.

## Deferred from: code review of spec-13-2-make-shell-navigation-and-route-focus-deterministic.md (2026-09-27)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Enroll the Story 13.2 route-contract, page-toolbar, and sidebar-responsive Playwright specs in the CI browser lane.
  evidence: The quality.yml a11y lane already serves the same Counter.Web Test host but runs only `test:a11y`; that host throws in `MapFrontComposerMcp` outside Development since `e5666650`, and the job currently fails earlier at submodule initialization. Add `test:route-contract`, `test:fc-page-toolbar`, and sidebar-responsive once the lane is healthy.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Give AdopterProofKit a working sign-in challenge or an explicit anonymous account state now that the account menu is always present.
  evidence: Story 13.2 makes the account menu mandatory, so the kit's `ShowAccountMenu="false"` no longer hides the sign-in link to `/authentication/challenge`, which returns 404 in that host; same class as the deferred Counter sign-in entry (BH3.5).
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Unverified medium: Firefox Quick Find may open on `/` and compete with the sole page-search focus.
  evidence: No code calls `preventDefault` on the handled `/` press (`fc-keyboard.js:167`, `focusSolePageSearch`), and focus arrives after a server round trip; e2e runs Chromium only. A Firefox check of which element holds focus after `/` would settle it.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Localize the FrontComposer UI host's polite "Authorizing..." route status text.
  evidence: `src/Hexalith.FrontComposer.UI/Components/Routes.razor` renders a hard-coded English `Authorizing...` live region during protected navigation; the literal predates Story 13.2, which only added the `data-fc-route-authorizing` marker.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2026.

## Deferred from: code review of spec-13-2-make-shell-navigation-and-route-focus-deterministic.md (2026-09-28)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Run the FrontComposer UI host-router suite (`tests/Hexalith.FrontComposer.UI.Tests/ProductionRouterTests.cs`) in a CI lane.
  evidence: The project is `Build Solution="Release|*" Project="false"` in `Hexalith.FrontComposer.slnx` under the package boundary (BH3.9), `quality.yml` tests Release only, and no workflow names the project, so the mounted-router "close only after the heading renders" contract has no CI check. The Story 13.2 Playwright specs are tracked by the 2026-09-27 entry above; add a Debug/source lane once the browser Test host is healthy.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-2-make-shell-navigation-and-route-focus-deterministic.md`
  summary: Remove the nested-interactive axe violation from `FcHamburgerToggle` below the Desktop tier.
  evidence: Found while verifying the 2026-09-28 review patches. `tests/e2e/specs/smoke.spec.ts` axe reports `nested-interactive` (serious) on `div.fluent-layout-hamburger[role="button"][data-testid="fc-hamburger-toggle"]`, which wraps a focusable `fluent-button` at the 1280px Playwright viewport. `FcHamburgerToggle.razor` passes `role="button"` to `FluentLayoutHamburger` and is unchanged from baseline; Story 13.6 owns the accessibility verification.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-09-29)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Make generated forms compile for nullable `bool?` and nullable enum command properties.
  evidence: Loop 1 ECH-02/ECH-03, carried as BH4-01. `CommandFormTransform.MapCategory` maps `Boolean` and `Enum` to Switch and Select whatever their nullability, while `CommandFormEmitter.EmitSwitch`/`EmitEnumSelect` now emit `(Expression<Func<bool>>)` / `Func<TEnum>` `ValueExpression` casts over the nullable member. That is CS0266, so an adopter command with a `bool?` or nullable enum field no longer compiles. The baseline already bound these values to non-nullable Fluent contracts. No sample or test uses such a field. Recommended before the story ships.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Give Guid and TimeOnly command properties typed adapters instead of the string-only text editor.
  evidence: Loop 1 ECH-01, carried as E2-10. `EmitTextInput` binds `Func<string>` expressions and string assignments to `Guid` (MonospaceText) and `TimeOnly` (TimeInput) members. The baseline native-input emitter already assigned strings to these typed properties.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Decide how validation summaries treat messages on fields hidden by `DerivableFieldsHidden`/`ShowFieldsOnly`, and whether such a rejection still counts as mapped.
  evidence: Unverified medium (ECH-04/BH-01/E2-08/E3-05/E4-04, and E3-06). Descriptors and `HasMappedFieldErrors` include allowlisted fields that the surface does not render. Missing link targets fall back to the next invalid control, but a mapped rejection on a hidden field suppresses AM-14. A real `ShowFieldsOnly` popover rejection naming a hidden field would settle it.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Enroll the Story 13.3 Playwright specs in the CI browser lane and restore a bootable Counter Test host.
  evidence: VG2-01, carried as VG4-11. No workflow runs `destructive-command-confirmation`, `form-abandonment-guard`, `one-at-a-time-execution-policy`, `policy-gated-command-authorization`, or `command-form-generation`, although their scripts (`test:fc-cnc`, `test:fc-auth`, `test:abandonment`) exist. They alone prove the shadow-control ARIA projection, settle focus, and focus containment. The Counter Test-environment host throws in `MapFrontComposerMcp` outside Development (since `e5666650`); the 2026-09-27 Story 13.2 entry tracks the same lane.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Regenerate the six `specimen-accessibility` visual baselines (linux and win32) for the Story 13.3 Fluent editor and denial markup.
  evidence: BH3-11, carried as BH4-15. The specimen CSS and contrast samples were retargeted, but the baselines render from the Test-environment Counter host, which cannot boot (`MapFrontComposerMcp`). Run `npm --prefix tests/e2e run test:visual:update` once it does. The allowed-policy Story 4.4 test and the dark-contrast test are also verified only up to Development-environment limits.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Surface a zero-field inline command's non-AM-20 outcomes (scope unavailable, submit-time denial) outside its hidden form.
  evidence: BH3-06. Story 13.3 moved only AM-20 to a renderer-owned node. Every other outcome of a zero-field inline form, and its focus target, still renders inside the `display:none` container, as it did before the story.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Keep renderer-hosted policy forms mounted through transient presentation-authorization failures.
  evidence: E3-16, carried as E4-19. `AuthorizationTriggerDisabled()` (`!Ready || !Allowed`) replaces FullPage/CompactInline forms with the denial card for any non-allowed presentation decision, including HandlerFailed, Pending, and exceptions, so typed values are lost. The baseline had the same gate; Story 13.3 fixed only the form's own submit path.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Localize the pre-existing rejection labels, fallback copy, and `ResolveRejectionTitle` in `FcLifecycleWrapper`, and the hard-coded "Invalid number format." parse error.
  evidence: BH4-06/BH4-07. The unmapped rejection branch hard-codes English labels ("Error code", "Docs code") and its fallback text, and generated forms push English parse errors into the EditContext. These now appear in French summaries. The strings predate Story 13.3.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Add a test that a declared field group's fieldset is omitted when every member is hidden.
  evidence: VG4-09. The emitted group condition hides a fieldset whose members are all filtered by `DerivableFieldsHidden`/`ShowFieldsOnly`, but no snapshot or rendered test covers it; only an all-derivable group can reach this.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Confirm whether a render between the renderer's `Ready=false` flip and its focus capture makes `captureFocusBeforeReplacement` record `body`.
  evidence: Unverified medium (review iteration 5, E5-09). BH3-01 moved `_authorizationPresentationReady = false` ahead of the `captureFocusBeforeReplacement` import/invoke round trip (`CommandRendererEmitter.cs:207`). If an unrelated render lands in that window (for example a `CascadingAuthenticationState` consumer re-rendering the parent on the same authentication-state change), the form is already replaced, the capture records `body`, and the denial heading never takes focus. Settle it with a Chromium run that re-renders the parent during the round trip and inspects the captured element.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Give nullable enum and `bool?` command fields an editor that can show and keep "no value" instead of the zero member or Off.
  evidence: Review iteration 6, BH6-01/E6-01/E6-02 (medium). The AA5-01 proxies (`_XProxy => _model.X.GetValueOrDefault()` / `?? false`) render a null model value as the first enum member or Off, so a `[Required]` nullable enum shows a selected value yet fails Required, and picking that shown option fires no change. A non-required field dispatches null while showing a value. This predates Story 13.3: the baseline bound `Value` straight to the nullable member, which Blazor assigns as `default` for null. A fix would give nullable enums a `FluentSelect<TEnum?, TEnum?>` with an empty option and `bool?` a tri-state editor.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-09-29, iteration 7)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Confirm whether the generated form's rejection catch notifies the EditContext off the renderer dispatcher.
  evidence: Unverified medium (review iteration 7, E7-17). After the `ConfigureAwait(false)` awaits in `SubmitAsync`, the `CommandRejectedException` catch clears and fills `_rejectionValidationMessages` and calls `_editContext.NotifyValidationStateChanged()` directly (`CommandFormEmitter.cs:1667`). Subscribed Fluent editors and the summary then call `StateHasChanged`, which may throw if the rejection completed on a thread-pool continuation. This predates Story 13.3: the baseline's 409 and 400 catches made the same direct call with `FluentValidationSummary` and Fluent editors subscribed. Settle it with a bUnit test whose command service throws `CommandRejectedException` from a thread-pool continuation; if it throws, marshal the store update and notification through `InvokeAsync` in both catches.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-09-29, iteration 8)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Show a `bool?` command field's validation error at its switch and describe the switch control with it, not only in the summary.
  evidence: Review iteration 8, E8-07/BH8-04/VG8-O1 (medium). `FluentSwitch` 5.0.0-rc.5 ignores `ValidationFieldFor`, so with the AA5-01 `_XProxy` binding its own Fluent field reads the proxy and renders no message; the host's `data-fc-invalid` still marks the control invalid, so a screen reader hears "invalid" with no error text (`CommandFormEmitter.cs` `EmitSwitch` comment). Pre-existing in effect: the baseline switch had no `ValueExpression`, so no switch showed a field message. The nullable enum half was fixed in iteration 7 by binding `FluentSelect<TEnum, TEnum?>` to the model. Resolve it with the "no value" editor for `bool?` already deferred from iteration 6 (BH6-01), or by feeding the model property's messages into the switch's Fluent `Message`/`MessageState`, then pin it with a `[Required] bool?` fixture member.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Stop a 400 server-validation message on a hidden or unedited field from blocking every later submit until the form remounts.
  evidence: Review iteration 8, E8-03 (medium). The generated submit path runs `_editContext.Validate()` before `_serverValidationMessages.Clear()`, and `EditContext.Validate` counts every store; a message on a field hidden by `DerivableFieldsHidden`/`ShowFieldsOnly` can never be cleared by an edit. Pre-existing: the baseline `EditForm.OnValidSubmit` gate validated across all stores before its own clear, and the iteration-5 VG5-O1 decision separated only rejection-mapped messages, leaving 400 handling unchanged.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-09-30, iteration 9 chunk 1)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Enroll Story 13.3's real-browser shadow-control ARIA and focus-management tests in the blocking CI browser lane.
  evidence: Verification Gap review confirmed that `quality.yml` runs only the specimen accessibility script while `command-form-generation`, `destructive-command-confirmation`, `form-abandonment-guard`, `one-at-a-time-execution-policy`, and `policy-gated-command-authorization` contain the real DOM proofs. This remains blocked by the pre-existing Counter Test-host `MapFrontComposerMcp` failure and carries the existing 2026-09-29 deferred entry.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Reset the complete abandonment-guard session when a direct consumer replaces its `EditContext`.
  evidence: `FcFormAbandonmentGuard.OnParametersSet` replaces the event subscription and captured field name but retains `_firstEditAt`, `_showingWarning`, and `_pendingTarget`, so a direct consumer can carry an expired timer or pending warning into a new model. The baseline already retained that state, and generated full-page forms do not swap contexts on a mounted guard.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-09-30, iteration 10 chunk 1)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Confirm whether the focused field-mapped rejection summary must speak the rejection's own reason.
  evidence: Unverified medium (review iteration 10, AA10-06). `FcValidationSummary` names and describes a mapped rejection with the generic "Command rejected" copy, while the operation's reason renders only in the `fc-rejected-mapped` card, which the summary does not reference. AM-19 (`ux-design.md:184`) asks for "Rejected lifecycle message plus mapped field summary"; settle whether that means the canonical rejected copy or the server reason.
- source_spec: `spec-dw-2032.md`
  summary: Decide how whitespace-only validation messages affect the form-level detail fallback.
  evidence: The validation path can treat a whitespace-only string in a nonempty field or global message list as a listed message. That can suppress useful detail. Preserve the empty-list fix while deciding whether blank listed values should be dropped by the parser or the applicator.

<!-- Originally after DW-2032 -->

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-09-30, iteration 10 chunk 2a)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Decide whether a standalone generated form must hide its editors behind the checking card while presentation authorization is Pending.
  evidence: Review iteration 10 chunk 2a, AA10B-04 (medium). The baseline standalone form already rendered its editors during Pending and disabled only the submit (`_authorizationPresentationReady`), while generated renderers replace the form with a checking card. So when a denied operator's policy evaluates asynchronously, the form appears before the denial card replaces it. Story 13.3's new `Denied → Pending` row of `ClearedAuthorizationDenials` (`CommandRendererWrapperIntegrationTests.cs:1334`) pins the same behavior for a restored form. The epics Story 13.3 criterion (SS-36/SS-38) says "no protected form flashes before authorization". A fix would gate the standalone form's editors on presentation readiness, as the renderer does. It would keep the BH3-10 rule that a check still pending at submit keeps the form, and would update the `Denied → Pending` row and `ProtectedGeneratedFormPendingAuthorizationKeepsSubmitDisabled`.

- source_spec: `spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Prove background authorization denial focus on a real generated renderer during a parent render while focus capture is awaiting interop.
  evidence: Iteration 11 VG11-02 found mocked bUnit capture, emitter ordering assertions, and synthetic browser replacement but no real generated-renderer transition. The baseline pending gate already unmounted the focused form; repair the authenticated Test host, settle that pending gate, and run the actual capture/render boundary assertion.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-01, iteration 12)

- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Reset the lifecycle when a scope change arrives after SubmittedAction and before server dispatch.
  evidence: The generated submit path dispatches SubmittedAction, then returns from the dispatch-scope mismatch after PresentScopeUnavailableAsync without ResetToIdleAction, so the lifecycle stays Submitting and later submits stay blocked. That return without a reset was already in the baseline; Story 13.3 only replaced SetCommandInProgressWarning with PresentScopeUnavailableAsync on the same path.

- source_spec: `_bmad-output/implementation-artifacts/spec-repair-tests-ci-and-release-publication.md`
  summary: Verify diagnostic-host cleanup behavior when child-process signaling itself fails; medium developer severity remains unverified.
  evidence: The only observed error event is spawn failure with no owned child. Reproduce an error event plus failed SIGTERM/SIGKILL and a still-running owned child on a supported platform to determine whether ownership is lost.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Reconcile the Linux browser diagnostic fixture with Hexalith Release-only CI build guidance.
  evidence: Review BH14-08 found the separate test/CI/publication repair job in `.github/workflows/quality.yml` builds Counter with `--configuration Debug`; its override-diagnostic browser fixture relies on DEBUG-only startup registration, so its CI owner must provide a compliant fixture without weakening the diagnostic gate.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Generated nullable enum fields with Required omit a pre-submit required indicator.
  evidence: The baseline CommandFormTransform derives IsRequired from nullability alone and the enum emitter omits Required. Preserve nullable semantics while carrying validation-required metadata to the editor.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Windows owned-process cleanup can retain descendants after the parent exits.
  evidence: The separate test/CI/publication repair helper calls taskkill only while its parent is running. Its owner needs a Windows parent-exits-first regression and independent descendant ownership.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Live provider proof conflates request query/projection types with observed response metadata.
  evidence: The separate provider runtime-evidence capture records get-tenant/tenants after tenant/provenance/version checks without validating response type identity. Its owner must validate available metadata or mark request-derived values as inferred.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-02, iteration 17)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Prove that the deferred overlay restore cannot overwrite focus after a confirmed destructive command is denied or rejected; medium severity if true, unverified.
  evidence: Review AA17-01 found that the destructive `finally` calls `restoreOverlayOrigin` (`CommandRendererEmitter.cs:626`), which focuses the invoker, or the route h1 once the invoker is gone, on the next animation frame and is cancelled only by a real pointer or key press (`fc-focus.js:559`). A post-BeforeSubmit policy denial or a fast 400/409 may focus the denial heading or the summary before that frame. No fixture combines `[Destructive]` with `[RequiresPolicy]`. Settle it with a Chromium run of such a fixture whose policy denies after Confirm, plus a zero-delay stub rejection, asserting that the denial heading or the summary still holds focus 100 ms after Confirm.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-02, iteration 18)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Restrict the Development Counter MCP sample endpoint when it uses the fixed public sample API key.
  evidence: The sample enables MCP in Development, registers `counter-e2e-mcp-key`, and applies its loopback transport policy only in Test. A Development host bound to a network interface can therefore accept the public credential. This belongs to the sample MCP access owner outside Story 13.3 command-focus intent.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Label request-derived query and projection types as inferred in provider runtime evidence, or verify them from response metadata.
  evidence: The separate provider proof records `queryType: get-tenant` and `projectionType: tenants` as observations after other response checks, but these names are copied from the request and not validated against response identity. Its evidence owner must correct that provenance claim.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-02, iteration 19)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Determine whether a render interleave can focus a validation summary with stale form-level errors; medium severity if reproduced.
  evidence: Review BH19-12 observed that generated ShowValidationSummaryAsync awaits InvokeAsync(StateHasChanged) before invoking the child ShowAndFocusAsync, but the method does not explicitly wait for child parameters to update. Existing integrated bUnit cases show correct final content. Settle with a controlled render-order test that captures the summary text at the focus call during a new server form-level error outcome.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-02, iteration 20)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Verify that delayed Fluent shadow-control creation still receives invalid state and error description; medium severity if reproduced.
  evidence: Review BH20-05 found that observeFieldAccessibility watches light-DOM mutations and schedules one retry after custom-element definition. A defined Fluent editor that creates its focusable control in the shadow root after that frame could miss projection without another observed mutation. Use a delayed-control browser fixture and inspect the focusable control accessibility state after it appears.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Required switch, date, and select fields omit their required indication.
  evidence: Iteration 21 BH21-02: Verified in EmitSwitch, EmitDatePicker, and EmitEnumSelect: none emits Required. Baseline 52fa0739ab8dfb02e1b9d8b5b05d2fd318f220d8 also omitted Required and provided no raw required label for these controls, so the missing indication predates this story.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Unmapped rejection dismissal removes its focused cancel button without focus recovery.
  evidence: Iteration 21 BH21-08: Verified against installed Fluent 5.0.0: FluentMessageBar.DismissClickAsync sets Visible=false, and BuildRenderTree then removes its focused button; the wrapper supplies no return handler. The baseline already used the same AllowDismiss=true rejection bar, so this cancellation-focus gap predates the story.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Umbrella sibling dependency selection has no runtime MSBuild verification.
  evidence: Iteration 21 VG21-01: Filed evidence: CiGovernanceTests:1059 checks text/existence, FakeRuntime supplies synthetic MSBuild results, and no test evaluates the sibling branch in deps.local.props:6. This dependency-layout change in the broad baseline diff belongs to the separate test/CI repair rather than Story 13.3 generated-command focus behavior.

- source_spec: `spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Fresh-tenant projection proof accepts tenant-sequence:0. Natural owner: the separate test/CI/evidence repair.
  evidence: is_tenant_projection_version accepts zero and both the capture and runtime validator consume it. EventStore EventMetadata requires sequence >= 1; the current fresh-tenant smoke should distinguish format-valid zero from evidence of its create event. This provider-evidence helper predates this run and belongs to the separate test/CI/evidence repair.

- source_spec: `spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Detached-child startup logs are not tracked for cleanup. Natural owner: the separate test/CI/evidence repair.
  evidence: capture_start_diagnostics reads the parsed child log, but remove_temporary_files lists only parent/start/describe/process-list paths. The fixture writes credential/token values into that child file and asserts only parent deletion. This launcher ownership/retention work predates this run and belongs to the separate test/CI repair.

- source_spec: `spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: DocFx reference selection may conflate equal-version assemblies from different TFMs. Natural owner: the separate test/CI/evidence repair.
  evidence: Prepare-DocFxReferences deduplicates by filename and greater assembly version, so equal identities keep the first input. The claim needs a real equal-name/equal-version dependency exposing different APIs across TFMs and a failing DocFx metadata fixture; current docs input order and prior gate evidence do not demonstrate that bad outcome. Medium if reproduced; separate docs/test repair ownership.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-04, iteration 25)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Story 13.4 hand-off. Unmapped rejections still speak "Submission rejected" through `role="alert"`/`aria-live="assertive"` instead of the canonical AM-14 "Command rejected. Review the message and try again." polite status.
  evidence: Iteration 25 AA25-01. `FcLifecycleWrapper.razor:229`/`:234`/`:240` are unchanged since baseline `52fa0739`. VR-03 and the canonical AM-14 channel (`ux-design.md:179`) require one polite status announcement. Story 13.3's frozen Never-list keeps AM-14 ownership in Story 13.4, so 13.3 only keeps the existing path and suppresses it for mapped rejections. Story 13.4 must move the unmapped rejection to the shared polite status with the canonical copy.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: HFC2122 schedules removal of the public `FrontComposerShortcutRegistrar.FocusFirstColumnFilterAsync` in minor release 4.7.0. Natural owner: `spec-repair-tests-ci-and-release-publication`.
  evidence: Iteration 25 BH25-03. `docs/diagnostics/diagnostic-registry.json:2512` sets `removedIn: "4.7.0"`, and the `[Obsolete]` message and `HFC2122.md` repeat "v4.7". Removing a public member in a minor release breaks semver and would trip package validation (CP0002) against a 4.6.0 baseline; the HFC0001 precedent removed at a major. Retarget to 5.0.0, or record an explicit policy exception.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: The 4.5→4.6 migration guide does not mention the HFC2122 deprecation of `FocusFirstColumnFilterAsync`. Natural owner: `spec-repair-tests-ci-and-release-publication`.
  evidence: Iteration 25 BH25-04b. `docs/migrations/4.5-to-4.6.md` has no HFC2122 row, but upgrading to 4.6 raises a new compiler warning, which is an error under TreatWarningsAsErrors. Add a row that points to `HFC2122.md` and `FocusSolePageSearchAsync`.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Confirm, then close, the Story 13.3 "Playwright specs do not run in CI" entry (VG2-01/VG4-11) and any visual-baseline entry blocked on the same Test host.
  evidence: Iteration 25 VG25-O2. Since `b7384b97` (2026-10-01), `quality.yml` job `browser-regressions-linux` runs `npx playwright test --workers 4` (`:995`) with `ASPNETCORE_ENVIRONMENT: Test`. `playwright.config.ts` uses `testDir: './specs'` with no `testIgnore`, so the Story 13.3 specs are enrolled. No passing run or required-check status was verified, so do not close the entry until a run shows these specs passing. Later reviews should stop carrying the "not in CI" premise.

## Deferred from: code review of spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md (2026-10-04, iteration 27)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: No test covers the `fc-expandinrow.js` guard that skips the initial scroll when the route heading is already focused. Natural owner: `spec-repair-tests-ci-and-release-publication` (`b7384b97`).
  evidence: Iteration 27 VG27-01. `initializeExpandInRow` returns early at `fc-expandinrow.js:29-34` when the route `h1` holds focus at initialization. Both `tests/e2e/scripts/expand-in-row.test.mjs` cases start with a non-heading `activeElement`, and its `scrollIntoView` stub records nothing, so deleting the guard keeps the suite green. Without the guard, an eager CompactInline form would scroll the just-focused route heading out of view. Add a third case: set the route heading as `activeElement` before init, make the stub record calls, and assert no `scrollIntoView` call and no queued frame.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-3-preserve-focus-and-input-through-command-safety-outcomes.md`
  summary: Story 13.4 hand-off addendum. The other lifecycle `FluentMessageBar`s (Acknowledged, Action prompt, Confirmed, Already confirmed) are implicit polite, atomic `status` live regions alongside the wrapper's own live region.
  evidence: Iteration 27 AA27-01. Fluent 5.0.0 sets `elementInternals.role="status"` on `fluent-message-bar`, and a Chromium CDP probe reports `live: polite, atomic: true` for that role. Story 13.3 silenced only the unmapped-rejection bar with `aria-live="off"` (`FcLifecycleWrapper.razor`). When Story 13.4 moves lifecycle announcements onto the shared polite status, it should decide each remaining bar's live semantics, so that no lifecycle event, and no later text change inside a bar (for example the Action prompt's "Start over"), speaks twice.

Reconfirmed existing open items without new ids: AA25-01 (Story 13.4 AM-14 hand-off); VG7-02/AA17-07 (`bool?` switch inline error); AA17-05/E3-16/E25-23 (presentation gate on infrastructure failures); BH3-06/E25-13 (zero-field hidden outcomes); AA10-06/BH19-11 (AM-19 rejection reason); AA17-01/BH22-06 (destructive + policy origin return); BH25-04b (HFC2122 migration row).


## Deferred from: build review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 43)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The caller-owned release provenance test gap is in the pre-existing HEAD release commit, outside Story 13.4; add a candidate publisher provenance fixture separately.
  evidence: VG-01 (medium): The caller-owned release provenance test gap is in the pre-existing HEAD release commit, outside Story 13.4; add a candidate publisher provenance fixture separately.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Terminal-to-Idle is rejected by LifecycleStateService while Fluxor can reset locally; the same behavior existed for Confirmed/Rejected before this story, and a new attempt needs a new correlation.
  evidence: EC-01 (medium): Terminal-to-Idle is rejected by LifecycleStateService while Fluxor can reset locally; the same behavior existed for Confirmed/Rejected before this story, and a new attempt needs a new correlation.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Generated `OnStateChanged` still calls `AnnounceProjectionState` before `InvokeAsync`.
  evidence: BH8-05 (maybe-false): Generated `OnStateChanged` still calls `AnnounceProjectionState` before `InvokeAsync`. A concurrent Fluxor notification could interleave `_pendingLoadingGroup` and `_activeFailureGroup`; whether Fluxor can deliver those notifications concurrently is not settled by this code. Unverified medium.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Visible lifecycle bars still use hardcoded English (“Submission acknowledged”, “Submission confirmed”, “Already confirmed”, and the action-prompt body) beside localized speech.
  evidence: BH8-25 (medium): Visible lifecycle bars still use hardcoded English (“Submission acknowledged”, “Submission confirmed”, “Already confirmed”, and the action-prompt body) beside localized speech. Those literals predate this story’s announcement channel.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: A non-whitelisted body-read exception would still leave the accepted-header path and surface as dispatch failure.
  evidence: EC10-10 (maybe-false): A non-whitelisted body-read exception would still leave the accepted-header path and surface as dispatch failure. The reader now throws `JsonException` for a bad shape, which the filter already keeps. Unverified medium until a reachable exception outside that filter is shown.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: SendAsync timeout cancellation propagates and generated catch resets Idle, although a sent POST may have been accepted.
  evidence: BH12-03 (medium): SendAsync timeout cancellation propagates and generated catch resets Idle, although a sent POST may have been accepted. Both the transport cancellation catch and generated ResetToIdle cancellation branch are present at the frozen baseline, so this is a pre-existing unknown-admission transport gap rather than a regression caused by this story.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The client has a generated MessageId, but CommandWarningException and the generated warning UI do not carry that identity or expose a command-specific status-review action for unproven admission.
  evidence: BH12-05 (medium): The client has a generated MessageId, but CommandWarningException and the generated warning UI do not carry that identity or expose a command-specific status-review action for unproven admission. The warning exception contract and accepted-only pending registration both predate the frozen baseline; adding unknown-admission tracking/review is a pre-existing recovery gap.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Publication is outside the lifecycle lock and the wrapper applies an older Syncing after Confirmed; a deterministic blocked first subscriber reproduces Confirmed,Syncing while stored state is Confirmed.
  evidence: BH13-04 (medium): Publication is outside the lifecycle lock and the wrapper applies an older Syncing after Confirmed; a deterministic blocked first subscriber reproduces Confirmed,Syncing while stored state is Confirmed. Both publication ordering and wrapper application are present at the frozen baseline, so this concurrency defect predates the story.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Pre-verified gap: the dual-publisher rejection test passes manually (11/11 suite), but required CI enumerates other Python suites and the normal C# fixture supplies one publisher.
  evidence: VG13-01 (medium): Pre-verified gap: the dual-publisher rejection test passes manually (11/11 suite), but required CI enumerates other Python suites and the normal C# fixture supplies one publisher. This release classifier/CI gap belongs to committed release history already present at initial HEAD, rather than Story 13.4; schedule its required-CI test separately.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: CompleteAcceptedCleanupAsync preserves direct/aggregate fatal faults as faulted tasks and production deliberately observes them after accepted return.
  evidence: BH14-06 (maybe-false): CompleteAcceptedCleanupAsync preserves direct/aggregate fatal faults as faulted tasks and production deliberately observes them after accepted return. The claim requires an additional fatal-host/consumer disposition that this code/spec does not define. Unverified medium: settle with a repository-backed required post-return fatal observer/host policy and a production-path demonstration that its expected signal is lost; do not invent that policy in this story.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Pre-verified regression gap: removing only the local-publisher ancestry conjunct keeps all 15 release-evidence tests green; the upstream policy projection does not independently check ancestry.
  evidence: VG14-01 (medium): Pre-verified regression gap: removing only the local-publisher ancestry conjunct keeps all 15 release-evidence tests green; the upstream policy projection does not independently check ancestry. This classifier/test code is unchanged from initial HEAD and belongs to committed release-governance history rather than Story 13.4. Add the non-ancestor negative fixture separately.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The release contract validator accepts decoy `uses` text and a pinned action mentioned only in a comment; a direct probe reproduced acceptance.
  evidence: BH15-11 (medium): The release contract validator accepts decoy `uses` text and a pinned action mentioned only in a comment; a direct probe reproduced acceptance. This release-governance code was changed by separate release commits, outside Story 13.4's projection and command intent.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Same validated release parser defect as BH15-11: comment-only action pin can satisfy `validate_builds_identity` although the actual preparation action is unapproved.
  evidence: EC15-02 (medium): Same validated release parser defect as BH15-11: comment-only action pin can satisfy `validate_builds_identity` although the actual preparation action is unapproved. Group with BH15-11.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: `_source_workflow_provenance` chooses a local publisher on raw bytes, so a comment-only path can misidentify the reusable workflow.
  evidence: EC15-03 (medium): `_source_workflow_provenance` chooses a local publisher on raw bytes, so a comment-only path can misidentify the reusable workflow. This is a separate release-governance source parser outside Story 13.4; group with the other textual workflow parsing defects.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: With publication-flag false, release-publish skips Semantic Release yet succeeds; release.yml still runs verify-publication for a release-required plan and requires a tag that was not published.
  evidence: BH17-01 (medium): With publication-flag false, release-publish skips Semantic Release yet succeeds; release.yml still runs verify-publication for a release-required plan and requires a tag that was not published. This release workflow was already present at the baseline and is outside projection/command intent.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Preverified gap: release publisher governance test only searches for a publication condition anywhere, so removing the condition from `nuget-login` leaves the test passing and permits a frozen OIDC credential exchange.
  evidence: VG20-01 (medium): Preverified gap: release publisher governance test only searches for a publication condition anywhere, so removing the condition from `nuget-login` leaves the test passing and permits a frozen OIDC credential exchange. The release publisher and test are committed release-governance history outside this story's projection/command intent; track separately after review cascade.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The committed release evidence helper fingerprints `release-publish.yml` as a release definition but omits it from fallback approval invalidation.
  evidence: BH21-09 (medium): The committed release evidence helper fingerprints `release-publish.yml` as a release definition but omits it from fallback approval invalidation. Its release-governance approval policy is separate from Story 13.4 projection/command intent; track after the review cascade.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Preverified gap: the release publisher test searches for one `publish-enabled` condition rather than binding it to both NuGet login and Semantic Release.
  evidence: VG21-01 (medium): Preverified gap: the release publisher test searches for one `publish-enabled` condition rather than binding it to both NuGet login and Semantic Release. Removing Semantic Release's guard leaves tests passing but a frozen dispatch runs and fails without a NuGet key. This committed release-governance path is separate from the story intent; track after the cascade.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Release provenance checks raw caller workflow bytes for a publisher `uses:` string, so a comment can satisfy it without an actual caller edge.
  evidence: EC23-04 (medium): Release provenance checks raw caller workflow bytes for a publisher `uses:` string, so a comment can satisfy it without an actual caller edge. This committed release-governance proof path is separate from Story 13.4 projection/command intent; record after the cascade.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The committed release workflow has SHA-256 `0ffbe2…` while `eng/dependency-graph-policy.json` still authorizes `ef1cae…`; exact caller-blob authorization can reject release.
  evidence: BH30-01 (medium): The committed release workflow has SHA-256 `0ffbe2…` while `eng/dependency-graph-policy.json` still authorizes `ef1cae…`; exact caller-blob authorization can reject release. This release-governance drift predates Story 13.4 and requires its separate rollout.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: `FcLifecycleWrapper` can publish generic Rejected, then receive `MappedRejection=true` for the same bound correlation without `OnParametersSet` withdrawing the old generic group.
  evidence: EC30-03 (medium): `FcLifecycleWrapper` can publish generic Rejected, then receive `MappedRejection=true` for the same bound correlation without `OnParametersSet` withdrawing the old generic group. This unchanged lifecycle parameter behavior predates the current story; investigate mapped-summary handoff separately.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: `FcProjectionFailure` itself is an unchanged visual component with no live role, so direct standalone adopters that omit a separate status owner may not announce failure.
  evidence: BH31-11 (medium): `FcProjectionFailure` itself is an unchanged visual component with no live role, so direct standalone adopters that omit a separate status owner may not announce failure. Generated Story 13.4 consumers mount `FcSurfaceStatus`; standalone adoption needs separate component-contract work.

<!-- Originally after DW-2014 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The unchanged legacy adapter evicts the oldest buffered preaccept terminal when capacity is one, so Confirmed then Rejected for the same MessageId can deliver Rejected at acceptance.
  evidence: BH32-05 (medium): The unchanged legacy adapter evicts the oldest buffered preaccept terminal when capacity is one, so Confirmed then Rejected for the same MessageId can deliver Rejected at acceptance. This first-terminal defect predates the Story diff and needs separate legacy-adapter correction.

<!-- Originally after DW-2011 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The unchanged public `LifecycleStateService.TransitionObserved` samples `ScopeGeneration` at call time, so an external delayed old-scope producer can bind an observation to the new scope.
  evidence: BH32-09 (medium): The unchanged public `LifecycleStateService.TransitionObserved` samples `ScopeGeneration` at call time, so an external delayed old-scope producer can bind an observation to the new scope. The generated form uses captured-scope guards; this public producer contract predates Story 13.4 and needs separate origin capture.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The direct `LoadPageEffects` success path accepts a provider's negative `TotalCount`, unlike the fallback scheduler.
  evidence: BH34-09 (medium): The direct `LoadPageEffects` success path accepts a provider's negative `TotalCount`, unlike the fallback scheduler. That path was already present at the baseline commit; malformed-provider validation is separate data-grid work.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2028.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The baseline release contract checks `uses:` and action SHA without structurally checking the publisher's environment, OIDC permission and conditional login/publish steps.
  evidence: BH36-08 (medium): The baseline release contract checks `uses:` and action SHA without structurally checking the publisher's environment, OIDC permission and conditional login/publish steps. This is separate pre-existing release-governance work; do not alter Story 13.4 policy pins.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: `release_disposition.py` treats a completed publish job as a governed publication attempt although a frozen publisher can complete without attempting publication.
  evidence: BH37-02 (medium): `release_disposition.py` treats a completed publish job as a governed publication attempt although a frozen publisher can complete without attempting publication. The unchanged release audit script predates Story 13.4 and needs separate publication-decision evidence.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The unchanged release disposition classifier permits a historical `release / governed-release` name in job topology but excludes it from publisher detection.
  evidence: BH38-03 (medium): The unchanged release disposition classifier permits a historical `release / governed-release` name in job topology but excludes it from publisher detection. Historical audit classification can be wrong; this is separate pre-existing release governance.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2021.

<!-- Originally after DW-2015 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Epic 13 context and accessibility verification guidance require dated manual assistive-technology and real-device evidence; the Story's recorded Chromium, axe, keyboard and visual runs do not supply it.
  evidence: BH38-11 (medium): Epic 13 context and accessibility verification guidance require dated manual assistive-technology and real-device evidence; the Story's recorded Chromium, axe, keyboard and visual runs do not supply it. This manual sign-off is an external Story 13.6/release gate; keep the automated claim explicit and do not invent a manual result.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Literal English badges and actions in `FcLifecycleWrapper.razor` were present at the baseline commit.
  evidence: BH39-04 (medium): Literal English badges and actions in `FcLifecycleWrapper.razor` were present at the baseline commit. Their localization remains separate pre-existing visual-copy work; Story 13.4's canonical EN/FR announcements do not resolve all visual UI.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The exact-`MaxUnfilteredItems` visibility predicate and its “first” copy existed at the baseline commit.
  evidence: BH40-10 (medium): The exact-`MaxUnfilteredItems` visibility predicate and its “first” copy existed at the baseline commit. This pre-existing cap semantics issue needs separate result-truncation evidence; changing the predicate here would alter the inherited grid contract.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: `NormalizeCorrelation` already accepted any nonblank response identifier at baseline, so an oversized/malformed correlation can enter `CommandResult`.
  evidence: BH41-07 (medium): `NormalizeCorrelation` already accepted any nonblank response identifier at baseline, so an oversized/malformed correlation can enter `CommandResult`. Telemetry applies `SafeIdentifier`, contrary to that part of the claim; a command-correlation contract and result bound require separate work.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The unchanged release contract does not structurally check the Builds checkout ref or `HEXALITH_BUILDS_EXECUTION_SHA`; this is separate release-governance validation and must not alter Story 13.4 pins.
  evidence: BH41-09 (medium): The unchanged release contract does not structurally check the Builds checkout ref or `HEXALITH_BUILDS_EXECUTION_SHA`; this is separate release-governance validation and must not alter Story 13.4 pins.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Preverified release-governance gap: current tests search for the NuGet login/output text but do not prove `steps.nuget-login.outputs.NUGET_API_KEY` resolves to the actual preceding login step ID.
  evidence: VG42-01 (medium): Preverified release-governance gap: current tests search for the NuGet login/output text but do not prove `steps.nuget-login.outputs.NUGET_API_KEY` resolves to the actual preceding login step ID. Renaming that step would leave tests green and publication without the key; this unchanged publisher contract is separate from Story 13.4 and its pins remain frozen here.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The wrapper's `IOptionsMonitor` deadline and pending service's construction-time `IOptions` deadline can differ after a runtime option change, so a remounted wrapper may close an accepted command early.
  evidence: BH43-07 (medium): The wrapper's `IOptionsMonitor` deadline and pending service's construction-time `IOptions` deadline can differ after a runtime option change, so a remounted wrapper may close an accepted command early. Both option lifetimes and the deadline calculation already existed at baseline; an accepted-entry duration policy is separate work.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: `validate_builds_identity` finds one four-space local publisher `uses` anywhere, so an unrelated job can satisfy it while the release job delegates elsewhere.
  evidence: BH43-10 (medium): `validate_builds_identity` finds one four-space local publisher `uses` anywhere, so an unrelated job can satisfy it while the release job delegates elsewhere. This is release-governance validation outside Story 13.4; bind the check to the named release job in separate work.

## Deferred from: code review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 44)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The ratified FC-RETRY v1 contract still describes the pre-13.4 retry policy and contradicts shipped command dispatch behavior.
  evidence: VG44-05 (medium): `_bmad-output/contracts/fc-cmd-retry-degraded-state-contract-2026-06-05.md` (lines 9-40) still states one pre-accept retry, "Accepted commands are never re-dispatched", malformed accepted bodies non-retryable, `NeedsReview` at exhaustion, a retry-delay hint and an `aria-live="polite"` pending summary. Shipped code sends zero pre-accept retries, one same-MessageId post-acknowledgement retry for an unreadable accepted body, closes as `DegradedExhausted`, suppresses the hint for `RetryableDispatchFailed`, and renders the summary `aria-live="off"`. `tests/e2e/specs/retry-and-degraded-state-handling.spec.ts:17-34` pins the stale sentences, so superseding the contract (owner action) must update that e2e check in the same change.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: A deleted (non-filter-hidden) expanded row shows a silent neutral banner with no speech or focus target, so focus inside the removed detail falls to <body>.
  evidence: BH44-16/EC44-04 (medium): `FcExpandedRowHiddenBanner.razor.cs:113` renders `ExpandedRowUnavailableBanner` with aria-live="off" when `IsMissing && !IsHiddenByFilter`; iteration 42 correctly removed the false AM-22, but UX-AM-1 has no canonical copy for an unavailable expanded item. Human decision D5 (2026-10-12): deferred - no canonical UX-AM copy exists for an unavailable expanded item; speech/focus recovery is owner-owned and belongs with Story 13.6 assistive verification.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: Coming back online clears the polite status text and then restores server copy in the same turn, and it is unverified whether assistive technology announces that intermediate blank.
  evidence: BH45-04 (maybe-false, would be medium if true): `fc-connectivity.js` calls `publish("", online:…)` and then `present()` synchronously. A browser assistive-technology check of one offline-to-online transition would show whether the polite node announces the empty string.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The Test-only read-proof refresh counter is not asserted when the tenant scope changes during reconciliation.
  evidence: VG45-01 (medium): `RefreshProjectionForProofAsync` returns before incrementing `_readProofAttempts` and `_readProofCount` when the captured scope is no longer current. Existing tests call `ReadProjectionForProofAsync` or click through a stable scope, so deleting that return would still pass. The untested branch only updates the sample proof button.

## Deferred from: code review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 46)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: After a silent blank status revision, the next announcement switches the status node from aria-live off to polite in the same render that inserts its text, and it is unverified whether assistive technology speaks that first message.
  evidence: EC46-08/VG46-O1 (maybe-false; medium if true): commit 29c95846 adds a SilentRevisions entry for every blank Cancel (`SurfaceAnnouncementCoordinator.cs:394`), so `FcSurfaceStatus.razor:7` renders aria-live="off" after background rows retire "No X available." A browser assistive-technology check of that withdrawal followed by an operator Retry would settle it. Same class as BH45-04.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The push-style direct LoadedAction breaking change has no versioned migration-guide edge and no breaking release signal.
  evidence: BH46-02 (medium): D4 put the breaking-change note only in `docs/how-to/test-generated-components.md` and in the generated XML docs. `docs/migrations/*.md` edges need an owner-chosen fromVersion/toVersion. The Story 13.4 commits are `fix(...)`, so semantic-release would publish a patch, and dropped results leave IsLoading set with no diagnostic.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: A zero-field inline command that fails before acceptance shows no visible outcome beside its trigger; the outcome is only spoken.
  evidence: AA46-02/EC46-04 (medium; decision D6 accept-and-defer, 2026-10-12): the hidden form renders in `display:none` (`CommandRendererEmitter.cs:992`), and the renderer-owned status node (`:987`) is now `fc-sr-only`. This matches baseline `7dd5f7cf`, where these outcomes were neither visible nor spoken. Accepted commands surface in `FcPendingCommandSummary`. Visible placement in toolbars and grid row-action cells is owner-owned visual design; route it to the owner and Story 13.6 visual/assistive verification.

## Deferred from: code review of spec-13-4-announce-projection-and-command-state-without-noise.md (2026-10-12, iteration 47)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: A non-grid projection may keep its stale label after a successful refresh that reuses the same result correlation.
  evidence: BH47-11 (maybe-false; medium if true): non-grid `FreshnessIdentity` is `state.LastResultCorrelationId` (`RazorEmitter.cs` stale-notice attributes). The browser stale marker clears when that attribute changes. A production non-grid reload that succeeds without a new correlation would settle whether the label stays.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-4-announce-projection-and-command-state-without-noise.md`
  summary: The release workflow still executes an older Hexalith.Builds commit than the Builds submodule.
  evidence: BH47-12 (medium): `.github/workflows/release.yml` pins `360a2b9c4e96809365a7de785be9a68152d5ac28`, and `references/Hexalith.Builds` is `608c164c3637240fed2dd92dbfdaaf581ba9846d`. Changing either value is a release-policy decision this announcement story was required to preserve.

## Deferred from: code review of spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md (2026-10-12)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: A direct entry-aware `FcNewItemIndicator` (`SharedStatusOwner=false`) inserts its exclusive live region in the same render as the cue, so AM-21 may land in a just-inserted region.
  evidence: BH-4 (maybe-false; medium if true): `FcNewItemIndicator.razor:16-21` renders `FcSurfaceStatus` only once `_scopeResolved` is true, and the claim publishes one `Task.Yield()` later. Blazor Server can apply both batches back to back, contradicting the AM-31 "the live region exists before its text arrives" rule (`FcPageTabs.razor:40-41`). Generated grids use the persistent shared node and are unaffected. An assistive-technology or accessibility-tree browser check of a direct cue would settle it.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: `ProjectionFallbackRefreshSchedulerTests.ReadyReplayBehindNewlyStalledReplayStillStartsWithinBudget` is intermittently flaky.
  evidence: VG-O3 (pre-existing): it failed once in a full default-lane run (`readsB` was 1, expected 2, at `ProjectionFallbackRefreshSchedulerTests.cs:1036`) and passed 3/3 in isolation. The Story 13.5 diff does not touch the scheduler.

## Deferred from: code re-review of spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md (2026-10-12)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: After any silent revision, `FcSurfaceStatus` changes `aria-live` from `off` to `polite` and renders the next message in the same update, so that message may not be spoken.
  evidence: RR-BH-4b (maybe-false; medium if true): `FcSurfaceStatus.razor:9,124` binds `aria-live` to the per-message `_suppressSpeech`. This is the pre-existing silent-revision design (restores, replays, reactivation and handoff), not specific to the 13.5 fix delta. Settle it with NVDA, JAWS and VoiceOver on a silent restore followed by a new message.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: No migration note tells adopters that generated `FcNewItemIndicator` cues no longer render `role="status"`, `aria-live`, `aria-label` or the "New item" copy.
  evidence: RR-BH-12 (pre-existing, introduced by `99d31eda`): `docs/reference/components/datagrid.md` describes the change, but `docs/migrations/` has no entry. Host styles or tests that select those attributes break on upgrade. It needs the target release's migration file.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: Confirm that exposed fresh-row status mutations are spoken once by supported assistive technologies.
  evidence: BH-9 (maybe-false; medium if true): the browser observer counts exposed DOM revisions, not human-heard speech. Story 13.6 owns the still-open manual assistive-technology sign-off; dated NVDA, JAWS, and VoiceOver runs would settle the claim.


## Deferred from: Story 13.5 resumed build review (2026-10-15)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: Restore Story 13.8's canonical sprint-tracking key after its pre-existing committed spelling change.
  evidence: F-BH-1/F-EC-2/F-VG-O2: Git blame attributes `13-8-a-e9-app-1-accept-the-completed-fresh-row-live-prrevokwg` to the human's pre-run commit `9a64a112980fd49441689fd0a3c41dd2ab88148d`. It prevents lookup by the declared `13-8-a-e9-app-1-accept-the-completed-fresh-row-live-proof` identity; this run preserves the unrelated committed change.
  status: done
  resolved: 2026-11-21
  resolution: The tracker uses the canonical live-proof key. Story 13.8 retains its done status and the sprint generator reports zero orphaned rows.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes.md`
  summary: Separate the sprint-status last_updated and project header comments and correct the malformed date.
  evidence: F-BH-2: the pre-run human commit `9a64a112980fd49441689fd0a3c41dd2ab88148d` introduced `# last_updated: 2026-10-124# project: frontcomposer`. The authoritative YAML fields remain readable; preserve the committed text here and handle this independent metadata cleanup separately.
  status: done
  resolved: 2026-11-21
  resolution: The header fields occupy separate lines and the last_updated comment matches the validated tracker timestamp.

## Deferred from: code review of spec-13-5-preserve-fresh-row-meaning-across-visual-and-data-changes (2026-10-15)

- `FcNewItemIndicator.Dispose` resolves `FreshRowAnnouncementLedger`/`ISurfaceAnnouncementCoordinator` via `IServiceProvider` at teardown; if a host disposes the scope provider before the renderer this throws `ObjectDisposedException` (unverified medium). Would settle: confirm Blazor Server/WASM/bUnit disposal order, or cache the services at first use.
- Five `references/Hexalith.*` gitlinks (Builds, EventStore, Memories, Parties, Tenants) moved inside the 985d3e70..HEAD range outside the Story 13.5 Code Map; pre-existing workspace movement, owned by their own dependency stories.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R01: keyboard boundary fallback.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/specs/responsive-accessibility.spec.ts:574` — The fallback manually wraps after an unprevented Tab and unchanged boundary index; a handler that refocuses the last button without preventDefault is accepted. The retained isolated probe reproduced the trap three times. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R02: pseudo opacity.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:631` — Pseudo opacity is checked only for zero; sample() receives no fractional pseudo alpha. The retained black border at .01/.1 opacity reports21:1. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R03: SVG graphics inventory.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:602` — The selector accepts path/polygon/circle/rect only. A passing rectangle masks an unmeasured low-contrast ellipse/line/polyline/use. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R04: zero-width stroke.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:605` — Sampling fill/stroke opacity never tests stroke-width. A fill:none, stroke:black, stroke-width:0 rectangle is reported as meaningful21:1 icon paint. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R05: filter and blend paint.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:535` — background() rejects background images and fractional group opacity but not filters/blending. brightness(0) can make white text black-on-black while its computed color still reports21:1. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R06: effective glyph fill.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:600` — Text nodes use textCss.color without the effective -webkit-text-fill-color. White glyph fill over white with color:black is falsely measured as21:1. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R07: nonancestor background layers.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:531` — background() composites ancestors only. An opaque black positioned sibling underneath black glyphs is absent from the reported white background. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R08: ancestor opacity in geometry.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:285` — focusGeometry skips a visual whose own opacity is0 but does not reject opacity0 ancestry; its contour can be reported visible in an invisible group. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R09: descendant obstruction.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:371` — related() exempts every descendant through contains(element,candidate); an opaque child extending across the target and ring is skipped by occlusion measurement. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R10: generated text inventory.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:592` — The text traversal samples actual text nodes/input content, not pseudo generated text. A low-contrast ::before label disappears beside a passing paragraph. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R11: collapsed negative-spread shadow.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:238` — outerShadows discards collapsed spread only at zero offset. A10px offset with -100px spread draws no pixels yet geometry/contrast pass; retained screenshots were identical resting/focused. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R12: unchanged shadow layer.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:625` — audit.changed qualifies a changed complete shadow list; all layers, including a permanent black layer, are then sampled. Appending an invisible white layer can produce a false focus pass with identical pixels. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R13: inset pseudo border adjacency.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:631` — Pseudo border samples always pass outside=true. A black border wholly inside a black control is compared against white ancestry and reported21:1 despite identical resting/focused pixels. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R14: placeholder opacity.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/helpers/responsive-accessibility.ts:589` — Placeholder sampling reads the pseudo color but not its separate opacity; an opacity.1 black placeholder on white is reported21:1. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

- source_spec: `spec-13-6-complete-automated-accessibility-coverage.md`
  summary: Story 13.6 evidence-hardening R15: Settings delayed vendor return regression.
  evidence: Medium, verified during gate reconciliation; `tests/e2e/specs/responsive-accessibility.spec.ts:236` — Pre-verified regression gap: the held actual Fluent25ms callback test opens palette only. Settings coverage ends at initial origin return; removing its vendor-return suppression has no equivalent delayed-operator-movement regression. Unchanged preceding helper/test code; not repaired in the current scheduler/visual diagnostic continuation. Details and reproducers: `evidence/story-13-6/2026-10-16-completion/gate-reconciliation/review/triage.md`. Broader accessibility certification remains open.

## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility (2026-10-16)

- `EventStoreCommandClient.cs:418` `await Task.Run(cancellation.Dispose)` still awaited; may not remove stall (maybe-false, medium if true). Settle via EventStoreClientTests :1246/:1361.
- `fc-datagrid.js` `observeRowMetrics` document-wide MutationObserver forces layout on any class/style change (maybe-false, perf). Settle with multi-grid profile.
- `fc-focus.js` detail tracker eviction at 32; `FcExpandedRowHiddenBanner` imports JS module every render (low).
- `AccessibilityScenarioControls.razor` `SetConnection` may await cancelled/stale `_pageCompletion` (Counter fixture only).
- `fc-shell.css` forced-colors override of `--colorNeutralForeground1..4` vs no-Fluent-theme-redefinition rule (maybe-false).
- Hidden zero-field feedback (`_hiddenOutcome`) is not cleared on scope change; verify a tenant switch recreates the renderer before adding a clear (decision 2026-10-16, no code change).

## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility pass 2 (2026-10-16)

- AE-01..03 real 400% zoom unperformed; keep as manual/owner evidence.
- No assertion that only labelled grid/tab regions scroll horizontally (`tests/e2e`).
- Keyboard-cycle proof limited to palette/settings; `verifyKeyboardCycle` boundary resume uses programmatic focus.
- 320px reflow loop skips clipping check unless text spacing is on.
- `Essential` target exception has no validation beyond non-empty strings; stale exceptions pass because `used.add` runs for conforming targets.
- Scope-change cancellation/clearing untested (Decisions 1 and 2); no fr-culture `RetryAfterSeconds` assertion.

## Deferred from: code review of spec-13-6-complete-automated-accessibility-coverage (2026-10-16)

- Evidence validator may report a false "Duplicate state evidence" when a CI retry passes after a failed first attempt wrote `ae-state-*.json` (`tests/e2e/scripts/a11y-state-evidence.mjs:32`). Unverified, medium if true; check whether Playwright keeps the failed attempt's output dir under `retries: 2`.
- Firefox/WebKit are not run through `validate:a11y-artifacts` in CI, and `test:a11y` is Chromium-only. Already disclosed in the spec.
- WebKit forced-colors cells are uncovered (media-rule-only). Engine limitation, disclosed in the spec.
- Evidence-hardening Mediums R01–R15 remain open, per the spec's triage log.
- 13 failing browser cases (12 Firefox/WebKit visual, 1 Chromium dark Settings focus return) remain open.

## Deferred from: code review of spec-13-6-complete-automated-accessibility-coverage (2026-10-16, follow-up pass)

- In-form warning body renders `Detail ?? EntityLabel ?? fallback` so blank/whitespace Detail yields an empty message bar (`CommandFormEmitter.cs:2049`); hidden path already guards. Pre-existing; fix needs SourceTools snapshot re-verify.
- No `fr` assertion for `RetryAfterSeconds` (key parity or rendered French text).
- Firefox/WebKit not in CI `test:a11y`; `validateStateEvidence` pinned to chromium.

## Resolution evidence: spec-13-6-close-automated-verification-gaps (2026-10-16)

These appended dispositions supersede only the named automated gaps; all historical entries above remain intact. Candidate `sha256:2ad017457f917b89770f291b2deea9c451af0779afd45748478d8010a0e6bef9`; [dated evidence](evidence/story-13-6/2026-10-16-gap-closure/report.md).

- R01: implemented; three-engine registered regression passes. Reject application refocus after an unprevented boundary Tab; inspect actual focus calls and focus events.
- R02: implemented; three-engine registered regression passes. Composite fractional pseudo-element opacity; .01/.1 fail and opaque paint passes.
- R03: implemented; three-engine registered regression passes. Inventory ellipse, line and polyline; SVG use remains explicitly unsupported and fails closed for pixel evidence.
- R04: implemented; three-engine registered regression passes. Exclude zero-width SVG strokes; an actual 2px stroke supplies the positive control.
- R05: implemented; three-engine registered regression passes. Reject filter, backdrop-filter and blend composition for pixel evidence; simple unfiltered paint passes.
- R06: implemented; three-engine registered regression passes. Measure effective glyph fill, including authored webkit text fill; system color replacement is capability checked.
- R07: implemented; three-engine registered regression passes. Reject positioned unrelated sibling background composition for pixel evidence; removing the layer supplies the positive control.
- R08: implemented; three-engine registered regression passes. Exclude invisible ancestor groups from focus geometry; visible ancestry passes.
- R09: implemented; three-engine registered regression passes. Measure opaque descendant obstruction across the target/ring. Fluent native contained parts and unshifted normal-flow tabs retain actual ownership.
- R10: implemented; three-engine registered regression passes. Inventory generated meaningful text, with generated-content opacity and effective glyph fill.
- R11: implemented; three-engine registered regression passes. Exclude collapsed negative-spread shadows regardless of offset.
- R12: implemented; three-engine registered regression passes. Compare individual changed shadow layers and exclude permanent or fully hidden layers.
- R13: implemented; three-engine registered regression passes. Compare inset pseudo borders against the control paint; unsupported straddling composition fails closed.
- R14: implemented; three-engine registered regression passes. Composite placeholder opacity before measuring contrast.
- R15: implemented; three-engine registered regression passes. Exercise the full dark toolbar→palette→Settings sequence, hold the actual Fluent 25ms callback, and preserve a later operator Tab. Native close resets modal input tracking for the current reservation on each reused host opening.
- Reflow, nested scrollports, stale/Essential exceptions: ordinary and spaced clipping are checked; only labelled grid/tab scrolling is accepted; target evidence mirrors finite dimensions and applicable exception traits. The reproduced 48px rail overflow is fixed through Fluent IconOnly and has a two-width regression.
- Blank ordinary warning and French retry: existing localized fallback covers whitespace title/body; rendered en/fr tests preserve retry guidance and values.
- Scope clearing/cancellation/speech: real tenant/user shell remount tests drain held dispatch and inspect old/new announcement surfaces; browser scope cases and held missing-detail generation checks pass.
- Retry artifact ambiguity and Linux engine coverage: authoritative final test/run/engine/retry outcomes and attachment bytes prevent pooling; negative tests include failed-first successful-retry, incomplete/mixed matrices and stale capability ownership. Linux CI validates each engine/run; Windows checks remain.
- Settings initial/native return and delayed Fluent callback: complete dark toolbar→palette→Settings journey passes in all engines, including held actual callback and later movement; reused host openings bind the current reservation.
- Polling full-Shell timeout: deterministic test-only synchronization correction preserves original budgets; single-worker before 3/3 failures, after 3/3 passes, configured Shell 3693/3693.
- Still open: twelve preserved Firefox/WebKit visual comparisons; Windows execution; Linux WebKit actual forced-palette paint; manual AT/heard speech/actual 400% zoom/physical devices; OI-16, G-4, FLUENT-APP-1, Product and separate live-backend approval. No overall story completion is claimed.

- source_spec: `spec-13-6-close-automated-verification-gaps.md`
  summary: Validate system-snapshot PNG integrity and bind snapshot bytes to the authoritative attempt.
  evidence: Build finding BH12 reproduces acceptance of nonempty non-PNG files; the pre-existing snapshot guard checks only name, same-directory identity and size. Add real PNG positive fixtures and corrupted/foreign snapshot negatives before claiming byte-level snapshot integrity.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-close-automated-verification-gaps.md`
  summary: Add automated effective Counter resource configuration coverage for explicit Test AppHost runs and Development/publish exclusion.
  evidence: Resumed review R-VG02 verified that FrontComposerUiAppHostTests checks Program.cs strings while normal Playwright starts Counter directly; changing the AppHost ConfirmDelayMs value would evade both. Current Test startup is executed evidence only; reusable coverage needs an AppHost configuration/launch harness.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Profile document traversal in row-metric observation on a representative multi-grid page.
  evidence: `observeContent` scans the document on scheduled measurements, but no profile shows whether this causes user-visible cost; a representative scrolling and rerender profile would settle it.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Make the committed bmad-loop agent hook executable path portable across workstations.
  evidence: `.codex/hooks.json` invokes `/home/administrator/.local/bin/bmad-loop`, which is user-specific; the hook is an agent-context file outside Story 13.6 and the baseline already used absolute paths.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Verify mixed-height virtualized scrolling does not leave a user-visible spacer error when an unseen taller row enters view.
  evidence: Review BH03 found that row metrics use materialized rows; no representative scroll trace establishes whether an unseen tall row causes visible incorrect spacing before remeasurement.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Extend full forward and reverse keyboard-cycle proof to destructive confirmation, abandonment, filter and view overlays.
  evidence: Review BH07 verified that the existing full-cycle browser helper is used for palette and Settings, while the other existing overlay journeys do not establish every stop and both boundaries.
- source_spec: `/home/administrator/projects/hexalith/frontcomposer/_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Verify reduced-motion behavior during a live reconciliation-marker transition.
  evidence: Review BH08 found a vacuous CSS-cue inventory; the current three-engine fixture now proves the three class rules under reduced motion but does not trigger the live reconciliation marker.

## Deferred from: Story 13.6 final gate rerun review (2026-10-18)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-rerun-browser-dotnet-gates.md`
  summary: Check whether a real second restore call can replace a pending native-dialog focus origin.
  evidence: Review BH-02 identified a possible focus reservation collision, but no production double-disposal sequence was established. Settle with a reproducible caller sequence before changing the focus owner.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-rerun-browser-dotnet-gates.md`
  summary: Check whether a supported browser can throw from deferred focus and retain focus-return listeners.
  evidence: Review BH-04 identified an exception cleanup path, but no reachable supported-browser focus exception was shown. Settle with a concrete browser reproduction.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-rerun-browser-dotnet-gates.md`
  summary: Define and enforce a Story 13.6 evidence-packet size threshold if an owner requires one.
  evidence: Review BH-09 found no threshold in tracked guidance or validator scripts. The final packet occupies 1,199,053,461 bytes by `du -sb`; size-gate disposition remains open pending a documented limit.


## Resolution evidence: Story 13.6 artifact-size reporting (2026-10-18)

The prior final-gate BH-09 entry's statement that no tracked threshold exists is superseded. `tests/e2e/scripts/validate-a11y-artifacts.mjs` already enforces 50 MiB (52,428,800 summed file bytes) per configured output root. That is distinct from a cap on the aggregate historical evidence packet. The retained final results root contains 103,254,316 file bytes and its HTML root 87,959,744, both over the existing limit; the read-only replay also rejects the retained packet. The field-layout result documents these measurements and preserves the limit and failed proof. This reporting correction does not close either packet's artifact-size gate or introduce an aggregate-history cap. See `evidence/story-13-6/2026-10-18-field-layout/prior-artifact-validation.log` and `13-6-accessibility-result.md`.


- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-restore-generated-field-description-layout.md`
  summary: Reduce duplicate Playwright HTML/results attachment retention without losing failed evidence or weakening the existing per-root size gate.
  evidence: Blind review F07 confirmed the pre-existing reporter pipeline duplicates 77,599,141 bytes across 126 attachments. The retained field-layout browser roots occupy 78,296,904 and 79,731,410 bytes, each over 52,428,800. Their failed proof remains intact; the final focused follow-up is small but cannot replace the broader gate. A bounded storage/reporting design and rerun are required before this size gate can close.


## Partial resolution evidence: Story 13.6 system-snapshot authority (2026-10-18)

The prior BH12 entry's authoritative-attempt portion is resolved by `spec-13-6-bind-state-screenshots-to-playwright-attempts.md`. State PNGs now have a unique path-backed final-attempt attachment and matching nonempty bytes; 18 Node tests cover substitution, state/engine/test/retry ownership, empty/unreadable files and WebKit without images. Candidate-bound final replay accepts all 116 rows per engine, using the separately attributed WebKit capability report. See `evidence/story-13-6/2026-10-18-attempt-ownership/verification.json` and the current result. PNG decoding/integrity beyond byte ownership remains open. The older oversized packets and separate duplicate-retention follow-up remain failed/open; current bounded roots fitting 50 MiB do not close them.

## Resolution evidence: Story 13.6 system-snapshot PNG integrity (2026-10-18)

The remaining PNG-decoding portion of BH12 is resolved by `spec-13-6-validate-state-screenshot-pngs.md`: matching owned bytes must pass bounded chunk/checksum, complete zlib-stream and pixel decoding checks. Genuine RGB/RGBA, grayscale, indexed, 16-bit and Adam7 fixtures pass; matching non-PNG, truncation, corrupt chunks/streams, missing/extra pixels and invalid/oversized headers fail. The original corruption regression is retained red; the final 21-test Node suite passes. Read-only replay of the retained hash-bound three-engine packet accepts all 116 rows per engine; WebKit is still its attributed media-only case, not actual forced-palette coverage. See `evidence/story-13-6/2026-10-18-png-integrity/source.json`, `state-replay.json` and the current accessibility result. Historical raw proof is unchanged. Artifact-size failures, duplicate retention, visual/catalog decisions and human/platform/owner gates remain open; no new browser execution or story completion is claimed.

Review follow-up for the PNG-integrity resolution adds a separate 33,554,432-byte expanded-data decoding ceiling and finishes with 24 passing tests. The frozen, hash-bound baseline replay of those final regressions records 19 passed / 5 failed; the earlier warm-up red source identity was not captured and its log is diagnostic only. Reviewed source identity and final state replay are `evidence/story-13-6/2026-10-18-png-integrity/source-reviewed.json` and `state-reviewed.json`. All nine review findings have individual dispositions in the bounded spec; four low-impact encoder/ancillary-metadata conformance suggestions were rejected and the decodability scope is explicit. No new deferred implementation obligation was added.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Verify whether row-metric resize observations retain detached virtual-window descendants (unverified medium).
  evidence: observeContent registers each materialized descendant without explicit unobserve until disposal; a pinned-engine detached-node/heap and callback trace across repeated windows is needed to establish material retention or delivery cost. No measured leak is claimed.

- source_spec: `spec-13-6-make-browser-accessibility-verification-repeatable.md`
  summary: Verify delayed Settings entry cannot leave Fluent focus restoration active before containment registration (unverified medium, pre-existing).
  evidence: Settings entry-before-containment order is unchanged; the normal real journey passes. Settle using the actual Settings component with delayed entry completion, native Escape, operator Tab and vendor return callbacks.

- source_spec: `spec-13-6-make-browser-accessibility-verification-repeatable.md`
  summary: Verify owned dialog return remains correct when Fluent initializes its native shadow dialog after containment registration (unverified medium).
  evidence: Fluent schedules native initialization from connectedCallback, while containment may cache a host before native cancel/close listeners attach. Establish observable operator harm with delayed real initialization after the new permanent vendor-slot guard.

## Deferred from: code review of spec-13-6-stabilize-remaining-automated-verification.md (2026-10-18)

<!-- Originally after DW-2006 -->

## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-10-18, pass 3 `src/` + `samples/Counter`)

- Zero-field inline `FluentStack` `ChildContent` lambda uses outer `seq++` (maybe-false, unverified medium): settle by asserting the trigger button keeps focus/identity across a hidden-outcome re-render.
- `HandleRowMetricsAsync` drops density-mismatched heights while JS marks them acknowledged (maybe-false, unverified medium): settle by switching density on a wrapping-row grid and asserting `data-fc-grid-item-size` converges.
- Hidden-form rejection uses `announce:false` into an `aria-live="off"` bar (maybe-false, unverified medium): confirm exactly one speaker.
- `FcExpandedRowHiddenBanner` dispose-during-render and stale same-key `focusReplacementHeading` (maybe-false, unverified medium): bUnit dispose-mid-import and two consecutive missing episodes.

## Deferred from: code review of spec-13-6-make-browser-accessibility-verification-repeatable (2026-10-18)

- `fc-focus.js` `containDialogFocus` attaches native `cancel`/`close` listeners only if the shadow `<dialog>` exists at registration (maybe-false, unverified medium): settle by asserting the dialog exists at registration on each engine, or resolve it at event time; the faked-close test is null-safe and passes vacuously.


- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-reconcile-completion-evidence-and-tracking.md`
  summary: Resolve the historical Story 13.7 commit attribution blockers before completion; owner is the FrontComposer repository maintainer.
  evidence: The strict original-story validator rejects delivery commit 7f57da411c3abf8e1d459d0611c49632c07393a7 as unmapped and commit ee9762e6c74914ccd33ec1d2caf322bdc21a10b4 as interleaved with 11 unrelated CI/release paths. The maintainer must choose and authorize a repository-policy-compliant attribution/history repair; this documentation follow-up does not authorize rewriting published history or changing validator policy. Retry the original-story strict validator over its preserved b9e1490cfe1c51406d3c8d4dc213971d06911a24 baseline through HEAD after the repair and its transition commit; only exit 0, reconciled inventory and passing verification permit completion. Until then the original spec and sprint stay in review.
  status: done
  resolved: 2026-10-20
  resolution: The maintainer selected option A, the dedicated code-only authorization in 6ea6c8b793669c0f577a5a22dab8ba0446f3ff6c. The unchanged original-story strict command exited 0 before the done transition over preserved baseline b9e1490cfe1c51406d3c8d4dc213971d06911a24, reconciling all 46 inventory paths; original delivery owns 44 paths and the mixed commit owns only five Testing paths while its 11 unrelated paths stay unowned. Validator tests passed 212 with the same two skips. No history rewrite, baseline movement, or manual status bypass was used. The original spec Verification section records the approved repair and exact results; the strict command is rerun through the transition commit before the final handoff.

<!-- Originally after DW-2016 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Align the pre-existing 4.7.0 package-validation baseline across quality.yml and Contracts.UI/SourceTools governance tests.
  evidence: R5-B1/E1: Directory.Build.targets and Contracts.UI now select 4.7.0; quality.yml line 628 and exact assertions at Contracts.UI.Tests/PackageBoundaryTests.cs:67 and SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs:963 retain 4.6.0. These bytes predate this run. Owner: FrontComposer release/CI maintainer; close after focused governance tests and package-validation lane pass against the published baseline.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Close the existing generic-token and unlabelled-JWT export gap in failed AppHost diagnostic receipts before publishing those artifacts.
  evidence: R5-B3, verified high: _export_failure_diagnostics reuses a scanner that misses a generic token JSON key and unlabelled JWT. A temporary synthetic apphost-smoke.json was exported with zero rejected files; quality.yml uploads diagnostics with always(). Owner: FrontComposer CI/security maintainer; close after real export-path redaction regressions and upload-boundary validation pass. No real credential was used or uploaded during this review.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Bound DNS resolution for anonymous localhost AppHost requests by the same request/phase deadline.
  evidence: R5-E2: json_request only numerically resolves credential-bearing URLs before urllib. The reviewer delayed DNS by 0.20 s and observed a 0.207 s anonymous request with timeout=0.02. Owner: FrontComposer AppHost/CI maintainer; close after a delayed anonymous-DNS regression proves the deadline and cleanup reserve are retained.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Preserve LoadPageEffects named-argument source compatibility while retaining the restored binary constructor.
  evidence: R5-E4: supplying userContextAccessor while omitting the previously optional timeProvider/localizer now yields CS7036 because the seven-parameter overload requires them. This was introduced by an intervening Shell compatibility commit before this run. Owner: FrontComposer Shell maintainer; close after the old source call compiles and both constructor/DI compatibility tests pass.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2025.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Verify structured runtime-log credential context at the written diagnostic artifact boundary.
  evidence: R5-V1 pre-verified regression gap: the log capture test throws before successful structured processing and sanitizer tests bypass _safe_resource_log_events. Scanning Message alone would retain a State.ClientSecret value interpolated into an unmarked Message. Owner: FrontComposer CI/security maintainer; close after structured/multiline log export tests preserve safe events and suppress credential canaries.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Reconcile the stale pre-existing AppHost diagnostic exception-output test with the structured JSON summary.
  evidence: R5-V2: python3 -m unittest discover -s tests/eng -p test_pact_provider_apphost_smoke.py -k failure_log_capture fails 1/1 at line 3202, expecting logs unavailable: RuntimeError instead of diagnosticExceptionType JSON; exact output is /tmp/fc137-round4/review-existing-diagnostic-test.log. Owner: FrontComposer CI maintainer; close after this focused test and its contract-artifact lane pass without weakening cleanup or redaction assertions.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Retain bounded sanitized stderr from failing Aspire describe/log commands in runtime diagnostics (pre-existing, medium).
  evidence: R7-B7: _capture_runtime_diagnostics records stdout and return codes only; the parent synthetic runtime returns explanatory stderr which never appears in the written packet. Owner: FrontComposer AppHost/CI maintainer; close with a failing-command diagnostic artifact assertion that retains useful detail while excluding credential canaries.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Keep oversized Aspire JSON log collection parseable before bounding retained diagnostic events (pre-existing, medium).
  evidence: R7-B8: SmokeRuntime.command truncates aspire logs output to its tail before _safe_resource_log_events parses JSON. A 5,017,010-byte synthetic logs envelope exceeds the 4,194,304-character bound and yields available=false, losing all events. Owner: FrontComposer AppHost/CI maintainer; close with an oversized-output regression and a bounded parseable collection strategy.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Remove stale exported AppHost console diagnostics when the current run has no console source (pre-existing, low).
  evidence: R7-B9: _export_failure_diagnostics removes receipt destinations before probing sources, but leaves apphost-smoke.redacted.log untouched when its source is absent. A parent synthetic probe retains prior-run bytes. Owner: FrontComposer AppHost/CI maintainer; close after repeated-export cases prove current-run ownership of every exported diagnostic.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Verify runtime diagnostic resource projection and malformed/oversized collector behavior (pre-existing, medium).
  evidence: R7-B10: tests search finds no assertions on _resource_diagnostic_state listener projection, process metadata, resource/state filtering or malformed records; existing capture tests assert receipt/cleanup behavior instead. Owner: FrontComposer AppHost/CI maintainer; add actual Aspire-shape and anonymous endpoint-filtering assertions. Successful structured credential-context capture is already independently covered by the R5-V1 deferred entry.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-7-provide-reusable-ux-assertions-for-adopters.md`
  summary: Redact credential-shaped log categories at the runtime diagnostic artifact boundary (pre-existing, high).
  evidence: R7-E3: _safe_resource_log_events exports a regex-valid Category and removes it from the context sent to _sanitized_diagnostic_text. A synthetic ClientSecret category survives as metadata and reaches the always-uploaded runtime diagnostics. Owner: FrontComposer CI/security maintainer; close with category/context/Message artifact-boundary redaction regressions. Only synthetic data was used; no artifact was uploaded.

## Deferred from: code review of spec-13-8-accept-the-completed-fresh-row-live-proof.md (2026-10-20)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-8-accept-the-completed-fresh-row-live-proof.md`
  summary: Give the three Story 9.8 AppHost-fallback residuals (complete dependency rebuild, structured invocation results, serialized-log redaction policy) a ledger identity and owner, and reconcile them with the later source-graph build mode (pre-existing, low).
  evidence: R2-B3: the items exist only in `spec-9-8-prove-composed-and-live-epic-9-acceptance.md` frontmatter and PRD §12.1 "Accepted residuals" with no DW ID or owner; `c6068f59` (2026-10-01) added `isolated-no-build-after-source-graph-build`, which rebuilds the full AppHost graph for current tooling. Story 13.8's frozen Never-list forbids closing them, so reconciliation belongs to a separate planning/residual pass.

<!-- Originally after DW-1984 -->

## Deferred from: Story 13.9 Fluent UI V5 decision (2026-10-21)

<!-- Originally after DW-1987 -->

## Deferred from: Story 13.9 review (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-9-decide-the-exact-fluent-ui-v5-posture.md`
  summary: Identify target-identity evidence for the mounted production-router tests when preparing Fluent re-decision.
  evidence: Pre-existing `Hexalith.FrontComposer.slnx:63-65` excludes UI.Tests from Release, while Quality Gate 3a executes the Release solution. Story 13.2 documents this Debug/source-only host boundary. Quality/Test must disclose which mounted-router proof ran or was separately dispositioned when presenting DW-1985 evidence; a green Quality result alone does not assert execution of this excluded project. The frozen 13.9 owner requirement and historical proof remain unchanged.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-9-decide-the-exact-fluent-ui-v5-posture.md`
  summary: Record retention or explicit disposition of the hosted browser evidence before its artifacts expire.
  evidence: Pre-existing `.github/workflows/quality.yml:955,1048` retains accessibility/browser artifacts for 14 days; run 39554582583's 2026-10-21 artifacts can expire on 2026-11-04. Quality/Test should identify the run attempt and artifact identities and either retain the necessary evidence through an approved existing evidence path or explicitly record its expiry and the need for fresh proof. The run URL preserves job metadata, not permanent screenshots, reports or traces. This negative decision and OI-4/FLUENT-APP-1 remain unchanged; no evidence is copied or promoted by this entry.

## Deferred from: Story 15.1 review (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-1-restore-current-artifact-integrity-validation.md`
  summary: Resolve pre-existing checked-task basename evidence attribution that depends on unrelated dirty paths.
  evidence: Story 15.1 review BH-01 reproduced identical behavior in HEAD and the candidate: an empty-list story claiming add `owned.txt` loses its checked-task evidence error when notes/unrelated/owned.txt is dirtied. The missing-File-List diagnostic remains stable; check_checked_tasks intentionally accepts basename shorthand from all discovered paths.
  status: done 2026-11-23
  resolution: Basename shorthand now uses listed or explicitly classified paths. A dirty path with the same basename still needs an exact match. See `spec-checked-task-evidence.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-1-restore-current-artifact-integrity-validation.md`
  summary: Escape artifact paths in pre-existing checked-task diagnostics.
  evidence: Story 15.1 review BH-02 reproduced a raw U+2028 artifact-path separator from check_checked_tasks in both HEAD and the candidate, while the repaired File List diagnostic escapes it. Cover both lacks-evidence and deferred-nonexistent-path branches.
  status: done 2026-11-23
  resolution: Both failure messages use the shared Git-path formatter and have source-line assertions for an artifact name containing U+2028. See `spec-checked-task-evidence.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-1-restore-current-artifact-integrity-validation.md`
  summary: Extend pre-existing repository artifact-to-queue reconciliation beyond the maintained Epic 11 corpus.
  evidence: Story 15.1 review BH-06 reproduced a done Story 15.1 artifact beside a review sprint row returning no global failures; parse_repository_story_artifacts filters non-Epic11 identities in unchanged code. Define the supported maintained corpus before extending parsing, uniqueness, lifecycle, and action associations.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Verify and redact the pre-existing stock ErrorBoundary logging path for customization faults.
  evidence: Baseline 099299cb5da4ec1ffa3b19cc0387f06d5bbb7634 already mounts stock ErrorBoundary in all three customization hosts; the framework default OnErrorAsync logs the original exception independently of sanitized host warnings. Existing tests capture host loggers only. Add IErrorBoundaryLogger coverage and a separately scoped logging correction; Story 15.2 panels remain payload-free.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2027.

## Deferred from: code review of spec-15-2-reconcile-component-and-page-pattern-documentation.md (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Include the Level 4 fault-fallback template host in the stock ErrorBoundary logging correction.
  evidence: Code review of dfa06286 found FcProjectionViewOverrideHost.RenderLowerLevel mounts FcProjectionTemplateHost inside Level 4 ErrorContent; a throwing fallback template's original exception reaches IErrorBoundaryLogger through that host's stock boundary (FcProjectionViewOverrideHostTests asserts Received(templateThrows ? 2 : 1) without inspecting content). Same pre-existing mechanism as the Story 15.2 BH-02 deferral; the host-boundary correction must cover this nested path and assert the fallback exception text is absent.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2027.

## Deferred from: code review round 4 of spec-15-2-reconcile-component-and-page-pattern-documentation.md (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Remove planning IDs from Shell component XML documentation published in the DocFX API reference.
  evidence: Round-4 review (R4-B13) found the round-2 rewrite cleaned only the Markdown parameter tables; source XML docs still publish D12, D13, AC8 D19, D22, H4, UX-DR7, UX-DR30 and Story 4-3/4.4/9-5 references (e.g. FcProjectionEmptyPlaceholder.razor.cs:57, FcFormAbandonmentGuard.razor.cs:68, FcColumnPrioritizer.razor.cs:62, FcProjectionLoadingSkeleton.razor.cs:26, FcStatusBadge.razor.cs:32, FcExpandedRowHiddenBanner.razor.cs:49, FcExpandInRowDetail.razor.cs:37/58, FcDestructiveConfirmationDialog.razor.cs). Pre-existing source documentation outside the Story 15.2 delta.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: State in the migration guide that AddFrontComposerDevMode() has no effect with the Release NuGet Shell package.
  evidence: Round-4 review (R4-B9) found docs/how-to/migration-guides.md:31 recommends services.AddFrontComposerDevMode() without the Shell-assembly DEBUG and DI IHostEnvironment prerequisites now stated in customization.md; the #if DEBUG registration body is compiled out of the published package. Migration guidance belongs to Story 15.3.

## Deferred from: code review round 5 of spec-15-2-reconcile-component-and-page-pattern-documentation.md (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Confirm whether the Debug-lane artifact name needs a `run_attempt` suffix to survive a job re-run.
  evidence: Round-5 review (R5-B1) found `.github/workflows/quality.yml:1193` uploads `name: debug-gated-test-results` with no `-${{ github.run_attempt }}` suffix. The repo convention (Story 11.25 EH-01; the browser and successor-candidate pins at CiGovernanceTests.cs:433,4337) suffixes new artifacts, while the main `test-results` upload does not. Unverified medium: upload-artifact v4+ returns 409 for duplicate names within a run, but the re-run-attempt case was not confirmed. Settle it by re-running one failed `debug-gated-tests` attempt on GitHub, or from the upload-artifact v7 documentation.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Correct the `FcPageLayout.Mode` XML documentation that DocFX publishes as "a bare `<FcPageLayout>` is a no-op".
  evidence: Round-5 review (R5-B12) found `src/Hexalith.FrontComposer.Shell/Components/Layout/FcPageLayout.razor.cs:23-26` still says no-op, but `OnAfterRender` applies the mode on every render and overrides an existing constrained mode, as the corrected docs/reference/components/page-patterns.md row now says. Pre-existing source XML outside the Story 15.2 File List; pick it up in the same source-XML pass as the round-4 planning-ID deferral.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Make the Gate 2b `build-and-test` pin reject job-level `if:` conditions anywhere in the job.
  evidence: Round-5 review (R5-V2) found `StoryArtifactValidatorGate_IsBlockingAndExact` (tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs:220-224) checks for `if:` only in the text before `\n    steps:`. YAML key order is free, so a job-level `if:` after the step list would skip the blocking job while the pin stays green. Pre-existing pin outside this delta; it has the same blind spot as the R5-V1 Debug-lane patch.

## Deferred from: code review round 6 of spec-15-2-reconcile-component-and-page-pattern-documentation.md (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-2-reconcile-component-and-page-pattern-documentation.md`
  summary: Make `FcLifecycleWrapper` Start over deliver `WrapperInitiatedNavigation = true` to `FcFormAbandonmentGuard` before it navigates.
  evidence: Round-6 review (R6-E7+B1) found `OnStartOverClicked` (src/Hexalith.FrontComposer.Shell/Components/Lifecycle/FcLifecycleWrapper.razor.cs:732-742) sets `_wrapperInitiatedNavigation = true` and calls `Nav.NavigateTo(Nav.Uri, forceLoad: true)` in the same handler, with no render in between. Microsoft's Blazor navigation docs state "Calling NavigateTo always invokes the handler" (forceLoad does not bypass `NavigationLock`), and the guard reads the cascaded flag before its first await (`FcFormAbandonmentGuard.razor.cs:165`). So an edited form past `FormAbandonmentThresholdSeconds` in Syncing gets the abandonment warning instead of a reload, and the wrapper comment "forceLoad:true bypasses NavigationLock anyway" is false. Pre-existing (Review 2026-04-17 P3) runtime behaviour outside the Story 15.2 documentation delta. Settle and fix it with a bUnit or Playwright Start-over case on an edited form past the threshold, for example by rendering the flag before navigating or by giving the guard a direct bypass.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2024.

## Deferred from: code review of spec-15-1-restore-current-artifact-integrity-validation.md (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-1-restore-current-artifact-integrity-validation.md`
  summary: Require a nonempty File List for done dispatch artifacts in repository integrity mode.
  evidence: Round-2 review found nine done `route: dispatch` specs without any File List heading at `9b8cbf28`, including Epic 11's `spec-11-25-current-eventstore-release-identity-and-evidence.md`, while `python3 eng/validate-story-artifacts.py` passes. Story 15.1 restored Story 11.32 only. Define how one-shot routes and historical artifacts are handled before enforcing this corpus-wide.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-1-restore-current-artifact-integrity-validation.md`
  summary: Escape story and artifact paths at remaining validator report sites.
  evidence: Round-2 review reproduced a raw U+2028 story path in the unrelated-dirty notice at `eng/validate-story-artifacts.py:1631`; repository-integrity messages such as lines 712, 791, and 903 also format raw `relative_to(root).as_posix()` paths. Extend the existing BH-02 checked-task escaping item with fixtures that combine unsafe story paths and documented unrelated paths.

## Deferred from: code review of spec-15-3-align-migration-and-classification-guidance.md (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md`
  summary: Fail closed with sanitized inspect diagnostics for unsupported JSON sidecar root and entry shapes.
  evidence: Story 15.3 review BH-7 verified that DiagnosticFileReader.Read calls TryGetProperty on primitive roots or non-object array entries, which throws InvalidOperationException outside the existing JsonException/IO/access catches. CliApplication does not catch that exception. The reader is unchanged from baseline bf40b9276f440646e753a0636854595cc7d0affc. Add focused primitive-root and non-object-entry regressions and an explicit sanitized rejected-shape policy; the current story corrects documentation and the separately approved symlink guard only.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md`
  summary: Confirm whether non-link Windows reparse points inside a project are refused as links by the migration write-safety check.
  evidence: Story 15.3 post-commit review CR-D1 (unverified; medium if true). `PathUtilities.HasLinkedPathSegment` (src/Hexalith.FrontComposer.Cli/PathUtilities.cs:39) refuses any `FileAttributes.ReparsePoint`, which also marks OneDrive Files-On-Demand placeholders, deduplicated files and mounted folders, not only symlinks and junctions. On Windows, check `File.GetAttributes` and `FileSystemInfo.LinkTarget` for a placeholder under default placeholder compatibility; if it reports ReparsePoint, test `LinkTarget is not null` (or the reparse tag) instead.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md`
  summary: Fail closed with sanitized migrate output for unsupported JSON sidecar root and entry shapes.
  evidence: Story 15.3 post-commit review CR-D2. `MigrationDiagnosticSidecarReader.Read` (src/Hexalith.FrontComposer.Cli/MigrationDiagnosticSidecarReader.cs:41) calls `TryGetProperty` on a scalar root, and `IsManualMigrationDiagnostic` does the same on non-object entries. A probe with a `42` sidecar under `obj/Debug/net10.0/generated/HexalithFrontComposer/` made `migrate` exit 134 with an unhandled `InvalidOperationException`, no report, and a raw stack trace. The reader is unchanged from baseline bf40b9276f440646e753a0636854595cc7d0affc. This is the migrate counterpart of the inspect `DiagnosticFileReader` deferral (BH-7); fix both readers with one `ValueKind` policy and focused regressions.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Verify and correct overlapping route-focus import ownership.
  evidence: BH-1/EC-1: baseline and current awaited import can overwrite the first module when two renders overlap; compiled probe at /tmp/fc-edge-import-xyv699j0 observed disposal counts 0/1. Preserve the completed R-1 held-import/disposal fix; prove acquisition and cleanup across overlapping renders before changing ownership.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2020.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Assess owner-scoped cancellation of already queued route-heading browser work.
  evidence: BH-2: unchanged fc-focus.js:869–1040 retains MutationObserver/timers/input guards after IJSObjectReference disposal, which baseline already did. Reproduce delayed heading appearance after component removal and preserve co-mounted owners before selecting a cancellation protocol.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Verify pending palette confirmation when the final focus owner is removed.
  evidence: BH-3, potential medium unverified: UnregisterFocusOwner does not settle pending tasks, but baseline disposal already invalidated callbacks and ResetForScopeChange clears confirmations. A composed removal without replacement or scope reset must demonstrate the claimed indefinite await before choosing cancellation semantics.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Preserve ordinary migration targets when a symlink alias precedes them.
  evidence: BH-4, preserved external Story 15.3: ProjectDocumentLoader canonical GroupBy keeps First before WriteSafetyPolicy rejects links. An A.cs symlink followed by target Z.cs can report successful apply with zero edits and leave the obsolete identifier. Cover both Compile orders in the owning CLI follow-up.
  status: done
  resolved: 2026-10-22
  resolution: Ordinary targets stay eligible when a symlink alias is also included. Documents are grouped by lexical full path, so the alias is skipped and the ordinary file is the safe fix in either Compile order. `MigrationCommandTests.MigrationPrefersOrdinaryTargetOverItsSymlinkAlias` and `MigrationRetainsOrdinarySourceWhenLinkedAliasSharesItsCanonicalTarget` pin that behavior. Recorded by the Story 15.3 round-4 review (R4-A7).

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Avoid source-identifier collisions in migration catalog literal tokenization.
  evidence: BH-5, preserved external Story 15.3: Get-MigrationCatalogEdges maps literals to valid __literalN identifier strings, so real same-named identifiers can select unrelated literal values; isolated reviewer probe returned a false edge without failures. Preserve token kinds or a collision-free representation and regress the exact case.
  status: done
  resolved: 2026-10-22
  resolution: Fixed by Story 15.3 resumed review R2-BH-3/EC-1 in 05dec310: catalog extraction no longer accepts real identifiers as generated literal tokens. The `literal-token-collision` case of `MigrationCommandTests.MigrationPublicationParityRejectsDriftWithDeterministicRelativeDiagnostics` regresses the exact `__literal0..2` collision. Recorded by the Story 15.3 round-4 review (R4-A7).

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Recognize unrelated C# character literals in migration catalog extraction.
  evidence: BH-6/EC-4, preserved external Story 15.3: the tokenizer omits character literals; an unrelated double-quote character declaration makes valid catalog extraction fail. Both reviewers reproduced the case. Extend the owning extraction regression rather than modifying the Epic 13 repair.
  status: done
  resolved: 2026-10-22
  resolution: Fixed by Story 15.3 resumed review R2-BH-4/EC-2 in 05dec310: the tokenizer recognizes character literals. `MigrationCommandTests.MigrationPublicationParityAcceptsTheCatalogAndIgnoresUnrelatedInitializersAndComments` keeps an unrelated `private const char DoubleQuote` declaration in the passing fixture. Recorded by the Story 15.3 round-4 review (R4-A7).

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-13-retrospective-follow-through.md`
  summary: Assess bounded child-process deadlines for supported historical replay.
  evidence: BH-10, potential medium unverified: version, npm restore and audit calls have no wrapper timeout. Reproduce a stalled supported child in an isolated fixture, choose practical budgets and prove process-tree cleanup on supported OSs before adding a timeout mechanism; no observed stalled replay or new deadline policy is claimed.

## Deferred from: Story 15.3 resumed independent review (2026-10-22)

- source_spec: `spec-15-3-align-migration-and-classification-guidance.md`
  summary: Bound recursive migration discovery when project directories contain cyclic directory links.
  evidence: Resumed Story 15.3 review R2-BH-2 and an independent parent CLI probe found that two directory links back to the project root prevent a report within three seconds (reviewer timeout: eight seconds). ProjectDocumentLoader.Expand uses recursive Directory.EnumerateFiles before link write-safety checks and is unchanged from baseline bf40b9276f440646e753a0636854595cc7d0affc. Separately prune linked directories/cycles during discovery and regress ordinary files, explicit linked targets, and process termination; preserve the approved minimal write-safety fix.

## Deferred from: code review of spec-15-3-align-migration-and-classification-guidance.md round 4 (2026-10-22)

- source_spec: `spec-15-3-align-migration-and-classification-guidance.md`
  summary: Migrate projects whose own directory is a symlink or junction instead of silently dropping every document.
  evidence: Story 15.3 round-4 review R4-V3/E2/A1. Three independent Release-CLI probes: `LinkedApp/Acme.App.csproj` (a directory link to the real project) returned exit 0 with changed 0, skipped 0, unchanged 1, while the real path and a linked strict ancestor returned changed 1. `ProjectDocumentLoader.EnumerateGlob` compared `PathUtilities.Canonical(projectDirectory)`, which resolves the directory's own link, with `Canonical(file)`, which resolved only a final-segment link.
  status: done
  resolved: 2026-10-23
  resolution: The pinned branch's ancestor-resolving `PathUtilities.Canonical` now walks parent links, so a project directory that is itself a link and its documents share one path space. `MigrationCommandTests.MigrationAllowsProjectWhoseDirectoryIsALink` pins dry-run and apply.

## Deferred from: Story 15.3 resumed review (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md`
  summary: Bound default-glob source discovery around directory links and cycles before migration safety filtering.
  evidence: R2-BH-3 reproduced Loop pointing to its project directory yielding 40 redundant skipped entries because ProjectDocumentLoader.Expand recursively traverses linked directories before WriteSafetyPolicy runs. The recursive enumeration is unchanged from baseline bf40b9276f440646e753a0636854595cc7d0affc. Add deterministic default-glob/cycle coverage and avoid traversing refused linked directories without changing ordinary source discovery.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-3-align-migration-and-classification-guidance.md`
  summary: Add the Shell extension namespace import to the 9.1-to-9.2 migration New Code snippet.
  evidence: R2-BH-9 verified that AddFrontComposerDevMode is declared in Hexalith.FrontComposer.Shell.Extensions while the full New Code snippet imports only Microsoft.Extensions.DependencyInjection. That snippet is unchanged from baseline bf40b9276f440646e753a0636854595cc7d0affc; include the missing using and validate the complete example under its documented host prerequisites.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2022.

## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-10-23, pass 6)

- `background()` in `tests/e2e/helpers/responsive-accessibility.ts` assumes every fill from an out-of-flow box's containing block upward is behind it; an absolute box placed outside its containing block (negative offsets, non-top-layer `top:100%` menus) is composited against that fill (pre-existing, medium). Settle with a non-top-layer menu fixture outside a filled containing block, then extend the inside/disjoint fill test beyond the containing block.

## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-10-23, pass 7)

- `background()` in `tests/e2e/helpers/responsive-accessibility.ts` composites every non-escaped ancestor fill without geometry. This extends the pass 6 containing-block entry above: in-flow text overflowing a zero-height filled ancestor is a probe-confirmed false pass (15.46:1 against black for text actually on white, about 1.4:1) (pre-existing, medium; R7-A3, R7-B10, R7-E8). Settle with an in-flow overflow fixture plus the non-top-layer menu fixture, then apply the inside/disjoint/empty fill test to in-flow and containing-block layers.
- `13-6-accessibility-result.md` does not record the reduced-motion reconciliation sweep's sub-3:1 non-text classification or the UX follow-up it permits (low; R7-A2). Covered by the open Story 13.6 Evidence task; record after the pending R7-A1 sweep-premise decision.

## Deferred from: evidence storage simplification review

- source_spec: `_bmad-output/implementation-artifacts/spec-evidence-storage-simplification.md`
  summary: Quality build-and-test is red on main because `eng/dependency-graph-policy.json` pins `FsCheck.Xunit.v3` 3.5.0 while the Builds catalog has 3.6.0, and `CiGovernanceTests.ToolchainPins_MatchApprovedDotnetAndAspireVersions` expects `Aspire.AppHost.Sdk/13.6.1` while the AppHost uses 13.6.3.
  evidence: Quality failed on main at 4a4051c2, 6f6eb898, 2d92bb1a and adc0dbe2 (2026-10-23); `InfrastructureGovernanceTests.CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds`, 8 `tests/eng/test_dependency_graph.py` cases and the ToolchainPins fact fail on inputs the evidence simplification did not change. Until fixed, no Quality run reaches a passing Gate 2c provider link for G-3.

## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-10-24, pass 8)

- The generated zero-field form's scope-unavailable branch (`CommandFormEmitter.cs:567`) calls `focusAttemptedControl(_formDomId + "-submit")`; in the inline zero-field renderer that button is inside `<div style="display:none">` (`CommandRendererEmitter.cs:1005-1006`), so the call cannot focus anything, while every other blocked reason focuses the visible trigger (`AttemptedControlId = _triggerButtonId`, `:998`) per Decision 2 "keep trigger focus" (medium; R8-B1, R8-V2). Reason: pre-existing Story 13.3 behavior (`b3744b3e`); only Safari-style pointer activation is affected, so settle it with a WebKit pointer-activation fixture before changing the generated form contract. Settle with a browser fixture that activates a scope-unavailable zero-field trigger by pointer in WebKit and asserts the focused element; if the trigger is not focused, pass the host's attempted-control id into generated forms and assert `triggerId` in `ScopeUnavailableIsVisibleWithoutDispatchOrHiddenFocusAndEachAttemptSpeaksOnce`.


## Deferred from: AppHost startup dependency graph review (2026-10-25)

- source_spec: `_bmad-output/implementation-artifacts/spec-fix-apphost-startup-dependency-graph.md`
  summary: Align direct external solution entries with the source-property vector before claiming source-graph coherence for solution-wide restore and no-restore builds.
  evidence: The independent review's isolated Debug `.slnx` restore exited 0 but selected packaged Commons.UniqueIds for EventStore.Contracts and packaged EventStore.Client/DomainService for Parties.Projections. External solution entry points bypassed FrontComposer's local properties before this repair, so this is a pre-existing limitation. The AppHost-entry restore and build are covered by the new regression; retain this separate solution-entry follow-up and add an isolated solution-restore/build regression when fixing it.

## Deferred from: code review of spec-15-4-correct-the-fluent-ui-v5-contingency-identity.md (2026-10-25)

- Git catalog reads in `eng/validate-docs.ps1:358` call `WaitForExit()` with no timeout. Unverified medium: the local `rev-parse`, `ls-tree`, and `show` commands were not shown to block. Settle by showing one of those commands waits on a prompt or lock while stdout and stderr are redirected.
- `Test-DocFxExclusion` calls `dotnet nuget locals` through `Invoke-Process` (`eng/validate-docs.ps1:503`) with no timeout when `NUGET_PACKAGES` is unset. Unverified medium: that command was not shown to hang. Settle by showing `dotnet nuget locals global-packages --list --force-english-output` does not return when that variable is unset.

## Deferred from: code review of spec-15-5-reconcile-the-published-compatibility-baseline.md (2026-10-26)

- HFC2122 still targets removal in 4.7.0 although the published 4.7.0 Shell package ships `FocusFirstColumnFilterAsync`: `removedIn: "4.7.0"` (`docs/diagnostics/diagnostic-registry.json:2512`), the `[Obsolete]` text "Removed in v4.7." (`src/Hexalith.FrontComposer.Shell/Shortcuts/FrontComposerShortcutRegistrar.cs:259`), `docs/diagnostics/HFC2122.md` and the message template all promise v4.7 removal. With the 4.7.0 ApiCompat baseline, any removal is now a CP0002 break that needs the intentional-break process (pre-existing, medium; Story 9-4 lifecycle, baseline advanced in `ee9762e6`). Settle by retargeting the removal release and its docs or approving the break.
- PRD OI-11 (`_bmad-output/planning-artifacts/prd.md:731`, also `:490`, `:621`) and the Story 15.5 AC (`_bmad-output/planning-artifacts/epics.md:3990`) still read "4.4.0 → currently v4.5.0" with OI-11 Open, although the published baseline is reconciled at 4.7.0 (medium; planning artifacts owned by PM/Release Owner, outside the Story 15.5 File List). Settle by recording the OI-11 disposition at epic acceptance.
- The `phase_build` docstring in `eng/release_prepublish.py:193` says the baseline packages are "currently 4.5.0" (pre-existing, low). Check `eng/workflow_source_closure.py` coverage before editing this release-chain script.
- `PLAN-INT-2` and `DOC-A`/`DOC-B`/`DOC-C` in `_bmad-output/implementation-artifacts/sprint-status.yaml:1044` and `:1067-1069` stay `proposed` although Stories 15.1–15.4 are done; only `REL-BASE-1` was reconciled (pre-existing since 2026-09-23, low).
- The regenerated `_bmad-output/implementation-artifacts/epic-15-context.md` dropped still-applicable details: "tenant/user values" from the mismatch/render-fault privacy rule (`epics.md:3912`, `:3917`), the Story 13.9 decision reference and the PRD §7 "Components + Icons 5.0.1 GA not approved" posture (low; agent-context file). Restore on the next context regeneration.


## Deferred from: Story 15.5 compatibility-baseline follow-up review (2026-10-26)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Verify existing-realm restart coverage when the concurrent Story 13.6 workload-identity amendment is complete.
  evidence: BH-F5 is unverified, medium if confirmed. The amendment in `spec-13-6-repair-hosted-verification-blockers.md` requires preserving existing users and clients, while its review snapshot matrix named only a fresh isolated realm. Its helper/tests were still being authored during this review, so a runtime defect is not established. Settle by inspecting the completed implementation and testing an existing realm across restart, including differing generated credentials and the existing service-account client. Story 15.5 does not own that amendment.

## Deferred from: code review of spec-15-5-reconcile-the-published-compatibility-baseline.md (2026-10-26, baseline 2c8e204c...5b8a8607)

- Publish mode still sets a JWT authority without workload client credentials (`src/Hexalith.FrontComposer.AppHost/Program.cs:24`). Pre-existing: `WithJwtBearerSecurity` already set the authority before this change, and the new credential call is run-mode only. A published EventStore still fails `ValidateWorkloadAssertionIssuerOptions` when that authority is set and client credentials are absent. EventStore's own AppHost supplies external parameters on the publish path.
- HFC2122 still promises removal in 4.7.0 (`docs/diagnostics/diagnostic-registry.json:2512`, `FrontComposerShortcutRegistrar.cs:259`). Pre-existing and already deferred above. This pass reconfirmed the member still ships against the ratified 4.7.0 baseline.
- Regenerated Epic 15 context dropped the tenant/user mismatch ban and the "Components + Icons 5.0.1 GA not approved" posture (`epic-15-context.md`). Deferred because the fix edits an agent-context file. Reconfirmed from the earlier deferral.
- The committed invalid-bearer result is still exit 1 (`13-6-accessibility-result.md:24`). Unverified, medium if confirmed: that record describes the pre-wiring run. Settle by running `eng/verify-apphost-invalid-bearer.sh` against `5b8a8607` and observing four completed 401/403 responses.
- Commit `62e3664c51c7cb7b9475728f3bf02a266d098fa7` is labelled Story 15.5 and contains only Story 13.6 paths. Already accepted on 2026-10-26. A repair would rewrite history, which that decision declined.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Require unique TRX ResultSummary and Counters elements in the Builds workflow report validators.
  evidence: "Review B5: the actual selected-Builds verifier accepts a passing first summary followed by a contradictory failed second summary. Existing upstream defect; exact-candidate qualification independently rejects duplicate summaries."
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Reject nonterminal pending and inProgress counters in successful Builds TRX reports.
  evidence: "Review B6: the actual selected-Builds verifier accepts pending=1/inProgress=1 alongside passing results. Existing upstream defect; exact-candidate qualification independently requires terminal counters."
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Pass an explicit end-of-options marker before optional Builds Aspire hook filenames.
  evidence: "Review E1: a valid root filename -e is treated as a Bash option and its hook is skipped with exit 0. bash -- -e executes it. FrontComposer leaves the Aspire job disabled; the defect belongs to the upstream optional hook path."

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Align the pre-existing optional Builds Aspire and performance restore graphs with their Release builds.
  evidence: Reviewed immutable CAD and derived695 domain-ci workflows still restore those two optional lanes without Configuration=Release before Release --no-restore builds. The active FrontComposer caller disables both lanes; the blocking-lane695 correction does not introduce their mismatch or establish their execution.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Reconcile confirmations received before command acceptance in the independently introduced optimistic feedback helper.
  evidence: R5-B1/E1: exact source subscribes after IssueCommand and has no initial connected read; a confirmation during the await leaves zero reads and a pending task. Introduced by external813b9c70 feature work, independently of CI adoption.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Keep presentation callback exceptions outside the optimistic helper command-failure boundary.
  status: resolved
  reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4
  reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 moves Revert/Rejected outside the command catch; exact-source reproduction and committed tests show one rollback, zero Failed calls and original callback propagation."
  evidence: R5-B2: a throwing Rejected callback is caught as a command exception, causing a second Revert and Failed callback; the copied-source reproduction reports two reverts and one command failure. External reconciler feature.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Suppress optimistic rollback and failure feedback when the command faults after caller cancellation.
  status: resolved
  reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4
  reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 adds the cancellation check in the generic command catch; exact-source reproduction shows only Saving and zero rollback/failure calls."
  evidence: R5-B3/E2: the generic exception path omits the cancellation guard and violates documented silent abandonment; independently reproduced against exact source. External reconciler feature.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Honor the fallback driver's per-read cancellation token in optimistic reconciliation.
  evidence: R5-B4: TryReconcileAsync ignores its argument and always uses the operation token; an already-canceled read token still reaches Reconcile. External callback contract, not introduced by CI adoption.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2017.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Give optimistic reconciliation a terminal outcome when its Reconciled announcement callback throws.
  status: resolved
  reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4
  reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 faults completion and tears down; exact-source reproduction propagates callback failure and disposes once. The separate fallback-predicate test gap is retained below."
  evidence: R5-B5/E3: done is set before Announce while the subscription discards the Task; an announcement exception prevents completion and suppresses subsequent reads. Independently reproduced external feature defect.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Unverified medium: establish the optimistic helper's caller callback dispatcher contract.
  evidence: R5-B6: ConfigureAwait(false) demonstrably loses the captured context, but no production consumer is present to establish renderer-affine callback behavior. Verify a real Blazor consumer after asynchronous IssueCommand or document/test dispatcher-wrapped adapters before choosing the owning feature fix.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Attempt browser-download module disposal even when operation cleanup times out.
  prior-status: partially-resolved
  reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4
  reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 guarantees disposal through nested finally. Remaining: cleanup TaskCanceledException still replaces an earlier transfer fault; exact-source reproduction verifies disposal once with original transfer failure lost."
  evidence: R5-B7/E4: TaskCanceledException from cancelDownload bypasses the following DisposeAsync and can replace a transfer exception; copied-source reproduction records zero module disposals. External download implementation from813b9c70/b633c07e.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2018.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Initialize typed-name accessibility when RequiredName mounts the editor after the first render.
  evidence: R5-B8/E6: the firstRender return guard prevents observeFieldAccessibility for a newly rendered editor; dynamic null-to-name is a valid parameter transition. External typed-name feature, not changed by CI adoption.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Associate caller-provided typed-name ConfirmationHelp with the native confirmation input.
  evidence: R5-B9: help renders without an ID while aria-describedby names only the separate Body. Domain-specific typing guidance is absent from the input description. External typed-name feature.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Refresh native description proxies when explicit references or external description text change.
  prior-status: partially-resolved
  reconciled_at: c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4
  reconciliation: "External c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4 observes external description text present at registration. Remaining: aria-describedby changes and new/replaced referenced elements do not refresh synchronization/subscriptions; native browser proof remains absent."
  evidence: R5-E5: the observer filters out aria-describedby and observes text only inside its root; external character-data changes are not covered by the document child-list observer. External fc-focus projection feature from5b6b55ca.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2019.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Verify actual optimistic state application and rejection rollback in feedback helper tests.
  evidence: R5-V1 pre-verified regression gap: all ApplyOptimistic fixtures are no-ops, so removing the production call leaves every assertion unchanged. Add observable mutable state and inspect it inside IssueCommand and after rejection; owning external feedback feature.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2023.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Verify a browser download initiated through the public C# download service.
  evidence: R5-V2 pre-verified integration gap: bUnit ignores operation IDs and browser tests call JS directly, so mismatched beginDownload/downloadStream IDs evade both layers. A service-triggered browser download must assert event, bytes and filename; owning external download feature.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Add real-browser proof of the typed-name shadow input's accessible description.
  evidence: R5-V3 pre-verified regression gap: component tests mock JS and existing browser cases never enter data-fc-description-proxy. Removing the native input association leaves current assertions green; owning external typed-name feature.

Aggregate Story13.6 review reproduction coordinates: reconciler command `dotnet run --project /tmp/fc-review-reconcile-sl70fu7_/repro.csproj --configuration Release --no-restore` and download command `dotnet run --project /tmp/fc-review-download-hticxexl/repro.csproj --configuration Release -p:NuGetAudit=false` each exit0 while printing the failing contract observations recorded in the adoption spec. Dispatcher-contract harm remains unverified; typed-name findings retain source-inspection/verification-gap attribution.

- source_spec: `spec-13-6-adopt-reviewed-ci-workflow.md`
  summary: Verify that fallback drivers observe terminal completion after reconciliation callback faults.
  evidence: C2-V1, source-inspected verification gap in independent external feature work. New callback-fault tests use a one-shot RunFallback that ignores the documented completion predicate. A fallback fixture consuming the predicate must terminate after throwing ReadFailed or Degraded announcements. No mutant test execution or new production defect is claimed.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2029.

Latest Story13.6 follow-up reconciliation at c2b925bae1c9b3bfa8c3a4698ad0104de02ed5a4: eighteen historical/current groups, three resolved, fifteen outstanding (including two partially resolved). R5-V3 additionally lacks browser assertions for c2's new external-description text observer. The exact-source feedback/download reproduction in `/tmp/fc-c2-feedback-reconcile-35_56cn9/` records source hashes, harness and successful-exit observations; hosted qualification remains separate.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-qualify-full-topology-readiness.md`
  summary: Add readiness-failure, pending-cancellation and awaited async-disposal regression cases for the independently published optimistic reconciler change.
  evidence: Review B10: tests/Hexalith.FrontComposer.Shell.Tests/Services/FcOptimisticReconcilerTests.cs covers delayed subscription success but not fault/cancellation while pending; FcOptimisticReconciler catch/finally paths exist. The four owning files are the preserved external 5af87f9e feature and remain equal to HEAD.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-qualify-full-topology-readiness.md`
  summary: Adopt subscription-readiness waiting in the selected Parties optimistic-reconcile adapter and test delayed real registration.
  evidence: Review V2 (pre-verified verification gap): references/Hexalith.Parties/src/Hexalith.Parties.UI/Services/OptimisticReconcile.cs omits WaitForSubscriptionAsync while PartiesProjectionSubscription registers asynchronously, so a fast accepted command can miss its only confirmation and remain Saving. Existing adapter tests use synchronous registration; ownership is the separately published 5af87f9e contract and selected Parties adapter.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-qualify-full-topology-readiness.md`
  summary: Align the Parties fallback driver with the shared reconciler lifetime contract and test connection followed by disconnect before confirmation.
  evidence: Review V3 (pre-verified verification gap): the shared reconciler invokes RunFallback once, but references/Hexalith.Parties/src/Hexalith.Parties.UI/Services/ProjectionFreshnessFallback.cs returns on connection and its tests assert that old behavior. A later disconnect therefore has no fallback restart. This is a distinct pre-existing adapter/contract mismatch in the external optimistic-reconcile work.

## Deferred from: Story 15.5 approved compatibility-baseline advancement (2026-10-29)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Exercise actual Aspire workload resource wiring and secret agreement in the Story 13.6 host-model tests.
  status: deferred
  owner: Story 13.6
  evidence: Reconfirmed pass-3 verification gap at `tests/Hexalith.FrontComposer.Shell.Tests/Integration/FrontComposerUiAppHostTests.cs:326`. `AppHostWorkloadWiringIsLocalAndUsesTheRenderedSecretParameter` reads `Program.cs` and asserts substrings; it does not build the Aspire resource model. Add an owning-story model check of the actual import directory, callback-supplied client secret and persistent-realm refusal. This is a source-inspected test gap, not a newly reproduced runtime failure. The approved 4.7.1 amendment excludes AppHost/runtime changes.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Separate the standalone invalid-bearer helper's lifecycle JSON from stderr and retain the Aspire child log.
  status: deferred
  owner: Story 13.6
  evidence: Reconfirmed pass-3 issue at `eng/verify-apphost-invalid-bearer.sh:94`: `aspire start --isolated --no-build --format Json` still redirects stdout and stderr together, then extracts from the first brace line. A JSON-shaped diagnostic can make ownership parsing fail closed. Follow the existing Epic 9 helper's separate `--log-file` approach and test a brace-prefixed stderr diagnostic while retaining exact owned cleanup and the four 401/403 checks. No helper/runtime change or new live bearer proof is claimed by Story 15.5.


## Deferred from: Story 15.5 full-history independent review (2026-10-29)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Install typed-input accessibility projection when RequiredName changes from null after initial render.
  evidence: Full-history review B1; FcDestructiveConfirmationDialog.razor.cs:126 returns for all non-first renders although RequiredName can mount a new input. The inherited accessibility observer is therefore absent for that transition. Owner: Story 13.6 dialog accessibility; runtime changes excluded by this approved baseline amendment.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Define and verify renderer dispatch for asynchronous optimistic-reconciliation presentation callbacks.
  evidence: Full-history review B2; FcOptimisticReconciler.cs awaits command/read/transport with ConfigureAwait(false), then invokes Action callbacks without dispatcher marshalling. Blazor adapters must marshal or can update UI off context. Owner: existing feedback routine; no baseline-amendment runtime fix is claimed.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Recover a connected reconciliation operation after its only confirmation read fails or remains stale.
  evidence: Full-history review B3; FcOptimisticReconciler.cs leaves completion pending after failed/stale reads, while the fallback wrapper suppresses polling whenever IsConnected is true. Without a second confirmation the operation waits until cancellation. Owner: existing feedback/reconciliation work.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Honor a fallback driver's per-read cancellation token in the reconciliation read.
  evidence: Full-history review B4; FcOptimisticReconciler.TryReconcileAsync(CancellationToken ignored) uses only the operation lifetime for gate/read; a driver cannot bound an individual read using its supplied token. Owner: existing feedback routine; no new runtime failure was exercised in this story.
  status: done 2026-12-04
  resolution: Duplicate tracking row closed by DW-2017.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Verify that disconnected fallback cannot mistake a pre-command current projection for operation confirmation.
  evidence: Full-history review B5; Unverified, medium if confirmed: the freshness enum describes a current projection, but domain mapping is caller-owned. Settle with a real adapter that returns Current for unchanged pre-command state and a disconnected-fallback test; no such adapter failure was demonstrated by this review. Owner: feedback/domain adapter work.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Associate caller-supplied typed-name confirmation help with the native input description.
  evidence: Full-history review B6; FcDestructiveConfirmationDialog.razor renders ConfirmationHelp in a paragraph without an ID; aria-describedby names only the body description. Owner: Story 13.6 accessibility; inherited runtime markup is outside this baseline amendment.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Require terminal authorized data or empty state after the second /tenants navigation in full-topology proof.
  evidence: Full-history review B7; full-topology-readiness.spec.ts:62-64 checks only focus and three absent selectors on the second navigation, unlike tenantSurface's stronger checks; a pending or other error surface can pass. Owner: Story 13.6 full-topology verification.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Exercise a real Blazor IFcBrowserDownloadService and DotNetStreamReference transfer through browser download and cancellation.
  evidence: Full-history review B8; browser-download.spec.ts fabricates the stream arrayBuffer object, while C# tests mock JS interop; neither covers the complete .NET/browser transfer seam. Owner: existing browser-download work; this is a verified coverage gap, not a new reproduced runtime defect.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Cover default values, nullability and property accessor/init contracts for feedback and download public APIs.
  evidence: Full-history review B9; FcFeedbackPublicApiTests records parameter types and accessor existence only. Those source-compatibility aspects can change without changing the snapshot; existing ApiCompat remains independently required. Owner: existing public-surface verification work.
  status: done 2026-12-04
  resolution: Tracked and completed by DW-2030.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Document feedback/download registration, ownership, cancellation, renderer dispatch and reconciliation fallback lifetimes for adopters.
  evidence: Full-history review B10; A repository docs search finds no AddFrontComposerFeedback, IFcBrowserDownloadService or FcOptimisticReconciler examples. Owner: existing feedback/download documentation work; the approved amendment changes only current compatibility guidance.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-published-compatibility-baseline.md`
  summary: Add an executable ordinary Tenants API receiver-policy binding regression before disposable overrides apply.
  evidence: Full-history review V1; Pre-verified gap: FrontComposerUiAppHostTests.cs:595 asserts source strings; replacing tenantsApiAccessControlConfigPath with the BFF policy at Program.cs:224 leaves those assertions satisfied. LocalReadinessTopology.cs:96 overwrites the binding, and the live suite is opt-in, so neither proves the ordinary resource selection. Owner: Story 13.6 AppHost verification; runtime changes excluded by this approved baseline amendment.


- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-repair-root-catalog-fallback.md`
  summary: Restore the historical E9-APP-1 to G-5/OI-1 mapping in Epic 13 agent context while preserving the later-candidate limitation.
  evidence: Independent review B8 verified that regenerated epic-13-context.md omits the prior explicit historical gate mapping; the build workflow defers fixes to agent-context files.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-repair-root-catalog-fallback.md`
  summary: Scope the agent-context prohibition on whole-owner and nested-source execution explicitly to the bounded Platform source projection.
  evidence: Independent review B9 found that epic-13-context.md names no owner in that restriction, which can be misread as excluding separately authorized Parties/Builds dependency validation; global trust and projection constraints must remain intact.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-correct-parties-shared-catalog-inheritance.md`
  summary: Assess the pre-existing Parties semantic-profile subset for a required Contracts.UI identity through its owning contract decision.
  evidence: Prior independent review B4 was held behind the now-resolved E1 intent loopback. Both current exact catalog paths build successfully, but the pre-existing profile required-name subset omits Contracts.UI; no broader future package-closure guarantee is inferred or profile change authorized by this repair.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-correct-parties-shared-catalog-inheritance.md`
  summary: Reconcile Parties' existing EventStore 3.128.3 property override with generic consumer-package authority under an owner-approved dependency decision.
  evidence: Prior independent review B10 retained the actual pre-existing generic-authority refusal and user-selected override. This repair preserves that pin and passing exact standalone proofs; it does not grant full Parties authority/CI acceptance or authorize an unrelated version change.

### Story 15.5 current catalog-object blocker

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
  summary: FrontComposer dependency-governance maintainers must resolve the missing exact catalog object blocking current local validation and hosted Quality.
  evidence: At source 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6, `python3 eng/dependency_graph.py --root . validate --commit 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6` exits 1 because `git ls-tree a9455fb3b57a65233020f4b3fc61426514521d7c -- Props/Directory.Packages.props` reports `fatal: not a tree object` in root Builds. Quality 40884129344 attempt 1 job 123483170149 fails InfrastructureGovernanceTests.CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds on the same lookup and skips Gate 4. Investigate approved exact-object acquisition/materialization while preserving committed selectors, active-policy guards and the no-nested-initialization boundary. Closure requires the ordinary committed-source graph command, hosted infrastructure gate and subsequent ApiCompat Gate 4 to pass at the repaired exact source; the earlier cde40df71ebcef6c6c74c25a5a5644bebef3fc17 activation pass is not a substitute.

### Story 15.5 current Testing catalog-version blocker

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-reconcile-the-activation-handoff.md`
  summary: FrontComposer package-test maintainers must reconcile Testing's localization-version expectation with the selected central catalog and rerun the affected CI tests.
  evidence: CI 40884129895 attempt 1 job 123483171783 at source 7319f44bcf02b67d7ee09a315ba8aa9c7251b1f6 reports two failures in tests/Hexalith.FrontComposer.Testing.Tests/PackageBoundaryTests.cs: CentralPackageVersion_Mismatch_ReportsExpectedAndActualBeforePackaging for Microsoft.Extensions.Localization.Abstractions, and CleanTemporaryConsumer_RestoresFromPackedNupkgs_WithoutRepoRelativeProjectReferences. The existing LocalizationAbstractionsVersion is 10.0.13, while the catalog and clean-consumer failure report 10.0.14. Preserve the catalog authority and fail-closed package checks; this handoff authorizes no dependency selection change. Closure requires the two existing cases, actual clean-consumer restore and blocking hosted CI lane to pass at the repaired exact source.


### Story 15.5 repair follow-up and preserved gates

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md`
  summary: Dependency-governance maintainers must reconcile the current root selector tuple through its separately approved projection-policy transition and obtain fresh hosted governance evidence.
  evidence: The authorized repair acquired exact missing Builds a9455fb3b57a65233020f4b3fc61426514521d7c without nested initialization. At 2fcb1e9b5802ed32fc387680c6e42369130e0384, ordinary committed validate and actual-parent push diff then both exit 1 with `consumer projection root source selectors changed`. Existing sealed root selector SHA-256 ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef / Builds 81225bcb6151c38ae891abd9110af17385e1b3b9 differ from current fabdab5dcd3946836a4fbd519875f58bf5ba374b96f1c071f15201cf9c428a38 / e38700b3a8de8ef57342688e9dfbbe3f573201ff. Guard, policy and dependency selections remain unchanged. The new explicit pre-governance preparation and its regressions pass locally; original catalog-blocker closure still requires passing actual graph, infrastructure, hosted CI/Quality and hosted Gate 4 at the repaired source. Local seven-library ApiCompat success is not that closure.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md`
  summary: Package-test maintainers must obtain blocking hosted CI for the repaired Testing expectation before closing its original deferred record.
  evidence: Localization expectation alone changed to catalog-selected 10.0.14; Testing's five boundary cases now pass, including the actual packed local clean-consumer restore/build. Contracts.UI's four boundary cases, all eight nupkg validations, both additional fresh package-only consumers and the unchanged seven-library ApiCompat lane pass locally. Hosted CI 40921392978 attempt 1 remains failed at pre-repair 2fcb1e9b5802ed32fc387680c6e42369130e0384; no later hosted pass or independent approval is inferred.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-repair-verification-blockers.md`
  summary: Workspace maintainers must resolve the existing npm self-link or qualify governance in a clean environment without changing the governance guard.
  evidence: `dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net10.0/Hexalith.FrontComposer.Shell.Tests.dll -class Hexalith.FrontComposer.Shell.Tests.Governance.InfrastructureGovernanceTests -class Hexalith.FrontComposer.Shell.Tests.Governance.CiGovernanceTests` exits 1 with 106 total, 104 passed and two failures. GovernanceBuildTrait_IsDeclaredOnlyInTheProjectTheHeavyLaneRuns follows the pre-existing tests/e2e/node_modules/node_modules symlink back to its parent and raises `Too many levels of symbolic links`; the other failure is the preserved selector seal above. This repair does not alter an unrelated dependency directory or suppress either test.


### Story 15.5 exact current policy prerequisite and clean-environment result — 2026-10-30

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: Dependency-governance maintainers must review and land the exact inactive projection-policy precursor before a later real event can pass under AD-12; the current request's passing-local-gates PR prerequisite remains unmet.
  evidence: Qualification source e7e892b6ed584501f6dd18e11acd299948c0113f and actual parent f3fef9f2dad49638521d7bc2fd3bf43c8056b516 share policy SHA-256 e9ad463b10e144c9117378c92f518306e914680e6ac9a2cc2542a9e8a07b5bd6, authorizing Platform b742b1b7a496ac72d6961ca6db5213d3df42d234 / Builds 81225bcb6151c38ae891abd9110af17385e1b3b9 / root digest ddf83f55971c78a6d265f46b3bc9d6364c1acf85cfc88ee5c3e60818c13f81ef. Current Platform a8e6276b512186b1e9e35160b8c150a50a17f789 / Builds 0b17f8022cdc23b8b242b000f5b2aa15580184ac / root digest b6534b18c7f4462366def97b1a0e5e79d1224e17c3543833de3042895dc4a40d is not that tuple. Both helper hashes and consumer configuration match, but raw inventory and 25 Builds.Tooling paths differ. Ordinary validate fails the candidate owner pin; actual-parent diff/catalog preparation fail base Platform 2cbb8a68d277bdd55e321972b8aa11ef015fc54e's owner pin. Candidate policy cannot authorize itself or its base; no policy/hash/guard/selector change or PR is made. Exact nine-selector tuples, source hashes and Git coordinates, commands and local/hosted results are in the supporting qualification record. No approval gate is inferred closed.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: The clean-environment alternative qualifies the self-link follow-up while preserving the failed governance and hosted closure conditions.
  evidence: At exact e7e892b6ed584501f6dd18e11acd299948c0113f, a separate clean worktree with exact root-declared dependencies, no copied npm directories and pinned npm ci runs 106 infrastructure/CI governance tests: 105 pass; only the owner-pin guard fails. GovernanceBuildTrait_IsDeclaredOnlyInTheProjectTheHeavyLaneRuns passes unchanged. Original npm contents are untouched and no nested submodule is initialized. The 427-case dependency suite passes with two skips; 60 release regressions, Testing 5/5, Contracts.UI 4/4, seven existing ApiCompat packs, eight package validations and both additional clean package-only consumer builds pass. Hosted CI 41023803195 attempt 1 passes its build/test job but fails dependency-governance job 123959451108 on the same actual-base projection guard; Quality 41023802429 attempt 1 job 123957050415 fails catalog preparation and skips infrastructure Gate 2b and ApiCompat Gate 4. Existing failed ledger records remain historical; Story 15.5 and REL-BASE-1 remain review. Concurrent a2ed597bfbf3e178928144963ad8c9cb63077b3c retains its reproduced strict no-match/unmapped/four-listed-unowned failure.

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: Retain the current Platform's exact nested Builds catalog obligation after authorized projection-policy activation.
  evidence: Independent review BH-3 identified that current Platform a8e6276b512186b1e9e35160b8c150a50a17f789 selects Builds 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9. Raw offline lookup in the clean root Builds store fails `git ls-tree 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9 -- Props/Directory.Packages.props` with `fatal: not a tree object`; no digest or remote unavailability is invented. After the separately reviewed inactive policy precursor lands, the existing bounded canonical-identity acquisition must prepare this exact metadata and ordinary validation must authenticate all in-boundary catalogs. Current active-base refusal remains unchanged. At 2026-10-30 08:20:37 UTC, Quality run 41023802429 attempt 1 is still in_progress overall but job 123957050415 has completed/failure; CI 41023803195 attempt 1 is completed/failure. The supporting record preserves full reproduction, named optional skips and checksum-addressed machine-local receipt retention without asserting hosted release-evidence durability.


### Story 15.5 inactive precursor candidate prerequisite — 2026-10-30

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: Parties maintainers must resolve the retained tracked catalog's inheritance violation before this precursor can satisfy candidate validation and the conditional draft-PR prerequisite.
  evidence: Four projection fields alone describe the reviewed committed tuple without changing dependencies or guards. Exact canonical root-Builds metadata acquisition resolved 1884a88ab80d3d0ae80c09a5ed9dfe23867d9fb9 locally (catalog SHA-256 fa3df877f1304db565456dd6c79da7d13ad2cff600fea94331ea093523568a10). Explicit candidate-policy validation at source b1d89648ae6feed1c89e48c265de013e1507fa97 exits 1 at Parties e2528a5d5853641f2b38e5e2e34bb02c0cc4be23's _bmad-output/implementation-artifacts/tests/five-reconciliation-and-migration-2026-10-28/retained-source-mapping/pinned-tree/Props/Directory.Packages.props (307 direct PackageVersion rows, SHA-256 48b3abca2eb67bc09bde33f3f0203e10fbca810614d0582852be4ab54294dc9d). The existing parties-catalog-v1 profile scans every committed .csproj/.props/.targets blob; no fixture exception exists or is added. This independent candidate refusal is outside the user's exception for expected actual-base refusal, so no draft PR is created. Owner-reviewed content/selection repair requires separately authorized work and fresh tuple review. Story 15.5, all independent approvals and a2ed597bfbf3e178928144963ad8c9cb63077b3c's strict attribution failure remain open; no delayed activation is claimed.


- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: Preserve the precursor's failed candidate governance separately from the explicitly permitted old-base refusal and require a fresh real-event activation only after owner-reviewed landing.
  evidence: At local committed precursor f75d774d281aa6d4764d9576597ff98ecfbaa3a7, ordinary validate fails Parties' retained tracked catalog, and clean infrastructure/CI governance reports 105 passed/1 failed of 106 on the same rule. The 427 focused Python cases pass with two optional skips. PR diff against actual remote main e7e892b6ed584501f6dd18e11acd299948c0113f, direct-parent push diff and acquire-catalogs each exit 1 at the existing Platform owner-pin guard. Only the latter expected actual-base refusal is permitted for this precursor PR; no draft/push occurs while candidate validation fails. Later owner-reviewed landing and activation remain prerequisites; no scratch descendant, candidate diagnostics or self-comparison substitutes for prior-base authority. Strict new-continuation attribution passes while a2ed597bfbf3e178928144963ad8c9cb63077b3c remains strictly failed. Existing approval dispositions and original baselines are unchanged.


- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: Reconcile the new external live-main tuple through renewed source/ancestry review before carrying the local precursor to a conditional owner-review PR.
  evidence: Read-only checks at 2026-10-30 09:34:14 UTC show remote main 65cc17f69f4d42a5a7e1a5f145c5e1c3090c4b15 and original-workspace merge HEAD 12dd17c92d023735ea77fe2840bee00581b851b9, recording Platform aa8c66edc782b1735539e60b2b949f7f4015e3e3 externally. The task preserves these commits and the unchanged checkout; its isolated precursor f75d774d281aa6d4764d9576597ff98ecfbaa3a7 remains on the reviewed b1/a8e tuple, with e7e892b6ed584501f6dd18e11acd299948c0113f merge base against new main. The live-base diff exits 1 on aa8c66ed's old projection pin before candidate or ancestry evaluation; candidate Parties validation is separately failed. No new tuple is authorized, no hashes silently refreshed and no initial-base receipt relabeled as live-main authority. New-main CI/Quality are still in progress at the observation time. No draft/push/merge or activation occurs.

<!-- Originally after DW-1989 -->

## Deferred from: resumed review of spec-15-5-prepare-the-inactive-policy-precursor.md (2026-10-30)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: Dependency-governance maintainers must qualify the externally advanced nine-selector tuple, acquire permitted exact catalog metadata and resolve its separately owned Parties catalog violation before an authorized successor can unblock Story 15.5.
  evidence: Resumed review BH-R1 reproduces Platform owner-pin refusal at FrontComposer dd575b67c82c377bd17c34fb3d14366277d2ac62; actual-parent diff fails its base before candidate semantics. Subsequent external f69562a2a1b0f11295278c4e715bbf7ecf2999f7 advances all nine selectors; ordinary validation now refuses Platform eba576951e61e9763341463516247dcbf8fc0b90 against the unchanged a8e6276b512186b1e9e35160b8c150a50a17f789 seal. Raw inspection confirms unchanged helper hashes but changed inventory/root selectors and root Builds 1160a3a7ddc0f4c6927456b5735a2963261016a0. Current nested Builds cc0db51b800be1d0d5badc3780395cfb5953d0f5 and parent 69701dfcf54cb9c69fc6cb0c51b031af8d218142 catalog objects are absent locally. Separately the existing inline-version predicate rejects selected Parties 8b0e23e437296691d0233fe86afc765063f9fef5's root Directory.Packages.props; DW-1988's retained-file failure also still applies there, masked because the root file is rejected first (corrected 2026-10-31: the identical retained blob dae4eaa21e728002a0304104327e5f4de8fff7c3 is present at 8b0e23e437296691d0233fe86afc765063f9fef5). Require renewed source/ancestry review, authorized owner-content/selection work, passing ordinary candidate and clean governance gates and the existing later-event activation process. The old three-scalar scratch preview is stale and unapplied; 93 focused tests and strict ownership at dd575 grant no authority over the new tuple. Preserve original baselines, user changes, all guards and independent approvals.

## Deferred from: code review of spec-15-5-prepare-the-inactive-policy-precursor.md (2026-10-30)

- Nine root selector bumps (f69562a2a1b0f11295278c4e715bbf7ecf2999f7, plus Platform eba57695→a185bfaa in e07e2f42605ffde307606f4ee027c382ef1e8aa4) have no executed Gate 2b–4a evidence. Quality 41097179475 and 41097863471 fail "Prepare exact governance catalog objects" on the Platform owner-pin guard and skip Gate 2c live EventStore provider verification, Gate 3a Shell/SourceTools and Gate 4 ApiCompat, so a real regression beneath the known guard failure would go unseen. Closing it needs separately authorized owner-pin seal renewal or Quality gate reordering; a local Gate 2c/3a run against the bumped tuple would give interim evidence (pre-existing/external, medium).
- Story 16.1 (`spec-16-1-capture-the-current-eventstore-runtime-tuple.md`) carries review findings rejected as outside Story 15.5's intent (precursor record BH-R4–BH-R10): no File List, no `--candidate` strict attribution, two vs three commit paths, run-vs-step pass wording, and no run-attempt/job binding for its planned tuple record. Route to the Story 16.1 owner (medium).
- Story 15.5 strict attribution fails `interleaved` for every candidate at or after e07e2f42605ffde307606f4ee027c382ef1e8aa4: that `fix: story 15.5` commit (on origin/main) also moves references/Hexalith.Platform eba57695→a185bfaa, which the precursor File List does not own; `--unrelated` cannot suppress it and the historical-owned recovery in `eng/validate-story-artifacts.py` is hardcoded to two Story 13.7 commits. Deferred (human decision): pushed history can't be rewritten and the validator has no per-commit exception outside Story 13.7; an authorized exception needs its own guard-change story (high).

## Deferred from: code review of spec-15-5-advance-the-published-baseline-to-4-7-2.md (2026-10-31)

- `.github/workflows/ci.yml:16-18` sets `concurrency: ci-${{ github.ref }}` with `cancel-in-progress: true`, so a later push to main cancels an earlier push's dependency-governance verdict. Observed on decbb195f1c010460530fde6b662a6118a83ee7c (the 4.7.2 seal change): CI 41182262969 was cancelled, and CI 41182438087 for 05f01d7265c064389419c3a9dc547114562235c7 used decbb195 as its event base. The seal transition's actual-base check never completed, yet the new seal became the active event-base policy. Pre-existing; changing ci.yml de-authorizes the release chain (pinned blob) and needs its own authorized change (medium).
- Focused strict `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-advance-the-published-baseline-to-4-7-2.md --candidate eacc218d431e198e1d48d83f3e4260c4dd53991b` exits 1: six later unrelated commits (5aeae9a9, d13fa361, 05f01d72, e9a0edd5, e08f0ef8, 126c43f6) touch listed paths (`CiGovernanceTests.cs`, `eng/dependency-graph-policy.json`) and are reported as unmapped story delivery commits. The global validator passes. Reconcile with `--base` and Documented Unrelated Changes on the next delivery that touches this spec (low).
- Advancing the published package-validation baseline has no maintained site checklist. One patch advance touches about 16 hand-maintained literals across 13 files (policy constant, two XML sites, six Quality workflow coordinates, five test files, the diagnostics README) plus a consumer-configuration seal recompute. `tests/eng/test_pack_release_packages.py:299` lagged from the 4.7.1 advance until 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 fixed it; that silent lag is the evidence, and the missing checklist remains (corrected 2026-10-31 by code review). A minor or major advance also moves the eleven `v4.7` release-line literals in `tests/eng/test_pack_release_packages.py`; its real-tree release-line test now derives its version from `PUBLISHED_BASELINE_VERSION` instead of a `"4.7.2"` literal (added 2026-11-01 by code review). The same advance moves the ledger's own release-line sites: `"currentRelease": "v4.7"` (`docs/diagnostics/compatibility-suppressions.json:3`), `ShouldBe("v4.7")` (`tests/Hexalith.FrontComposer.SourceTools.Tests/Diagnostics/DiagnosticRegistryTests.cs:701`) and the diagnostics README's "active `v4.7` ledger" (`docs/diagnostics/README.md:7`) (added 2026-11-01 by code review round 3). Pre-existing (low).

## Deferred from: round-3 review resolution of spec-15-5-prepare-the-inactive-policy-precursor.md (2026-10-31)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: RESOLVED 2026-10-31 — Commit a55960f5441239410107bda3d547b381fdfa6f3a moved root Builds a22b55f0a4f6d2aaa3a5ccc505896064ac595364 → bb1b71ebc2b966b50b974e624e55cf540ad8a29c and changed `Directory.Packages.props`/`deps.local.props` without renewing the Platform projection seals, which made main's dependency governance red at a55960f5 and 188d8b733090a83108bd006aaa9fa71cd9a5a2d8. Resolved before this entry landed: bf87ab6224979d7ba8a297b23365ec99db861cbf renewed all three fields, so no reseal remains to do (corrected 2026-10-31 by code review; filed as high).
  evidence: In a clean clone, `python3 eng/dependency_graph.py --root . validate --commit <sha>` exits 0 for 34d0afde14c43b6079208c47f95297d0cf99b51d and 126c43f670cfa3a36f31e9281271f54d8779b322, but exits 1 for a55960f5 and 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 with `consumer projection root source selectors changed`. A raw comparison shows three sealed fields drift at both: `root_selectors_sha256`, `builds_commit` (sealed a22b55f0, selected bb1b71eb) and `consumer_configuration_sha256`. All three match at 126c43f6. Only the first, in evaluation order, is reported. The actual-parent push diff fails at its base. Clean infrastructure governance fails only `CentralPackageVersions_WhenCatalogIsCentralized_AreInheritedFromPinnedBuilds` (108/109). Hosted failed-step logs for CI 41214552453/41215250922 and Quality 41215250572 (Gate 2b, one Shell.Tests error) show the same message, and Gate 2c–4a are skipped. Correction 2026-10-31: ancestor bf87ab6224979d7ba8a297b23365ec99db861cbf (`spec-requalify-selected-hosting-helper.md`) renewed `builds_commit` (a22b55f0 → bb1b71eb), `root_selectors_sha256` and `consumer_configuration_sha256` before this entry's delivery commit 6811bfd6ca47e3272c692288503c68552040df4c. `validate --commit <sha>` exits 0 at bf87ab62, 86e07bab, 51121f24 and 6811bfd6, and hosted CI/Quality succeed at 86e07bab (41223391369/41223391036), 51121f24 (41225916404/41225916043) and 6811bfd6 (41229072774/41229072509). The reseal's own CI 41223229013 and Quality 41223228512 were cancelled by cancel-in-progress, the pattern deferred above for decbb195. Later e442544ca2369a43c3e5244eb8005a551a713a77 fails ordinary validation for a different reason (Platform 03a099bba258c37a8f16c8b2e842ae842b1ad6d6 owner pin changed); this entry does not track that.
  status: done 2026-10-31
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: DW-1988's owners must decide whether the upstream Parties repair closes it; its Parties content prerequisite no longer fails, and the precursor PR criterion was overtaken by the unreviewed direct merge (medium).
  evidence: Parties d651173dc4b9b121217a28a97b3090ddf9e60960 removed the root Contracts.UI fallback and renamed the retained `…/retained-source-mapping/pinned-tree/Props/Directory.Packages.props` to `.props.snapshot` (same blob dae4eaa21e728002a0304104327e5f4de8fff7c3), outside parties-catalog-v1's .csproj/.props/.targets scan. FrontComposer fa30a34785b27a1a95903e35a7a1c1507426a5ab sealed Parties 6b8f0f8637c9a3bc7596794e2f819e5015e40e8e. The unchanged predicate rejects nothing at selected Parties 9e29b203e1c5af9d92ef8172a507843e6cb0e068. Precursor merge 92eff2e7b1b0f53631c53fa8284b466e202ae921 had no PR, and its f75d774d281aa6d4764d9576597ff98ecfbaa3a7 policy stays unreviewed. Closing DW-1988 needs an owner decision on the extension rename and on the remaining completion criteria; it is not inferred here.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: Owner acceptance of the unreviewed, directly merged precursor policy has no tracker, and no record names which committed policy may serve as the reviewed prior policy for a later activation event (medium).
  evidence: Per the 2026-10-30 human decision, the f75d774d281aa6d4764d9576597ff98ecfbaa3a7 policy that landed through 92eff2e7b1b0f53631c53fa8284b466e202ae921 with no PR is unreviewed, must not serve as a reviewed prior policy, and its owner acceptance stays open. Later seal commits 3725144b19cf3453fe1f607f9711c1d33743cc60 through 126c43f670cfa3a36f31e9281271f54d8779b322 replaced the projection row, but neither the precursor, the handoff nor the release ledger states their review status or the activation prerequisite they satisfy. Settle this through the owner/protection process; nothing is inferred here.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md`
  summary: Strict attribution cannot pass for any one Story 15.5 spec, because `eng/validate-story-artifacts.py` attributes commits by story ID rather than by spec, so each sibling 15.5 spec's commits are `interleaved` for the others (medium).
  evidence: `python3 eng/validate-story-artifacts.py --story _bmad-output/implementation-artifacts/spec-15-5-prepare-the-inactive-policy-precursor.md --candidate 188d8b733090a83108bd006aaa9fa71cd9a5a2d8` exits 1 on four 15.5-labelled commits. Only e07e2f42605ffde307606f4ee027c382ef1e8aa4 is covered by the existing high deferral. decbb195f1c010460530fde6b662a6118a83ee7c, eb1f0f7158b254dfacf460b2e30199ac8912944f and 188d8b733090a83108bd006aaa9fa71cd9a5a2d8 deliver the sibling 4.7.2 spec and its review, outside this File List. fc17308d969129edc461c451e16dedacf777b2b0 was interleaved until `sprint-status.yaml` joined the File List. `--unrelated` cannot suppress interleaving. A fix needs per-spec attribution or an authorized exception in the validator, which is a guard change.

## Deferred from: code review of spec-15-5-qualify-the-governance-transition.md (2026-11-01)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: RESOLVED 2026-11-01 — Main's dependency governance is red again on a Platform owner pin, and no deferral tracked it. e442544ca2369a43c3e5244eb8005a551a713a77 (`fix: submodules`, outside Story 15.5) moved six root submodule pointers without renewing the consumer source projection (high).
  evidence: `python3 eng/dependency_graph.py --root . validate --commit <sha>` exits 1 at e442544ca2369a43c3e5244eb8005a551a713a77 and c46c1fb540604f76ce6754437ba68c894007ca8f with `github.com/hexalith/hexalith.platform@03a099bba258c37a8f16c8b2e842ae842b1ad6d6: consumer source projection owner pin changed`. CI 41246730936 for e442544c failed, and c46c1fb5's CI 41250039661 and Quality 41250039403 inherit the same base. The corrected a55960f5 entry above says only "this entry does not track that". Every later push stays red until a separately authorized seal transition renews the Platform owner pin. That reseal push is itself a red seal transition, so release from a later non-seal commit. Resolution 2026-11-01 (E15R-AI-1, authorized seal transition): fdb61860e6eea6ce8f8bfb0bc3d6235406f7f222 resealed Platform 55592ec3, but that commit's nested Builds 74c1bc5ca68bc9856a5fa7d06323f60a0b48b604 and EventStore 9a962a1be8cdc0df814a63254eed0fca77328e54 were never published, so CI 41328585991 at dbc846fa still failed exact-object acquisition (`not our ref 74c1bc5c…`). 1a4761d831bf51edb8c55ca7eba1fa66932f96f0 moved every root submodule to its latest main and resealed the Platform row (owner 4c43913231b54214b40574d02ce5ed5ed30c470d, Builds 17616d439b36957a7c5da078e293e598bb339790); 4436dd53643e3b9a8de121f231303744a51cb0f1 then advanced EventStore and Tenants and 78ba5c24cdad39bb3cf7b6b7926dadfaebd5670b renewed `root_selectors_sha256`. On the non-seal descendant 0c9012a61a53519db160c7127a0c677c7e03b772, `validate --commit` exits 0, CI 41330569875 succeeds including dependency-governance, the exact-source release proof and the AD-13 handoff, and Quality 41330569491 passes "Prepare exact governance catalog objects". Recorded in the qualification spec's `Hosted governance qualification — 2026-11-01 (E15R-AI-1)` section.
  status: done 2026-11-01
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: The activation handoff's round-3 entry still says the a55960f5 seal drift "is deferred and not repaired here", and the handoff never records Story 15.5's return to review (medium).
  evidence: `spec-15-5-reconcile-the-activation-handoff.md:542`. bf87ab6224979d7ba8a297b23365ec99db861cbf had already renewed all three sealed fields. The 2026-10-31 code review's release-ledger patch named the missing "ledger and handoff entries", but c46c1fb540604f76ce6754437ba68c894007ca8f corrected only the deferred ledger, the release ledger and sprint-status. The qualification spec's intent requires appending to the handoff. The fix is a dated, append-only handoff correction; it edits another spec, so this review defers it.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: The precursor's `Human amendment — 2026-10-31` does not say that it leaves the successor's renewed current-tuple qualification and Parties content/dependency-selection repair amendment unmet, so it can be read as that amendment (medium).
  evidence: `spec-15-5-prepare-the-inactive-policy-precursor.md:489-493` sets two conditions: the spec "must not be promoted to done", and "Completing the successor requires a human amendment permitting renewed current-tuple qualification and the necessary Parties content/dependency-selection repair". The amendment at line 724 quotes both and "supersedes the 2026-10-30 condition" (singular). Its "does not" list omits renewed qualification and the Parties repair. The 2026-10-31 human decision (option 1) granted only the bounded record closure. Clarify the amendment with a dated note; it edits another spec, so this review defers it.
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: The 4.7.2 record still describes 188d8b73's Gate 4 collector as current, and nothing points it to the c46c1fb5 and 589d63aa changes (low).
  evidence: `spec-15-5-advance-the-published-baseline-to-4-7-2.md:504` says the collector "accepts every `-`/`--`/`/`" spelling. That record owns `tests/Hexalith.FrontComposer.Shell.Tests/Governance/CiGovernanceTests.cs` in its File List. c46c1fb540604f76ce6754437ba68c894007ca8f changed the collector, and 589d63aa1a91c9c602f4caa15deef48bcf035b0c changed its theory rows and comment, both under the qualification record (589d63aa added 2026-11-01 by code review round 3). Add a forward pointer to the qualification record, which logs later changes, with the next delivery that touches the 4.7.2 spec.

## Deferred from: code review round 3 of spec-15-5-qualify-the-governance-transition.md (2026-11-01)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: RESOLVED 2026-11-01 — No hosted run has executed the c46c1fb5 or 589d63aa test changes, or Gate 4 ApiCompat, since e442544c. Quality fails "Prepare exact governance catalog objects" and skips every Gate 2b–4a step (medium).
  evidence: Quality 41250039403 (c46c1fb540604f76ce6754437ba68c894007ca8f, failure), 41282260584 (589d63aa1a91c9c602f4caa15deef48bcf035b0c; the preparation step failed and the run was cancelled) and 41289068705 (c092e8f9, failure) skip Gate 2b "Infrastructure governance and telemetry contracts" and "Release suppression lifecycle tests", Gate 4 and Gate 4a. Push CI does not run Shell.Tests, so Quality is the only hosted lane for the new theory rows and the edited release-line test. The last executed Gate 4 is Quality 41229072509 at 6811bfd6ca47e3272c692288503c68552040df4c (success). Ordinary validation at c092e8f9 now refuses `github.com/hexalith/hexalith.platform@55592ec3a57e26d11928971d5e04d9e50235a959: consumer source projection owner pin changed`, after 1e1f3fde moved Platform from 03a099bba258c37a8f16c8b2e842ae842b1ad6d6. Closing this needs the separately authorized owner-pin reseal tracked by the high entry above, then a Quality run on a later non-seal commit in which Gate 2b and Gate 4 execute. Resolution 2026-11-01 (E15R-AI-1): Quality 41330569491 at the non-seal commit 0c9012a61a53519db160c7127a0c677c7e03b772 executed every build-and-test step from Gate 1 through Gate 4a with success, including Gate 2b "Infrastructure governance and telemetry contracts" and "Release suppression lifecycle tests", Gate 4 "Library Package Validation (ApiCompat baseline)" and Gate 4a. Its `test-results` artifact records all 10 `CiGovernanceTests.QualityWorkflow_Gate4ValidatesEveryPackableLibrary` rows as Passed, covering the c46c1fb5/589d63aa spellings and the bd189a4e `-P:{property}` row. The run's overall conclusion is failure only because the separate `epic9-live-acceptance` job failed "AppHost rejects invalid bearer tokens", a regression that predates both reseals (deferred below).
  status: done 2026-11-01
- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: The activation handoff and the repair record neither Story 15.5's 2026-10-31 return to review nor its 2026-11-01 closure, and the round-2 handoff deferral above covers only the handoff's return to review (medium).
  evidence: The qualification spec's frozen intent requires appending to "the repair, activation handoff, release ledger and deferred ledger". `spec-15-5-reconcile-the-activation-handoff.md` ends with `### Precursor round-3 review resolution — 2026-10-31` (line 508), and `spec-15-5-repair-verification-blockers.md` ends with a 2026-10-30 section (line 248); neither has a 2026-11-01 entry. 589d63aa1a91c9c602f4caa15deef48bcf035b0c recorded the closure only in the release ledger, this ledger, sprint-status and the qualification spec. The fix is a dated, append-only entry in each record; it edits other specs, so this review defers it.

2026-11-01 note (code review round 3): Story 15.5 closed by human decision (round-2 option 2). The
resumed-review entry from 2026-10-30 (line 11071) and the precursor owner-acceptance entry (line 11096)
stay open outside the story. Only line 11071's "unblock Story 15.5" purpose is obsolete. This note
supplements both entries; it does not close or rewrite either.

## Deferred from: E15R-AI-1 hosted qualification of spec-15-5-qualify-the-governance-transition.md (2026-11-01)

- source_spec: `_bmad-output/implementation-artifacts/spec-15-5-qualify-the-governance-transition.md`
  summary: RESOLVED 2026-11-01 — Quality's `epic9-live-acceptance` job has failed "AppHost rejects invalid bearer tokens" on main since 1e1f3fde, because every advertised EventStore endpoint times out. Quality's run conclusion therefore stays failure even when every build-and-test gate passes (medium).
  evidence: `eng/verify-apphost-invalid-bearer.sh` reports `curl exit 28 (request timed out); no HTTP response` on both advertised endpoints for POST /api/v1/commands, GET /api/v1/commands/status/…, POST /api/v1/queries and the projection-changes negotiate request. It then reports "all advertised endpoints were unreachable; no authentication result". The output is identical in Quality 41283830089 (1e1f3fde331dec07516bb6f6b23e8c12da8062f6), 41289068705 (c092e8f9), 41325767157 (31fb36c0) and 41330569491 (0c9012a61a53519db160c7127a0c677c7e03b772). The preceding "Run AppHost-discovered Epic 9 live proof" step succeeds in each. The job last passed in Quality 41282260584 (589d63aa1a91c9c602f4caa15deef48bcf035b0c); 44453a45's run was cancelled. Between them, the `/pushall` commits 5c8a89a08f343af834a2bd5bccc8d433e9a6d4be, 44453a45074c66fda4137821835f131db8b72714 and 1e1f3fde moved the Builds, Commons, EventStore, Memories, Parties, Platform and Tenants gitlinks. The E15R-AI-1 reseals changed no AppHost, script or workflow file. The cause is not established, and the failure was not reproduced locally. Resolution 2026-11-01: the failure reproduces locally in an isolated worktree at 98a382a33517084564ecaad3eb4ca313a728ef62. `aspire logs eventstore` shows the gateway exiting at startup with `FileNotFoundException: Could not load file or assembly 'Hexalith.EventStore.Contracts, Version=3.130.2.0'`. Aspire still reports the resource Running/Healthy, because it has no health check outside verification mode, and its DCP proxy keeps accepting connections, hence the timeouts. 1e1f3fde moved the root Builds `HexalithEventStoreVersion` from 3.129.0 to 3.130.1 (3.130.2 at 98a382a3). Tenants' `Directory.Build.props` still defaults to 3.129.0, and its `Directory.Build.targets` forwards that value on every EventStore edge in source mode. The Debug AppHost graph therefore built the same EventStore projects under two Version identities into one bin/obj. The gateway's deps.json mixed 3.129.0 (Contracts, Client, Gateway, ServiceDefaults) with 3.130.2 (Hexalith.EventStore, Server, DomainService). At 589d63aa both values were 3.129.0, so the double build was benign. ac7ed9f7491f43b43a57fead472c7e20d295553c makes the FrontComposer root `Directory.Build.targets` forward its own selection on every ProjectReference, including SDK-promoted transitive edges. It also renews the Platform row's `consumer_configuration_sha256`. `tests/eng/test_apphost_dependency_modes.py` guards the fix; both new assertions fail on the pre-fix file with `'3.129.0' != '3.130.2'`. A clean local build then stamps every EventStore project 3.130.2, and `eng/verify-apphost-invalid-bearer.sh` gets 401 on all four probes. Quality 41340535041 (https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41340535041) at ac7ed9f7 succeeds, including both `epic9-live-acceptance` steps and every build-and-test gate. CI 41340535355 at ac7ed9f7 fails only dependency-governance, with `consumer Compile/ProjectReference configuration changed from its sealed source projection`, as every seal transition does against its base policy; the next non-seal push runs it against the renewed seal.
  status: done 2026-11-01

## Deferred from: code review of spec-13-6-resolve-final-accessibility-acceptance.md (2026-11-02)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-resolve-final-accessibility-acceptance.md`
  summary: Make `page-toolbar.spec.ts:83` detect an opened palette again; its `getByRole('searchbox')` `toHaveCount(0)` assertion has passed vacuously since `9b386d4f0b305c06f2a7b00e949506970fda4ba2` gave the palette input `role="combobox"`. Also annotate `spec-13-6-fix-native-palette-option-announcements.md` with the hosted failure its change caused and the follow-up that repaired it. Updated 2026-11-03: the six-locator repair and hosted re-qualification originally listed here are resolved.
  evidence: `fc-keyboard.js` `registerPaletteAccessibility` (lines 342-398) sets `role="combobox"` at registration, on the native input or, without ARIA element reflection, on the `fluent-text-input` host. Nothing on `/counter` has the `searchbox` role, so line 83 always passes and only the preceding trigger `toBeFocused()` still guards; the assertion is unchanged at `25139b7f59e5ae5465d1665825e24c638928ccb2`. The palette-fix record still says `done` with no note of the regression. Resolved part: Quality [41502327525](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41502327525) on `b547cd80` (bytes equal to `9b386d4f`) failed six tests on every Linux engine: `form-abandonment-guard.spec.ts:95`, `overlay-initialization.spec.ts:50` and `route-contract.spec.ts:43/122/148/304`. `25139b7f` replaced those locators with `getByTestId('fc-palette-search').locator('input')`, and its [Quality 41526310096](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/41526310096) succeeded on all eight jobs (see `13-6-accessibility-result.md#locator-follow-up-hosted-qualification--2026-11-03`).

### Resolution: palette absence assertion and correction annotation — 2026-11-03

The remaining work in the immediately preceding unnumbered entry is resolved locally by [the supporting follow-up](spec-13-6-repair-palette-absence-verification.md): the toolbar checks the stable palette test ID, includes a real open/close control, and passes all 21 toolbar cases across three engines with no skips/retries. A separate three-engine control demonstrates the old assertion accepting an open palette and the new assertion rejecting it. The original palette correction now records both the hosted regression and successful locator recovery. Exact local attribution and commands are in the [owning result](13-6-accessibility-result.md#palette-absence-verification-repair--2026-11-03). The historical entry above remains unchanged. Hosted qualification of these new test bytes, current-candidate human observations and independent owner decisions remain open; primary Story/sprint stay in-progress.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-make-reconciliation-outline-perceptible.md`
  summary: Certify generated grid focus visibility when the existing geometry helper conservatively rejects owned sticky table-header borders.
  evidence: `focusGeometry` reports internal TH borders as competing paint for the real Counter grid on both pre-change and corrected CSS; outline remains 2px at 14.5801:1 and full-viewport old/new PNGs are byte-identical (SHA-256 `41f9c4311f7b73c58346d04103c7accbff4f867d43d97d144c8af2e030e8eee9`). Reproduction and raw geometry are `/tmp/fc-13-6-outline-4x7rv22s/geometry-diagnostic.{mjs,json}`. This is an existing measurement limitation, not demonstrated new occlusion. Owner: accessibility testing helper backlog; improve contained-sticky-paint/ring proof with positive and obscured negatives or reusable pixel evidence, preserving fail-closed thresholds. Current bounded correction asserts focused contrast and priority, not a generic geometry pass.


### Resolution: owned sticky-border geometry and actual Firefox focus obstruction — 2026-11-03

The preceding unnumbered Story 13.6 outline entry is resolved locally by the primary spec's [GEO1–GEO4 implementation](spec-13-6-verify-responsive-and-assistive-accessibility.md#remaining-owned-border-focus-geometry--2026-11-03). Its original Chromium diagnostic and bounded contrast-fix disposition remain historical. Restoring real-grid geometry also demonstrated actual Firefox sticky-header overlap, which is corrected with the existing 2px Fluent focus stroke outside the grid; stable token clearance is funded from existing padding, preserving content positions and approved visuals. The helper proves only disjoint owned header-border paint; genuine overlap, unrelated covers and unsupported geometry still fail.

Candidate `fbe01c913cb863abb0fd4a317d370d36fff593b3` plus source/test patch SHA-256 `4e50ecd68e8b45f4f4db9feec43bc62a0331eafd474897d20f6e1efd5db46f0e` passes **42/42** focused cases within **807** final responsive/specimen passes (three unrelated named skips), **18/18** unchanged visual comparisons, **39/39** Fluent conformance and **32/32** automated native zoom cases. Exact commands, failed/interrupted attempts and remaining limits are in the [owning result](13-6-accessibility-result.md#owned-border-geometry-and-unobscured-grid-focus--2026-11-03). This resolves the demonstrated local engineering gap only; current human observations, hosted qualification and independent owner/platform decisions remain open. Original primary acceptance tasks and in-progress status are unchanged.

## Deferred from: native NVDA evidence of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-11-04)

The user chose to correct D1 (Firefox generated-grid width) in Story 13.6 and defer the findings below. Each reproduced without NVDA. Full observations, hashes and diagnostics are in `13-6-accessibility-result.md#agent-generated-native-nvda-evidence--2026-11-03`.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: D2 — at actual 400% browser zoom (320×225 CSS pixels), Tab onto badge-grid cells in rows 5–7 leaves the focused cell clipped by the grid scrollport or below the viewport (AE-05, high).
  evidence: Native NAT4 `traverse-scenario-400` failed with 15 grid-cell stops, with and without spacing, in the canonical run and the focused rerun (identical failing stops). In Linux Firefox 157 and Chromium 156 at a 320×225 reflow viewport, the region stays at `scrollTop` 29 of a 137-pixel range while rows 6–7 hold focus, and `elementsFromPoint` at their centers is not the cell. The counter Metadata cell (800–996 px) cannot fit a 320-pixel viewport and fails the same fail-closed rule. Diagnostic: `diag-grid-narrow.json` (SHA-256 `c7c54de96d06b99abc2fdb861bb65af312e96de7c94586246432940c662e8c1d`) in the 2026-11-03 session scratchpad.
  resolution: Corrected locally on 2026-11-04 (uncommitted; Story 13.6 FX6). The `fc-datagrid.js` row-metric probe now restores the scroll offsets its forced layout clamped, and focused body cells clear the sticky header. The new D2 regression passes on Chromium, Firefox and WebKit at 320×225 and fails on all three against the HEAD module. The wider Metadata cell has a WCAG 2.4.11 disposition with its canonical result recorded unchanged. Native 400% NVDA confirmation is pending an unlocked session; see `13-6-accessibility-result.md#remaining-native-findings-correction-fx4fx8--2026-11-04`. Native confirmation (2026-11-04, `fx8-nat`, summary `a53468d2…`): at actual 400% Firefox zoom all 24 badge-grid stops pass with and without spacing; only the recorded Metadata disposition remains.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: D3 — opening the command palette makes NVDA generate "Command palette dialog", "Search results list" and "COMMANDS grouping" twice before the active option (AE-09 duplicate speech, medium).
  evidence: Reproduced in both native 400% overlay checks, the focused rerun and the earlier `b105c846` native log at 100%. A Linux Firefox focus trace shows focus entering the native dialog and then the search input 11 ms later, after its combobox attributes are assigned (`diag-palette-focus.json`, SHA-256 `625023d02daca599f7727ecd10bf887a3a3bf06f1b837344338f336d218aa04b`).
  resolution: Partly corrected locally on 2026-11-04 (uncommitted; Story 13.6 FX5 remains open). The nested palette `role="dialog"` is removed, Fluent's dialog host is named "Command palette", and Fluent focuses the combobox in the opening frame through `autofocus`. Fluent's native `showModal` entry focus still precedes the input. Whether NVDA now generates the dialog context once is unverified until a native rerun on an unlocked session. Native rerun (2026-11-04, `fx8-nat`): not confirmed. The dialog name is single within each sequence, but the context is still generated twice; reported for human direction (Fluent native entry step).
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: O1 — every full page load generates "Density set to Compact." through the polite region without any operator change, although `FcDensityAnnouncer` documents skipping first-render announcements (silent-restore noise, medium).
  evidence: 18 records in the canonical native NVDA log; 14 and 12 in two earlier native logs. Linux Firefox and Chromium populate the same polite region on `/counter` and `/home` with no stored density (`diag-density.json`, SHA-256 `0079e068a698d47418c3d999472e32d1a730bd2ac5291597dc7072aa4e7fb527`). This bears on the direct-speech silent-restore and silent-tick checklist boxes.
  resolution: Corrected locally on 2026-11-04 (uncommitted; Story 13.6 FX4). `FcDensityAnnouncer` is silent during hydration and for the first measured-tier recompute, and still announces later operator and viewport changes. bUnit regressions and the O1 browser test pass on three engines. Native NVDA confirmation is pending an unlocked session. Native confirmation (2026-11-04, `fx8-nat`): no density speech on any full load or reload; only two zoom-forced tier changes were announced.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: O2–O5 need triage — closing the palette, Settings or drawer focuses "Skip to content" before the trigger (O2); Firefox exposes the Home `<header>` inside `div role="main"` as a second banner landmark (O3); the drawer dialog has no accessible name (O4); at desktop width the scrollable shell content container is an unnamed Tab stop whose whole content NVDA reads as one record (O5, 1,526 characters on `/counter`) (low to medium).
  evidence: Native NVDA logs of the 2026-11-03 NAT run in `C:\Users\JeromePiquot\AppData\Local\Temp\fc-story13-6-nat-ybWKjtDb` (canonical summary SHA-256 `9d330accdbeba22e90d7ed915b88052e4de7ac7403d29da72ebd80570d408e5e`); O2 also appears at 100% in the earlier `b105c846` log. None failed a NAT criterion; each needs a disposition (defect, accepted behavior or measurement artifact).
  resolution: Triaged and corrected locally on 2026-11-04 (uncommitted; Story 13.6 FX7). O2: palette and Settings Escape return focus to the trigger in the same task. O3: the Home header is `role="presentation"`. O4: the drawer dialog is named "Primary navigation" / "Navigation principale". O5: the redundant Firefox content-scrollport stop is removed with `tabindex="-1"`, and keyboard scrolling stays available. Browser and bUnit regressions pass; no finding was accepted as is. Native NVDA confirmation is pending an unlocked session. Native rerun (2026-11-04, `fx8-nat`): O3, O4, O5 and the drawer part of O2 are confirmed. Palette and Settings Escape still generate "Skip to content" before the trigger, so FX7 is reopened for human direction.


## Deferred from: FX8 native rerun of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-11-04)

The user chose to defer the two residuals left after the Story 13.6 corrections and to proceed to review. Both reproduce only in native NVDA 2026.2 with Firefox 155.0.1; browser traces in three engines show no wrong DOM focus step. Full record: `13-6-accessibility-result.md#fx8-native-nat-rerun-on-an-idle-unlocked-session--2026-11-04`.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: D3 residual — opening the command palette still makes NVDA generate "Command palette dialog", "Search results list" and "COMMANDS grouping" twice before the active option. The palette now exposes a single dialog name and focuses its combobox in the opening frame (AE-09 duplicate speech, medium).
  evidence: Native `fx8-nat` overlay checks at actual 400% zoom, with and without spacing, both fail only on this duplicate. Summary SHA-256 `a53468d2c089e97fa380251bcd15bbf3a02ceaa3bb75c9ed1ac24c797ee27c9c`; NVDA log SHA-256 `da5cde289f1bcbf9502ab5bcfcf18c9c42b3fb0e96af3f12f6df62849f860400`. With spacing, "Focus mode" separates the two sequences. Browser traces show Fluent's native `showModal` entry focus (the dialog or its shadow `div tabindex="-1"`) before the input in the same frame, with an unchanged active option. Likely cause, not proven: that vendor entry focus, NVDA rebuilding its virtual buffer when the modal makes the page inert, or both. A correction may need a Fluent dependency change or different palette modality.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: O2 residual — closing the command palette or Settings with Escape still makes NVDA generate "same page link Skip to content" before the restored trigger. DOM focus returns directly to the trigger, and the navigation drawer no longer reproduces it (low to medium).
  evidence: Native `fx8-nat` (same summary and NVDA log as above). In the palette, NVDA consumed the first Escape to switch to browse mode. The second Escape closed the palette, generating "same page link Skip to content" and then the trigger. Settings generated "clickable same page link Skip to content" and then the trigger. The three-engine O2 regressions in `responsive-accessibility.spec.ts` show one focus event on the trigger and no `<body>` frame. Likely cause, not proven: NVDA resetting its virtual buffer to the document start when the modal's inertness lifts.


## Deferred from: code review of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-11-04)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: ND01 — the command palette and Settings dialogs are exposed as `alertdialog`, because `options.Modal = true` selects the Fluent dialog type whose `dialogRole` is `alertdialog`, although neither is an urgent alert.
  evidence: Fluent 5.0.1 `lib.module.js` returns "alertdialog" only for `type === alert`. The pre-fix Playwright trace showed an unnamed host `alertdialog` above the nested palette `dialog`, and Story 13.6 D3 made the host the palette's single dialog. NVDA 2026.2 speaks it as "dialog"; other screen readers may announce an alert. A correction needs a non-alert modal type that keeps native `showModal` inertness.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: ND02 — at phone/tablet tiers in Firefox, the global-scrollbar `.fluent-layout` root is an unnamed Tab stop that NVDA reads as one record covering the banner, main and footer (the O5 symptom outside desktop).
  evidence: Native `traversal-home-400.json` stop 2 (a DIV, Fluent id) in both the 2026-11-03 canonical run and `fx8-nat` (summary `a53468d2…`). Story 13.6 O5 removed only the desktop `.fc-shell-content` stop. A `tabindex="-1"` on the layout root would also make clicks on blank header or footer areas focus the whole layout, so the disposition needs a design choice.
- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: ND03 — the shell's content landmark is `div role="main"`, so Firefox can expose a bare `<header>` rendered by adopter content inside it as an extra banner landmark.
  evidence: Story 13.6 O3 reproduced this natively for `FcHomeDirectory`, fixed with `role="presentation"`. In-repo surfaces use that pattern (`FcPageHeader`, `FcHomeDirectory`), but adopter pages are unconstrained. Settle it by rendering adopter content with a bare `<header>` and counting banners in Firefox; a native `<main>` would need the FC-LYT locked id/tabindex contract reviewed.

- source_spec: `_bmad-output/implementation-artifacts/spec-refresh-dependencies-and-restore-release-readiness.md`
  summary: Unverified medium — bunit 2.13.3 invocation dictionaries and per-identifier lists have no general concurrent read/write contract; determine whether cleanup tests need a completion-aware recorder beyond the corrected global-enumeration race.
  evidence: Upstream JSRuntimeInvocationDictionary.cs uses Dictionary<string,List<JSRuntimeInvocation>> and returns the live per-identifier list. The new helper removes the observed cross-identifier enumerator failure; all 13 focused and 3,673 selected Shell tests pass. No failure of the new lookup was demonstrated. Settle with a controlled production-equivalent concurrent lookup/registration reproducer or proof that cleanup has completed before collection inspection. https://raw.githubusercontent.com/bUnit-dev/bUnit/v2.13.3/src/bunit/JSInterop/JSRuntimeInvocationDictionary.cs

- source_spec: `gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`
  summary: Complete the atomic handoff-v3, total attempt classifier and typed append-only ledger migration so every missing/invalid AD-15 attempt receives a durable incident observation.
  evidence: The local authority review confirmed that the existing release-evidence workflow leaves its seeded unclassified record and skips classifier-output-gated ledger/incident steps after authentication or classification fails; NC-10/NC-19/NC-26/NC-29 and SCB-5 remain open. Keep the missing-candidate source-substitution refusal; do not synthesize a candidate from the run head.

- source_spec: `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`
  summary: Reconcile the selected catalog's System.Collections.Immutable 11.0.0 with FrontComposer's required 10.0.15 through an independently qualified catalog/policy decision.
  evidence: After resolving the user's EventStore 5.0.1 default/import proof, the parent checked all 14 required packages against the actual committed Builds catalog and found this mismatch; the other 13 pins matched. The immutable-source receipt is /tmp/frontcomposer-gov1-eventstore501-2r2jo7ji/parent-actual-committed-selection.json. Keep the existing generator/netstandard compatibility requirements and AD-12 activation; no version or policy change was authorized by the EventStore choice.

- source_spec: `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`
  summary: Refresh the owning Builds package-audit acceptance for the landed catalog and its qualified FrontComposer Immutable consumer context before adoption/publication.
  evidence: validate-package-version-audit.ps1 reports a stale declaration hash plus 18 unmatched EventStore/Memories selections. The stored catalog hash 5930f828feb09cb8f10bda882f17d35f90ff347bdba26e1331ffd9f1ef06d8e7 already differs from the pre-change 8cbf2779f0d971c72c71d37e035af908c0092242326b456eedaa0839761aa8e0. New candidate bytes and 64 actual view evaluations are qualified locally; no owning commit or historical approval evidence was changed.

- source_spec: `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`
  summary: Land and select the locally qualified FrontComposer Immutable catalog view, retaining the separate audit/activation gates.
  evidence: The user's later `fix mismatch` instruction authorized the local correction to the earlier mismatch entry. The shared catalog now selects 10.0.15 for 25 exact FrontComposer/compiler roles and 11.0.0 elsewhere; all 14 FrontComposer package requirements qualify in a committed fixture, 327 graph/release tests and 40 generator tests pass, and SDK 10.0.404 loads both analyzers. Selected Builds 1fc93c238d5ef2a8f5c2590a8e9fa0cdab63c57c remains unchanged and lacks the correction. Owning landing, consumer selection, accepted audit refresh and AD-12 activation remain open; no commit/pointer or approval evidence was rewritten.

- source_spec: `_bmad-output/implementation-artifacts/gov-1-validate-shared-catalog-compatibility-and-seal-dependency-provenance.md`
  summary: Reconcile the pre-existing Platform SDK/OpenAPI expectations in the owning Builds authoritative catalog guard before its full lane can pass.
  evidence: Exact pre-change 1fc93c2 script/catalog fail 966 assertions; after correcting stale current-default EventStore 5.0.0 expectations to the existing 5.0.1 and admitting the qualified FrontComposer Immutable view, 462 unchanged Platform tuple assertions remain. All 142 view probes and 17 authority controls execute, with no FrontComposer/Immutable failure. The unchanged catalog's SDK4.2 conditional applies only to Parties/Builds roles while the guard expects it for 33 Platform roles. Baseline/candidate receipts: /tmp/frontcomposer-immutable-reviewfix-03ohw556/review-fix-receipt.json. Resolve in the owning Platform compatibility work without broadening the current FrontComposer view or changing historical controls.

## Deferred from: Owner acceptance of spec-13-6-verify-responsive-and-assistive-accessibility.md (2026-11-14)

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Story 13.6 post-v1 manual AT/device revalidation — after v1, run the JAWS/Chrome, VoiceOver/Safari, physical tablet and physical phone journeys on the then-current candidate.
  evidence: On 2026-11-14 the Owner accepted agent-generated native NVDA/Firefox evidence for build c24a7a27 ("Accept for this build") and recorded these four pairings as post-v1 roadmap (owner Jérôme Piquot; reopen at the v1 release-readiness review, when an adopter needs a pairing, or on a material speech/focus change); this workstation has no JAWS, macOS or physical device. The 2026-10-25/27 Owner-reported Pass applies only to its earlier candidate. See 13-6-accessibility-result.md#owner-acceptance-of-native-nvda-evidence--2026-11-14.


- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Align the Story 13.7 reusable Equivalent target-size assertion with reachable non-overlapping equivalent-control geometry.
  evidence: H2-BH09 code inspection confirms UxAccessibilityAssertions.cs accepts distinct ordinals and conforming dimensions without rejecting overlapping target/equivalent bounds. This public adopter helper was introduced by separate Story 13.7 at 7f57da411c3abf8e1d459d0611c49632c07393a7 and predates the heading-reflow continuation; the browser validator already rejects overlap. Add a focused overlapping/valid-equivalent regression in the owning Testing work.
  status: done 2026-11-23
  resolution: Equivalent bounds must be disjoint and must match the cited control when it appears in the inventory. Tests cover overlap, edge contact, large finite coordinates and conflicting ordinal evidence. See `spec-five-deferred-validation-fixes.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Reject negative or inconsistent AE09 audit counts in the Story 13.7 reusable evidence recorder.
  evidence: H2-BH10 code inspection confirms TestAccessibilityEvidenceRecorder.cs requires FindingCount/CriticalFindingCount/AnnouncementCount presence but permits negatives, including a Passed record, and does not compare critical totals with overall findings. This separate Story 13.7 public helper predates the current continuation; add owning recorder regression cases and reject malformed totals without changing Story 13.6 browser evidence authority.
  status: done 2026-11-23
  resolution: AE-09 refuses negative totals, negative announcement counts and critical findings above the total, including in failed packets. Genuine failed audit outcomes remain recordable. See `spec-five-deferred-validation-fixes.md`.


- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Define fail-closed reauthentication or shared session credential storage after process-local token-store loss.
  evidence: H3-BH05 traces an authenticated session cookie with a missing in-memory FrontComposerUserTokenStore entry to a null relay token after restart or rerouting. This belongs to separate session-isolation auth capability f577f958ed1c043eec7feabc4885f59d48428818 and independent backend readiness. Preserve the explicit ban on ambient-cookie credential fallback; qualify restart and multi-instance behavior in the owning auth work.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Define and enforce destructive confirmation's terminal Cancel/Escape behavior while OnConfirm is pending.
  evidence: H3-BH07 confirms InvokeCancelAsync ignores _confirming/_completed, allowing OnCancel after OnConfirm begins. The original baseline also permitted both callbacks, predating this story; this is the Story 2.5/2.14 destructive-interaction contract. Settle whether post-dispatch cancel is allowed, then add a held-confirmation/Escape regression and preserve safe dispatch ownership.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Reconcile the pre-existing DEBUG-gated CI diagnostic lane with the shared Release-only CI baseline.
  evidence: H3-BH10 verifies quality.yml debug-gated-tests builds/runs Debug while Hexalith LLM guidance requires Release-only CI. Current UI verification does not authorize pipeline or baseline-policy changes. The CI owner must select a compliant diagnostic seam or obtain an explicit baseline exception without presenting Debug outputs as packaged release evidence.


- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Reject duplicate target ordinals in the Story 13.7 reusable AE04 evidence recorder.
  evidence: H5-BH09 confirms TestAccessibilityEvidenceRecorder.Validate checks each target independently and accepts two distinct targets with TargetNumber=1. This separate adopter-helper capability predates the current heading correction. Add an owning full-inventory uniqueness regression so recorded target references are unambiguous.
  status: done 2026-11-23
  resolution: AE-04 requires distinct target ordinals in both passed and failed packets. A refused packet is never retained. See `spec-five-deferred-validation-fixes.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-13-6-verify-responsive-and-assistive-accessibility.md`
  summary: Cross-check spacing exceptions against the complete Story 13.7 AE04 target inventory.
  evidence: H5-BH10 confirms a 12x12 Spacing target with Neighbors=[] passes even when another recorded 24x24 target overlaps it. UxAccessibilityAssertions trusts the supplied neighbor list and the recorder does not compare the full inventory. This separate adopter-helper capability predates the current heading correction; prove overlapping omitted-neighbor rejection and a valid separated-inventory positive in the owning work.
  status: done 2026-11-23
  resolution: Spacing checks both supplied neighbors and other recorded controls, including equivalent controls recorded by reference. Regressions cover each conflicting source and a valid boundary separation. See `spec-five-deferred-validation-fixes.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-1-capture-the-current-eventstore-runtime-tuple.md`
  summary: Workspace auto-commits carried submodule gitlink moves into Story 16.1's commits, so its AC 3 ('touches only `_bmad-output/` record files') fails in pushed history and strict `--candidate` attribution exits 1 (medium).
  evidence: Review 16.1 iteration 1 (BH05, BH11, ECH02, ECH05): `fbb9c3822dfa407e72739238cd472567f45f1e82` (`build: sync local changes via /pushall`) landed the Tuple Record and moved six gitlinks, including EventStore 1be8dcf43347efaf007538f1cd652fc5488bc6e6 -> eff9f6947a3762da61d10642f20d002123ccbe6a and Builds 06a51f55bfe2e03a06e1121d94a41e98f1e3e251 -> 7c7c1b9646821174e013f6fffe75bb36ebf09c77; `dd575b67c82c377bd17c34fb3d14366277d2ac62` (`fix: story 16.1`) moved references/Hexalith.Platform. `python3 eng/validate-story-artifacts.py --story <16.1 spec> --candidate HEAD` reports the unsuppressible `interleaved` failure for dd575b67. Same class as Story 15.5's e07e2f42605ffde307606f4ee027c382ef1e8aa4; needs a guard-change story or an explicit owner acceptance, and workspace auto-commit tooling should stop sweeping gitlinks into story commits.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-1-capture-the-current-eventstore-runtime-tuple.md`
  summary: The current Platform owner-pin refusal skips Gate 2c on every current `main` commit and has no owner, so no Story 16.1 recapture (and therefore no Story 16.3 approval) is possible (medium).
  evidence: Review 16.1 iteration 1 (BH09): Quality 43702436144 (bca9dff291ce42c57516598732340a80703dfb6d), 43710270227 (0d065fceb2bfca9999307cb864a3f93392fb3400), 43728107585 (b22be84bdbb23d9263a8835496ad0c95adf1843f) and 43736184654 (60d2088c26e5cedb7c61471d2e4b813a86996ea2) fail build-and-test step 14 'Prepare exact governance catalog objects' with `consumer source projection owner pin changed` for Platform 5a58ba20102847a3110a0a6c71430ec4d99157e5 / f6f85032598865b9123f16364448bfd02c0ff5b0, skipping all four Gate 2c steps. No deferred-work or sprint-status entry names these refusals; the dependency-governance owner must reseal or otherwise restore Gate 2c on a current commit.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-1-capture-the-current-eventstore-runtime-tuple.md`
  summary: Epic 16 has no rule that keeps a tuple capture possible under continuous drift, so 'recapture on any drift' plus 'approve only the exact tuple' can block G-3 indefinitely (medium).
  evidence: Review 16.1 iteration 1 (BH16c): `epic-16-context.md` requires a new tuple on any HEAD, gitlink or catalog change and requires 16.3 to approve only the exact tuple; the 2026-11-06 tuple drifted in its own landing commit and 125 commits later HEAD selects new EventStore, Builds and catalog (5.1.0) identities, while gitlink bumps are seal transitions that turn Quality red. A planning decision (freeze window, capture-and-approve cadence or escalation owner) is needed, likely via correct-course.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-1-capture-the-current-eventstore-runtime-tuple.md`
  summary: The next tuple capture must decide which evaluated `HexalithEventStoreVersion` counts when the Builds catalog selects versions per project view (low).
  evidence: Review 16.1 iteration 1 (BH08): at Builds 73e60af8a1fcdf3f06726d5d1b6e1199cce778ee, `Props/Directory.Packages.props:148-149` selects 4.2.0 for the Parties, Platform and Builds packaged-host SDK 4.2 views (opt-in projects listed in `eng/dependency_graph.py:1526,1568`) and 5.1.0 otherwise. The frozen 16.1 decision names only the catalog default; evaluate FrontComposer's consuming projects with `dotnet msbuild -getProperty:HexalithEventStoreVersion` and flag any divergence in the new record.

## Follow-up outcomes — Story 16.1 review D1–D4, 2026-11-15

The original four entries above remain historical findings. The approved repair is `spec-restore-quality-gate-2c-current-tuple.md`.

- D1 (BH05/BH11/ECH02/ECH05): bounded historical engineering exception accepted by the requesting user (“approve both and continue”), recorded in Story 16.1's dated exception receipt. AC 3's historical failure and the strict validator failure are preserved. No role credentials, migration decision, guard waiver for future captures or G-3 closure are inferred.
- D2 (BH09): assigned to this dependency-governance repair. Seal `50def1fe238787e9365c93991e3dc83af8c2e299` passes both exact committed-object proofs; hosted activation qualification is pending. This entry remains open until catalog preparation and every required same-attempt runtime step succeed.
- D3 (BH16c): the approved 24-hour qualification window, two-hour capture cadence, four-working-hour Release Owner/Architect escalation and exact-tested-commit lineage rule are adopted in the active PRD, Epic 16, architecture and epic context. Current approver identities and any latest-main lineage conflict still require the named owners; G-3 stays open.
- D4 (BH08): per-project/configuration/target-framework/mode MSBuild evaluation and lane identities are required for the successor capture. Remains open until evaluation against the hosted green candidate is recorded.

## Verified follow-up outcomes — Story 16.1 D1–D4, 2026-11-15

- D1: the approved bounded historical engineering exception remains in the dated Story 16.1 receipt. Historical AC 3 and strict attribution still failed; no role or migration approval is inferred.
- D2: technical blocker resolved at current `8ce46cfc1293925459c8b6af15ef7719cf0fc071`, Quality 43744582233 attempt 1: catalog preparation plus all four Gate 2c steps succeeded and all 27 Epic 9 steps succeeded. The later default-lane failure is separate and remains recorded below.
- D3: cadence/lineage policy is adopted, with outer deadline `2026-11-16T17:27:10Z`. Two concurrent pushes ended earlier observations. Named Release Owner/Architect escalation disposition and migration authority remain open; no rescheduling receipt or approval transfer is fabricated.
- D4: technical evaluation gap resolved by the immutable current capture: all six AppHost/UI/CounterFixture Release-package/Debug-source net11.0 contexts select EventStore 5.1.0, all SDK 4.2 views false. Source/package lane identities and coverage limits are explicit.

## Deferred from: current tuple qualification default lane (2026-11-15)

The current tuple's required steps pass, but Quality 43744582233 overall fails with exactly five failed TRX invocations (artifact 14175076344), 6,680 successes and zero skips. These bounded residuals receive no guard bypass or unrelated source fix in the dependency-governance repair.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Restore default-lane test `Hexalith.FrontComposer.Shell.Tests.Generated.CommandTargetGeneratedFormTests.SynchronouslyBlockingProvider_DeadlineStillAllowsDispatch` through its owning SourceTools/generated-form/lifecycle work.
  evidence: Current Quality 43744582233 attempt 1, build-and-test 132905063083, artifact 14175076344. Observed `TimeoutException` waiting up to two seconds for `provider.Started`; causal origin is unproven. The test file predates and is unchanged by both concurrent commits. Preserve the existing assertions and establish a focused/full-lane reproduction before changing behavior or wait budgets; no flakiness or seven-policy-change causality is claimed.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Restore default-lane test `Hexalith.FrontComposer.SourceTools.Tests.Emitters.CommandFormValidationCompilationTests.EmittedValidationCompilesWithoutWarningsAgainstTheSupportedFramework(frameworkMajor: 11)` through its owning SourceTools/generated-form/lifecycle work.
  evidence: Current Quality 43744582233 attempt 1, build-and-test 132905063083, artifact 14175076344. `ArgumentOutOfRangeException(startIndex)`: the fixture searches the old emitted `_editContext` validation marker, then calls `IndexOf` with -1. Concurrent `923988d855cd6131b4287e3da763f12baf60ab22` renamed that marker to `validatedEditContext`; the fixture was not updated. Preserve the existing assertions and establish a focused/full-lane reproduction before changing behavior or wait budgets; no flakiness or seven-policy-change causality is claimed.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Restore default-lane test `Hexalith.FrontComposer.SourceTools.Tests.Emitters.CommandFormValidationCompilationTests.EmittedValidationCompilesWithoutWarningsAgainstTheSupportedFramework(frameworkMajor: 10)` through its owning SourceTools/generated-form/lifecycle work.
  evidence: Current Quality 43744582233 attempt 1, build-and-test 132905063083, artifact 14175076344. Same proven stale-marker failure introduced by the concurrent forms change; no framework compilation verdict was reached. Preserve the existing assertions and establish a focused/full-lane reproduction before changing behavior or wait budgets; no flakiness or seven-policy-change causality is claimed.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Restore default-lane test `Hexalith.FrontComposer.Shell.Tests.Services.Lifecycle.UlidFactoryTests.ProductionCommandIdentityPaths_DoNotUseGuidIdentityApis` through its owning SourceTools/generated-form/lifecycle work.
  evidence: Current Quality 43744582233 attempt 1, build-and-test 132905063083, artifact 14175076344. Broad source-token assertion finds `Guid.TryParse(` in the emitter's GUID-valued field parsing. Both that occurrence and the test already exist at baseline `22f76488e8878e3f879c1dd1b6d7bf75534b2b1b`; no command-identity use is inferred from this scan. Preserve the existing assertions and establish a focused/full-lane reproduction before changing behavior or wait budgets; no flakiness or seven-policy-change causality is claimed.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Restore default-lane test `Hexalith.FrontComposer.Shell.Tests.Generated.CommandRendererWrapperIntegrationTests.GeneratedForm_SubmitAccepted_RendersLifecyclePhasesAndKeepsFormPresent` through its owning SourceTools/generated-form/lifecycle work.
  evidence: Current Quality 43744582233 attempt 1, build-and-test 132905063083, artifact 14175076344. Observed bUnit assertion timeout: expected wrapper class `fc-lifecycle-pulse`, actual `fc-lifecycle-wrapper `. The test file is unchanged by both concurrent commits; causality and repeatability are unproven. Preserve the existing assertions and establish a focused/full-lane reproduction before changing behavior or wait budgets; no flakiness or seven-policy-change causality is claimed.

## Deferred from: independent owner-pin repair review (2026-11-15)

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Repair concurrent SourceTools framework-compilation extraction after the validatedEditContext rename (BH1/EC2/VG1).
  evidence: All three review lenses independently confirm the stale marker returns -1 before compilation in both net10/net11 cases; current Quality 43744582233 records both failures. This source change belongs to concurrent 923988d855cd6131b4287e3da763f12baf60ab22 and is preserved by the policy/capture repair. Include moved local declarations and validate extraction bounds in the owning fix.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Reconcile derived-value BeforeSubmit assignments with validation freshness (BH2).
  evidence: CommandRendererEmitter.RefreshDerivedValuesBeforeSubmitAsync assigns the shared model through TrySetPropertyValue without notifying EditContext; revision checks do not detect those writes. This flow predates the owner-pin repair. Owning generated-form maintainers must cover post-validation derived-value changes and preserve dispatch admission.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Close the mutable-model window after final validation freshness checking (BH3).
  evidence: Concurrent emitter guard precedes awaited StateHasChanged and target resolution; the command is still derived from the shared model afterward. Owning generated-form work must prove behavior when the model changes during these awaits, without removing validation or target guards.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Restore nullable-clean net10 generated validation after the concurrent alias guard (EC1, high).
  evidence: The validatedEditContext alias is narrowed, while the synchronous branch dereferences nullable _editContext. Independent reviewer reproduced CS8602 against Microsoft.AspNetCore.App with nullable warnings as errors. No earlier field guard exists in SubmitAsync. The stale extraction fixture currently masks this compilation regression; fix the owning emitter and its async replacement anchor together.

## Review correction — D4 remains scoped/open (2026-11-15)

The earlier “D4 technical evaluation gap resolved” entry describes insufficient top-level queries and is superseded by Story 16.1's append-only Review Addendum. CounterFixture's standalone Release query has an empty EventStorePath and dangling unconditional source edge, so its package-context interpretation is withdrawn. Its inherited Debug/source context is valid. Sixteen evaluated immediate AppHost/UI source edges (fourteen projects) inherit effective EventStore 5.1.0; Parties SDK 4.2 views are true and standalone Debug controls select 4.2.0. This closes only those evaluated context questions. D4 remains open for unenumerated transitive/restore/build and path-only launch contexts; package-runtime coverage is not proved. Both Tuple Records remain byte-identical.

Repository-wide coordination remains an unmet prerequisite/open Release Owner action. With no supplied working calendar, the current incident uses conservative UTC disposition due `2026-11-15T21:49:35Z`, four elapsed hours after first drift, while retaining the original outer deadline and Architect involvement. No named owner receipt is claimed. Expected seal-transition refusal alone is not failed successor qualification. Overall Quality failure still leaves G-3's passing-workflow release gate unmet.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-quality-gate-2c-current-tuple.md`
  summary: Consider durable workflow-expression regression execution for manual Quality concurrency (QC-BH1/QC-VG1).
  evidence: Existing CI governance tests protect the main-ref acquisition script and trigger layout but do not execute the concurrency expression. Current change is verified through eight assertions and two negative controls using temporary GitHub-maintained @actions/expressions@0.3.61; all pass, with no repository dependencies added. A future CI harness should preserve automatic ref-based cancellation and distinct manual run-ID groups without mirroring expression text.

## Green-successor dispositions — Story 16.1 and owner-pin repair (2026-11-15)

At `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc`, primary automatic Quality 43755163930 attempt 1 is fully successful in all eight jobs; shared CI 43755164227 and supplemental isolated main manual Quality 43755164106 also succeed. The later green Tuple Record uses primary counts only. Earlier failed/cancelled entries remain historical observations.

- D1: the requesting-user-approved bounded historical scope exception is included in the separate engineering acceptance receipt. Historical AC 3/strict-attribution failures remain failures; no future scope waiver or role credential is invented.
- D2: exact reseal and later active-policy qualification are complete; catalog and all Gate 2c / Epic 9 required steps succeed on the current full-green tuple.
- D3: protected main manual scheduling in e0 preserves automatic cancellation groups, main-only acquisition and all guards/pins; both full runs succeed. Repository-wide coordination and a named Release Owner/Architect incident/lineage disposition remain open. The due times and exact-tuple approval requirements are unchanged.
- D4: direct scoped property questions are evidenced for 35 actual source consumer contexts / 27 projects, seven standalone SDK42 controls and two own Release root controls. Effective source selection is 5.1.0; standalone Parties 4.2.0 divergence, UI property-only mode and invalid CounterFixture Release are explicit. Four nonconsumer framework negotiations plus four dependent edges, launch-time contexts, restored assets and package-runtime coverage remain limits; no blanket coverage closure is claimed.
- The five failed default invocations from Quality 43744582233 now each report Passed in primary artifact 14179161540 after source fixes 984b6be79a09e5e5796f75c9c0eb35ab4ccc2707 and a6ed4b94b74aacf833c76ba1391a51e383bd6478. This closes those current failure/extraction/nullable-alias cases (BH1/EC1/EC2/VG1) without rewriting their historical result.
- Remaining BH2 derived-value/revision behavior predates the policy repair and remains with generated-form ownership. BH3's unproved post-check mutation window is scoped to the concurrent check lineage from 923988d855cd6131b4287e3da763f12baf60ab22 and remains separate; source-fix/default-test success does not prove these scenarios.
- QC-BH1/QC-VG1 durable workflow-expression CI integration remains future work for scheduling change e0. The temporary eight assertions/two negatives and completed hosted runs are real current evidence, not a committed permanent regression harness.
- Primary Epic 9 has one final passing JUnit test and one Playwright-flaky result: first execution failed, configured retry 1 passed. Preserve that outcome; do not copy another run's zero-flaky result or claim first-attempt browser success.

Story 16.1 engineering acceptance is recorded separately and state is done. Migration approval, role transfer, named migration receipts and G-3 closure are not supplied; Stories 16.2/16.3 remain pending.

## Epic 16 approval preparation — 2026-11-15

The accepted Story 16.1 record at tested candidate `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc`, primary Quality 43755163930 attempt 1, and D1 engineering acceptance remain unchanged. Current main/capture revision `695d23149c56a6104e81d23a54116b4fb914df95` is two documentation commits later, with the same EventStore/Builds/catalog selections; it is not the tested tuple. No evidence or approval transfers to it.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Confirm current named approval authority and resolve the coordinated-window/latest-main lineage conflict before exact-tuple migration decisions; G-3 remains open.
  evidence: The [prepared owner decisions](epic-16-context.md#prepared-owner-decisions--2026-11-15) cite separate historical role evidence for Jérôme Piquot / jpiquot / Administrator. Current EventStore-maintainer remit/availability, FrontComposer-maintainer and Release Owner authority, and Product/Architect capacities remain unconfirmed. Story 16.2 is not invoked because transfer necessity is not established; if authority must move, all three named Product/Architect/Release transfer decisions are required first. Release Owner with Architect must select one fresh coordinated attempt, rejection with corrective work, or explicit planning amendment request by unchanged incident due `2026-11-15T21:49:35Z`. Original outer deadline `2026-11-16T17:27:10Z` is unrenewed. No global coordination or named disposition receipt is claimed. The Story 16.3 draft gives the exact four identities, existing CI/artifact links, scoped property/package/runtime/retry limitations and three separate approve/reject requests. All migration decisions remain pending. Closure requires all prerequisites and valid current exact-tuple owner approvals; missing, rejected, expired or mismatched decisions keep G-3 open.

All prior deferred findings/outcomes remain intact. This entry continues D3's existing authority/coordination/lineage work; it creates no evidence workflow and closes no unrelated residual.

## Epic 16 named response — 2026-11-15

The [Story 16.3 human response](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#human-response-and-incident-disposition--2026-11-15) supersedes the preceding preparation's pending-identity state. The user confirmed jpiquot separately in all five requested capacities and provided “approve” for all three migration-owner decisions on the exact accepted C tuple. Story16.2 is **not invoked** because the original EventStore authority is available. The received approvals remain ineligible for G-3 while coordination/current-candidate lineage prerequisites are unmet; they are neither missing human answers nor operative release approvals.

The named Release Owner/Architect selected the recommended **request for a planning amendment**, recorded `2026-11-15T21:49:02Z` before incident due `2026-11-15T21:49:35Z`. That incident-disposition request is supplied; it does not close D3's coordination/lineage work. The [concrete proposed text](../planning-artifacts/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md) now awaits explicit Product/Architect/Release decision. jpiquot owns this planning decision and prospective coordination; the actual workspace automation owner, active-session acknowledgments and hold times remain required or must be recorded unavailable. Original outer deadline `2026-11-16T17:27:10Z` is unchanged.

C `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc` and R `695d23149c56a6104e81d23a54116b4fb914df95` remain distinct. R's independent Quality43759663406 now succeeds, but no new R capture or owner approval is claimed. Historical records, current property/runtime/retry limits and all unrelated deferred findings remain unchanged. No new evidence workflow, selector exemption, gate waiver, automatic receipt activation or G-3 closure is introduced.

## Epic 16 planning and coordination questions answered — 2026-11-15

The [actual planning receipt](../planning-artifacts/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#planning-approval-receipt--2026-11-15), received `2026-11-15T21:58:49Z`, adopts the concrete amendment with jpiquot separately approving as Product Owner, Architect and Release Owner. The five previously requested capacities were explicitly confirmed at `2026-11-15T21:49:02Z`; the original EventStore maintainer is available and 16.2 is not invoked. The latest “2 jpiquot and confirm” additionally names the workspace automation owner and attests actual prospective session/automation coordination from receipt to no later than original outer deadline `2026-11-16T17:27:10Z`, ending earlier on decision, drift or urgent fix. No earlier global hold, individual roster or independently observed acknowledgments are invented. The identity, concrete amendment-decision and prospective coordination questions are answered; their preceding pending states remain historical.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Current-candidate exact capture and operative migration receipts remain blocked; jpiquot as Release Owner with Architect involvement owns readiness or a terminal blocker/next-action disposition by `2026-11-16T17:27:10Z`.
  evidence: Tested C `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc` and current record/main R `695d23149c56a6104e81d23a54116b4fb914df95` remain distinct. C's three received approvals stay nonoperative and never activate or transfer through planning adoption or later coordination. R's independent green Quality supplies no exact R capture or owner decisions. R or any different release candidate needs its own exact four-part 16.1 capture, passing required same-attempt live lanes and overall Quality, and three valid named receipts within an authorized window. Exact-current-main, successful push CI/Quality and protected-credential current-main rechecks remain; record descendants gain no exemption. This adoption authorizes no recapture, fresh attempt, release or automatic retry loop. If the valid attempt cannot finish by the original deadline, end it with G-3 open; any fresh attempt needs a separately explicit named schedule of at most 24 hours and its own evidence and decisions.

This continues the existing D3/current-candidate approval residual and closes no unrelated technical findings. Story 16.1 remains done, 16.2 not invoked/backlog and 16.3 in-progress; **Epic 16 / G-3 remain open**. All immutable tuples, D1 acceptance, source/property/package/runtime/browser limits and BH2/BH3/QC-BH1/QC-VG1 deferrals remain unchanged.

### Review clarification of coordination, lineage and cadence — 2026-11-15

The [review clarifications](../planning-artifacts/sprint-change-proposal-2026-11-15-epic-16-approval-lineage.md#review-clarifications--2026-11-15) preserve the approved rule and earlier records. Accept jpiquot's resolved automation-owner identity and coordination attestation from `2026-11-15T21:58:49Z`; provision 4's active-session roster/acknowledgments remain undocumented and required. Hold-ending “decision” means final migration disposition or named terminal blocker disposition, with drift, urgent fix or original deadline `2026-11-16T17:27:10Z` also ending it; the planning approval at hold start does not end it.

The structural record-descendant/current-main cycle remains blocked: committing another capture/receipt advances main, so another capture alone is insufficient. jpiquot as Release Owner with Architect must bound its resolution under unchanged exact-current-main/evidence/receipt and release guards, or record a terminal blocker and next action by that outer deadline. The supplied parent GitHub main and C/R run queries completed by `2026-11-15T21:59:14Z`; separate parent review metadata at `2026-11-15T22:13:43Z` reports R's last required success `2026-11-15T20:57:29Z` and capture deadline **`2026-11-15T22:57:29Z`**. This establishes time-only eligibility at that observation, without capture/receipt transfer, deadline extension, recapture, retry or new-attempt authorization. No new remote check is made. **16.3 remains in-progress; G-3 remains open**, with 16.1 done and 16.2 not invoked/backlog.


## Lineage-procedure preparation result — 2026-11-15

Prepared [one conditional M procedure](epic-16-lineage-procedure-2026-11-15.md) under the latest bounded instruction. It proposes the same-repository `refs/heads/docs/epic-16-b34be924-records` for owning 16.1/16.3 records, immutable capture/receipt permalink discovery and human release review while main remains M `b34be9245443d21b72a6076cf205bbbc8a8c521f`. This is a reasoned implementation for owner review of the already approved amendment, not a new adopted amendment or a workflow input. Another record commit on main restarts the lineage cycle. No future branch, commit, push, capture, coordination contact, workflow run or release is authorized by preparing this document.

The implementation agent's read-only main/run checks completed by `2026-11-15T22:57:50Z`: main remains M; Quality 43771512600 attempt 1 and CI 43771512961 attempt 1 remain in progress. Exact M tree/catalog reads confirm EventStore `fdb59895975e86a1e234325a01237f259cdbd53b`, Builds `73e60af8a1fcdf3f06726d5d1b6e1199cce778ee` and empty-property default `5.1.0`, preserving SDK42 opt-in `4.2.0`. No M runtime capture, green-run claim, copied C/R counts, D4 evaluation or migration decision is added.

R's capture deadline **`2026-11-15T22:57:29Z` has expired**, checked at 22:57:50Z and separately by the parent at 22:57:55Z, with no new capture. C's timely accepted record remains historical and its 22:12:06Z capture deadline is past; its earlier decisions remain nonoperative. M's committer timestamp is 22:50:16Z, push-run creation is 22:50:30Z, and the parent main read completed by 22:53:23Z observed the R-to-M change. None is an exact observed push/drift timestamp; the observed change ends reliance on the earlier attested hold. Complete actual FrontComposer-main writer/automation coverage and dated acknowledgments, M-specific scheduling/hold continuity and admissibility of the already-running evidence remain unestablished. If current M evidence cannot be admitted without a prospective authorized window, stop rather than reinterpret the prior schedule. A green run or off-main storage/Git permission does not authorize qualification or a fresh attempt.

jpiquot as Release Owner with Architect involvement owns the actual bounded disposition no later than unchanged **`2026-11-16T17:27:10Z`**: satisfied readiness or the concrete remaining blocker and next owner action. This preparation supplies no decision, renewal, automatic retry or publication. **16.1 done; 16.2 not invoked/backlog; 16.3 in-progress; Epic 16/G-3 open.** Historical text, frozen intent, all 16.1 bytes and all prior evidence/limits remain intact.


### Completion observation and disposition target — 2026-11-15

At the implementation agent's read-only GitHub checks completed by **2026-11-15T23:01:52Z**, main remains M, M CI 43771512961 attempt 1 succeeds, and M Quality 43771512600 attempt 1 remains in progress. R's 22:57:29Z capture deadline is expired; C's timely accepted capture remains valid historical evidence. Neither deadline is renewed and no M capture is made. The original outer cap 2026-11-16T17:27:10Z remains time-unexpired at this observation.

The original incident disposition was already met at 21:49:02Z. The observed R-to-M change separately engages the retained four-working-hour owner rule; no exact drift timestamp or working calendar is supplied. The procedure recommends **2026-11-16T02:50:16Z** as a conservative proposed handling target referenced to M’s 22:50:16Z committer metadata plus four elapsed hours, bounded by the unchanged outer cap, strictly as a preparation recommendation; it is not a derived actual-drift deadline. It creates no adopted calendar, renewed allowance, schedule, owner receipt or execution permission. jpiquot as Release Owner with Architect involvement must record the actual disposition.


### Final parent observation — 2026-11-15

The parent's read-only batch started with UTC clock `2026-11-15T23:17:14Z` and completed before the next clock read `2026-11-15T23:18:19Z`. GitHub main remained M `b34be9245443d21b72a6076cf205bbbc8a8c521f`. Primary Quality 43771512600 attempt 1 remained in progress, with build-and-test still pending overall completion. Its [attempt-specific jobs](https://api.github.com/repos/Hexalith/Hexalith.FrontComposer/actions/runs/43771512600/attempts/1/jobs?per_page=100) contained all eight jobs and all 32 required catalog/four Gate 2c/27 Epic 9 steps successful. Last required completion was **`2026-11-15T23:11:05Z`**, so M's independent time-only capture deadline is **`2026-11-16T01:11:05Z`**. Overall Quality success remains required; waiting for it does not pause this clock. These are metadata observations, not a new 16.1 capture or evidence admission.

R's no-capture deadline `2026-11-15T22:57:29Z` is expired. The original outer deadline remains **`2026-11-16T17:27:10Z`**. No deadline is renewed, and M's independently calculated cadence neither transfers R/C evidence nor authorizes an attempt. The procedure remains conditional on actual M-specific schedule/admission, complete writer/automation coverage and dated acknowledgments, separate Git/capture authority, passing overall Quality and valid exact-M receipts. The independent G-8 production halt remains. **Story 16.3 in-progress; G-3 open; Story 16.2 not invoked.** No new decision or Git authorization is requested by recording this observation.

## Epic 16 M terminal disposition — 2026-11-16

The [Story 16.3 terminal disposition](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#m-terminal-disposition--2026-11-16), with receipt observed at `2026-11-16T10:10:24Z`, records jpiquot, acting as Release Owner with Architect involvement, selecting “End; correct course”. The conditional M attempt is ended, and the [M lineage procedure](epic-16-lineage-procedure-2026-11-15.md#terminal-disposition--2026-11-16) was never executed. This section supersedes the preceding pending-disposition state from that receipt onward; those sections remain history.

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: G-3 candidate-identity correct course. jpiquot (Release Owner with Architect involvement) runs `bmad-correct-course` on what a migration approval binds to, how release verifies it, and whether the coordination, cadence and record-lineage controls remain. It must address both actual causes (C/R self-record supersession; M's preconditions, required before step 1 and unsupplied at the receipt) plus the `/pushall` gitlink-sync input. Closure: that proposal is approved or rejected. No due date supplied. The independent G-8 production halt remains.
  evidence: C `e0eef14ddbbcd03823863a4f417a4b07f6f5bafc` and R `695d23149c56a6104e81d23a54116b4fb914df95` were each superseded on first-parent main by their own record lineage: C by `902fe13fc411c9eb7cd3786180761a904a3b47fb` and then R, which records C's capture; R by M, which records R-time amendment adoption and review. Per parent observation, from C through `fb454047dbf45f2bbd1a58bd6b84bb7ef056a3e2` only the FrontComposer commit changed; EventStore, Builds, catalog default 5.1.0 and the absent root preset stayed the same. M `b34be9245443d21b72a6076cf205bbbc8a8c521f` stayed main at least until `11c8377a858a756c4e4069bf08e62db1f58e1733` (commit time 2026-11-16T05:01:35Z; its push Quality 43807619578 was created at 2026-11-16T05:01:57Z). Its capture never ran because M admission and schedule, a complete writer roster with dated acknowledgments, and record-ref Git authorization were never supplied, and its capture deadline `2026-11-16T01:11:05Z` expired while M was still main. M Quality 43771512600 and CI 43771512961 attempt 1 succeeded, but no M Tuple Record or decision exists. Later main moved EventStore to `97c02f7bf99a694528a2b15f0b3b0a6e5fb10e9d`, Builds to `65fd22f37b9fad64b595841923cdbe050563ab99` and the catalog default to 5.1.1, with new SDK42 source-mode gating from Builds `801f268cd1b37ecae41d4fb20d115c055b4c5793`. Both tuple moves were workspace `/pushall` gitlink syncs; `c6233bdaf445d6a87e465a1e67f9eb266b0e322f` (2026-11-16T08:47:45Z) landed while the owner question was open, and seven other gitlinks also moved. Current-main push CI 43834275373 and Quality 43834274896 failed. The related action items E11R-AI-1 (likely redefined by the correct course) and E12R-AI-2 (gitlink-bump bundling, bearing on the red current main) are unchanged. C's three received decisions stay nonoperative. The example direction “approve the runtime tuple (EventStore/Builds/catalog) and have release verify it” is input to the correct course only. If the proposal is rejected, provision 5's existing fresh-attempt rule continues unchanged, and Epic 17's final readiness keeps waiting on G-3. As of this build (`2026-11-16T11:03:16Z`), this build committed nothing, under the user's “no commit” answer. The first commit carrying these records that is reachable on `origin` closes the durability item by itself; its commit and push metadata is the evidence, and no follow-up edit is needed. If no such commit is reachable by `2026-11-16T17:27:10Z`, jpiquot as Release Owner reports missing repository durability as the remaining blocker in the owner decision conversation, Claude Code session `f1c496f3-d5c9-4e70-9e18-2c6ba8cc8d69` (distinct from the earlier thread `01a1e169-527e-7800-bc63-aa56bca0b1eb`).

This continues the existing D3/current-candidate approval residual and closes no unrelated technical findings. **Story 16.1 done; Story 16.2 done as not invoked; Story 16.3 in-progress; Epic 16 / G-3 open.**

## Epic 16 candidate-identity planning adoption — 2026-11-16

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: The candidate-identity correct-course decision action is closed by jpiquot's actual “approve” as Product Owner, Architect and Release Owner, observed at 2026-11-16T12:23:13Z. Adopt Option A and §§3.1–3.5 of the complete proposal prospectively: exact four-part tested-candidate identity, authorized same-repository off-main records and readiness before qualification. The remaining action is jpiquot as Release Owner with Architect completing actual §3.2 preflight with workspace automation and repository/Git owners before any separately authorized future schedule. No candidate, record-ref name, schedule, working calendar, new acknowledgment or operational authority is supplied. No new due date is assigned. E11R-AI-1 stays open and E12R-AI-2 in-progress; 16.3/Epic 16 stay in-progress, G-3 stays open and G-8's halt remains independent.
  evidence: The [planning receipt](../planning-artifacts/sprint-change-proposal-2026-11-16.md#planning-approval-receipt--2026-11-16) and [owning adoption](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#candidate-identity-planning-adoption--2026-11-16) preserve the actual answer and supersede only the pending correct-course decision state. C/R self-record supersession and M's never-supplied execution prerequisites remain distinct causes; M's capture deadline expired while M was still main. The M procedure remains ended, never executed and must not be executed; C's statements remain nonoperative, with no evidence or approval transfer. Prior records, decisions, deadlines, limits and durability conditions remain history with their original scope. Planning sources and tracking are updated; no qualification, Git action or release is performed. Epic 17's final readiness continues waiting on G-3.


## Epic 16 delegated prospective preflight — 2026-11-16

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: The user delegated routine preflight choices; the [owning plan](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#delegated-prospective-preflight--2026-11-16) now supplies an exact reproducible planned candidate, 2026-11-17 08:00–16:00Z window, role appointments, record-ref/worktree, proposed Git/retention scope and incident calendar/channel. jpiquot as Release Owner with Architect involvement owns obtaining the remaining actual writer acknowledgments, capacity and scoped storage authority. Do not ask the user to design those routine choices again.
  evidence: Planned T ffb75718c02dafd9b7f0ae777e937d34893962da is calculated from exact existing-tree commit bytes but is uncreated. The 07:45Z cutoff and future window are preparation selections, not an authorized or started attempt. Session/process/workflow observations provide leads, not complete writer coverage. No actual hold acknowledgments, reviewer acceptance, new Git permission or remotely durable record storage is claimed. Prior no-commit scope, all historical deadlines/decisions, current in-progress/open states and independent G-8 halt remain. No-go clears only when actual approved §3.2 evidence exists; a missed slot stops without automatic renewal.


## Story 17.1 review deferrals — 2026-11-16

- source_spec: `_bmad-output/implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md`
  summary: Builds code selected by the mutable `main` branch feeds the release prerequisites and other lanes. Examples: `quality.yml` L52/L893 `Hexalith.Builds/Github/initialize-build@main`; codeql, commitlint and dependency-review reusables `@main`; nightly, quarantine, flaky and mutation `initialize-build@main`. The five-identity register does not record these refs as out of scope or nonconforming.
  evidence: `grep -n -E "Hexalith\.Builds/[^@]*@main" .github/workflows/*.yml` lists 11 floating references at baseline `eddca353d566554af527064925798ec827e07c36`. A successful `quality.yml` run is a release-gate prerequisite, so mutable Builds code can influence it. This predates Story 17.1, which neither changes workflows nor is allowed to (Blind Hunter BH-7, review pass 1).
- source_spec: `_bmad-output/implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md`
  summary: No interim containment instruction or deadline exists while `HEXALITH_RELEASE_PUBLISH_ENABLED` reads `true`. No source tells operators not to dispatch `release.yml` or approve `production` until literal `false` is recorded. NC-35 names no deadline, escalation or responsible contact for the ongoing deviation.
  evidence: The authenticated read at 2026-11-16T15:55:29Z returned `true` (updated 2026-10-05T06:13:40Z). v4.6.0–v6.0.0 were published, so any dispatch can publish today. The previous docs page told operators to set `true`, so the gap predates Story 17.1. Containment and deadlines are Release Owner decisions for Story 17.2's incident runbook and GOV-ACCEPT-1 (Blind Hunter BH-11, review pass 1).

## Deferred from: code review of spec-17-1-reconcile-publication-governance-sources.md (2026-11-16)

- source_spec: `_bmad-output/implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md`
  summary: Eight `evaluator_authorizations.release` rows in `eng/dependency-graph-policy.json` still authorize older `.github/workflows/release.yml` blobs. Each delegates to the Builds `domain-release.yml` reusable, at `4eb33928a1d8c7775f97221cf9edc171db0cb5f8`, `0a3508b3e5685602dc13983c5371cab7fabaf015`, `99d5a46c3d0db007b2d2f9c5e277a7d2c32b9a38`, `a8a50859fa2f27f511a9470dfe1e3ae54d0ebc1a` or `3f0e3595be693fce56a37648c0bd0f89390f5fd3`. These are legacy publication-capable paths: a byte-identical revert of `release.yml` would still match an authorized row. NC-34 and identity-register row 2a cite only the `release-publish.yml` rows.
  evidence: Review pass 2 (Blind Hunter BH-5) listed the 13 `release` rows at `5a7e2a2ad0de47ddb566b7d23ac58ccee666e834`. Eight name `reusable.workflow_path` `.github/workflows/domain-release.yml`; five name `release-publish.yml` (`c97156de…`, `2670339e…`, `31c6ecd0…`). NC-16 covers only the `0a3508b3…` rows. The rows predate Story 17.1, which may not change the policy. Pruning them, or recording them as non-conforming, needs a Release Owner decision and a two-phase policy change (NC-7 pattern).
- source_spec: `_bmad-output/implementation-artifacts/spec-17-1-reconcile-publication-governance-sources.md`
  summary: No test runs the hardened `eng/release_contract.py builds` gate against the committed `.github/workflows/release.yml`/`.github/workflows/release-publish.yml` pair. Every `validate_builds_identity` fixture is synthetic, and the live acceptance is a manual command. A plausible caller edit, such as a second `builds-execution-sha: ${{ env.BUILDS_EXECUTION_SHA }}` input, passes CI, Quality and `CiGovernanceTests`. It then fails `verify-source` at the next dispatch.
  evidence: Review pass 2 (Verification Gap VG-1, Blind Hunter BH-14), at `5a7e2a2ad0de47ddb566b7d23ac58ccee666e834`. The failure is fail-closed in the first `release.yml` job, before `production` approval or any side effect. Repairing it needs a workflow edit plus an earlier `evaluator_authorizations` commit. 27 commits touched the two workflows between 2026-08-01 and 2026-11-16.
  reason: Deferred by human decision on 2026-11-16: it guards a path that must stay halted. Add the committed-caller acceptance test with the Epic 17 caller switch (GOV-B to GOV-H, Stories 17.3–17.7), when the gate is rewritten for the split topology. Decide then whether the test fits the Hexalith baseline "Do not write tests that assert workflow YAML". `tests/eng/test_release_contract.py` L148/L968/L997 already read `release.yml`.

**Correction — 2026-11-16, Story 17.1 review follow-up (BH-11, pass 1 containment deferral):** The earlier claim that no source prohibits release approval or dispatch before a literal-false observation is incorrect. The GOV-1 spine's Adoption and Release Eligibility section already prohibits both until the Release Owner or a repository administrator sets literal `false` and an authenticated API read records that value and the server timestamp. The G2 request's Deny-Only Publication Stop section also requires setting and verifying literal `false` before either approval or dispatch. Preserve the earlier deferral as review history; its unresolved scope is the containment deadline, escalation and explicit public operator guidance for Story 17.2 and GOV-ACCEPT-1.

## Epic 16 authorized preflight operator stop — 2026-11-16

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Human-owned G-3 preflight stop and CiCd adoption/compatibility disposition. jpiquot as Release Owner with Architect involvement records the actual bounded stop/corrective disposition, routes the exact pinned Builds/configuration mismatch to CiCd ownership, and accepts or revises the concrete next action in Codex thread `01a1e4c9-0aad-7c03-ab11-b6b4dd06c3e8`. Due `2026-11-17T10:39:17Z`, four working hours from the `2026-11-16T14:39:17Z` incident observation under the accepted Monday–Friday 09:00–17:00 Europe/Paris calendar and before the selected 16:00Z cap. Closure requires the actual owner disposition with its bounded next action; the operator stop does not sign that decision. Qualification and all pushes stop; the selected November 17 08:00–16:00Z slot must not start or automatically retry. New records are local-only and missing remote durability is reported in that decision conversation; no repair or replacement candidate is authorized here.
  evidence: The [owning execution and stop record](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#authorized-preflight-execution-and-stop--2026-11-16) preserves the actual scoped authorization, observed after receipt at `2026-11-16T14:35:53Z`, exact T `ffb75718c02dafd9b7f0ae777e937d34893962da`, local record ref `refs/heads/docs/epic-16-ffb75718-records` and persistent isolated worktree created by `14:39:17Z`, with all four preflight records transferred. T retains EventStore `97c02f7bf99a694528a2b15f0b3b0a6e5fb10e9d`, Builds `65fd22f37b9fad64b595841923cdbe050563ab99`, catalog default `5.1.1`, conditional package SDK42 `4.2.0` and no root preset. Original local main `eddca353d566554af527064925798ec827e07c36` is preserved ahead of observed live main/base `bc9dbedc6141b750ca92f01b40ac840dc2066704`; local divergence is not remote drift. The mandatory `run-with-temp env PYTHONDONTWRITEBYTECODE=1 python3 references/Hexalith.Builds/check.py` exited 1 for missing `.github/hexalith-ci.json` at the original root and independently at exact T with pinned Builds. It blocks every push, including records; this is a prerequisite failure before the cutoff, not failed qualification or cutoff expiry. CiCd owner/session `01a1e494-3a92-70f3-8aec-5092e973ca15` acknowledged ownership and routing at `2026-11-16 14:39 UTC`, without claiming independent verification or FrontComposer exception authority. The [actual dated contacts](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#actual-writer-contacts-and-bounded-acknowledgments) establish only their owners' task/child/job abstentions or absence of FrontComposer-main scope; their source IDs and limits remain recorded there. Human/editor/other-host/app/job coverage, actual review capacity and retention acceptance remain incomplete; truncated inventories and refused collaborator/app access prove none of them. No candidate push, qualifying run, Q/S/F, runtime test, release or background timer exists. Historical evidence/deadlines and the 07:45Z preflight cutoff are unchanged; no automatic retry, deadline renewal or operative approval is supplied.

This is one human-owned continuation of the existing G-3 readiness/approval residual. Story 16.1/16.2 remain done (16.2 not invoked), Story 16.3/Epic 16 in-progress, G-3/E11R-AI-1 open and E12R-AI-2 in-progress. C's decisions remain nonoperative, Epic 17's final readiness keeps waiting, G-8 remains independent and all unrelated findings remain untouched.


## Epic 16 actual stop disposition and accepted CiCd routing — 2026-11-16

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: jpiquot as Release Owner with Architect involvement has actually recorded the stop and accepted the next action: route the exact missing CiCd-owned configuration / pinned-Builds mismatch to a separately authorized CiCd adoption or compatibility decision, preserving local evidence and keeping every push blocked. The pending-human-answer item is answered; the CiCd action and remote receipt durability remain unresolved. No configuration/workflow edit, bypass, candidate substitution, restart, new deadline or publication is authorized. The selected November 17 slot stays stopped; G-3/Story 16.3 remain open/in-progress.
  evidence: The [owning receipt](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#human-stop-disposition-and-accepted-next-action--2026-11-16) preserves the actual answer “Record the stop and accept this next action”, observed by the first post-answer UTC read `2026-11-16T15:02:34Z` in the existing owner conversation. It precedes the unchanged `2026-11-17T10:39:17Z` disposition due; no authoring time is inferred. The original 07:45Z preflight cutoff and historical deadlines are unchanged. Mandatory Builds check exit 1 for missing `.github/hexalith-ci.json` still blocks all pushes, including `docs/epic-16-ffb75718-records`; record commit `264411d10d270ee566359cf1f6753d57223b4a9f` and this receipt are local-only. No migration approval, writer/capacity/retention acknowledgment or qualification evidence is supplied. Existing readiness-routing actions, 16.1/16.2 done, E11R-AI-1 open, E12R-AI-2 in-progress and G-8 independent remain.

- source_spec: `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md`
  summary: Restore exact release-entry constraints in the generated Epic 17 agent context before downstream publication implementation consumes it.
  evidence: Story 17.2 review BH-7 verified that the refreshed epic-17-context.md omits the prior explicit refs/heads/main requirement, lowercase 40-hex candidate equal to live main, successful candidate CI and Quality runs, and authenticated run-bound CI handoff. Canonical governance sources are unchanged. The review workflow routes agent-context edits to deferred work; consult those authorities until the generated context is repaired.

## Epic 16 stop-record reachability and remaining owner actions — 2026-11-22

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: The historical stop records are reachable from origin/main. The selected record branch was absent from the remote listing. jpiquot as Release Owner with Architect involvement follows up on the accepted CiCd route and routes the retention disposition to the repository owner. The November 17 slot remains closed. G-3 requires a separately authorized candidate with its own preflight, evidence and human decisions.
  evidence: The [November 22 reconciliation](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#current-main-and-the-stopped-preflight--2026-11-22) identifies the merge, the current pre-adoption checker policy, and the dependency graph failure on the committed Platform pin at `f73a8f25`. The Architect and Release Owner must decide how to recover the base before selecting it. Story 16.3 and Epic 16 remain in-progress, E11R-AI-1 open and E12R-AI-2 in-progress.

## Deferred from: code review of spec-17-2-publish-and-exercise-the-release-incident-runbook.md (2026-11-22)

- F1 carries forward the existing BH-7 task. Restore live-main equality, candidate CI/Quality success and authenticated handoff requirements in the generated Epic 17 context.
- F2. Restore AD-15 classifier precedence in the generated context. Incomplete or unequal external publication takes precedence over a missing handoff.
- F3. Update the generated context to the November 19 GOV-1 amendment. FrontComposer owns the builder and protected publisher workflows. The accepted Builds revision supplies the implementation actions.
- F4. The Story 17.8 preservation-gap triage deadline accepted by `jpiquot` was November 18 at 00:00 UTC. No dated disposition was located in the tracked release records on November 22. The Release Owner and Story 17.8 owner retain the follow-up. Verified immutable preservation remains a recovery prerequisite.

November 22 disposition for Story 17.2. F1 (the earlier BH-7), F2 and F3 were applied to the Epic 17 context following the user's instruction. F4 remains overdue with `jpiquot` and the Story 17.8 owner. The user could supply neither a new date nor a triage receipt. The existing recovery hold still applies.

November 28 disposition for Story 17.2 (observed `2026-11-28T07:29:30Z`). `jpiquot` triaged F4 (“confirm 1A, 2A, and 3A”): AD-15 immutable preservation remains routed to Story 17.8 in normal Epic 17 order (after Stories 17.3–17.7) with no interim ambient workaround. This closes the overdue November 18 triage action while keeping real product retry forbidden until Story 17.8 is implemented and independently verified. See [the November 28 approval and triage receipt](spec-17-2-publish-and-exercise-the-release-incident-runbook.md#revised-runbook-approval-verification-confirmation-and-f4-triage-receipt--2026-11-28).

## Deferred from review of story Markdown task evidence — 2026-11-23

- source_spec: `_bmad-output/implementation-artifacts/spec-story-markdown-task-evidence.md`
  summary: Exclude hidden HTML authoring comments from general task evidence.
  evidence: A pathless checked task with only `<!-- Blocker example -->` in its Test Evidence section passes. Cover comment-only sections and comments mixed with visible evidence when defining how the validator handles HTML in Markdown.
  status: done 2026-11-23
  resolution: General evidence and blocker entries ignore hidden comments while preserving surrounding visible text. See `spec-checked-task-evidence.md`.

## Deferred from review of skill corpus validation and discovery — 2026-11-23

- source_spec: `_bmad-output/implementation-artifacts/spec-skill-corpus-validation-and-discovery.md`
  summary: Report errors in a supplied skill corpus baseline during release validation.
  evidence: A baseline returned by the parser after a file fails validation has diagnostics and an empty resource list. ValidateAgainstBaseline currently compares only its resources. A valid current corpus can therefore pass comparison against a malformed baseline.
  status: done 2026-11-23
  resolution: The release guard returns supplied baseline diagnostics and stops comparison on errors. Regression cases include an invalid parser result and an invalid provider snapshot that still has resources. See `spec-five-deferred-validation-fixes.md`.

## Deferred from review of migration diagnostics and results — 2026-11-23

- source_spec: `_bmad-output/implementation-artifacts/spec-migration-diagnostics-and-results.md`
  summary: Report well-formed migration diagnostics whose source is absent from the eligible project documents.
  evidence: MigrationPlanner joins normalized source keys against scanned documents. A diagnostic for a deleted, skipped, or uncompiled source has no match and is omitted. A follow-up can report that case with guidance to regenerate the sidecar.
  status: done 2026-11-23
  resolution: Unmatched diagnostics are reported as manual findings for the affected source path, with regeneration guidance in text and JSON. See `spec-cli-diagnostic-reporting.md`.

## Deferred from review of release evidence outputs — 2026-11-23

- source_spec: `spec-five-release-evidence-output-fixes.md`
  summary: Coordinate the incident placeholder check with other writers to the incident path.
  evidence: Both the baseline and current code allow a placeholder to overwrite a real incident written between its existence check and its atomic replacement. Exclusive staging keeps each report intact but does not coordinate the two operations.
  status: done 2026-11-23
  resolution: A staged placeholder can create the destination only when it is absent. Existing placeholders make retries idempotent. The publisher now delegates replacement to the atomic incident writer.
- source_spec: `spec-five-release-evidence-output-fixes.md`
  summary: Decide how release budget appends should handle a missing path explicitly supplied with `--manifest`.
  evidence: An absent file already selects the CLI tag and package-count fallbacks, including when the operator supplied the path. A distinct diagnostic for an explicit missing path needs a compatibility decision for callers running without a manifest.
  status: done 2026-11-23
  resolution: An explicitly missing manifest still permits the append using CLI values and emits a diagnostic on stderr. Omission keeps the same fallback silent.

<!-- Originally after DW-1991 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-1980.md`
  summary: Verify that generated command routes expose the main landmark name before route focus lands.
  evidence: `FcContentLabel` registers its name from `OnAfterRender`, and the shell applies it on a later render, while `FcRouteFocus` moves focus from its own `OnAfterRenderAsync`; a screen reader could announce the unnamed landmark first. Unverified (medium if confirmed): a native NVDA run on `/commands/Counter/ConfigureCounterCommand` that records the announced landmark name would settle it.

<!-- Originally after DW-2012 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-886.md`
  summary: Decide whether the English authorization copy and generated fallbacks should quote the command label too.
  evidence: When a command has no display name, `CommandFormTransform.BuildButtonLabel` splits the type name into words, often a noun phrase, so "You do not have permission to Protected Two Field Compact." reads badly. The test rows at `CommandRendererWrapperIntegrationTests.cs:879` and `:941` pin that English output. French now quotes the label; the English resources and the generated fallbacks in `CommandFormEmitter` and `CommandRendererEmitter` still insert it bare.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-892.md`
  summary: Decide whether a tenant change detected by `Revalidate` should report HFC2019 instead of HFC2017.
  evidence: `FrontComposerTenantContextAccessor.Revalidate` calls `TryGetContext(snapshot.TenantId)` first, so a snapshot whose tenant changed fails as TenantMismatch (HFC2017). Only a user change reaches the StaleTenantContext branch (HFC2019), although `FcDiagnosticIds` documents HFC2019 as "the authenticated context changed after the operation snapshot was accepted".

- source_spec: `_bmad-output/implementation-artifacts/spec-deferred-eventstore-boundaries-and-auth-help.md`
  summary: Define whether projection unsubscribe waits for admitted notifications or stops fan-out between subscribers.
  evidence: DW-922 suppresses callback dispatch when the original registration retires before admission. An already admitted callback can continue after unsubscribe, and the default detail notifier awaits its subscriber list in sequence. A stronger completion guarantee needs a reentrancy policy for subscribers that call unsubscribe.

<!-- Originally after DW-1990 -->

## Epic 16 prospective preflight plan — 2026-11-27

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Prospective §3.2 preflight choices prepared locally in `_bmad-output/` for current main `3dc3867bb48de8792e99f8786a72c0c3946868e4` without Git mutations or remote operations; readiness remains no-go. Planned uncreated T `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` carries four disclosed catalog-divergent root `Directory.Packages.props` presets vs pinned Builds `bf8a28b4bbcec619e8d9764d335f786f2bafb69e` (`HexalithEventStoreVersion`/`HexalithCatalogEventStoreVersion` `5.6.0` vs `5.5.1`, `HexalithCommonsVersion` `3.0.4` vs `3.0.2`, `HexalithConversationsVersion` `2.2.0` vs `2.1.0`, `HexalithPolymorphicSerializationsVersion` `2.0.2` vs `2.0.1`; plus matching cohort presets `HexalithMemoriesVersion` `4.1.1`, `HexalithTenantsVersion` `8.0.4`, `HexalithPartiesVersion` `4.0.1`), a proposed Monday `2026-11-30T08:00:00Z`–`2026-11-30T16:00:00Z` qualification window (`07:45:00Z` durable preflight cutoff), and proposed record ref `refs/heads/docs/epic-16-55ed3d84-records`. Before any qualification starts, accountable owners (`jpiquot` as Release Owner, Architect, FrontComposer maintainer, EventStore maintainer, workspace automation owner, and repository/Git owner) must resolve the full four-preset root-divergence posture (qualify disclosed presets vs align `Hexalith.Builds` first, invalidating T), record the open dependency-graph push-diff disposition covering the November 22 failed restoration (`4cecae4e` → `a79cc810`) and post-November-22 push-diff failures (`f3147e72`, `adcc8b32`, `55445f13`), perform live remote/ruleset/app checks, obtain complete writer/`/pushall`/`Hexalith.Builds` `main` coverage and dated hold acknowledgments, confirm actual reviewer/decision availability, grant scoped Git and retention authorization, and retain open follow-through on merge `66250f89230e1b261b51ce873c83d96176a9d325` retention and CiCd routing.
  evidence: The [prospective preflight plan](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#prospective-preflight-plan--2026-11-27) records the reproducible uncreated commit payload, all 10 committed gitlinks (including EventStore `295b5a6ba584167f21cfef40787477b8814e32da`, Builds `bf8a28b4bbcec619e8d9764d335f786f2bafb69e`, Platform `3bcac63c6fe20b46687b6e0bb7a333ea8c66fb4d`, AI.Tools `44140342fcd7ba9cbdcf7d989ff7c95aa75209d9`), standalone `dependency_graph.py validate` passing (`76` edges) vs `dependency_graph.py diff --event push` failing exit 1 on `f3147e72`, `adcc8b32`, and `55445f13`, absent `.github/hexalith-ci.json` (pre-adoption CI gates apply), 5-step execution/admission sequence, local process/workflow leads, and Monday–Friday 09:00–17:00 Europe/Paris incident calendar. No Git object, ref, worktree, remote read, session contact, hold acknowledgment, or migration decision was created. C's three statements remain nonoperative; November 17 slot for `ffb75718` stays closed; Story 16.1/16.2 done (16.2 not invoked); Story 16.3 and Epic 16 in-progress; G-3/E11R-AI-1 open; E12R-AI-2 in-progress; G-8 halt independent; Epic 17 final readiness waits on G-3.
  note: During final verification (`2026-11-27T17:30:19Z`), `/pushall` advanced `main` and `origin/main` to `31cd7c30acf3146e9cd31b0ae05ca1e164a61dd4` (`25` files in `eng/` and `SourceTools`), superseding planned uncreated T `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` before start without silent candidate replacement.

**Local follow-up, 2026-11-27.** At `a3b1e3da2e354cbb03f446541e4988eaab7117c4`, local graph validation and the three first-parent comparisons since the prior plan's base passed. The four previously failed push comparisons reproduced. The Architect and Release Owner still own those dispositions, and the four-preset qualification posture is still undecided. The `55ed3d84c44b49613d382fa76afcf5bc8d1e3894` plan remains superseded. [Exact comparisons and owner actions](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#local-graph-verification-after-candidate-drift--2026-11-27)

## Epic 16 Builds alignment and graph recovery — 2026-11-27

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Align Hexalith.Builds before qualifying a fresh candidate. The FrontComposer maintainer and Architect own the package inputs with Builds and CiCd, and the Architect and Release Owner own recovery acceptance for the actual event base and candidate.
  evidence: [Owner receipts](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#owner-decisions-after-local-graph-verification--2026-11-27) settle the package direction and retain all four failed comparisons. The [alignment and recovery handoff](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#builds-alignment-and-graph-recovery-handoff--2026-11-27) identifies the local catalog lead, remaining root-preset differences and sealed projection. Close recovery only with a passing actual base/candidate comparison and the required affected-module evidence. G-3 remains open pending the fresh candidate's evidence and receipts.

## Deferred from: review pass 2 of spec-17-2-publish-and-exercise-the-release-incident-runbook.md (2026-11-28)

<!-- Originally after DW-2003 -->

- source_spec: `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md`
  summary: Refresh `_bmad-output/implementation-artifacts/epic-17-context.md` with the 2026-11-17/19 literal-`false` emergency-stop observations, governance IDs in the Stories list, canonical runbook path, GOV-H asset-name constraint, and Story 17.15 sample-host assumption.
  evidence: Verified at `_bmad-output/implementation-artifacts/epic-17-context.md:7,11-26,31`; deferred per review routing rule because `epic-17-context.md` is a compiled agent-context file. Canonical planning and architecture sources remain authoritative.

- source_spec: `_bmad-output/implementation-artifacts/spec-17-2-publish-and-exercise-the-release-incident-runbook.md`
  summary: Update the `ARCHITECTURE-SPINE.md` Deferred incident-preservation link from the superseded November 17 runbook approval receipt to the current approved Story 17.2 receipt during the next governed source-reconciliation update.
  evidence: Verified at `_bmad-output/planning-artifacts/architecture/architecture-gov-1-2026-07-19/ARCHITECTURE-SPINE.md:1196`; deferred so Story 17.2 does not alter a `GOV-SRC-1` digest-sealed planning authority outside governed source reconciliation (`GOV-ACCEPT-2`).

<!-- Originally after DW-2013 -->

## Owner-approved SourceTools mutation deferrals (2026-11-28)

- source_spec: `_bmad-output/implementation-artifacts/spec-source-tools-fresh-mutation-controls.md`
  summary: Track hash-distribution performance for arithmetic mutants `13760`, `13761`, `15088`, `15089`, `15413`, `15414`, `15735`, and `15736`. The owner approved deferral on the tested equal-value and nested-identity hashing contract.
  evidence: All eight passed the focused literal controls and had survived both historical native cohorts. See the [decision record](spec-source-tools-fresh-mutation-controls.md#owner-approved-deferrals) for replay identity and scope.

- source_spec: `_bmad-output/implementation-artifacts/spec-source-tools-fresh-mutation-controls.md`
  summary: Record the owner-approved nonprogress deferral for namespace collision mutant `14194`. Review any future native allowance separately.
  evidence: The isolated literal replay exceeded the 25-second bound because the collision loop reused the same occupied root. See the [decision record](spec-source-tools-fresh-mutation-controls.md#owner-approved-deferrals) for native statuses and replay evidence.

## Epic 16 local prerequisite reconciliation — 2026-11-28

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Continue the existing G-3 readiness residual. The Architect and Release Owner own recovery acceptance for the actual hosted dependency comparison and required affected-module results, with CiCd delivery coordinates. The FrontComposer maintainer and Architect own authenticated native replay with the new controls and disposition of remaining mutation gate refusals.
  evidence: The [local reconciliation](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#local-reconciliation-after-the-dependency-and-mutation-changes--2026-11-28) records the 76-edge local validation, exact passing and refused comparisons, and the scope of the SourceTools controls. After prerequisite integration, the Release Owner with Architect involvement owns a separately authorized preflight. G-3 requires timely Story 16.1 evidence on its exact candidate, three separate role decisions and the durable final Release Owner comparison.

## Epic 16 hosted prerequisite follow-up — 2026-11-28

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Continue the existing G-3 residual. CiCd and the FrontComposer maintainer own the exact Builds delivery and preset decision. The Architect and Release Owner own projection review and acceptance of the actual hosted recovery and affected-module evidence. The FrontComposer maintainer and Architect own the Happy-path initial test failure, the pending Error-handling result and paired native gate evidence.
  evidence: The [Story 16.3 check](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#builds-delivery-decision-and-hosted-mutation-check--2026-11-28) records the proposed exact Builds revision and versions, the verified provenance-only artifact, and the pending cohort and aggregate outcomes. G-3 stays open for separately authorized preflight, timely exact-candidate evidence, three role decisions and the durable Release Owner comparison.

## Deferred from: code review of spec-17-2-publish-and-exercise-the-release-incident-runbook.md (2026-11-29)

- The authentication-help anchor coverage gap was independently confirmed at `tests/Hexalith.FrontComposer.SourceTools.Tests/Docs/DocsSiteValidationTests.cs:52`. Continue tracking it under the existing November 28 deferral for commit `793b9566`.

## Epic 16 local readiness check — 2026-12-01

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Continue the existing G-3 residual. The Architect and Release Owner own disposition of the dependency-governance regression that `/pushall` commit `03402b2ff504bb6be62f0f5f90658970e1a7638e` introduced by moving nine gitlinks without a projection transition, and that later gitlink moves, including Platform `e1be7961807b90743f46f5cb88c44540e200e258` in `408c7c5692e85e88f9e6d2aeb3c9bb1cc129f246`, carried to current main. Recovery closes only with a passing actual base and candidate hosted comparison and the required affected-module evidence. The FrontComposer maintainer and Architect own disposition of the failed native mutation gate from run `46171136100`.
  evidence: The [local readiness record](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#local-readiness-check-after-the-november-30-gitlink-moves--2026-12-01) shows parent `b153d88e1f34cfbcf517dd3c68eb4163f240f179` passing and every later first-parent commit checked, through `0903dcf878efced8213f946afdc2d99d482353e4`, failing standalone validation with `consumer source projection owner pin changed` for Platform. `d1a6f9f79053ad552d17e27e8e58a675e79e5c16` selects standalone EventStore `5.8.0`. After both dispositions, the Release Owner with Architect involvement owns a separately authorized preflight. G-3 requires timely Story 16.1 evidence on its exact candidate, three separate role decisions and the durable final Release Owner comparison.

## Epic 16 recovery proposal and fresh mutation run — 2026-12-01

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Continue the existing G-3 residual. The Architect, Release Owner, FrontComposer maintainer and CiCd owner decide the drafted dependency recovery. It restores the ten governed gitlinks, raises the contract-tree ceiling and stages transition `a32845ae23c86af4707502ecebb4eac9b0faa1f665f8ec504826c4a082b082ee`, and it includes a Commons or EventStore package-preset choice. The FrontComposer maintainer and Architect own the outcome of fresh mutation run `46608940650`.
  evidence: The [decision and proposal record](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#owner-decisions-record-push-fresh-mutation-run-and-draft-recovery-proposal--2026-12-01) contains the receipts, the rehearsed transition digests and outcomes, and the unavoidable failing restore push. It also records the `NU1109` Commons.UniqueIds `3.0.5` versus `3.0.4` restore failure on main at `96f54f2f49a4782e01f76760e9898062663dd246`.

## Epic 16 recovery follow-up transitions — 2026-12-01

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: After the retirement of transition `c6ac624193233ad52503d2b682545336c71347028ff90e73b066c874b79dc3d4`, two pins need separate later transitions. Builds `6d560cb3726c95ce3d2a574cb2bf692d8dda6223` needs a reviewed checker admission of its catalog fixture block. Parties `a4c1f5a7` and Tenants `a8a1c272` need a build-registry or materialization fix.
  evidence: The [execution record](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#recovery-approvals-and-hosted-execution-through-the-selector-move--2026-12-01) and the [draft proposal](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#owner-decisions-record-push-fresh-mutation-run-and-draft-recovery-proposal--2026-12-01) record why the T3 target holds those pins. Builds `750e98c7` adds a `Choose`/`When` block that `frontcomposer-catalog-v1` rejects. Parties and Tenants Release builds fail on missing nested EventStore sources and the canonical Platform checkout, and the governed pins fail the same way.

## Epic 16 mutation run outcomes — 2026-12-01

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Continue the existing G-3 residual. The FrontComposer maintainer and Architect own the disposition of the outcomes of mutation run `46608940650` on `96f54f2f49a4782e01f76760e9898062663dd246` and of queued run `46634587800` on `02f5878770b8f707f84e984452fc16d36f13ba42`, the first native run with the Commons `3.0.5` preset. A separately authorized preflight follows their disposition.
  evidence: The [receipts and run state](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#push-and-mutation-dispatch-receipts-and-run-state--2026-12-01) record the push and dispatch receipts. At `2026-12-01T12:56:44Z`, the older run's lifecycle job had failed with `NU1109`, its Error-handling segment had scored `78.15%`, and its Happy-path segment was still running.

## Epic 16 nested projection hash distribution — 2026-12-01

- source_spec: `_bmad-output/implementation-artifacts/spec-16-3-approve-or-reject-the-exact-runtime-migration.md`
  summary: Continue the November 28 hash-distribution follow-up under its reviewed December native IDs. FrontComposer maintainer `jpiquot` owns collision-distribution follow-up for the eight reviewed `Survived` literals in both cohorts: `14068`, `14069`, `15396`, `15397`, `15721`, `15722`, `16043`, and `16044`.
  evidence: The [owner disposition](spec-16-3-approve-or-reject-the-exact-runtime-migration.md#mutation-dispositions-and-workflow-delivery-route-approval--2026-12-01) binds both archived cohorts and the exact literal controls. The collection test passed for all eight literals. The [November disposition](spec-source-tools-fresh-mutation-controls.md#owner-approved-deferrals) assigned the same expressions under earlier native IDs. The exact predecessor-to-successor pairs are `13760` → `14068`, `13761` → `14069`, `15088` → `15396`, `15089` → `15397`, `15413` → `15721`, `15414` → `15722`, `15735` → `16043`, and `15736` → `16044`. Compare equality-probe counts for a representative corpus of nested identities across DomainModel, FluxorModel, RazorModel and RegistrationModel, varying model fields alongside nested identity. Tie any regression threshold to collection cost and allow ordinary hash collisions. Retain the measured result and owner disposition with the exact identities when closing the follow-up.

## Deferred from: DW-1820 review (2026-12-03)

<!-- Originally after DW-1992 -->

## Deferred from: DW-1822 review (2026-12-03)

<!-- Originally after DW-2009 -->

## Deferred from: DW-1825 review (2026-12-03)

<!-- Originally after DW-1993 -->

## Deferred from: DW-1828 review (2026-12-03)

<!-- Originally after DW-1994 -->

## Deferred from: DW-1487 review (2026-12-04)

<!-- Originally after DW-2004 -->

## Deferred from: DW-2002 review (2026-12-04)

<!-- Originally after DW-2031 -->

- source_spec: `spec-dw-2031.md`
  summary: Verify restart marker lifetime under a custom navigation-handler veto before all Shell handlers.
  evidence: Blind review identified an unverified case in which a host callback may retain an inherited restart context without a Shell guard observing the original veto. An actual host callback reproduction would establish whether a stale marker can alter navigation.

- source_spec: `spec-dw-2031.md`
  summary: Provide explicit focus ownership when a competing navigation supersedes a pending Start over prompt.
  evidence: The competing-navigation regression confirms that the stale Leave action does not navigate. Automatic clearing or focus restoration would need to distinguish the current prompt across multiple guards so it does not steal focus.
