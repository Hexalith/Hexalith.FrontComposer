---
title: "Build your first FrontComposer projection"
description: "Create a small projection and inspect generated FrontComposer output."
genre: tutorial
audience: adopter
ownerStory: 9-5-diataxis-documentation-site
status: published
reviewed: 2026-11-20
uid: frontcomposer.tutorials.getting-started
slug: tutorials/getting-started/
---

# Build your first FrontComposer projection

Use the included Counter domain for your first run. It has a working Blazor host and a domain project configured with Contracts, Contracts.UI, Shell, and the SourceTools analyzer.

## Build the sample

Install Git and the .NET 11 SDK selected in `global.json` (11.0.100 with latest-patch roll-forward). From a shell, clone the repository and initialize its direct dependencies at their recorded revisions.

```sh
git clone --no-recurse-submodules https://github.com/Hexalith/Hexalith.FrontComposer.git
cd Hexalith.FrontComposer
git -c submodule.recurse=false submodule update --init
dotnet --version
dotnet build Hexalith.FrontComposer.slnx -c Release
```

## Render a projection

Start the sample from the repository root. Open the local Counter page, enter an amount in **Batch Increment**, and submit the form. The page shows the command acknowledgement and confirmation. Counter uses a simulated service for this feedback. A production domain host registers the EventStore clients through `AddHexalithEventStore`. See the [adopter bootstrap proof](../how-to/adopter-bootstrap-proof.md).

```sh
dotnet run --project samples/Counter/Counter.Web -c Release --no-build --no-launch-profile --environment ASPNETCORE_ENVIRONMENT=Development --urls http://127.0.0.1:5201
```

[Open the local Counter page](http://127.0.0.1:5201/counter)

## Inspect the generated output

In another shell at the repository root, run the CLI against the domain project.

```sh
dotnet run --project src/Hexalith.FrontComposer.Cli -c Release --no-build -- inspect --project samples/Counter/Counter.Domain/Counter.Domain.csproj --configuration Release --framework net11.0 --build --format json
```

The JSON report lists both `CounterProjection` and `BatchIncrementCommand` in the generated file inventory. To try your own projection, add the following type to the Counter.Domain project, then run the same inspection command again. Look for `OrderSummaryProjection` in `generatedFiles`.

```csharp compile
using System;
using Hexalith.FrontComposer.Contracts.Attributes;

namespace Acme.Orders;

[Projection]
public sealed partial class OrderSummaryProjection
{
    public string OrderId { get; init; } = "";

    public DateTimeOffset UpdatedAt { get; init; }
}
```

After the first build, keep generated files read-only. Edit the domain type, rebuild, and use the generated-output reference when an IDE or CLI report points to an `obj/.../generated/HexalithFrontComposer` path.

## Use NuGet packages in your own solution

The Counter checkout builds the analyzer from source. In your own solution, use the
published FrontComposer packages and pin them to one release version. If you use
central package management, add the versions to `Directory.Packages.props`.

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <FrontComposerPackageVersion>YOUR_FRONT_COMPOSER_VERSION</FrontComposerPackageVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Hexalith.FrontComposer.Contracts" Version="$(FrontComposerPackageVersion)" />
    <PackageVersion Include="Hexalith.FrontComposer.Contracts.UI" Version="$(FrontComposerPackageVersion)" />
    <PackageVersion Include="Hexalith.FrontComposer.Shell" Version="$(FrontComposerPackageVersion)" />
    <PackageVersion Include="Hexalith.FrontComposer.SourceTools" Version="$(FrontComposerPackageVersion)" />
  </ItemGroup>
</Project>
```

Replace `YOUR_FRONT_COMPOSER_VERSION` with the exact version you want to restore.
In the Razor class library that declares `[Projection]` and `[Command]`, add these
references. With project-level versioning, put the chosen version in a `Version`
attribute on each `PackageReference`. SourceTools supplies the analyzer assets to
the compiler. `PrivateAssets="all"` keeps SourceTools out of downstream projects' dependencies.

```xml
<ItemGroup>
  <FrameworkReference Include="Microsoft.AspNetCore.App" />
  <PackageReference Include="Hexalith.FrontComposer.Contracts" />
  <PackageReference Include="Hexalith.FrontComposer.Contracts.UI" />
  <PackageReference Include="Hexalith.FrontComposer.Shell" />
  <PackageReference Include="Hexalith.FrontComposer.SourceTools" PrivateAssets="all" />
</ItemGroup>
```

Reference the domain project and the Shell package from the Blazor host. If the
host declares `[ProjectionTemplate]` markers, add the same private SourceTools
package reference there so the analyzer discovers the markers in that compilation.

Build the host and domain together to generate and compile their output. To render
the generated views, register `AddHexalithFrontComposerQuickstart` first and scan
the domain assembly with `ScanAssemblies`. Register `AddHexalithDomain<TMarker>()`
next, then call `AddHexalithEventStore` with the host endpoint. The package-based
fixture and its rendering checks are in the [adopter bootstrap proof](../how-to/adopter-bootstrap-proof.md).
