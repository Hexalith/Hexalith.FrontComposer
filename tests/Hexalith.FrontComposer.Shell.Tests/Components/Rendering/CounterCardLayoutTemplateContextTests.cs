using Bunit;

using Counter.Domain;
using Counter.Web.Components.Templates;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Rendering;

/// <summary>Verifies the required context and empty projection fallback for the Counter card template.</summary>
public sealed class CounterCardLayoutTemplateContextTests : BunitContext
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingContextReportsTheRequiredParameter(bool passNullExplicitly)
    {
        ArgumentNullException exception = Should.Throw<ArgumentNullException>(() => Render<CounterCardLayoutTemplate>(parameters =>
        {
            if (passNullExplicitly)
            {
                parameters.Add(component => component.Context, null!);
            }
        }));

        exception.ParamName.ShouldBe(nameof(CounterCardLayoutTemplate.Context));
    }

    [Fact]
    public void EmptyProjectionRendersTheSuppliedDefaultBody()
    {
        const string defaultBodyText = "Generated empty-state body";
        RenderFragment empty = static _ => { };
        ProjectionTemplateContext<CounterProjection> projectionContext = new(
            projectionType: typeof(CounterProjection),
            boundedContext: "Counter",
            role: null,
            renderContext: null,
            items: [],
            columns: [],
            sections: [],
            defaultBody: builder => builder.AddContent(0, defaultBodyText),
            sectionRenderer: _ => empty,
            rowRenderer: _ => empty,
            fieldRenderer: (_, _) => empty);

        IRenderedComponent<CounterCardLayoutTemplate> cut = Render<CounterCardLayoutTemplate>(parameters => parameters
            .Add(component => component.Context, projectionContext));

        cut.Markup.ShouldContain(defaultBodyText);
        cut.FindAll(".counter-cards").ShouldBeEmpty();
        cut.FindAll("[role='article']").ShouldBeEmpty();
    }
}
