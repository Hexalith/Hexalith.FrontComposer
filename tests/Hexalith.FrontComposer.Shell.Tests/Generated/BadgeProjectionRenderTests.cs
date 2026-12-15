#pragma warning disable CA2007
using System.Globalization;

using Bunit;

using Fluxor;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Components.Rendering;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.ProjectionTemplates;
using Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>
/// Story 2-3 AC3 — end-to-end pin: a generated grid column for a <c>[ProjectionBadge]</c>-annotated
/// status enum renders through <c>FcStatusIcon</c> carrying the mandatory aria-label
/// <c>"{ColumnHeader}: {Label}"</c>. The emitted source is pinned by
/// <c>RoleSpecificProjectionApprovalTests</c> and the component aria-label by <c>FcStatusIconTests</c>;
/// this closes the runtime-render wiring between the two halves.
/// </summary>
public sealed class BadgeProjectionRenderTests : GeneratedComponentTestBase {
    public BadgeProjectionRenderTests()
        : base(typeof(BadgeProjection).Assembly) {
    }

    [Fact]
    public async Task BadgeColumn_RendersFcStatusIcon_WithAccessibleColumnHeaderAriaLabel() {
        using CultureScope _ = new("en");
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        dispatcher.Dispatch(new BadgeProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new BadgeProjection { Name = "Alpha", Status = ReviewState.Pending },
                new BadgeProjection { Name = "Beta", Status = ReviewState.Approved },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<BadgeProjectionView> cut = await RenderVirtualizedAsync<BadgeProjectionView, BadgeProjection>();

        await cut.WaitForAssertionAsync(() => {
            cut.Markup.ShouldContain("data-testid=\"fc-status-icon\"");
            cut.Markup.ShouldContain("aria-label=\"Status: Pending\"");
            cut.Markup.ShouldContain("aria-label=\"Status: Approved\"");
            cut.Find("[aria-label='Status: Pending'] .fc-status-icon__label").TextContent.ShouldBe("Pending");
            cut.Find("[aria-label='Status: Approved'] .fc-status-icon__label").TextContent.ShouldBe("Approved");
            cut.Markup.ShouldContain("data-fc-badge-slot=\"Warning\"");
            cut.Markup.ShouldContain("data-fc-badge-slot=\"Success\"");
            cut.Markup.ShouldNotContain("data-testid=\"fc-status-badge\"");
            cut.Markup.ShouldNotContain("fluent-badge", Case.Insensitive);
        });
    }

    [Fact]
    public async Task BadgeColumn_RendersPlainTextForUnannotatedAndUnknownEnumStates() {
        using CultureScope _ = new("en");
        await InitializeStoreAsync();
        IDispatcher dispatcher = Services.GetRequiredService<IDispatcher>();

        dispatcher.Dispatch(new BadgeProjectionLoadedAction(
            Guid.NewGuid().ToString(),
            [
                new BadgeProjection { Name = "Gamma", Status = ReviewState.Cancelled },
                new BadgeProjection { Name = "Delta", Status = (ReviewState)42 },
            ]) { ScopeTenantId = "test-tenant", ScopeUserId = "test-user" });

        IRenderedComponent<BadgeProjectionView> cut = await RenderVirtualizedAsync<BadgeProjectionView, BadgeProjection>();

        await cut.WaitForAssertionAsync(() => {
            cut.Markup.ShouldContain("Cancelled");
            cut.Markup.ShouldContain("Unknown");
            cut.Markup.ShouldNotContain("data-testid=\"fc-status-icon\"");
            cut.Markup.ShouldNotContain("aria-label=\"Status: Cancelled\"");
            cut.Markup.ShouldNotContain("aria-label=\"Status: Unknown\"");
        });
    }

    /// <summary>Verifies unsupported metadata and the default callback through stock and template slots.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GeneratedFieldSlots_UnsupportedField_ExposesPlaceholderTypeAndFallbackAsync(bool useTemplate)
    {
        if (useTemplate)
        {
            Services.AddSingleton(new ProjectionTemplateAssemblySource([
                new ProjectionTemplateDescriptor(typeof(BadgeProjection), null, typeof(BadgeFieldRendererTemplate),
                    ProjectionTemplateContractVersion.Current),
            ]));
        }

        Services.AddSlotOverride<BadgeProjection, Dictionary<string, string>, ProjectionSlotFieldTestComponent<BadgeProjection, Dictionary<string, string>>>(row => row.Metadata);
        Services.AddSlotOverride<BadgeProjection, string?, ProjectionSlotFieldTestComponent<BadgeProjection, string?>>(row => row.Name);
        await InitializeStoreAsync();
        BadgeProjection row = new()
        {
            Name = "Alpha",
        };
        Services.GetRequiredService<IDispatcher>().Dispatch(new BadgeProjectionLoadedAction(
            Services.GetRequiredService<IUlidFactory>().NewUlid(), [row])
        {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<BadgeProjectionView> cut = await RenderVirtualizedAsync<BadgeProjectionView, BadgeProjection>();
        await cut.WaitForAssertionAsync(() =>
        {
            cut.FindComponents<BadgeFieldRendererTemplate>().Count.ShouldBe(useTemplate ? 1 : 0);
            cut.FindComponents<ProjectionSlotFieldTestComponent<BadgeProjection, Dictionary<string, string>>>().ShouldHaveSingleItem();
            cut.FindComponents<ProjectionSlotFieldTestComponent<BadgeProjection, string?>>().ShouldHaveSingleItem()
                .Instance.Context.Field.UnsupportedTypeName.ShouldBeNull();
            cut.FindComponents<FcFieldPlaceholder>().ShouldBeEmpty();
        });

        var context = cut.FindComponent<ProjectionSlotFieldTestComponent<BadgeProjection, Dictionary<string, string>>>().Instance.Context;
        const string generatedTypeName = "System.Collections.Generic.Dictionary";
        context.Field.UnsupportedTypeName.ShouldBe(generatedTypeName);

        IRenderedComponent<FcFieldPlaceholder> fallback = Render(context.RenderDefault.ShouldNotBeNull()(context))
            .FindComponents<FcFieldPlaceholder>().ShouldHaveSingleItem();
        fallback.Instance.FieldName.ShouldBe(nameof(BadgeProjection.Metadata));
        fallback.Instance.TypeName.ShouldBe(generatedTypeName);
        fallback.Find("a").GetAttribute("href").ShouldEndWith("/HFC1002");
    }

    [Theory]
    [InlineData(false, "en-US", "USD")]
    [InlineData(true, "en-US", "USD")]
    [InlineData(false, "fr-FR", "EUR")]
    [InlineData(true, "fr-FR", "EUR")]
    [InlineData(false, "", null)]
    [InlineData(true, "en", null)]
    [InlineData(false, "en-US", null, "custom")]
    public async Task GeneratedFieldSlots_StockAndTemplate_RenderApplicableHints(
        bool useTemplate, string cultureName, string? currencyCode, string? currencySymbol = null) {
        CultureInfo culture = new(cultureName);
        if (currencySymbol is not null) {
            culture.NumberFormat.CurrencySymbol = currencySymbol;
        }

        using CultureScope _ = new(culture);
        DateTimeOffset now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FakeTimeProvider(now)));
        if (useTemplate) {
            Services.AddSingleton(new ProjectionTemplateAssemblySource([
                new ProjectionTemplateDescriptor(typeof(BadgeProjection), null, typeof(BadgeFieldRendererTemplate),
                    ProjectionTemplateContractVersion.Current),
            ]));
        }

        Services.AddSlotOverride<BadgeProjection, ReviewState?, ProjectionSlotFieldTestComponent<BadgeProjection, ReviewState?>>(row => row.Status);
        Services.AddSlotOverride<BadgeProjection, DateOnly, ProjectionSlotFieldTestComponent<BadgeProjection, DateOnly>>(row => row.ReviewedOn);
        Services.AddSlotOverride<BadgeProjection, DateTimeOffset?, ProjectionSlotFieldTestComponent<BadgeProjection, DateTimeOffset?>>(row => row.LastChanged);
        Services.AddSlotOverride<BadgeProjection, decimal, ProjectionSlotFieldTestComponent<BadgeProjection, decimal>>(row => row.Amount);

        await InitializeStoreAsync();
        BadgeProjection[] rows = [
            new() { Name = "Mapped warning", Status = ReviewState.Pending, LastChanged = now.AddDays(-7) },
            new() { Name = "Mapped success", Status = ReviewState.Approved, LastChanged = now.AddDays(-7).AddTicks(-1) },
            new() { Name = "Unannotated", Status = ReviewState.Cancelled },
            new() { Name = "Unrecognized", Status = (ReviewState)42 },
            new() { Name = "Missing", Status = null },
        ];
        Services.GetRequiredService<IDispatcher>().Dispatch(new BadgeProjectionLoadedAction(
            Services.GetRequiredService<IUlidFactory>().NewUlid(), rows) {
            ScopeTenantId = "test-tenant",
            ScopeUserId = "test-user",
        });

        IRenderedComponent<BadgeProjectionView> cut = await RenderVirtualizedAsync<BadgeProjectionView, BadgeProjection>();
        await cut.WaitForAssertionAsync(() => {
            cut.FindComponents<BadgeFieldRendererTemplate>().Count.ShouldBe(useTemplate ? 1 : 0);
            cut.Markup.ShouldContain("Missing");
            FieldSlotContext<BadgeProjection, ReviewState?>[] statusContexts = cut
                .FindComponents<ProjectionSlotFieldTestComponent<BadgeProjection, ReviewState?>>()
                .Select(slot => slot.Instance.Context)
                .ToArray();
            statusContexts.Select(context => context.Parent).ShouldBe(rows);
            statusContexts.Select(context => context.Field.Hints).ShouldBe([
                new RenderHints(BadgeSlot.Warning, Icon: "Warning", IsSortable: false, IsFilterable: true),
                new RenderHints(BadgeSlot.Success, Icon: "CheckmarkCircle", IsSortable: false, IsFilterable: true),
                new RenderHints(IsSortable: false, IsFilterable: true),
                new RenderHints(IsSortable: false, IsFilterable: true),
                new RenderHints(IsSortable: false, IsFilterable: true),
            ]);

            var relativeTimeSlots = cut.FindComponents<ProjectionSlotFieldTestComponent<BadgeProjection, DateTimeOffset?>>();
            relativeTimeSlots.Count.ShouldBe(rows.Length);
            relativeTimeSlots.Select(slot => slot.Instance.Context.Field.Hints.ShouldNotBeNull().DateFormat)
                .ShouldBe([null, "d", null, null, null]);
            relativeTimeSlots.Select(slot => slot.Instance.Context.Field.Format).ShouldAllBe(format => format == "RelativeTime");

            var dateSlots = cut.FindComponents<ProjectionSlotFieldTestComponent<BadgeProjection, DateOnly>>();
            dateSlots.Count.ShouldBe(rows.Length);
            foreach (var slot in dateSlots) {
                FieldDescriptor field = slot.Instance.Context.Field;
                field.Format.ShouldBe("d");
                field.Hints.ShouldBe(new RenderHints(DateFormat: "d", IsSortable: false, IsFilterable: false));
            }

            var currencySlots = cut.FindComponents<ProjectionSlotFieldTestComponent<BadgeProjection, decimal>>();
            currencySlots.Count.ShouldBe(rows.Length);
            foreach (var slot in currencySlots) {
                FieldDescriptor field = slot.Instance.Context.Field;
                field.Format.ShouldBe("C");
                field.Description.ShouldBe("Amount under review");
                field.Hints.ShouldBe(new RenderHints(CurrencyCode: currencyCode, IsSortable: false, IsFilterable: false));
            }
        });
    }
}
