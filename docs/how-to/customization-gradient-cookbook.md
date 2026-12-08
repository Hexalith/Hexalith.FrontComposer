---
title: "Customize a relative-time field at four levels"
description: "Day-1 cookbook for solving one DateTimeOffset relative-time rendering problem across the FrontComposer customization gradient."
genre: how-to
audience: adopter
ownerStory: 9-5-diataxis-documentation-site
status: published
reviewed: 2026-05-10
uid: frontcomposer.how-to.customization-gradient-cookbook
slug: how-to/customization-gradient-cookbook/
---

# Customize a relative-time field at four levels

Use the lowest level that solves the field problem. The shared example is an `UpdatedAt` `DateTimeOffset` field that should render as relative time.

| Level | Use when | Preserves |
| --- | --- | --- |
| 1. Annotation | The generated renderer already has the behavior you need. | Lifecycle wrapper, accessibility contract, generated metadata, hot reload, diagnostics, and generated tests. |
| 2. Typed template | You need to rearrange sections or rows while keeping field rendering framework-owned. | Lifecycle wrapper, field diagnostics, generated metadata, and default field rendering. |
| 3. Typed slot | One field needs custom rendering. | Generated view shell, lifecycle wrapper, field identity, registry diagnostics, and default fallback rendering. |
| 4. Full replacement | The projection body needs complete replacement. | Shell, lifecycle wrapper boundary, authorization, telemetry context, and override diagnostics. |

## Level 1: annotation

```csharp compile
using System;
using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;

namespace Acme.Orders;

[Projection]
public sealed class OrderActivityProjection
{
    public string OrderId { get; init; } = "";

    [RelativeTime(relativeWindowDays: 14)]
    public DateTimeOffset UpdatedAt { get; init; }
}
```

Choose this first. It keeps the generated metadata authoritative and is the friendliest path for hot reload, diagnostics, MCP schemas, and adopter tests.

## Level 2: typed Razor template

```csharp compile
#if NET10_0_OR_GREATER
using System;
using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Acme.Orders;

[Projection]
public sealed class OrderActivityProjection
{
    public string OrderId { get; init; } = "";

    [RelativeTime]
    public DateTimeOffset UpdatedAt { get; init; }
}

[ProjectionTemplate(typeof(OrderActivityProjection), ProjectionTemplateContractVersion.Current)]
public sealed class OrderActivityTemplate : ComponentBase
{
    [Parameter]
    public ProjectionTemplateContext<OrderActivityProjection> Context { get; set; } = default!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        foreach (OrderActivityProjection row in Context.Items)
        {
            builder.OpenElement(0, "article");
            builder.AddAttribute(1, "data-order-id", row.OrderId);
            Context.FieldRenderer(row, nameof(OrderActivityProjection.UpdatedAt))(builder);
            builder.CloseElement();
        }
    }
}
#endif
```

Use Level 2 when the problem is layout, not field rendering. This template changes the row wrapper but still calls `Context.FieldRenderer(row, nameof(OrderActivityProjection.UpdatedAt))`, so FrontComposer owns the relative-time output.

## Level 3: typed slot

```csharp compile
#if NET10_0_OR_GREATER
using System;
using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Hexalith.FrontComposer.Shell.Extensions;

namespace Acme.Orders;

[Projection]
public sealed class OrderActivityProjection
{
    public string OrderId { get; init; } = "";

    public DateTimeOffset UpdatedAt { get; init; }
}

public sealed class UpdatedAtRelativeTimeSlot : ComponentBase
{
    [Parameter]
    public FieldSlotContext<OrderActivityProjection, DateTimeOffset> Context { get; set; } = default!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (Context.DensityLevel is DensityLevel.Compact && Context.RenderDefault is { } renderDefault)
        {
            builder.AddContent(0, renderDefault(Context));
            return;
        }

        DateTimeOffset value = Context.Value;
        builder.OpenElement(1, "time");
        builder.AddAttribute(2, "datetime", value.ToString("O"));
        builder.AddContent(3, FormatRelativeTime(value, DateTimeOffset.UtcNow, 14));
        builder.CloseElement();
    }

    private static string FormatRelativeTime(DateTimeOffset value, DateTimeOffset now, int relativeWindowDays)
    {
        TimeSpan age = now - value;
        if (age.TotalDays > relativeWindowDays)
        {
            return value.ToString("u");
        }

        if (age.TotalHours >= 1)
        {
            return $"{Math.Floor(age.TotalHours):0}h ago";
        }

        return $"{Math.Max(1, Math.Floor(age.TotalMinutes)):0}m ago";
    }
}

public static class OrderActivitySlots
{
    public static IServiceCollection AddOrderActivitySlots(this IServiceCollection services)
        => services.AddSlotOverride<OrderActivityProjection, DateTimeOffset, UpdatedAtRelativeTimeSlot>(
            row => row.UpdatedAt);
}
#endif
```

Use Level 3 when one field needs custom rendering. Call `builder.Services.AddOrderActivitySlots()` during host startup to register the typed override. The example uses `Context.Value` for the relative-time display and calls `Context.RenderDefault(Context)` when the density is compact and the host supplies a fallback. The generated renderer already skips the active slot, so the call renders this field once without looking up the slot again.

Finish all `AddSlotOverride` calls on the service collection before building the host. The singleton `IProjectionSlotRegistry` reads its registrations when it is first created and does not discover overrides added later. In bUnit, register slots on `Services` before the first service lookup (including `Services.GetRequiredService<IProjectionSlotRegistry>()`) or component render. If a test needs a different registration set, use a fresh test context and register the slots before rendering. With a Debug build of the Shell and the dev-mode overlay enabled, slot annotations describe the override selected during rendering. Toggling the overlay does not reload registrations. Release builds do not emit slot annotations.

The Counter sample demonstrates this path in the running app. Open the **Projection** tab at desktop width, then choose **Compact** under **Settings**. If Compact is already selected as the shell default, choose **Comfortable** first, then choose **Compact** to set an explicit preference. The sample’s projection uses the effective density for an explicit choice, so a narrow viewport can still force Comfortable. Verify that the count uses generated rendering in Compact, then choose Comfortable to restore the custom label and value.

Run the Counter sample as a Debug build in Development to see the host context handled by the same slot. In Comfortable density, inspect the count group in the browser’s Elements panel. Its `data-fc-counter-slot-mode="Server"` and `data-fc-counter-slot-read-only="true"` attributes come from `Context.RenderContext.Mode` and `Context.IsReadOnly`. The sample sets `IsDevMode` on the projection context only for this Debug Development path, independently of the shell’s developer-overlay toggle. The attributes do not affect the count label or its accessible name, and the sample does not expose an edit affordance.

Read `Context.Field` for the field’s current label and `Context.Parent` for related values in the same row. Use `Context.RenderContext.Mode` only when rendering depends on the active Blazor host mode. Honor `Context.IsReadOnly` before offering any edit affordance, and reserve `Context.IsDevMode` for developer diagnostics. Read these values on each render and keep tenant and user identifiers out of the markup.

## Level 4: full projection-body replacement

```csharp compile
#if NET10_0_OR_GREATER
using System;
using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Acme.Orders;

[Projection]
public sealed class OrderActivityProjection
{
    public string OrderId { get; init; } = "";

    public DateTimeOffset UpdatedAt { get; init; }
}

public sealed class OrderActivityViewReplacement : ComponentBase
{
    [Parameter]
    public ProjectionViewContext<OrderActivityProjection> Context { get; set; } = default!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.OpenElement(0, "section");
        builder.AddAttribute(1, "aria-label", Context.EntityPluralLabel);
        foreach (OrderActivityProjection row in Context.Items)
        {
            builder.OpenElement(2, "article");
            builder.AddContent(3, row.OrderId);
            builder.OpenElement(4, "time");
            builder.AddAttribute(5, "datetime", row.UpdatedAt.ToString("O"));
            builder.AddContent(6, FormatRelativeTime(row.UpdatedAt, DateTimeOffset.UtcNow, 14));
            builder.CloseElement();
            builder.CloseElement();
        }

        builder.CloseElement();
    }

    private static string FormatRelativeTime(DateTimeOffset value, DateTimeOffset now, int relativeWindowDays)
    {
        TimeSpan age = now - value;
        if (age.TotalDays > relativeWindowDays)
        {
            return value.ToString("u");
        }

        if (age.TotalHours >= 1)
        {
            return $"{Math.Floor(age.TotalHours):0}h ago";
        }

        return $"{Math.Max(1, Math.Floor(age.TotalMinutes)):0}m ago";
    }
}

public static class OrderActivityViewOverrides
{
    public static ProjectionViewOverrideDescriptor Descriptor { get; } = new(
        typeof(OrderActivityProjection),
        Role: null,
        typeof(OrderActivityViewReplacement),
        ProjectionViewOverrideContractVersion.Current,
        "Acme.Orders.OrderActivityViewReplacement");
}
#endif
```

Use Level 4 only when the generated projection body is the wrong shape. The shell still owns lifecycle, loading and empty states, authorization boundaries, telemetry, diagnostics, density, and disposal hooks.

## Resolution and safe fault recovery

Compatible Level 4 → Level 2 → generated body is the resolution order. A failed full replacement tries the existing Level 2 registry directly, then generated output if that template also faults. A failed template uses generated `DefaultBody`; a failed field slot uses its generated field fallback. `DefaultBody` always means generated output. Call the context delegates instead of remounting the generated component, which would recursively select the same override.

Major mismatch follows the configured `LogAndSkip` or `FailClosedOnMajorMismatch` startup policy; minor drift remains selectable with rebuild guidance. Render faults do not change that policy. Diagnostic panels, retry controls and `IDiagnosticSink` events require the Shell assembly itself to be compiled with `DEBUG` and a DI-registered `IHostEnvironment` identifying Development. The published Release NuGet package does not enable them even in a Debug adopter application or Development environment. Missing `IHostEnvironment` fails closed, including WebAssembly hosts that register only `IWebAssemblyHostEnvironment`. Safe generated content and sanitized once-per-episode logging remain available without panels. See [Customization](../reference/components/customization.md).
