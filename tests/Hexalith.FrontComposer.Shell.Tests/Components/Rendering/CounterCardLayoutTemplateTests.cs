using AngleSharp.Dom;

using Bunit;

using Counter.Domain;
using Counter.Web.Components.Templates;

using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Components.Rendering;

/// <summary>Verifies the article labels of the Counter card template.</summary>
public sealed class CounterCardLayoutTemplateTests : BunitContext
{
    [Fact]
    public void ArticlesUseTheirOwnCounterIdentifierOrFallbackName()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _ = Services.AddFluentUIComponents();

        RenderFragment empty = static _ => { };
        ProjectionTemplateContext<CounterProjection> context = new(
            projectionType: typeof(CounterProjection),
            boundedContext: "Counter",
            role: null,
            renderContext: null,
            items:
            [
                new() { Id = "Shared" },
                new() { Id = "Other" },
                new() { Id = "Shared" },
                new(),
                new() { Id = "  " },
            ],
            columns: [],
            sections: [],
            defaultBody: empty,
            sectionRenderer: _ => empty,
            rowRenderer: _ => empty,
            fieldRenderer: (row, field) => field == nameof(CounterProjection.Id)
                ? builder => builder.AddContent(0, row.Id)
                : empty);

        IRenderedComponent<IComponent> cut = Render(builder =>
        {
            builder.OpenComponent<CounterCardLayoutTemplate>(0);
            builder.AddComponentParameter(1, nameof(CounterCardLayoutTemplate.Context), context);
            builder.CloseComponent();
            builder.OpenComponent<CounterCardLayoutTemplate>(2);
            builder.AddComponentParameter(3, nameof(CounterCardLayoutTemplate.Context), context);
            builder.CloseComponent();
        });

        IElement[] articles = cut.FindAll("[role='article']").ToArray();
        string?[] expectedLabels = ["Shared", "Other", "Shared", null, null, "Shared", "Other", "Shared", null, null];
        articles.Length.ShouldBe(expectedLabels.Length);
        for (int index = 0; index < articles.Length; index++)
        {
            IElement article = articles[index];
            string? labelId = article.GetAttribute("aria-labelledby");
            if (expectedLabels[index] is string expectedLabel)
            {
                labelId.ShouldNotBeNullOrWhiteSpace();
                string selector = $"[id='{labelId}']";
                cut.FindAll(selector).ShouldHaveSingleItem();
                article.QuerySelector(selector).ShouldNotBeNull().TextContent.Trim().ShouldBe(expectedLabel);
                article.GetAttribute("aria-label").ShouldBeNull();
            }
            else
            {
                labelId.ShouldBeNull();
                article.GetAttribute("aria-label").ShouldBe("Unnamed counter");
            }
        }
    }
}
