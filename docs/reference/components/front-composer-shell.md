---
title: "FrontComposerShell"
description: "The framework-owned application shell: Header / Navigation / Content / Footer regions, skip links, theme toggle, settings, and command palette."
genre: reference
audience: adopter
ownerStory: 8-3-brand-logo-cell-in-header-start
status: published
reviewed: 2026-10-21
uid: frontcomposer.reference.components.frontcomposershell
slug: reference/components/front-composer-shell/
---

# FrontComposerShell

## Overview

`FrontComposerShell` is the framework-owned application shell. It composes Fluent UI v5's
`FluentLayout` into the four spec-pinned regions — **Header**, **Navigation**, **Content**, and
**Footer** — and mounts the cross-cutting infrastructure every FrontComposer app needs: the Fluxor
store initializer, `FluentProviders`, accessibility skip links, the theme toggle, the settings
launcher, the command palette trigger, and the global keyboard shortcuts. Adopt it when you want the
standard FrontComposer chrome: your `MainLayout.razor` collapses to a single element wrapping
`@Body`, and the shell supplies everything else. You do not need to read its source to use it — the
slots and behaviors below are the whole contract.

## Usage

Wrap your routed page body in your layout. The shell fills the header chrome, navigation rail, and
footer automatically:

```razor
@* MainLayout.razor *@
@inherits LayoutComponentBase

<FrontComposerShell>
    @Body
</FrontComposerShell>
```

Register the shell services once at startup. The granular three-call path keeps you in control of
`LocalizationOptions`:

```csharp no-compile reason="illustrative adopter bootstrap"
// Program.cs
builder.Services
    .AddLocalization()
    .AddHexalithShellLocalization()
    .AddHexalithFrontComposer();
```

First-time adopters can use the one-line `AddHexalithFrontComposerQuickstart()` sugar, which chains
`AddLocalization()` + `AddHexalithShellLocalization()` for you.

### Startup option validation

`AddHexalithFrontComposer()` validates `FcShellOptions` when the host starts. Besides each
property's own allowed range, the bound values must satisfy the rules below. A violation causes
an `OptionsValidationException` at startup. For comparisons between properties, the error names
both properties and their values. The fixed degraded threshold check names
`MaxPendingCommandPollingDurationMs`, its value and the 10,000 ms threshold. This check applies
even if polling is disabled or the action prompt starts earlier. Both deadline errors can appear
together.

| Rule | Defaults |
|---|---|
| `SyncPulseThresholdMs` < `StillSyncingThresholdMs` < `TimeoutActionThresholdMs` | 300 < 2000 < 10000 |
| `FormAbandonmentThresholdSeconds` × 1000 > `StillSyncingThresholdMs` | 30000 > 2000 |
| `IdempotentInfoToastDurationMs` ≤ `ConfirmedToastDurationMs` | 5000 ≤ 5000 |
| `SupportedCultures` contains `DefaultCulture` | `en`, `fr` contains `en` |
| `VirtualizationServerSideThreshold` < `MaxUnfilteredItems` | 500 < 10000 |
| `MaxETagCacheEntries` ≤ `LocalStorageMaxEntries` | 200 ≤ 500 |
| `MaxPendingCommandPollingPerTick` ≤ `MaxPendingCommandEntries` | 25 ≤ 100 |
| `PendingCommandPollingIntervalMs` ≤ `MaxPendingCommandPollingDurationMs`, when the interval is above 0 | 1000 ≤ 120000 |
| `MaxPendingCommandPollingDurationMs` > `TimeoutActionThresholdMs` | 120000 > 10000 |
| `MaxPendingCommandPollingDurationMs` > 10000 ms (fixed degraded threshold) | 120000 > 10000 |
| `CommandDispatchRetryDelayMs` ≤ `MaxPendingCommandPollingDurationMs`, when `CommandDispatchRetryAttempts` is above 0 | 250 ≤ 120000 |

For example, `LocalStorageMaxEntries = 100` is within its range but fails against the default
`MaxETagCacheEntries` of 200; lower both together.

Set `FcShellOptions.ProjectionConnectionLogWindowMs` through your existing shell options configuration
to control how long the shell suppresses repeated `Reconnecting` logs with the same failure category.
The allowed range is **1 to 3,600,000 milliseconds**, and the default is **30,000 milliseconds**.
The shell reports pending suppression counts when the window expires or when a `Connected` or
`Disconnected` transition logs immediately.

## Parameters / slots

The shell exposes a **locked 12-parameter surface**. The original header/navigation/content/footer
slots keep their established order, and newer accessibility/brand parameters are appended to preserve
metadata-order compatibility. All slots are optional render fragments except `AppTitle` (a string);
leaving a slot `null` triggers the documented default. Internal Fluent children are implementation details.

### `FrontComposerShell`

| Parameter | Type | Default when `null` |
|---|---|---|
| `HeaderStart` | `RenderFragment?` | Optional content after the always-present `FcHamburgerToggle` and before the app title. |
| `HeaderCenter` | `RenderFragment?` | Slot omitted (breadcrumb slot; filled by later stories). |
| `HeaderEnd` | `RenderFragment?` | Auto-populates the command-palette trigger + settings button. |
| `Navigation` | `RenderFragment?` | Auto-renders the 72px labeled or 48px icon-only `FrontComposerNavigation` rail when the registry has ≥ 1 renderable manifest; the Navigation area is omitted entirely when the registry is empty. |
| `Footer` | `RenderFragment?` | Renders the localized copyright using `ResolvedAppTitle` and the current year (`{resolved app title} © {Year}`). |
| `ChildContent` | `RenderFragment?` | The page body (your `@Body`). |
| `AppTitle` | `string?` | Resolves `FcShellOptions.AppTitle`, then the framework-owned `FcShellResources.AppTitle` product-name string. |
| `ContentLabel` | `string?` | Optional accessible name for the `#fc-main-content` landmark when no visible heading labels it. |
| `ContentLabelledBy` | `string?` | Optional id reference that names the `#fc-main-content` landmark; takes precedence over `ContentLabel`. |
| `HeaderLogo` | `RenderFragment?` | Optional adopter-supplied logo rendered between `HeaderStart` and `AppTitle`. |
| `ShowDefaultHeaderLogo` | `bool` | Opts into the framework default decorative logo when `HeaderLogo` is not supplied; default is `false`. |
| `ShowAccountMenu` | `bool` | Compatibility parameter; the framework account menu remains visible regardless of its value. |

The header always renders the hamburger, theme toggle, and account menu. The dev-mode toggle requires `Hexalith.FrontComposer.Shell` itself to be compiled with `DEBUG` and `AddFrontComposerDevMode(...)` to register its controller using a Development host environment, registered as described in [Customization](customization.md); building only the adopter application in Debug does not enable it in the published Release NuGet package. An adopter-supplied
fragment always wins over the framework default; to render **no**
sidebar even with registered domains, pass an empty fragment to `Navigation`.

> **Surface stability:** this 12-parameter list is locked by `FrontComposerShellParameterSurfaceTests`.
> Additions must be append-only; no parameter may be removed, renamed, or retyped without a major
> version bump.

### `FcRouteFocus`

| Parameter | Type | Contract |
|---|---|---|
| `RouteKey` | `string` | Pass the exact current `NavigationManager.Uri` value. Success and failure callbacks compare it using ordinal equality; a relative or normalized URI does not match. Changing it reruns route-heading focus after content renders. |
| `FocusHeading` | `bool` | Defaults to true. Set false when `FcRouteUnavailable` owns heading focus. |

### `FcRouteUnavailable`

No public component parameters. Mount it in the router's unavailable branch; framework services supply localized unavailable content and heading focus.

### `FcRouteBodyLayout`

| Parameter | Type | Contract |
|---|---|---|
| `Body` | `RenderFragment?` | Inherited from `LayoutComponentBase`; renders routed content inside the existing shell without adding another shell or main landmark. |

## Layout (FC-LYT)

The shell's content region (`#fc-main-content`) honors the **FC-LYT page-layout contract**. Pages
render at one of two measures, selected per page:

- **`FullWidth`** *(default)* — content spans the content area edge-to-edge, exactly the shell's
  out-of-the-box behavior. Right for DataGrid-dense, read-only projection pages.
- **`Constrained`** *(opt-in)* — content is capped at a readable max measure and centred
  (`max-inline-size: var(--fc-page-max-inline-size, 75rem); margin-inline: auto;`). Right for prose,
  forms, and detail pages.

A page opts in to constrained measure by dropping `<FcPageLayout Mode="FcPageLayoutMode.Constrained">`
into its content; it lives *inside* `ChildContent` and signals the shell through a cascaded
coordinator, so the shell's parameter surface stays untouched. The max measure is the themeable
`--fc-page-max-inline-size` custom property (default `75rem`), expressed with logical properties for
RTL-awareness.

## Accessibility (FC-A11Y)

The shell ships the FC-A11Y primitive set as part of its own frame:

- **Skip links** — visually-hidden-until-focused `.fc-skip-link` anchors render first in the shell
  root: `href="#fc-main-content"` (always) and `href="#fc-nav"` (when navigation is present). Each
  target carries `tabindex="-1"` so the link resolves to a real, focusable region. *(WCAG 2.4.1)*
- **Focus visibility** — focus rings inherit Fluent UI's `:focus-visible` default; the shell CSS
  suppresses no focus. *(WCAG 2.4.7)*
- **`aria-live` status** — status surfaces (projection connection, pending commands, density
  announcer) use the polite→assertive politeness ladder with skip-first-render. *(WCAG 4.1.3)*
- **Accessible names + keyboard reachability** — the theme toggle, palette trigger, settings button,
  and nav rail all carry accessible names; global `Ctrl+K` (command palette), `Ctrl+,` (settings),
  and `g h` (home) never swallow `Tab`, so no focus trap is introduced. *(WCAG 4.1.2 / 2.1.1)*

The shell banner title is deliberately rendered as non-heading text. Its size and weight still come
from the public `Typography.AppTitle` token, whose `H1` tag mapping remains available to external
consumers, but the shell overrides that tag to `Span` so routed content owns the page's single `h1`.
Generated full-page command routes already render a non-blank `FcPageHeader` with
`HeadingTabIndex="-1"` and must not be wrapped in another page header. Once the page is interactive,
they also name `#fc-main-content` from that heading through an `FcContentLabel`; the heading id is
generated and is not a public contract. A page-level `FcContentLabel` takes precedence over the automatic
names on module landing and aggregate list pages, and both take precedence over the shell's `ContentLabel`
and `ContentLabelledBy` parameters. A custom route can name the landmark by setting `HeadingId` on its header and rendering
`<FcContentLabel LabelledBy="..." />` with the same id. Custom route pages should
render one such header; this gives Blazor's `FocusOnNavigate Selector="h1"` an unambiguous,
focusable route-content target.

Adopter customizations are held to the same bar at build time by the **override-accessibility
diagnostics**, which are `Warning` severity promoted to build-breakers under
`TreatWarningsAsErrors=true`:

- [HFC1050](../../diagnostics/HFC1050.md) — interactive element missing an accessible name.
- [HFC1051](../../diagnostics/HFC1051.md) — keyboard reachability blocked.
- [HFC1052](../../diagnostics/HFC1052.md) — suppressed focus without a `:focus-visible` restore.
- [HFC1053](../../diagnostics/HFC1053.md) — status override missing `aria-live` parity.
- [HFC1054](../../diagnostics/HFC1054.md) — motion without a reduced-motion fallback.
- [HFC1055](../../diagnostics/HFC1055.md) — custom colors without forced-colors evidence.

## Localization (FC-L10N)

The shell follows the **FC-L10N two-localizer ownership split**:

- **Shell chrome** — nav, settings, status, palette, footer, skip-links, the default `AppTitle`, and
  every other framework string — is **shell-owned** and resolves through
  `IStringLocalizer<FcShellResources>` (the embedded `FcShellResources.resx` / `.fr.resx`, EN + FR at
  parity). You do not author these strings.
- **Domain / host text** — projection column titles and command-form field labels — is **host-owned**
  via `[Display(Name=…)]` or your own `IStringLocalizer<T>`.

To whitelabel or DB-back the shell's strings, swap the localizer without touching the resx convention:
`services.Replace(...)` the `IStringLocalizer<FcShellResources>` registration. Set
`Hexalith:Shell:AppTitle` when you only need the product name changed, for example
`"Hexalith Tenants"` in a tenants UI host. Override `AppTitle` directly via the parameter for
per-layout exceptions. Add a culture by extending
`FcShellOptions.SupportedCultures` and shipping the matching `FcShellResources.<culture>.resx`
satellite — no code change required.

## Related

- [Navigation](navigation.md) — the registry-driven navigation rail the shell auto-populates.
- [Components](index.md) — the component reference index.
- [Reference](../index.md) — the full reference index.

## Routing and keyboard integration

Include `typeof(FrontComposerShell).Assembly` in both the router's `AdditionalAssemblies` and
`MapRazorComponents(...).AddAdditionalAssemblies(...)`. The Shell supplies `/home` and the generic
`/{Module}`, `/{Module}/overview`, and `/{Module}/{Tab}` routes. Hosts own `/` and must not redeclare
these shared routes. Specific Module pages take precedence over the generic routes.

Mount `FcRouteFocus` after routed content to confirm successful navigation only after its heading
renders. Keep it mounted in the router's unavailable branch with `FocusHeading="false"` when
`FcRouteUnavailable` owns that heading. Use `RouteComponentIdentity.For(routeData)` to preserve page
instances across `Tab`/`RouteTab` selection and query changes while separating entity parameters.
Hosts retaining `FocusOnNavigate` use matching location changes to settle palette activation.
Declare host-owned top-level names in `FrontComposerRouteOptions.ReservedSegments`; Shell always
reserves `home`, `commands`, and `__frontcomposer`. Modules may declare `DomainManifest.CanonicalRouteAliases`
for legacy redirects to their child routes, with optional query selectors.

The route-focus and page-search scripts read markers that the host router renders:

- `data-fc-route-content="@Nav.Uri"` wraps the routed page. The `/` page-search shortcut only
  targets a search inside the container for the current URL, and route focus waits for that
  container's heading. Without it, `/` does nothing.
- `data-fc-route-denied="true"` wraps the forbidden view, so a shell-owned activation that reaches
  a denied page settles as a failed navigation instead of a success.
- `data-fc-route-authorizing="true"` marks the authorizing view, so route focus extends its
  heading deadline while authorization is pending.

Before using this router, remove shell-bearing `@layout MainLayout` declarations from routed pages
and inherited `_Imports.razor` files, or replace them with `@layout FcRouteBodyLayout`. Apply the
same rule to explicit `LayoutAttribute` declarations and their layout chains. A page's
`LayoutAttribute` overrides `AuthorizeRouteView.DefaultLayout`; retaining a shell-bearing page
layout would nest another shell inside the outer `LayoutView`.

A minimal router that satisfies this contract:

```razor
@inject NavigationManager Nav
@inject Microsoft.Extensions.Localization.IStringLocalizer<Hexalith.FrontComposer.Shell.Resources.FcShellResources> Localizer

<CascadingAuthenticationState>
    <LayoutView Layout="typeof(MainLayout)">
        <Router AppAssembly="typeof(App).Assembly"
                AdditionalAssemblies="new[] { typeof(FrontComposerShell).Assembly }">
            <Found Context="routeData">
                <div @key="RouteComponentIdentity.For(routeData)" data-fc-route-content="@Nav.Uri">
                    <AuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(FcRouteBodyLayout)">
                        <NotAuthorized>
                            <div data-fc-route-denied="true">
                                <FcPageHeader Heading="Forbidden" />
                            </div>
                        </NotAuthorized>
                        <Authorizing>
                            <FluentText role="status" aria-live="polite" data-fc-route-authorizing="true">@Localizer["RouteAuthorizingStatus"]</FluentText>
                        </Authorizing>
                    </AuthorizeRouteView>
                </div>
                <FcRouteFocus RouteKey="@Nav.Uri" />
            </Found>
            <NotFound>
                <FcRouteUnavailable @key="Nav.Uri" />
                <FcRouteFocus RouteKey="@Nav.Uri" FocusHeading="false" />
            </NotFound>
        </Router>
    </LayoutView>
</CascadingAuthenticationState>
```

The shell layout is applied once through `LayoutView`, and routed pages use `FcRouteBodyLayout` so
that `FcRouteFocus` stays inside the shell's single `main` landmark.

`ShortcutBinding.TryFromKeyboardEvent` and `ShortcutBinding.Normalize` both drop Shift for
single-character non-letter keys, so a `shift+/` registration becomes `/` and works on layouts that
require Shift to type it.
