#pragma warning disable CA2007
using Bunit;

using Fluxor;

using Microsoft.Extensions.DependencyInjection;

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
}
