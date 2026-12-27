---
title: "FrontComposer and EventStore 8.1.0 compatibility"
ticket: ""
source: "spec-eventstore-8-1-compatibility.md"
status: blocked
blocked_reason: "CiCd delivery, source selection, full topology and authorized live queries remain open."
interactive: true
review: medium
baseline_revision: "c5452b1d325d2df32677649a430eb75595533c2b"
---

# EventStore 8.1.0 compatibility on 2026-12-27

## Isolated gateway fix and replay, 2026-12-27

**Passed with ordinary workers enabled.** Both `GET /health` and `GET /ready` returned HTTP 200 and Healthy. All 12 health components passed. This supersedes the isolated gateway failure in the historical runs below. Full topology, authorized domain dispatch and provisioned two-tenant qualification remain open.

I used FrontComposer `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243` plus the local readiness changes, Builds `03c4106ee81a09161a16dc63940cc9a95d08ae7a` and EventStore `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` (8.1.0). Other direct dependencies came from the FrontComposer gitlinks. The disposable workspace used `run-with-temp`, private HOME, daprd 1.18.7, Redis 7.4.12, Keycloak, placement and scheduler. No dependency pins changed.

| Check | Observation |
| --- | --- |
| Reproduction | HTTP 503 with both `route-catalog` and `projection-delivery-writer-protocol` unhealthy. The JWT contract was healthy. |
| Maintenance | The [verification host](../../src/Hexalith.FrontComposer.AppHost/LocalReadinessTopology.cs) registered EventStore's compiled Counter sample and both receivers through the SDK. It used separate credentialed Redis for the catalog. Only the inactive writer marker remained unhealthy, as required. |
| Activation | The [runner](../../eng/verify-isolated-readiness.py) checked the owned store before and after the native backup and before activation. Zero keys matched the RDB inventory. Checksum, copy digest, worker quiescence, authenticated activation HTTP 200 and persisted v2 marker for the exact EventStore commit all passed. |
| Restart | Aspire waits passed for EventStore and Counter Web. Both direct endpoints passed. Both phases verified the workload exchange, audience, operation, owned containers and Dapr component inventory. |
| Rejection | Invalid bearer on command, status, query and hub negotiation returned 401 on all four routes. The runner stopped the owned host and removed private containers and configuration. |

The old inventory required one never-used stream even when Redis was empty. The runner now accepts either a consistent zero-key inventory or the one strictly verified unused stream. A separate retry exposed a collision between Docker and Dapr metrics on 11934. The runner now selects private ports from 20000–29999.

I ran `FrontComposerVerification__Enabled=true dotnet build "$A" -c Debug -m:3` and the ordinary Debug build without that flag. Both finished with zero warnings and errors. The following focused checks passed.

- `python3 -B tests/e2e/scripts/verify-isolated-readiness.test.py` passed 86/86.
- `python3 -B tests/eng/test_apphost_dependency_modes.py` passed four selected cases covering the opt-in sample, Debug source selection, canonical mTLS source and Release restore. Only opted-in Debug source builds reference the catalog owner.
- `python3 -B tests/eng/test_dependency_graph.py ConsumerProjectionTests` passed 36/36. Graph validation passed on the committed base only. The proposed consumer configuration digest covers the AppHost project change. FrontComposer still owns seal activation and replay under the preceding policy.

The scoped driver `python3 -B "$TMPDIR/replay.py" 125` exited 0. It called `create_configuration`, `owned_apphost(build=False)`, `activate`, then a fresh `owned_apphost` with maintenance false and `verify_gateway` followed by the four HTTP probes. The driver limited the EventStore wait to 125 seconds. Both starts used `aspire start --isolated --no-build` against the verification build. The full mTLS graph, Epic 9 browser proof and hosted CI were outside this replay. The SDK sample emitted a scratch cleanup warning about missing `IReadModelStore` during diagnosis. Its projection cleanup remains unverified. No production owner, deployed route or story status changed.

## Verification of the activation commit, 2026-12-27

**Dependency checks passed. Live qualification remains blocked.** I validated the committed graph and compared it with its parent using existing local objects. I did not perform the separate remote acquisition replay or a hosted Quality check. It uses FrontComposer `97f09a0f2969d4a59719fcf261ea8ee3bf4c1243`, the immediate child of `f060cf08786854c23704608cbde5b8cf9cdf60de`. The [hosted CI run](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/52142735365) passed on the committed **8.0.0 catalog**. It does not establish hosted 8.1.0 acceptance.

The ten local submodule checkouts differed from the committed revisions. I used disposable, revision-specific local clones under `run-with-temp`. The candidate selected the merged Builds catalog `03c4106ee81a09161a16dc63940cc9a95d08ae7a` and EventStore tag `v8.1.0` at `9a7bdde3d0a35aca1f08101754628cdf54eaeacf`. Other FrontComposer references came from the activation commit's gitlinks. The disposable Projects copy used the JWT edits and hashes recorded below. For the mapped integration build its private index selected these two revisions, the same EventStore tag for PackageMode and the FrontComposer activation commit.

| ID | Check on the exact candidate | Result |
| --- | --- | --- |
| REQ-01 | Direct Shell target in the unchanged Projects checkout | Exit 1 at the older guard on line 92 for 8.0.0. |
| REQ-02 | Read all 13 NuGet archive manifests and run `Tools/validate-central-package-versions.ps1` and `Tools/validate-package-version-audit.ps1` | All 13 named the 8.1.0 release commit. Catalog and audit passed for 339 entries and 159 families. |
| REQ-03 | Repeat the mapped Debug build, standalone AppHost build, CI Release solution build and Release AppHost restore below | All passed. One MSB3026 retry for Parties.Contracts in Debug. AppHost assets contained the same four 8.1.0 projects in Debug and packages in Release. |
| REQ-04 | Repeat the focused Shell, UI, Projects and isolated runtime checks below | Shell 464 passed, one live two-tenant skip for missing credentials. Catalog test passed separately. FrontComposer UI 33/33. Projects Debug UI 313/313. Projects Release solution clean, UI authentication 13/13, server authentication 153/153, integration configuration 40/40. Eight Release EventStore DLLs matched their package entries. Projects Release still consumes FrontComposer 6.6.1. |
| REQ-05 | Run the exact-version matrix and five focused AppHost dependency mode tests | 6/6 passed, including explicit downgrade refusal, renamed package detection, single Release selection, Debug propagation and Tenants edges. |
| INV-1 | Run `python3 -B eng/dependency_graph.py --root . validate --commit "$candidate"` and `python3 -B eng/dependency_graph.py --root . diff --event push --event-base "$seal" --candidate "$candidate"` on the committed graph | Both returned `ok: true`, 76 edges, nine selectors, zero changes and zero affected modules. ConsumerProjectionTests passed 36/36. This seal covers the committed pins only. |
| INV-2 | Repeat the Projects Debug integration build with the 8.1.0 source mapping | The mapper rejected the old index with HXW004. Matching the four gitlinks inside the disposable clone resolved it. HXW011 and HXW009 remain. The build passed with zero warnings and errors, nine EventStore 8.1.0 project entries and 40/40 configuration tests. |

The first Debug authentication invocation found no Server.Tests assembly after building Integration.Tests. I built `tests/Hexalith.Projects.Server.Tests/Hexalith.Projects.Server.Tests.csproj` with `dotnet build -c Debug -m:3` in the same source mapping. `ProjectsAuthenticationContractTests` passed 153/153. Against a separate private Dapr 1.19.3 and Redis 7.4 instance, `dotnet "$serverTests" -method Hexalith.Projects.Server.Tests.Queries.SupportedProjectAuthorityHttpTests.RealBrokerAndBothRs256ReceiversAuthorizeListOpenAndContinuationWithoutDomainWrites` passed 1/1. This verifies signed two-hop queries with synthetic identities and unchanged domain state. The live FrontComposer gateway remains a separate check.

I used the [isolated readiness helper](../../eng/verify-isolated-readiness.py#L1116) with the audited Debug AppHost, `build=False`, the gateway maintenance profile, a private home and daprd 1.18.7. The helper waited for Redis, placement, scheduler and Keycloak. All four passed. The EventStore process ran. After the sidecar and placement became healthy, `GET /health` returned 503 with ten healthy components including JWT. All four invalid-bearer probes listed below returned 401. The writer marker was inactive as required. The extra unhealthy component was `route-catalog`. `aspire wait eventstore --status healthy --timeout 300 --apphost "$A" --non-interactive --nologo` timed out and the probe exited 1. The helper stopped its AppHost and the probe removed the private containers and configuration.

At the activation commit the gateway-only topology supplied no domain owner. The [8.1.0 SDK](https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.Aspire/DevelopmentRouteCatalogAspireExtensions.cs#L153) requires actual owners and receivers. FrontComposer, EventStore and Platform must identify the compiled owner, approved receiver identities and private catalog custody before the authorized live query and two-tenant proof can run. No readiness condition was relaxed.

The remaining owner decisions below still apply. The [latest published Builds release](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v6.25.1) at verification time still selected EventStore 8.0.0. The merged 8.1.0 catalog passed its audit. CiCd delivery, FrontComposer source approval and a seal for the new dependency selection are separate steps. I left Projects approvals, production routes, dependency pins and story status unchanged.

### Review

An independent medium review checked the initial replay record, asset selection, tests, guard and gateway callers. I narrowed the graph claim to the local objects used. I verified the subsequent Debug server test XML, gateway timeout and cleanup separately.

## Original local candidate

**Epic 7 remains NOT_READY.** The original committed FrontComposer selection was 8.0.0. The guard addition covers dependency compatibility only. The proposed Builds catalog and the exact 8.1.0 source ran in disposable workspaces. No hosted CI, release, enrollment or deployment took place.

## Inputs

- FrontComposer `c5452b1d325d2df32677649a430eb75595533c2b` already accepted 8.0.0. Its delivered Builds is `4abb324547789db4f304f0a56fda67b3f90f1866`, EventStore source is `29888de94a59453772885ab11a7704f3560afaec` and Platform is `f311290218fb7758b4c37e293f2c0b99165e7077`. All gitlinks stayed in place.
- Builds `29b3dcba9735912b0e321dc5b2287313eb6d490e` plus the two-file change in its own checkout. Catalog SHA-256 `bb724f5eb66dcbb597eb8adf80ca67a75bb564d2949eff6ec62ab02200070897` (BOM and CRLF). Declaration index SHA-256 `b5abba8c8c95643abe8fff2056f81b4b7ba1536cb8b587812ac7ec3348c30f4f`.
- EventStore v8.1.0 `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` compared with v8.0.0 `2ecaf16cdea445be8310d0a1666528f8ddfd50a5`. The released module declaration has the same SHA-256 at both tags.
- Projects `d9b96d0653338b6397c80a24be7492ef876bad7b` including the working JWT fix described in [the JWT result](../../../projects/_bmad-output/initiative-projects/eventstore-8-jwt-compatibility-result.md) after [the consumption run](../../../projects/_bmad-output/initiative-projects/eventstore-8-consumption-result.md). The binary Git diff SHA-256 was `f3a4d7faaf184d8c02c383bda8815b225b235ff7bf74b0f201d7db44ce029f79` and the untracked ProjectsJsonWebTokenHandler.cs SHA-256 was `61caeba0af29b9a3a6d52bde9c78ea2b05036581c708c16f9407db55bcd9c76c`.

## Verification & AC Proof

| ID | Implementation | Executed check | Observed result |
| --- | --- | --- | --- |
| REQ-01 | Projects pins FrontComposer `2f3e33125ac13f794d391e5eaf3915aef389294e` | Projects Integration.Tests Debug build and direct target on Shell | Both exited 1 at `Directory.Build.targets(92,5)` for 8.0.0. Current FrontComposer stopped 8.1.0 at line 90 standalone and line 92 under an umbrella before the change. |
| REQ-02 | Builds `Props/Directory.Packages.props:27` and `Props/release-declarations.json` | NuGet listing, archive nuspecs, Microsoft.DotNet.ApiCompat.Tool 11.0.101 and Builds validators | 13/13 listed. Both sets of 13 archives matched their release commits. No breaking public API difference reported in 13 assembly comparisons. Central validation passed 339 entries. Authoritative catalog tests and Builds Release passed. Audit passed on the merged Builds revision below. |
| REQ-03 | FrontComposer AppHost and solution | Debug and CI Release builds plus Release AppHost restore | Debug solution passed with two MSB3026 retries on Parties files. Debug AppHost passed separately. The FrontComposer and Projects Release solution builds and the standalone Debug host had zero warnings and errors. The AppHost selected Aspire, Client, Contracts and ServiceDefaults at 8.1.0 as projects in Debug and packages on Release restore. The Release solution excludes Debug-only hosts. |
| REQ-04 | Shell HTTP clients, UI authorization and Projects | Shell, UI, JWT, consumer and Aspire runs below | Shell 464 passed, one live two-tenant test skipped for absent provisioned credentials. Catalog contract passed separately. FrontComposer UI 33/33. Projects UI Debug 313/313, Release UI authentication 13/13 and server authentication 153/153. |
| REQ-05 | [Version guard](../../Directory.Build.targets#L90) | [Guard matrix](../../tests/eng/test_apphost_dependency_modes.py#L222) before and after the edit | Red on 8.1.0, then green. The checked-in 8.0.0 catalog still refuses a forwarded 8.1.0 at line 94. Mismatches in both directions, 8.1.0-preview.1, 8.1.0.0, 8.1.1 and 8.2.0 refused. |
| INV-1 | [Dependency policy](../../eng/dependency-graph-policy.json) | Validate committed HEAD, compare all 45 MSBuild inputs, run ConsumerProjectionTests | 76 edges and 9 selectors on HEAD. New proposed configuration SHA-256 `cde7e17e913a7cd876dc56b5c758dc79ecbc9f804431c8b695e7bcd92d9f6c39` changes only Directory.Build.targets. 36/36 projection tests passed. Committed candidate validation remains open. |
| INV-2 | Projects and FrontComposer working trees | Mapped 8.0.0 integration build and 8.1.0 source UI tests, Git status and diff checks | Integration build passed with zero warnings and errors. Nine EventStore source dependencies at 8.0.0. Projects pins, local JWT edits, production routes, authority and planning stayed unchanged. |

## Compatibility findings

The upstream delta adds admin mutation audit, admin read authorization and projection recovery changes. The shared JWT registration and query dispatch contracts consumed here did not need an adapter. FrontComposer forwards the user bearer through [EventStoreHttp](../../src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreHttp.cs#L23). [EventStoreQueryClient](../../src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreQueryClient.cs#L137) posts to the configured query endpoint after checking the tenant. The Projects circuit test checked 12 sends across four sessions and two tenants. Shell coverage includes cache isolation, 304 handling, cancellation, command status and authentication errors. The server tests use Projects' shared JWT configurator and additional validation. A consumer without those local JWT edits has no equivalent result.

Projects Release used the published FrontComposer 6.6.1 and eight 8.1.0 package DLLs byte-identical to their NuGet entries. The separate 8.1.0 Debug UI run used the changed FrontComposer source with EventStore Client and Contracts projects. The mapped Projects integration build tested the existing 8.0.0 selection with current FrontComposer. No claim is made for a full mapped Projects 8.1.0 topology or governed G-4 or G-6.

## Execution record

Ran with .NET SDK 11.0.101, runtime 11.0.1 and Aspire CLI 17.0.2. Used `run-with-temp bash` with private workspaces under `$TMPDIR`, `DiffEngine_Disabled=true`, `DOTNET_PROCESSOR_COUNT=8`, `MSBUILDDISABLENODEREUSE=1` and a fresh `NUGET_HTTP_CACHE_PATH=$TMPDIR/nuget-http` for retries. Each run below starts at its own repository root. The private local command ledger records working directories, expanded arguments, exit codes and matching log labels. That directory also holds the archive and asset check scripts and digests, phase observations and launch drivers. Scratch binaries and private runtime data are disposable. No hosted CI was invoked during qualification.

For the source tests, copied the local checkouts into private roots, retaining the pinned siblings. Used local `git clone --shared --no-recurse-submodules --revision="$sha"` for revision-aware workspaces. The physical EventStore and Builds directories selected the above 8.1.0 revisions and the proposed Builds bytes. The original checkouts retained their gitlinks. The tested targets file SHA-256 is `55644caa285b95f89f3161bc620a849c0f54b32b3a8724d79c99f301baa7b440`.

### FrontComposer and Projects

```bash
# Projects, first with pinned FrontComposer, then with current source and the prepared mapping
I=tests/Hexalith.Projects.Integration.Tests/Hexalith.Projects.Integration.Tests.csproj
dotnet build "$I" -c Debug -m:4
dotnet msbuild references/Hexalith.FrontComposer/src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -t:ValidateFrontComposerEventStoreVersion
source scripts/prepare-projects-source.sh
projects_reference_roots "$PWD"
export Configuration=Debug UseHexalithProjectReferences=true UseNuGetDeps=false
dotnet "$HOME/.nuget/packages/hexalith.builds.module.cli/6.24.5/tools/net11.0/any/Hexalith.Builds.Module.Cli.dll" prepare-build --manifest module/hexalith.module-manifest.v2.json --mode source --workspace "$TMPDIR/map80full" --output json >"$L/map80full.json"
while IFS= read -r -d '' pair; do export "$pair"; done < <(jq -j '.buildPreparation.environment | to_entries[] | .key + "=" + .value + "\u0000"' "$L/map80full.json")
dotnet build "$I" -c Debug -m:4

# FrontComposer, separate candidate workspaces
A=src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj
dotnet restore "$A" -p:Configuration=Debug -m:1
dotnet build "$A" -c Debug -m:1
(
  export UseHexalithProjectReferences=true HexalithFrontComposerRoot="$PWD" HexalithFrontComposerFromSource=true
  for name in EventStore Tenants Parties Memories Commons Platform Builds; do export "Hexalith${name}Root=$PWD/references/Hexalith.$name"; done
  export HexalithTenantsBasePath="$HexalithTenantsRoot/src"
  for name in EventStore Tenants Parties Memories Commons; do export "Hexalith${name}FromSource=true"; done
  dotnet build Hexalith.FrontComposer.slnx -c Debug -m:3 -p:HexalithEventStoreVersion=8.1.0
)
CI=true dotnet build Hexalith.FrontComposer.slnx -c Release -m:4
dotnet restore "$A" -p:Configuration=Release --artifacts-path "$TMPDIR/release-restore" -m:1
python3 -B tests/eng/test_apphost_dependency_modes.py AppHostDependencyModeTests.test_eventstore_guard_checks_the_catalog_independently_of_forwarded_versions
env DOTNET_PROCESSOR_COUNT=12 python3 -B -m unittest discover -s tests/eng -p test_apphost_dependency_modes.py -v
python3 -B tests/eng/test_dependency_graph.py ConsumerProjectionTests
python3 -B eng/dependency_graph.py --root . validate --commit c5452b1d325d2df32677649a430eb75595533c2b

# Projects, disposable 8.1.0 candidate, clean environment
CI=true dotnet build Hexalith.Projects.CI.slnx -c Release -m:2
dotnet build tests/Hexalith.Projects.UI.Tests/Hexalith.Projects.UI.Tests.csproj -c Debug -m:2
```

For the two standalone guard probes, ran `dotnet msbuild src/Hexalith.FrontComposer.Shell/Hexalith.FrontComposer.Shell.csproj -t:ValidateFrontComposerEventStoreVersion` with and without `-p:HexalithEventStoreVersion=8.1.0`. The version passed to the Debug solution equals the independently read catalog. It propagates to embedded projects. A bare baseline solution build from a file copy hit duplicate Commons.UniqueIds assemblies and missing Tenants compatibility types (7 errors). With only the two source flags the candidate hit unresolved nested FrontComposer paths, Razor errors and a different Tenants selection (305 and 335 errors across two trials). The explicit root mapping above resolved those failures. The separate Debug host needed no flags. Projects with current source passed the original guard but an unmapped build stopped at Conversations. Early mapper trials hit HXP020 and HXW004 before the revision-aware preparation.

The initial 8.1.0 dependency mode suite passed 19 tests and timed out inside the Debug build after 300 seconds. The same test passed on rerun in 86.632 seconds with its original timeout. Fresh runs with the updated test matrix passed all 20 tests on each selection, 8.0.0 and 8.1.0. Graph validation without `--commit` exits 2. HEAD validation and the working-tree input digest are separate checks.

### Test commands

For each assembly below, ran the built xUnit executable via `dotnet` with `DiffEngine_Disabled=true`. The two integration runs used the same classes on the original 8.0.0 mapped source and on the 8.1.0 package selection. Both passed 40/40 covering Dapr configuration, Aspire composition and Keycloak workload grants. These are configuration and model checks.

```bash
dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore -namespace Hexalith.FrontComposer.Shell.Tests.Services.Auth -namespace Hexalith.FrontComposer.Shell.Tests.Extensions -namespace Hexalith.FrontComposer.Shell.Tests.Governance -class Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore.\* -class Hexalith.FrontComposer.Shell.Tests.Services.Auth.\* -class Hexalith.FrontComposer.Shell.Tests.Governance.ProductBuildContractTests -class Hexalith.FrontComposer.Shell.Tests.Extensions.FrontComposerAuthenticationServiceExtensionsTests -result-xml $TMPDIR/shell.xml
dotnet tests/Hexalith.FrontComposer.Shell.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Shell.Tests.dll -method Hexalith.FrontComposer.Shell.Tests.Governance.ProductBuildContractTests.AppHostReleaseEventStoreAspireVersionMatchesBuildsCatalog
dotnet tests/Hexalith.FrontComposer.UI.Tests/bin/Debug/net11.0/Hexalith.FrontComposer.UI.Tests.dll -result-xml $TMPDIR/fc-ui.xml
dotnet tests/Hexalith.Projects.Integration.Tests/bin/Debug/net11.0/Hexalith.Projects.Integration.Tests.dll -class Hexalith.Projects.Integration.Tests.KeycloakWorkloadRealmTests -class Hexalith.Projects.Integration.Tests.DaprConfigurationTests -class Hexalith.Projects.Integration.Tests.AspireTopologyTests -result-xml $TMPDIR/integration80.xml
dotnet tests/Hexalith.Projects.Integration.Tests/bin/Release/net11.0/Hexalith.Projects.Integration.Tests.dll -class Hexalith.Projects.Integration.Tests.KeycloakWorkloadRealmTests -class Hexalith.Projects.Integration.Tests.DaprConfigurationTests -class Hexalith.Projects.Integration.Tests.AspireTopologyTests -result-xml $TMPDIR/integration81.xml
dotnet tests/Hexalith.Projects.Server.Tests/bin/Release/net11.0/Hexalith.Projects.Server.Tests.dll -class Hexalith.Projects.Server.Tests.Authentication.ProjectsAuthenticationContractTests -result-xml $TMPDIR/auth81.xml
dotnet tests/Hexalith.Projects.UI.Tests/bin/Release/net11.0/Hexalith.Projects.UI.Tests.dll -class Hexalith.Projects.UI.Tests.Authentication.ProjectsUiAuthenticationCompositionTests -result-xml $TMPDIR/uiauth81.xml
dotnet tests/Hexalith.Projects.UI.Tests/bin/Debug/net11.0/Hexalith.Projects.UI.Tests.dll -result-xml $TMPDIR/consumer-ui.xml
```

### Isolated runtime

Used `python3 -B "$TMPDIR/boot.py"` at the exact audited Debug build path and `python3 -B "$TMPDIR/compare.py"` at the original 8.0.0 build. Both drivers used [FrontComposer's ownership and component checks](../../eng/verify-isolated-readiness.py#L1116) with a private HOME, daprd 1.18.7, no inherited HEXALITH_DAPR_HOME, unique loopback Redis, placement and scheduler, and a disposable Keycloak realm. The profile was `FrontComposerVerification__Topology=gateway`, enabled with maintenance true. The AppHost started with `aspire start --apphost "$A" --isolated --no-build --format Json --non-interactive --nologo`. The 8.1.0 run confirmed the source commit and resource ownership. All four infrastructure waits passed.

- `aspire wait eventstore --status healthy --timeout 300 --apphost "$A" --non-interactive --nologo` timed out on 8.1.0. `aspire describe eventstore --format Json --apphost "$A" --non-interactive --nologo` reported Running and Unhealthy. Direct GET /health reported ten healthy checks including JWT, Dapr placement, state, pub/sub and app-channel token. The original 8.0.0 comparison sampled at 80 seconds returned HTTP 503 with the same ten healthy and two unhealthy checks. The ServiceDefaults Routing tree is identical at the delivered source and candidate (`91ad186c313874f3f86acf7a967c7e9f044863a6`).
- [Maintenance](../../src/Hexalith.FrontComposer.AppHost/LocalReadinessHealthCheck.cs) expects only the writer marker to be inactive. Both versions also failed `route-catalog`. EventStore reported no activated catalog matching the profile, inventory, authentication and topology. Its Development composition requires actual compiled owners, receiver identities and private owner custody. The [gateway-only topology](../../src/Hexalith.FrontComposer.AppHost/LocalReadinessTopology.cs) supplies no such owner cohort. No authority was invented, no marker was activated and no health condition was removed. Normal workers, Counter startup behind this gate and successful live authorized queries remain unverified.
- During the 8.1.0 wait, the local HTTP endpoint returned 401 to an invalid bearer on POST /api/v1/commands, GET /api/v1/commands/status/01K8AAAAAAAAAAAAAAAAAAAAAA, POST /api/v1/queries and POST /hubs/projection-changes/negotiate?negotiateVersion=1. These prove rejection only.
- An initial run refused an inherited isolation override. A relocated build failed the AppHost identity check and the owned PID was stopped with `aspire stop --pid 2650764`. Reruns used the actual build paths. Both exact-path hosts were stopped by identity and all owned containers were removed. The full-topology runner also requires Platform `b742b1b7a496ac72d6961ca6db5213d3df42d234`, different from the current source. No full enrollment ran.

### Builds catalog and audit

For the 13 package pairs, ran `python3 -B "$TMPDIR/archives.py"` and `dotnet "$APIC" -l "$old" -r "$new"` per matching DLL, with APIC pointing to Microsoft.DotNet.ApiCompat.Tool.dll and old/new pointing to the 8.0.0 and 8.1.0 assemblies. Ran `python3 -B "$TMPDIR/assets.py"` on the resulting dependency and runtime manifests. The ledger contains each full path.

From the Builds root with the approved profile verified as jpiquot, ran the following commands. The first Release attempt with `-m:4` got NU1102 from a stale NuGet listing. The fresh private cache resolved it.

```bash
env -u GH_TOKEN -u GITHUB_TOKEN GH_CONFIG_DIR="$HOME/.config/gh" gh api user --jq .login
env -u GH_TOKEN -u GITHUB_TOKEN GH_CONFIG_DIR="$HOME/.config/gh" GIT_CONFIG_COUNT=2 GIT_CONFIG_KEY_0=credential.helper GIT_CONFIG_VALUE_0='' GIT_CONFIG_KEY_1=credential.helper GIT_CONFIG_VALUE_1='!gh auth git-credential' python3 -B Tools/ci/update_package_family.py --apply hexalith-eventstore 8.1.0
pwsh -NoProfile -File Tools/validate-central-package-versions.ps1
pwsh -NoProfile -File Tools/test-authoritative-package-catalog.ps1
CI=true dotnet build Hexalith.Builds.slnx -c Release -m:3 --artifacts-path "$TMPDIR/builds-out"
pwsh -NoProfile -File Tools/validate-package-version-audit.ps1
python3 -B -m unittest discover -s Tools/ci -p test_update_package_family.py
pwsh -NoProfile -File Tools/audit-central-package-versions.ps1 -Family hexalith-eventstore -PriorAuditPath Tools/package-version-audit.json -OutputPath "$TMPDIR/audit.json"
```

Before the upstream merge, the audit validator exited 1 with 14 errors, one catalog hash mismatch and 13 unmatched selections. The updater suite passed four and errored in `test_all_audited_family_owners_preserve_catalog_bytes` because the initial audit still selected 8.0.0. The refresh exited 1 because the catalog is dirty relative to `29b3dcba9735912b0e321dc5b2287313eb6d490e`. The [Builds procedure](../../../builds/Tools/README.md) requires committed input bytes. No audit or history was manufactured.

During push preparation, `git fetch --no-recurse-submodules origin main` in Builds found the [catalog commit](https://github.com/Hexalith/Hexalith.Builds/commit/bb29ee5339e18a4834cfa9273a26eccf0cd87219) and [audit refresh](https://github.com/Hexalith/Hexalith.Builds/commit/ecd90dbda7fe114e1e6eb89cc3f0e3c4501ef06c) already merged at `03c4106ee81a09161a16dc63940cc9a95d08ae7a`. The two catalog files matched the locally tested bytes exactly. After `git merge --ff-only origin/main`, the audit validator above passed for 339 packages, 159 families and one source. The updater suite passed 5/5. This resolves the original audit failure.

## Review and decisions still required

The independent review found no code defect. The timed-out build was rerun and the runtime limitation was reproduced on both selections. The qualification diff in tracked FrontComposer product, test and seal files is +17/−4, with a separate quick spec and this report. Builds has +8/−1. The separate accessibility review records are outside this qualification.

1. **Builds** owns release of the merged catalog and audit through its normal process.
2. **CiCd** owns delivery of the audited Builds gitlink. No workflow edit was identified. **FrontComposer** must approve the corresponding EventStore source revision, reconcile the dependency seal with delivered inputs and validate the committed candidate under the preceding policy and AD-13. This work grants no release approval.
3. **FrontComposer, EventStore and Platform** must agree on the full owner and receiver topology and authorized catalog provisioning path. The isolated sample passed health, writer activation and readiness. Authorized dispatch and the provisioned two-tenant scenario still require live proof.
4. **Projects and Identity/Security** retain their own dependency selection and provider verification. Platform and Builds still own HXW011 and HXW009. The Folders and Conversations authority proofs, Setup and Archive G-4 decisions and exact-source G-6 remain with the named owners in the Projects records. No Projects pins, production authority, deployed routes or planning status changed. **Epic 7 remains NOT_READY.**
