# Counter FrontComposer sample

## Using SourceTools in your solution

Counter references the SourceTools project so it exercises the analyzer from this checkout.
SourceTools runs separately in each compilation that declares markers. `Counter.Domain`
references it for `[Projection]` and `[Command]`. `Counter.Web` and the `Counter.Specimens`
Razor class library reference it for their own `[ProjectionTemplate]` markers.

In your own solution, use the published package instead of copying the sample's analyzer
`ProjectReference`. Add it to every project that declares markers, whether that is the domain,
a Blazor host, or a Razor class library. With central package management, add this versionless
reference to each project file.

```xml
<PackageReference Include="Hexalith.FrontComposer.SourceTools" PrivateAssets="all" />
```

Then add the version to the `ItemGroup` in `Directory.Packages.props`.

```xml
<PackageVersion Include="Hexalith.FrontComposer.SourceTools" Version="YOUR_FRONT_COMPOSER_VERSION" />
```

Without central package management, put `Version="YOUR_FRONT_COMPOSER_VERSION"` on the
`PackageReference` instead. Replace the placeholder with the same release version as your
other FrontComposer packages. The package supplies the compiler analyzer assets, so no
`OutputItemType` or `ReferenceOutputAssembly` metadata is needed. `PrivateAssets="all"`
keeps the analyzer from flowing to downstream projects. See the [complete NuGet setup](../../../docs/tutorials/getting-started.md#use-nuget-packages-in-your-own-solution).

## Authentication notes

The Counter sample keeps `DemoUserContextAccessor` as the default so local development runs without external identity provider credentials. Story 7-2 allows that synthetic `counter-demo` / `demo-user` context only when `FcShellOptions.AllowDemoTenantContext` is enabled by the sample in Development/Test.

To smoke-test an authenticated-looking sample context without live OIDC/SAML infrastructure, set:

```json
{
  "Hexalith": {
    "FrontComposer": {
      "FakeAuth": {
        "Enabled": true
      }
    }
  }
}
```

Production hosts should replace the demo/fake accessor with the Story 7-1 bridge:

```csharp
builder.Services.AddHexalithFrontComposerQuickstart(...);
builder.Services.AddHexalithFrontComposerAuthentication(options =>
{
    options.UseKeycloak(
        authority: new Uri("https://identity.example.com/realms/frontcomposer"),
        clientId: "frontcomposer",
        clientSecret: builder.Configuration["Auth:ClientSecret"]
            ?? throw new InvalidOperationException("Auth:ClientSecret is required."),
        tenantClaimType: "tenant_id",
        userClaimType: "sub");
});
builder.Services.AddHexalithEventStore(options =>
{
    options.BaseAddress = new Uri("https://eventstore.example.com");
});
```

In production, Story 7-1 supplies real `TenantId` / `UserId` values through `IUserContextAccessor`. Story 7-2 starts at the Shell boundary and propagates that validated context into commands, queries, live projection subscriptions, and ETag cache keys. Do not configure `AllowDemoTenantContext` for production deployments.

Keep provider secrets in user secrets or deployment secret storage. Do not put real client secrets, tokens, tenant IDs, user IDs, SAML assertions, or provider payloads in sample configuration.

## Level 4 startup diagnostic fixture

In Development or Test, run Counter.Web with
`Hexalith__FrontComposer__E2E__SeedInvalidViewOverride=true` and specimens disabled. The sample
registers a raw Level 4 descriptor whose component lacks a public `Context` parameter. Startup
logs HFC1043 once, and the Counter projection uses its Level 2 template and Level 3 count slot.
