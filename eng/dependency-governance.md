# Dependency governance source projection

## 2027-01-02 Builds v6.28.0 EventStore 8.2.2 cohort and DocFX output seal

This dependency seal aligns standalone FrontComposer with the CiCd-delivered
Builds `v6.28.0` catalog (`50bc1e26ce3771775bb7be1ad49bb38692de382a`),
qualifying EventStore `8.2.2` alongside `8.0.0`, `8.1.0`, and `8.2.0` in
`Directory.Build.targets` and `tests/eng/test_apphost_dependency_modes.py`,
keeping standalone `Directory.Packages.props` pins (Commons `3.0.10`,
Conversations `2.6.1`, PolymorphicSerializations `2.0.7`, Memories `4.6.0`,
Tenants `8.2.6`, Parties `4.2.0`, and McpCli `6.0.6`) and all fourteen
`frontcomposer-catalog-v1` required catalog package pins unchanged, and sealing
the `eng/docfx/FrontComposer.Docfx.csproj` targets that omit unused
`Microsoft.Playwright` build output files while preserving lockfile and audit
coverage.

The consumer source projection binds the ten direct references (root selector
digest `0283c84e98d8dfc2a86ca85248c98b7ea04df4e75775279572af9a106cdb984d`) and
the 46-file MSBuild/source-reference configuration (consumer configuration
digest `8a51fd02b67f817d72486c49fe30988dcde458a779209442db7f96cfb91152e7`).
Platform `f311290218fb7758b4c37e293f2c0b99165e7077`, both canonical Platform
source-file digests, and the 18-edge Platform inventory remain unchanged across
the 76-edge graph.

Per CI's previous-commit policy rule, this seal cannot authorize its own
changed selectors or consumer configuration in a single push; after it lands on
`main`, publish a separate documentation-only child following the
[replay procedure](#activating-and-replaying-this-seal). Live dispatch,
independent review, native verification, and release approval remain open.

This documentation-only child activates the landed
[dependency seal](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca)
from its immediate parent and actual push base
`0cdbfcc27dbbcffec6c78a614c029bc7ac2adfca` using the
[replay procedure](#activating-and-replaying-this-seal). All ten direct
references, the 46-file consumer configuration, and
`eng/dependency-graph-policy.json` are unchanged. Hosted push CI, independent
review, native verification, and release approval remain required.

## 2027-01-02 Builds v6.27.2 EventStore 8.2.0 cohort and source selection

This dependency seal aligns standalone FrontComposer with the CiCd-delivered
Builds `v6.27.2` catalog (`a075c39633016a6fd249d6afef4a844c9b009f50`),
qualifying EventStore `8.2.0` alongside `8.0.0` and `8.1.0` in
`Directory.Build.targets`, aligning standalone `Directory.Packages.props` pins
to Memories `4.6.0` and McpCli `6.0.6` (keeping Commons `3.0.10`,
Conversations `2.6.1`, PolymorphicSerializations `2.0.7`, Tenants `8.2.6`, and
Parties `4.2.0` unchanged), and requiring `FsCheck.Xunit.v3` `3.6.1` in
`frontcomposer-catalog-v1`.

The consumer source projection binds the ten direct references (root selector
digest `f1114ebc97419938f2137c9ad0f0242a6a5eb07590019f1ad7ce43ffb8cd485f`) and
the 46-file MSBuild/source-reference configuration (consumer configuration
digest `22a65a5a09b68a31a58e00c28ec5d920248305e0ac9b6e8ae87e60564e37a586`),
including `Directory.Solution.targets`,
`eng/FrontComposer.SourceReferences.targets`,
`src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj`,
and `tests/Hexalith.FrontComposer.UI.Tests/Hexalith.FrontComposer.UI.Tests.csproj`.
Platform `f311290218fb7758b4c37e293f2c0b99165e7077`, both canonical Platform
source-file digests, and the 18-edge Platform inventory remain unchanged across
the 76-edge graph.

Per CI's previous-commit policy rule, this seal cannot authorize its own
changed selectors or consumer configuration in a single push; after it lands on
`main`, publish a separate documentation-only child following the
[replay procedure](#activating-and-replaying-this-seal). Live dispatch,
independent review, native verification, and release approval remain open.

This documentation-only child activates the landed
[dependency seal](https://github.com/Hexalith/Hexalith.FrontComposer/commit/36c5efb9c79fc455e3437606698fe8543d64a13d)
from its immediate parent and actual push base
`36c5efb9c79fc455e3437606698fe8543d64a13d` using the
[replay procedure](#activating-and-replaying-this-seal). All ten direct
references, the 46-file consumer configuration, and
`eng/dependency-graph-policy.json` are unchanged. Hosted push CI, independent
review, native verification, and release approval remain required.

## 2026-12-27 EventStore 8.1.0 compatibility

This documentation-only child activates the [dependency seal](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f060cf08786854c23704608cbde5b8cf9cdf60de)
using the [replay procedure](#activating-and-replaying-this-seal).
The previous policy rejected the changed consumer configuration on the
initial push comparison. The new seal keeps all ten direct references and
binds the updated version guard to the existing Builds and Platform revisions.

Standalone and umbrella builds can use a matching 8.1.0 catalog. Builds
v6.25.0 still selects EventStore 8.0.0, so forwarding 8.1.0 alone fails.
The [qualification results](../_bmad-output/initiative-frontcomposer/eventstore-8-1-compatibility-result.md)
cover both selections and the isolated gateway readiness failure shared
by both versions. Live dispatch and release approval remain open.

## 2026-12-27 Builds v6.25.0 EventStore 8.0.0 cohort

This dependency seal aligns standalone FrontComposer with the CiCd-delivered
Builds `v6.25.0` catalog (`4abb324547789db4f304f0a56fda67b3f90f1866`),
qualifying EventStore `8.0.0` in `Directory.Build.targets` and
`tests/eng/test_apphost_dependency_modes.py` while keeping standalone
`Directory.Packages.props` pins (Memories `4.4.0`, Parties `4.2.0`, McpCli
`6.0.5`, Commons `3.0.10`, Conversations `2.6.1`, Tenants `8.2.6`,
PolymorphicSerializations `2.0.7`) and the nine synced non-Builds direct
references unchanged across the 76-edge graph.

## 2026-12-27 Builds v6.24.5 cohort and source references

This dependency seal aligns standalone FrontComposer with the CiCd-delivered
Builds `v6.24.5` catalog (`0818c1c0401f41507392b5a58382f57395c9d5c3`),
qualifying EventStore `7.7.0` in `Directory.Build.targets`, updating standalone
`Directory.Packages.props` pins to Memories `4.4.0`, Parties `4.2.0`, and
McpCli `6.0.5` (with Commons `3.0.10`, Conversations `2.6.1`, Tenants `8.2.6`,
and PolymorphicSerializations `2.0.7` unchanged), and aligning
`Hexalith.FrontComposer.AppHost` to `Aspire.AppHost.Sdk/17.0.2`. The nine
non-Builds direct references advance to their synced `origin/main` commits
(including Platform `f311290218fb7758b4c37e293f2c0b99165e7077`), retaining both
canonical Platform source-file digests and the 18-edge Platform inventory
structure.

## 2026-12-26 Builds v6.24.3 cohort and SDK 11.0.101

[The dependency seal](https://github.com/Hexalith/Hexalith.FrontComposer/commit/884e24f06300f8c71ffe807345c97d3636196179)
aligns standalone FrontComposer with the CiCd-delivered Builds `v6.24.3`
catalog (`f2b7186a7c9e95a74236320d12aa7ef2db4b38e5`): Commons `3.0.10`,
Conversations `2.6.1`, and Parties `4.1.0` (with EventStore `7.6.0`,
Memories `4.3.0`, Tenants `8.2.6`, PolymorphicSerializations `2.0.7`, and
McpCli `6.0.4` unchanged). It bumps `global.json` and IDE parity pins to
.NET SDK `11.0.101`, refreshes `eng/docfx/packages.lock.json` for the
`v6.24.3` central transitive pins while retaining YamlDotNet `18.1.2` and
JsonSchema.Net `8.0.5`, and updates the seven bumped
`frontcomposer-catalog-v1` required package pins (`Localization` `11.0.1`,
`TimeProvider.Testing` `11.1.0`, `ModelContextProtocol.AspNetCore` `2.5.0`,
`PactNet` `5.1.0`, `System.Collections.Immutable` `11.0.1`, and `Verify` /
`Verify.XunitV3` `33.9.4`). All nine non-Builds direct references, both
canonical Platform source-file digests, and the 18-edge Platform inventory
remain unchanged across the 76-edge graph.

This documentation-only child activates the policy from its immediate
parent `884e24f06` using the [replay procedure](#activating-and-replaying-this-seal).
The dependency selectors, consumer configuration, and policy are unchanged.

## 2026-12-25 Builds v6.23.4 cohort and source references

[The dependency seal](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4f0ad3bd587ba759f3b4807ae6f8e132876dec41)
aligns standalone FrontComposer with the CiCd-delivered Builds `v6.23.4`
catalog (`82ffd84987ea2acc46319bb44edcc413bae9404c`): EventStore `7.6.0`,
Conversations `2.6.0`, Memories `4.3.0`, Tenants `8.2.6`, and McpCli `6.0.4`.
Source-mode edges forward `HexalithCatalogMcpCliVersion` alongside
`HexalithMcpCliVersion` (and strip it from `Hexalith.Builds.Tooling`), and
`eng/dependency_graph.py` accepts the closed two-target
`Props/AspireAppHost.Build.targets` XML shape introduced by `v6.23.4`.
The nine non-Builds direct references advance to their synced `origin/main`
commits, retaining both canonical Platform source-file digests and the 18-edge
Platform inventory structure.

This documentation-only child activates the policy from its immediate
parent `4f0ad3bd5` using the [replay procedure](#activating-and-replaying-this-seal).
The dependency selectors and inventory of direct references are unchanged.

## 2026-12-25 browser tooling and documentation build

[The CI solution update](https://github.com/Hexalith/Hexalith.FrontComposer/commit/707bf8350a3635342bb5c04ef2c6e8fdbf4b46cc)
registers FrontComposer.Docfx in the root project inventory and the CI
solution. The host now builds in the selected solution configuration and
keeps its complete Playwright installation in its own output. The
SourceTools test project builds the host without copying its browser files.

This documentation-only child activates the policy from its immediate
parent `707bf8350` using the [replay procedure](#activating-and-replaying-this-seal).
The dependency selectors and inventory of direct references are unchanged.

## 2026-12-25 EventStore 7.6.0 and DocFX build isolation

An umbrella workspace can select EventStore 7.6.0 through its shared
Builds catalog. The forwarded SDK version must match the selected
catalog. Standalone FrontComposer uses EventStore 7.5.1 from Builds
6.23.3 and rejects a 7.6.0 override.

The SourceTools tests build DocFX as a separate executable. Playwright
files stay with that host. The browser suite uses the npm version locked
in `tests/e2e`.

This documentation-only commit follows the [activation procedure](#activating-and-replaying-this-seal)
for [the dependency policy](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f0462f8933572a811f66fcc67e1ec6aed6379775).
The policy binds the new MSBuild configuration to the existing Builds
and Platform revisions.

## 2026-12-25 documentation host and mutation runner

[The tool update](https://github.com/Hexalith/Hexalith.FrontComposer/commit/925572f2ea1a66e88867d3286a67ca35c322b6c6)
binds the documentation host, its solution entry and the SourceTools test
project to the Builds v6.23.3 revision delivered by CiCd. The ten direct
references still produce 76 dependency edges.

The documentation host builds from Docfx.App and Docfx.Dotnet 2.82.0.
Its lockfile pins YamlDotNet 18.1.2 and retains the exact JsonSchema.Net
8.0.5 requirement of DocFX. The private Stryker build also locks
YamlDotNet 18.1.2. Run the following on Linux with SDK 11.0.101 to
audit both built runtimes and the local documentation preview server.

```sh
run-with-temp python3 -B eng/check_dotnet_tools_security.py --manifest .config/dotnet-tools.json --audit
```

This documentation-only commit activates the policy from its immediate
parent `925572f2e` using the [replay procedure](#activating-and-replaying-this-seal).

## 2026-12-25 standalone package and source refresh

[The dependency update](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9f1432abf50292ee2c3e56613ed719cd890d70c2)
selects Tenants 8.2.5 and McpCli 6.0.3 in standalone builds. EventStore
remains at 7.5.1 from the CiCd-managed Builds v6.23.2 catalog. Umbrella
workspaces continue to supply their own catalog.

The update advances CiCd, Commons, EventStore, Memories, Platform and
Tenants. Platform `97d8f6ade` changes the dependency inventory while
retaining both linked source files. The dependency policy covers all
ten direct references and the updated package settings.

This documentation-only child uses the [activation procedure](#activating-and-replaying-this-seal)
with `9f1432abf` as its immediate parent. Hosted CI and release checks
still determine publication eligibility.

## 2026-12-24 EventStore 7.5.1 catalog reconciliation

FrontComposer main at `7484b0f7c` selects Hexalith.Builds
`v6.23.2` (`7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`).
Standalone restore inherits EventStore 7.5.1 from this catalog. Both
standalone and umbrella restores check the forwarded version against
the selected catalog. Earlier qualified versions remain available in
umbrella workspaces only.

The Platform consumer projection binds the updated catalog, the ten
direct dependency selectors and the MSBuild configuration. The Platform
projection now selects `2e8a69271` and records its 18 dependency pins.
Both linked source files and the Platform `.gitmodules` file retain their
previously verified hashes.

The [activation procedure](#activating-and-replaying-this-seal) applies
after the policy change lands. A local validation covers the candidate
tree only.

## 2026-12-20 EventStore 7.5.1 in an umbrella workspace

An umbrella workspace can select the published EventStore 7.5.1 family
through its sibling Builds catalog. The forwarded version must match that
catalog exactly. The guard still rejects 7.5.0 and unlisted versions.
Standalone FrontComposer retains its 7.4.0 selection and rejects a 7.5.1
override.

## 2026-12-19 EventStore 7.4.0 qualification

FrontComposer's standalone restore selects the published EventStore `7.4.0`
family (with Commons `3.0.9` and Conversations `2.5.2`) from Hexalith.Builds
`v6.22.2` at `13b0e048675ee8e3aa2a97eaa9e322d87bad680c`. The umbrella guard
accepts a matching `7.4.0` selection alongside the earlier qualified versions,
including `7.1.0`. In a standalone checkout the guard rejects a `7.1.0`
override.

The consumer projection binds the already selected Platform
`e2985c46a27cc9c29fafb3fbb0ae0c231295202c`, Builds catalog, and MSBuild
configuration. Both Platform source-file digests and the inventory-only
identities are retained. The root selector, Platform inventory, and consumer
configuration digests are recorded in
[`dependency-graph-policy.json`](dependency-graph-policy.json).

## 2026-12-17 EventStore 7.1.0 qualification

FrontComposer's standalone restore selects the published EventStore 7.1.0
family from Hexalith.Builds v6.20.0 at
`1baff7c591cc184838d7b269301626b1b13c9ee3`. The umbrella guard accepts a
matching 7.1.0 selection alongside the earlier qualified versions, including
7.0.1. In a standalone checkout the guard rejects a 7.0.1 override.

The consumer projection binds the already selected Platform
`b96d43b0ae1690e60dd00cb14214ff9964e27a69`, Builds catalog, and MSBuild
configuration across 76 edges. Both Platform source-file digests and the
inventory-only identities are retained. The root selector, Platform inventory,
and consumer configuration digests are recorded in
[`dependency-graph-policy.json`](dependency-graph-policy.json).

The prior seal on main expected Platform `a3eb5d2f3d0a1805c9076ccaae23a87ef075b6d3`
and rejected the already selected Platform pin. Exact-commit graph validation
evaluates the new seal locally. An event-base consumer still requires a
separate later-base activation after the seal lands
on main, as described in [Activating and replaying this seal](#activating-and-replaying-this-seal).
The current governed CI run provides product validation. Story 17.16 remains
pending.

## 2026-12-08 EventStore 6.0.0 qualification and standalone cohort reseal

FrontComposer now qualifies EventStore `6.0.0` in both standalone and umbrella
catalogs (while retaining umbrella compatibility for `5.4.0`, `5.5.1`, `5.5.2`,
`5.6.0`, `5.7.0`, `5.7.1`, and `5.8.0`). Standalone companion pins in
`Directory.Packages.props` align with the pinned `Hexalith.Builds` catalog at
`e4c75d97deb0a22ea277dcffe4712f65ba62aad0`: Commons `3.0.6`, Conversations
`2.4.2`, PolymorphicSerializations `2.0.6`, Memories `4.1.5`, Tenants `8.1.3`,
Parties `4.0.3`, and EventStore `6.0.0`.

The consumer source projection in `eng/dependency-graph-policy.json` is resealed
for the current `df004a32` submodule pins — including `Hexalith.Platform`
`a3eb5d2f3d0a1805c9076ccaae23a87ef075b6d3`, `Hexalith.Builds`
`e4c75d97deb0a22ea277dcffe4712f65ba62aad0`, and `Hexalith.EventStore`
`11b8e5593f4eb6e61dc6d088f18bfde051aa5116` — together with the updated MSBuild
files (`Directory.Build.targets` and `Directory.Packages.props`). Root selector
digest is `c0ab9f30a1a49b12f010e51f84e7ce0ccbdc78cc7647c962686c3829ecc158d5`,
Platform inventory digest is
`f15102177624120c9f85069625dbe576dbed6e758cc622ebaf3e1da66c4a3d4e`, and consumer
configuration digest is
`80cef5f26967ab50e78527efbfa3bc632e187cbee6d466bfe99b0a005daffdb6`. Both
canonical Platform source files and the seven inventory-only identities remain
unchanged. The graph still contains 76 edges.

Per CI's previous-commit policy evaluation rule, this reseal cannot authorize
its own changed selectors or consumer configuration in a single push. Publish
this seal commit first; after it lands on `main`, create and push a separate
documentation-only later-base activation commit whose immediate parent is the
landed seal so hosted CI and Quality evaluate the newly active policy. Local
validation does not replace hosted CI and Quality gates, and G-3 release-owner
migration sign-off remains owned by Story `16.3`.

The matching policy reseal landed on `main` at
`6384fb03f180eca20dca1dfc7aa7c856ec4258e9` (PR `#130`, commit
`3554e9ddb7c97661356a07debcdb23570b0e92b9`). This documentation-only child is
the later-base activation of that policy so hosted CI and Quality evaluate the
newly active `eng/dependency-graph-policy.json` directly against its landed
parent.

## 2026-11-28 EventStore 5.7.0 compatibility in umbrella workspaces

FrontComposer's standalone checkout retains its sealed EventStore `5.6.0`
cohort. When an enclosing workspace supplies the Builds catalog, FrontComposer
now also admits its `5.7.0` default alongside `5.4.0`, `5.5.1`, `5.5.2`, and
`5.6.0`. Consumer configuration digest is
`03fc65cb0df4432b69572c482951249d7a12013934efd4ec2f0256be6b7ab584`.
Root selector digest remains
`05f67b86a15c0ab8e7ef6ad5ae4eef3aedce05234c31a21d6ed76bdad187c3e7`.
The graph still contains 76 edges.

The matching policy reseal is `c9da9b17f5f487c21f770a026f16b680f7ec807d`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed consumer
configuration, as expected. Hosted CI and Quality on this commit are the
release evidence; local validation does not replace those gates.

## 2026-11-28 v6.3 compatibility ledger and 6.2.0 baseline

FrontComposer now plans release line `v6.3` and validates packs against published
`6.2.0`. Consumer configuration digest is
`a1b67aad9d16d9d9356ef10d970fcafcdbb4bde87c98a2a459eac55302ed845b`.
Root selector digest remains
`05f67b86a15c0ab8e7ef6ad5ae4eef3aedce05234c31a21d6ed76bdad187c3e7`.
The graph still contains 76 edges.

The matching policy reseal is `4ea2d16590f43378218a2a2c9d571bf614968662`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed consumer
configuration, as expected. Hosted CI and Quality on this commit are the
release evidence; local validation of 76 edges does not replace those gates.

## 2026-11-28 published Hexalith package cohort and module sources

FrontComposer now selects Memories `4.1.4`, Tenants `8.1.1`, and Parties `4.0.2`
with EventStore `5.6.0`, Commons `3.0.4`, PolymorphicSerializations `2.0.2`, and
Conversations `2.2.0`. Direct module gitlinks match current origin/main, including
Builds `aebabdadadffa108801992253c7910f37437b115` and Platform
`d72ec18aa07250f632e5e23a43f0fa79931fe71a`. Root selector digest is
`05f67b86a15c0ab8e7ef6ad5ae4eef3aedce05234c31a21d6ed76bdad187c3e7`.
Consumer configuration digest is
`60258dfc12c24beafc497c672847fa9ae24d6b5f6c4e7bc66edc5aed2ede87f6`.
Platform inventory digest is
`a26c3353d0e75206ff8762f3cc39289fd8461ac56d35b0be987fa56eeec78033`.
The FrontComposer catalog profile requires Verify `33.7.3` to match that Builds
catalog. The graph still contains 76 edges.

The matching policy reseal is `add44c91cb8d5877741112ac03247a9be4b823fa`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed selectors and consumer
configuration, as expected. Local replay under the new seal validated 76 edges.
Hosted CI and Quality on this commit are the release evidence; that local
validation does not replace those gates.

## 2026-11-25 v6.2 compatibility ledger and 6.1.0 baseline

FrontComposer now plans release line `v6.2` and validates packs against published
`6.1.0`. Consumer configuration digest is
`92ffc5762fc1ab9755beb5eec065ee4ea28c4a99cce8adfcf046b5c6984c5aa7`.
Root selector digest remains
`ea3e2b0fe00f6389d394ccb50bb1c26082954797f0762f90886a4f22b26ad650`.
The graph still contains 76 edges.

The matching policy reseal is `13bc0732cba1bb3b44d279665e69a7669864b7ea`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed consumer
configuration, as expected. Hosted CI and Quality on this commit are the
release evidence; local validation of 76 edges does not replace those gates.

## 2026-11-25 AppHost Tooling EventStore isolation

FrontComposer Debug source-graph restore no longer forwards EventStore `5.6.0`
onto Builds.Tooling. Tooling keeps the Builds catalog identity so the platform
catalog writer can validate. EventStore guards resolve catalogs from this
repository, not from a nested module Directory.Packages.props. Package pins
and module gitlinks are unchanged. Consumer configuration digest is
`a4e16fef6e1712a07aa5cd755daee9ae8aadff6dd22ec3e688c1061a4e458c95`.
Root selector digest remains
`ea3e2b0fe00f6389d394ccb50bb1c26082954797f0762f90886a4f22b26ad650`.
The graph still contains 76 edges.

The matching policy reseal is `55445f13e1bdaa22a37cd87edbc1684586fa3e71`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed consumer
configuration, as expected. Hosted CI and Quality on this commit are the
release evidence; local validation of 76 edges does not replace those gates.

## 2026-11-25 published EventStore 5.6.0 package cohort

FrontComposer now selects EventStore `5.6.0` with Commons `3.0.4`, Memories
`4.1.1`, Tenants `8.0.4`, Parties `4.0.1`, PolymorphicSerializations `2.0.2`,
and Conversations `2.2.0`. Direct module gitlinks match current origin/main
except Builds, which remains the CiCd-owned
`bf8a28b4bbcec619e8d9764d335f786f2bafb69e`. Platform is
`3bcac63c6fe20b46687b6e0bb7a333ea8c66fb4d`. Root selector digest is
`ea3e2b0fe00f6389d394ccb50bb1c26082954797f0762f90886a4f22b26ad650`.
Consumer configuration digest is
`ae96ac68cde82dc657b125401b46be1fec2e817ba09d4f61846d03773d41276f`.
Platform inventory digest is
`0de1aa068c76e452eabac7ce1871963a2e54c53d4ef6ee09d7d72310ea0c8bab`.
The FrontComposer catalog profile requires TimeProvider.Testing `11.0.1` and
Verify `33.7.2` to match that Builds catalog. The graph still contains 76
edges.

The matching policy reseal is `adcc8b3267beb87a9f444a7b18886c9cdd238443`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed selectors and consumer
configuration, as expected. Hosted CI and Quality on this commit are the
release evidence; local validation of 76 edges does not replace those gates.

## 2026-11-23 EventStore compatibility in umbrella workspaces

FrontComposer's standalone checkout selects EventStore `5.4.0`. When an
enclosing workspace supplies the Builds catalog, FrontComposer also supports
its `5.5.1` and `5.5.2` defaults. Restore and build compare the effective version with
the catalog, including when a parent forwards the version on a project edge.
The guard rejects an override that differs from that selection.

This commit activates policy `13566d2f8a17c3b9979557ab025c881f3bc48bd6`.
The consumer configuration digest is
`75376039b93700fb9f8d986ec8e47744e80a246016c81e87c2e189c528329071`.

## 2026-11-23 Parties Commons 3.0.2 source selector

FrontComposer now selects Parties `34fe48dbea826019dcbc42396f797ad6d479ea00`.
That revision aligns the unmapped Commons fallback with UniqueIds `3.0.2`,
matching Tenants.Client `8.0.3`. Root selector digest is
`141e8daf093ff0cd6ee96a7452eeb50b2dd2ce9f4a5f423cfa31bf7a9ade30e4`.
Platform inventory, canonical source-file digests, Hexalith catalog pins,
and consumer configuration are unchanged. The graph still contains 76 edges.

The matching policy reseal is `aa1d94c1cd5944654c826608f94d8b0666695f43`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed Parties selector, as
expected. Hosted CI and Quality on this commit are the release evidence;
local validation of 76 edges does not replace those gates.

## 2026-11-22 published 6.0.1 package-validation configuration

FrontComposer now validates library packs against published `6.0.1`. That
baseline lives in `Directory.Build.targets` and
`src/Hexalith.FrontComposer.Contracts.UI/Hexalith.FrontComposer.Contracts.UI.csproj`.
Those two MSBuild inputs are part of the sealed consumer configuration.
Their digest is
`1ea2bc5b3e45b67514d1827e92ac0bece0761c1a99ae244bdc0e84696a5f4dba`.
Root selectors, Platform inventory, canonical source-file digests, and the
Hexalith catalog pins are unchanged. The graph still contains 76 edges.

The XML advance is `313c907e48d86bf16c23a65ea5a9a7e5d434ae4a`. The matching
policy reseal is `9fc46b6018429c867f9efa4de68f6499b371c376`. This
documentation-only child is the later-base activation of that policy. The
previous event-base policy rejected the changed consumer configuration, as
expected. Hosted CI and Quality on this commit are the release evidence;
local validation of 76 edges does not replace those gates.

## 2026-11-22 SDK 11 catalog and Platform projection

FrontComposer selects the unified .NET 11 Builds catalog at
`6439a71d240a32a7486c4fd437539a56c7a909b8`. That catalog pins
`System.Collections.Immutable` to `11.0.0` through a single
`HexalithImmutableVersion` property. The retired net10
`HexalithFrontComposerImmutable10CatalogView` is no longer present. The
FrontComposer profile proves the bound package row and allows the catalog's
framework and EventStore validator targets.

The same seal binds Platform `44dd1e52904cd07ef49be74edd947c75f9b76374` and
the latest published Hexalith package families from that catalog: Commons
`3.0.2`, EventStore `5.4.0`, Tenants `8.0.3`, Parties `4.0.1`, Memories
`4.1.0`, PolymorphicSerializations `2.0.1`, and Projects `2.0.0`. The graph
contains 76 edges. Root selectors, Platform inventory, canonical source-file
digests, and consumer configuration match the sealed policy.

The pin reseal is `f3147e728e76feb80fa8980cf6a31ec98d13fc43`. The Immutable
`11.0.0` policy and reader are `772f283496f94c2c76f44fb58c5f75f3ee4586a3`.
This documentation-only child is the later-base activation of that policy.
The previous event-base policy rejected the changed Platform pin, then the
`10.0.15` compatibility view, as expected. Hosted CI and Quality on this
commit are the release evidence; local validation of 76 edges does not
replace those gates.

## 2026-11-20 FrontComposer EventStore selection

FrontComposer requires EventStore `5.4.0` for source and package builds.
The AppHost restore selects that version in Debug, Release and Debug with
`HexalithEventStoreFromSource=false`. An explicit downgrade fails before
FrontComposer restores packages or compiles. The shared Builds catalog at
`6548f2486a0cb1618e99a503bce999a00ec857fa` supplies the version. Its
remaining SDK 4.2 selectors apply to Platform, packaged Builds hosts and
Timesheets. The catalog validator checks the exact projects in those selectors.

This commit activates dependency policy `aa6f9e87baa60fa479685b9aa62726694587cf9a`.
That policy binds the updated Builds pointer and FrontComposer build check to
the graph's 76 edges and nine catalog selections.

## 2026-11-20 audit correction

The dependency refresh advances five direct selectors. The exact values for all ten are recorded in the superproject tree. Read them with `git ls-tree HEAD:references`.

| Changed direct dependency | Selected commit |
| --- | --- |
| Builds | `dc55dcc2304a402ad297f939f4bf04f2834cf345` |
| CiCd | `80a95724a8f91decca16e08e44368b58156d7b77` |
| Memories | `11343d16b9682fd25dc651c5fc32e48d5274c616` |
| Parties | `f907ff97de4f129ad8897976e6b1fa0c361baf68` |
| Platform | `5f6845005eaa7f1d4e2481b59642f81b8b214d4a` |

The Builds change confines the OIDC 10 compatibility selection to net10 consumers. The CiCd commit records the workflow-pin proposal in the owning repository. Module adoption and workflow deployment require their own owner decisions.

The Platform projection binds these direct selectors to SHA-256 `70658e4c3675226bd99ad96fdfb435b0ec916c1d3e1fe33e42b03e185f8b7e41` and the selected Platform inventory to `eeca89b48c8f95968ff06e864ce8d8ad9861298b37a32ea8093ad739125a2a2b`. The UI host and router test project files change with the Parties authorization adapter and its tests. The digest for the exact consumer configuration is `b0c6e74e0f565becc06bcf53945880154e148bce1c06d91bd666bdbd71309aab`. Both canonical Platform source files and the set of inventory-only repositories match the previous seal. The graph contains 76 edges.

The seal commit is `afa37b156d1b1ccc6970139c255bb218ff1342c1`. It was pushed and verified on the review branch before this documentation-only child. Local replay under the new seal validated 76 edges. The previous policy rejected the changed Platform pin as expected. Main-branch activation requires the separate pushes and hosted CI and Quality evidence described below.

The combined host passed all 29 Debug UI tests. In the interactive Keycloak test, the verified tenant owner made a bearer-authenticated Parties query. A tenant reader with the same realm Admin role made none. Both signed-out sessions were challenged on the next protected request.

## Historical maintenance selection

The November 11 maintenance selection used these direct commits.

| Root dependency | Selected commit |
| --- | --- |
| Hexalith.AI.Tools | `8a3885dd22aea88edd57771cfe592c382df2c583` |
| Hexalith.Builds | `0677db83636bca702d74c212c72f8b08a84616f3` |
| Hexalith.Commons | `1f9ab9afebdaa0f64333b5117e0ac45185fad4a4` |
| Hexalith.EventStore | `15c8ccd525d743f68eed8ff19ba95c6c6bd2e563` |
| Hexalith.Memories | `e19d7a704ef10ba01cbaf141776160e6467dff19` |
| Hexalith.Parties | `b6b4f8a5c83b77ab57a9b947436317162b4fb337` |
| Hexalith.Platform | `fc047fe7ede228d7d356772212c478ccbf36bcdc` |
| Hexalith.PolymorphicSerializations | `e3b455fcdbfdb702c9b74491778f7adaa6ce3625` |
| Hexalith.Tenants | `6188ea48cab9fdf4207072135c66aab5a7b7fe32` |

That Platform inventory, the two canonical source-file digests, consumer
configuration, root Builds source and root selectors were resealed in
`dependency-graph-policy.json`. Platform remains evidence-only, with only the
existing canonical source pair consumed by the AppHost. All nine repositories
were fetched and synchronized individually; nested checkouts were not moved or
initialized. The Builds catalog and its audit were then committed in the owning
repository.

The 2026-11-11 refresh selects the remote-equal root Builds catalog at
`0677db83636bca702d74c212c72f8b08a84616f3`, including Aspire `13.6.5`,
OpenTelemetry `1.21.0`, Microsoft.NET.Test.Sdk `18.12.0`, and Tenants `7.0.7`.
The existing catalog audit records the exact compatible selection. FrontComposer
imports that catalog without local version overrides. The selected-catalog
policy mirrors now match Localization and TimeProvider.Testing `11.0.0`, Immutable `11.0.0`, and external MCP
ASP.NET Core `2.4.0`.

The active SDK is stable .NET `11.0.100`. Current runtime, sample and test projects
target `net11.0`; Contracts and Schema also retain `netstandard2.0`, and SourceTools
remains `netstandard2.0`. Test workflows use matching .NET and ASP.NET Core 11 runtimes; the live source-resource lane retains SDK `10.0.302` alongside
the root SDK, plus SDK `10.0.404` for dependencies that pin the 10.0.4xx band.
IDE and hot-reload documentation retains its historical manual
validation dates and does not claim that SDK 11 manual checks have run.
The main three-engine npm workspace pins Playwright `1.64.1` and its matching
core override; the legacy Chromium-only workspace resolves `1.65.0`.
Node 24 type declarations remain selected. The local mutation tool selects
Stryker `5.1.0`; DocFX stays at `2.81.0`.
The Quality default lane uses `--no-artifact-post-processing` to retain one
complete TRX and Cobertura report per test module under SDK 11. Its evidence
gate still requires eight distinct test modules and eight measured coverage
reports; automatic SDK aggregation would add a duplicate summary.

The Parties compatibility repair qualified [Platform v2.1.0](https://github.com/Hexalith/Hexalith.Platform/releases/tag/v2.1.0)
at `b76e0c7c70162653bbff6a8263ebfc4500c1631b` through
[tuple CI](https://github.com/Hexalith/Hexalith.Platform/actions/runs/43462834314),
[catalog CI](https://github.com/Hexalith/Hexalith.Platform/actions/runs/43462834460),
and the existing [source release workflow](https://github.com/Hexalith/Hexalith.Platform/actions/runs/43468621091).
The original retained artifacts independently verify the unchanged 349 legacy
and 412 pre-extension controls, plus 478 current, 97 base and 9 extension
controls, with zero failures, skips or unexecuted cases. The release remains
source-only and grants no additional native, candidate or Story acceptance.

Its matching producer is [Builds v5.2.2](https://github.com/Hexalith/Hexalith.Builds/releases/tag/v5.2.2),
source `02ed624aa19781cac75d2c9112940e9bd830441a`. Its
[CI](https://github.com/Hexalith/Hexalith.Builds/actions/runs/43451348835) and
[normal release](https://github.com/Hexalith/Hexalith.Builds/actions/runs/43455256492)
passed. Both `Hexalith.Builds.Evidence.Cli` and `Hexalith.Builds.Module.Cli`
5.2.2 were independently verified against official NuGet repository signatures,
official SHA512 values and their exact source/version identities; all 354
unsigned publisher payload files match. This is the Platform/Parties producer;
FrontComposer retains its separately qualified NET10-compatible root Builds
catalog and its existing package target frameworks.

Compatibility holds remain explicit:

- The main browser cohort retains `1.64.1`: Firefox bundled with `1.65.0`
  crashes during cross-world native `aria-labelledby` array reflection, including
  the complete WCAG axe scan. Rules, frames, locators, and assertions stay enabled.
  Script-set reflected-name locator support newly added in `1.65.0` remains
  deferred; the older cohort does not provide equivalent coverage of that feature.
  Revisit after a released patched Firefox passes the full matrix and native
  reflection regression; see the [recorded compatibility hold](../docs/accessibility-verification/baseline-change-rationale.md).
- ASP.NET Core authentication/server packages, SignalR Client/Common,
  Microsoft.Extensions, System.Text.Json and Immutable use the current `11.0.0`
  catalog cohort for the `net11.0` consumers. Retained netstandard2.0 faces use
  the compatible assets supplied by those packages.
- Microsoft.Build and Microsoft.Build.Framework use the catalog's `18.12.2`.
- Microsoft.OpenApi uses `3.11.0` with ASP.NET Core OpenApi `11.0.0`.
- AngleSharp stays at patched `1.9.1`. The published `1.10.0` fails the Shell
  and Testing suites with a `TypeLoadException`: latest stable bunit `2.13.3`
  wrappers do not implement the new `add_BeforeToggle` member. Upgrade this pin
  when a compatible bunit release passes those suites.

The FrontComposer catalog profile requires the selected external MCP ASP.NET
Core package version `2.4.0` exactly. Other strict package expectations and all
automated build and release gates remain intact.

The push graph gate evaluates both the event base and candidate under the event
base's committed policy. This reseal cannot authorize its own changed source or
selectors. After it lands, a separate later-base activation push must be
evaluated under the landed reseal. Successful local checks do not assert any
hosted CI, release or NuGet publication outcome; those authoritative gates and
publication verification remain required.

Catalog preparation first validates both root mappings and their approved
existing object stores. It acquires only missing exact historical owner commits
from canonical policy-approved repositories before reading their inventories,
using bounded network retries. Acquisition does not move any checkout HEAD,
change working-tree bytes or initialize nested submodules. The seven
inventory-only Platform descendants remain outside global trust and execution.

## Story 2.14 .NET 11 prerequisite candidate

The Story 2.14 prerequisite candidate aligns Shell, Testing, the combined UI and AppHost,
and their source/test/sample consumers with the selected .NET 11 dependency graph.
Shell and Testing now require .NET 11. This drops their .NET 10 consumer target and is a
SemVer-major compatibility change for their next publication. Contracts retains
`net10.0;netstandard2.0`, Contracts.UI retains `net10.0`, Schema retains
`net10.0;netstandard2.0`, and SourceTools retains `netstandard2.0`.
Generated forms select `EditContext.ValidateAsync()` for .NET 11 and retain the supported
synchronous API on earlier target frameworks. Async validation holds command admission,
resumes on the renderer context, and rechecks disposal and scope before dispatch.

This candidate does not change or activate the committed dependency source seal.
The consumer configuration includes project target frameworks, so the owner-controlled
policy/activation transition must qualify the new framework projection before release.
The prior-policy, exact-source CI, package/API compatibility, publication and downstream
consumer-adoption gates remain required. No package publication is authorized by this
prerequisite implementation.

## 2026-11-18 dependency refresh

The root Builds catalog now selects EventStore `5.3.1`, Tenants `8.0.2`, and
Folders `2.0.1`. The dependency policy checks the updated catalog against the
synchronized Memories, Parties, and Platform gitlinks and the committed Platform inventory. The two
linked Platform source files retain their previously recorded digests.

This documentation commit activates the dependency policy from its immediate
parent. The push CI and Quality runs on this commit evaluate the newly active
policy.

## 2026-11-19 dependency refresh

The root Builds catalog now selects EventStore `5.4.0`, Memories `4.1.0`, and
Tenants `8.0.2`. The dependency policy checks that catalog against the
synchronized module gitlinks and the committed Platform inventory. The two
linked Platform source files retain their previously recorded digests. Tenants
qualifies EventStore `5.4.0` for current package production.

This documentation commit activates the dependency policy from its immediate
parent. The push CI and Quality runs on this commit evaluate the newly active
policy.

## Activating and replaying this seal

Publish the initial seal commit, containing the complete selected dependency
pointers, consumer configuration, and matching policy, as its own push. The
previous event-base policy still evaluates that push; the new seal cannot
authorize itself. Do not infer release readiness from publishing the seal.

After the seal is remote-visible, create and push a separate documentation-only
activation commit whose immediate parent is that seal. This activation changes
no dependency selector, consumer configuration, or policy byte. Its actual push
event base must be the landed seal, so hosted CI evaluates it under that policy.
The commands below derive the seal from the latest policy-changing committed
revision in the chosen candidate's first-parent history. They do not name an
obsolete selection or treat an uncommitted policy as active.
Run the following while checked out at this activation commit, or assign its
full 40-hex commit to `candidate`. The immediate-parent check prevents replay
against an unrelated later source. Temporary bare object stores do not
initialize any nested checkout.

```bash
set -euo pipefail
candidate="$(git rev-parse HEAD)"
seal="$(git log --first-parent -1 --format=%H "$candidate" -- eng/dependency-graph-policy.json)"

test -n "$seal"
test "$(git rev-parse "${candidate}^")" = "$seal"
git diff --exit-code "$seal" "$candidate" -- eng/dependency-graph-policy.json
objects="$(mktemp -d)"
python3 eng/dependency_graph.py acquire-catalogs --event-base "$seal" --candidate "$candidate"
python3 eng/dependency_graph.py validate --commit "$candidate"
python3 eng/dependency_graph.py acquire --event-base "$seal" --candidate "$candidate" --destination "$objects"
python3 eng/dependency_graph.py --root "$objects" diff --event push --event-base "$seal" --candidate "$candidate"
```

Each command must exit zero; JSON results must report `ok: true`. The graph
diff must report no dependency changes and no affected-module rebuilds. The
hosted push CI must independently pass under the seal's active policy and
produce its run-bound dependency release handoff. Release additionally requires
successful Quality for that exact candidate; local replay alone cannot
substitute for those hosted results or authorize publication.

## Inactive GOV-1 publication-candidate boundary

`eng/publication_candidate.py` implements the local AD-7/AD-19 transfer-data
producer and verifier. `create` snapshots explicitly inventoried regular files,
computes their hashes and sizes, checks the independent package/evidence
inventories, and writes a deterministic, exclusive-create ZIP containing the
closed `hexalith.publication-candidate.v1` descriptor. Its output coordinates
are builder diagnostics; the Actions artifact ID exists only after upload.

`verify` consumes independently authenticated run/artifact coordinates, the
original raw CI handoff, the exact Release evaluator, and the committed active
policy. The CLI revalidates that CI handoff against exact objects. It bounds and
snapshots the raw ZIP, scans the central and local structures, checks ZIP64 and
data descriptors, streams CRC/size/hash verification, and rejects overlap,
encryption, symlinks, undeclared files, compression bombs and destination-name
collisions before materializing fresh regular data files. Every descriptor
asset name is checked against the combined publisher-produced durable names.
Package and symbol identities, canonical versions and unsigned contents are
checked against the independent package inventory; release notes remain bounded
UTF-8 data. The owner supplies the required FR-24 evidence-path array separately
from candidate bytes. These checks do not assess the contents of test/SBOM
evidence or create a final manifest or publication authorization.

The library API requires its caller to authenticate the run, artifact, CI and
policy inputs independently; it performs no network authentication. This helper
has no publication credentials, API writer or attester. Protected integration
requires an owner-accepted Builds split successor, bundling every executable
byte into its pinned owner closure, and AD-12 delayed activation. Existing
Release callers and policy authorizations have not been switched. The Quality
workflow runs its hostile-data fixtures as a deny-only check; this does not
supply the separate trusted dependency-governance or live hostile-credential
proofs. All GOV-1 closure bundles and release/adoption gates remain open.

## Legacy release denial checks

`release_contract.py select-ci` requires `--runs` and `--quality-runs` alongside
the exact dispatch SHA and live-main observation. Each complete API response
must identify exactly one completed successful push run for its workflow,
candidate and `main`; failed/cancelled runs are excluded before uniqueness.
The result retains CI coordinates and the selected `quality_run` denial
projection. Release carries that Quality projection with the original CI handoff;
it does not add Quality to evaluator trust or fingerprint definitions.

Production classification preserves the exact owner-recorded
`RELEASE_ATTESTATION_FALLBACK_FINGERPRINTS_SHA256` input. An absent, malformed or
stale digest denies the legacy fallback instead of refreshing its approval.
The release-disposition helper likewise refuses a governed attempt with a
missing or unequal AD-15 candidate. These refusal checks do not implement the
target handoff-v3/manifest-v4/run-bound fallback-v3 or append-only ledger and do
not close GOV-1 or authorize publication. Any changed evaluator caller still
requires AD-12's independent authorization and delayed activation.

Handoff creation now also fails the CI/Release gate when the active policy does
not authorize its exact evaluator. `create-release` also requires the requested
policy commit and loaded raw policy projection to equal the authenticated CI
handoff, preventing candidate-policy substitution through its CLI input.
`create-ci` and `create-release` return exit 1 for an authority failure and
produce neither a normative handoff nor a deferred sentinel. CI rejects a zero/malformed push-before before drafting an evaluator;
it never substitutes candidate policy, and every nonzero handoff result fails
the push job. Release reserves the deferred sentinel for the emitter's
no-authenticated-CI path; once CI is authenticated, even a legacy exit 2 fails
the emitter while its `if: always()` artifact upload remains in place. These
caller edits do not pre-authorize themselves: unchanged active-policy rows may
intentionally block CI until the required independent, later-base authorization
process completes.

```bash
python3 eng/publication_candidate.py create --help
python3 eng/publication_candidate.py verify --help
python3 -m unittest tests/eng/test_publication_candidate.py tests/eng/test_dependency_handoff.py
```

Object-backed handoff creation and live validation additionally compare each
CI/Release caller with its actual committed candidate workflow bytes. Release
creation rechecks CI authorization under that same bound policy; declarations
or self-rehashed evaluator data cannot replace those checks. Offline structural
validators and supplied-data factories require their caller to provide
independently authenticated inputs. The disposition CLI validates the complete
AD-15 shape and binds repository/workflow/run/attempt/conclusion to the supplied
authenticated API run before consuming its candidate. Quality includes the
candidate-refusal regressions. These checks remain legacy-path denials, not the
atomic handoff-v3/manifest-v4/total-ledger migration or conformance acceptance.


## FrontComposer EventStore 5.0.1 selection

The 2026-11-14 user selection retains the shared catalog's current `5.0.1`
default. Shell's read-only Debug MSBuild projection confirms
`HexalithEventStoreVersion=5.0.1`, with both `HexalithPartiesSdk42CatalogView`
and `HexalithBuildsPackagedHostSdk42CatalogView` false. No catalog, package
version, dependency selector or local version override changes are required.

The FrontComposer semantic profile now recognizes the exact retained `4.2.0`
compatibility assignment only after a static proof that its two selectors'
catalog-default scopes exclude FrontComposer. Each selector must have exactly
one unconditional literal false default and one conditional literal true assignment, in that
order before the override, directly in unconditional top-level property groups.
Conditions contain only literal project-name `Equals` disjunctions for Parties
identities or exactly the three Builds packaged-host roles. Case-insensitive
version aliases, reassignment, ambiguous scope, changed overrides and invalid
placement fail closed. Unknown, grouped, duplicate or misplaced imports are
rejected. The supported imports are the exact optional
`$(MSBuildThisFileDirectory)Logging.Build.targets` import and Exists condition,
then the exact optional `$(MSBuildThisFileDirectory)AspireAppHost.Build.targets`
import and Exists condition, directly at the root after the canonical default.
Absence of either file must be proved from the same selected Builds commit.
A present Logging target must be a bounded regular committed blob with the
closed analyzer-selection/removal XML structure; a present AppHost target must
be a bounded regular committed blob with the closed implicit-package rewrite
XML structure; property assignments, further imports, tasks or unfamiliar
content fail.
Working-tree files and ambient HEAD cannot supply this proof. The canonical
default must follow the compatibility row and still pass the ordinary unique literal-version contract. Other profiles
retain the strict single-property rule; compatible future default-version
changes remain value-independent.

This is a catalog-default contract when no version or selector is supplied as an
invocation-level global property. MSBuild deliberately honors global overrides;
this static proof neither constrains arbitrary invocations nor changes that
precedence. Governed affected builds separately execute the fixed argv in the
active policy's module build registry, whose changes require AD-12 delayed
activation. This correction adds no override mechanism or authorization.

The raw shared catalog is preserved, including the retained SDK4.2 consumers.
The raw logging import remains in synthetic copies too; those metadata-only
fixtures prove its target absent from their exact committed trees, while
additional fixtures exercise committed present targets and hostile changes.
The intermediate blanket import-free refusal is retained as failed evidence.
This EventStore-default/import proof is separate from whole-profile acceptance:
the actual catalog's Immutable `11.0.0` still differs from policy `10.0.15`.
Neither that package pin nor the raw catalog is changed here.
This static semantic correction does not activate changed evaluators or close
GOV-1's independent release, upstream, owner or conformance gates.

## FrontComposer Immutable compatibility view — 2026-11-14

The locally corrected shared Builds catalog selects `System.Collections.Immutable`
`10.0.15` for the exact 25 current FrontComposer and Counter/IdeParity project
identities through `HexalithFrontComposerImmutable10CatalogView`. Other consumers
retain the intentional `11.0.0` default. Both values come from one central package
row; the FrontComposer policy remains `10.0.15`, with no consumer-local override.
EventStore remains `5.0.1`. Raising Immutable to 11 reproduced CS1705 in the
net10 generator test build and CS8032 in an SDK 10.0.404 analyzer host.

The `frontcomposer-catalog-v1` reader proves this closed consumer view from the
selected committed catalog: exact literal project-name scope, false default,
conditional true assignment, ordered version declarations, one unmasked package
row and the existing bounded same-commit analyzer import. It rejects changed
scope, aliases, dynamic or escaped item identities, wildcard masking and inline
executable targets or outputs. Other profiles retain their existing strict rule.
A tracked-project inventory check prevents the catalog, reader and owning view
matrix from silently omitting a new consumer together.

The corrected candidate satisfies all 14 unchanged FrontComposer package
requirements in an isolated committed fixture. Local checks pass: 327 graph and
release regression tests, 40 generator tests, 64 actual Debug/Release view
evaluations, 317 central package entries, and the SDK 10 analyzer-host rebuild.
The selected Builds commit is still `1fc93c238d5ef2a8f5c2590a8e9fa0cdab63c57c`;
it does not contain these uncommitted changes. Owning landing and subsequent
selection/AD-12 activation remain required. The existing Builds audit still
reports 19 stale-evidence errors, and its broader catalog guard retains 462
pre-existing Platform assertions; neither is treated as a passing release gate.
GOV-1 remains in progress with its upstream, owner and conformance gates open.

## Owner-tree `no_minver` check scope

When an owner profile enables `owner_checks.no_minver` (such as
`parties-catalog-v1`), `eng/dependency_graph.py` inspects the owner's selected
committed tree (never the working tree) and fails closed if:

- Root `Directory.Build.props` is absent or is not a regular committed blob.
- Any owner-committed regular blob ending in `.csproj`, `.props`, or `.targets`
  (case-insensitive) cannot be read, is a symlink/non-regular blob, or contains
  malformed XML.
- Any scanned file declares a `PackageReference` or `GlobalPackageReference`
  whose `Include` or `Update` attribute (case-insensitive, semicolon-delimited,
  including MSBuild percent-escaped package IDs and unnamespaced or legacy
  `http://schemas.microsoft.com/developer/msbuild/2003` XML namespaces) matches
  `MinVer`.
- Root `Directory.Build.props` retains any `MinVer*` configuration property
  (case-insensitive). Unrelated feature properties such as `MinVersion` in
  other project/props files and explicit `Remove="MinVer"` items remain allowed.
- Submodule gitlink entries (`160000 commit`) are strictly excluded from the
  owner-tree enumeration and are never read as owner MSBuild files.
