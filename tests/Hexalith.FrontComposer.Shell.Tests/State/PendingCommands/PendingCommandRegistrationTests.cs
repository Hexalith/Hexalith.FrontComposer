using Hexalith.FrontComposer.Shell.State.PendingCommands;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.State.PendingCommands;

/// <summary>Tests the required metadata of a pending command registration.</summary>
public sealed class PendingCommandRegistrationTests
{
    /// <summary>Rejects blank metadata at construction with the relevant parameter name.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public void ConstructionRejectsBlankRequiredMetadata(string? invalidValue)
    {
        Should.Throw<ArgumentException>(() => new PendingCommandRegistration(invalidValue!, "message", "Command"))
            .ParamName.ShouldBe(nameof(PendingCommandRegistration.CorrelationId));
        Should.Throw<ArgumentException>(() => new PendingCommandRegistration("correlation", invalidValue!, "Command"))
            .ParamName.ShouldBe(nameof(PendingCommandRegistration.MessageId));
        Should.Throw<ArgumentException>(() => new PendingCommandRegistration("correlation", "message", invalidValue!))
            .ParamName.ShouldBe(nameof(PendingCommandRegistration.CommandTypeName));
    }

    /// <summary>Rejects blank metadata during copy and leaves the original intact.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public void CloningRejectsBlankRequiredMetadata(string? invalidValue)
    {
        PendingCommandRegistration original = new("correlation", "message", "Command");

        Should.Throw<ArgumentException>(() => original with { CorrelationId = invalidValue! })
            .ParamName.ShouldBe(nameof(PendingCommandRegistration.CorrelationId));
        Should.Throw<ArgumentException>(() => original with { MessageId = invalidValue! })
            .ParamName.ShouldBe(nameof(PendingCommandRegistration.MessageId));
        Should.Throw<ArgumentException>(() => original with { CommandTypeName = invalidValue! })
            .ParamName.ShouldBe(nameof(PendingCommandRegistration.CommandTypeName));

        original.ShouldBe(new PendingCommandRegistration("correlation", "message", "Command"));
    }

    /// <summary>Rejects blank metadata assigned by an object initializer.</summary>
    [Fact]
    public void InitializersRejectBlankRequiredMetadata()
    {
        Should.Throw<ArgumentException>(() => new PendingCommandRegistration("correlation", "message", "Command")
        {
            CommandTypeName = " ",
        }).ParamName.ShouldBe(nameof(PendingCommandRegistration.CommandTypeName));
    }

    /// <summary>Retains optional metadata and value equality when a copy updates valid values.</summary>
    [Fact]
    public void CloningSupportsValidRequiredMetadata()
    {
        PendingCommandRegistration original = new("original-correlation", "original-message", "OriginalCommand", LaneKey: "lane");

        PendingCommandRegistration updated = original with
        {
            CorrelationId = "new-correlation",
            MessageId = "new-message",
            CommandTypeName = "NewCommand",
        };

        updated.ShouldBe(new PendingCommandRegistration("new-correlation", "new-message", "NewCommand", LaneKey: "lane"));
        original.ShouldBe(new PendingCommandRegistration("original-correlation", "original-message", "OriginalCommand", LaneKey: "lane"));
    }
}
