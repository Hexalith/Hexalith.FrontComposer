using System.Reflection;

using Hexalith.FrontComposer.Mcp.Schema;

using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Logging;

public sealed class FrontComposerMcpLogTests
{
    private static readonly LogLevel[] EmittableLevels =
    [
        LogLevel.Trace,
        LogLevel.Debug,
        LogLevel.Information,
        LogLevel.Warning,
        LogLevel.Error,
        LogLevel.Critical,
    ];

    private static readonly (string Name, LogLevel Level, int EventId, Action<ILogger> Invoke)[] Wrappers =
    [
        ("ToolsListFailedClosed", LogLevel.Warning, 8310,
            static logger => FrontComposerMcpLog.ToolsListFailedClosed(logger, FrontComposerMcpFailureCategory.SchemaMismatch, "Exception")),
        ("LifecyclePrecheckFailedClosed", LogLevel.Warning, 8311,
            static logger => FrontComposerMcpLog.LifecyclePrecheckFailedClosed(logger, FrontComposerMcpFailureCategory.SchemaMismatch, "Exception")),
        ("ProjectionReaderFailedClosed", LogLevel.Warning, 8312,
            static logger => FrontComposerMcpLog.ProjectionReaderFailedClosed(logger, FrontComposerMcpFailureCategory.SchemaMismatch, "Exception")),
        ("TenantToolGateFailedClosed", LogLevel.Warning, 8313,
            static logger => FrontComposerMcpLog.TenantToolGateFailedClosed(logger, "orders", "Exception")),
        ("PolicyGateFailedClosed", LogLevel.Warning, 8314,
            static logger => FrontComposerMcpLog.PolicyGateFailedClosed(logger, "orders", "Exception")),
        ("CommandInvocationSchemaFailed", LogLevel.Information, 8315,
            static logger => FrontComposerMcpLog.CommandInvocationSchemaFailed(logger, FrontComposerMcpFailureCategory.SchemaMismatch)),
        ("CommandInvocationKnownFailure", LogLevel.Warning, 8316,
            static logger => FrontComposerMcpLog.CommandInvocationKnownFailure(logger, FrontComposerMcpFailureCategory.AuthFailed)),
        ("CommandInvocationUnexpectedFailure", LogLevel.Warning, 8317,
            static logger => FrontComposerMcpLog.CommandInvocationUnexpectedFailure(logger, typeof(InvalidOperationException).FullName!)),
        ("SchemaNegotiationDecision", LogLevel.Information, 8318,
            static logger => FrontComposerMcpLog.SchemaNegotiationDecision(
                logger,
                "schema-compatible-warning",
                "schema.compatible-warning",
                "HFC-SCHEMA-COMPATIBLE-WARNING",
                McpSchemaNegotiationResultKind.CompatibleWarning)),
    ];

    /// <summary>
    /// Verifies that disabled generated logging wrappers return without emitting.
    /// </summary>
    [Fact]
    public void DisabledLogger_AllWrappersReturnWithoutEmitting()
    {
        ILogger logger = Substitute.For<ILogger>();
        FrontComposerMcpFailureCategory invalidCategory = (FrontComposerMcpFailureCategory)int.MaxValue;
        string oversizedContext = new('x', 4097);

        Should.NotThrow(() =>
        {
            FrontComposerMcpLog.ToolsListFailedClosed(logger, invalidCategory, "Exception");
            FrontComposerMcpLog.LifecyclePrecheckFailedClosed(logger, invalidCategory, "Exception");
            FrontComposerMcpLog.ProjectionReaderFailedClosed(logger, invalidCategory, "Exception");
            FrontComposerMcpLog.TenantToolGateFailedClosed(logger, oversizedContext, "Exception");
            FrontComposerMcpLog.PolicyGateFailedClosed(logger, oversizedContext, "Exception");
            FrontComposerMcpLog.CommandInvocationSchemaFailed(logger, invalidCategory);
            FrontComposerMcpLog.CommandInvocationKnownFailure(logger, invalidCategory);
            FrontComposerMcpLog.CommandInvocationUnexpectedFailure(logger, string.Empty);
            FrontComposerMcpLog.SchemaNegotiationDecision(
                logger,
                oversizedContext,
                oversizedContext,
                oversizedContext,
                (McpSchemaNegotiationResultKind)int.MaxValue);
        });
        logger.ReceivedCalls().ShouldAllBe(static call =>
            !string.Equals(call.GetMethodInfo().Name, nameof(ILogger.Log), StringComparison.Ordinal));
    }

    [Fact]
    public void CommandInvocationEvents_SecurityInputs_EmitPinnedSanitizedContracts()
    {
        const string ExceptionSentinel = "jwt.payload.secret";
        CapturingLogger<FrontComposerMcpLogTests> logger = new();

        FrontComposerMcpLog.CommandInvocationSchemaFailed(logger, FrontComposerMcpFailureCategory.SchemaMismatch);
        FrontComposerMcpLog.CommandInvocationKnownFailure(logger, FrontComposerMcpFailureCategory.AuthFailed);
        FrontComposerMcpLog.CommandInvocationUnexpectedFailure(logger, typeof(InvalidOperationException).FullName!);
        FrontComposerMcpLog.SchemaNegotiationDecision(
            logger,
            "schema-compatible-warning",
            "schema.compatible-warning",
            "HFC-SCHEMA-COMPATIBLE-WARNING",
            McpSchemaNegotiationResultKind.CompatibleWarning);

        logger.Entries.Select(static entry => entry.EventId.Id).ShouldBe([8315, 8316, 8317, 8318]);
        logger.Entries.Select(static entry => entry.EventId.Name).ShouldBe([
            "McpCommandSchemaFailed",
            "McpCommandKnownFailure",
            "McpCommandDownstreamFailed",
            "McpSchemaDecision",
        ]);
        logger.Entries.Select(static entry => entry.Level).ShouldBe([
            LogLevel.Information,
            LogLevel.Warning,
            LogLevel.Warning,
            LogLevel.Information,
        ]);
        logger.Entries.ShouldAllBe(static entry => entry.Exception == null);
        logger.Entries.ShouldAllBe(entry => !entry.Message.Contains(ExceptionSentinel, StringComparison.Ordinal));
        logger.Entries[2].State["ExceptionType"].ShouldBe(typeof(InvalidOperationException).FullName);
    }

    [Theory]
    [InlineData(McpSchemaNegotiationResultKind.Exact, "schema-exact", "schema.exact", "HFC-SCHEMA-EXACT")]
    [InlineData(McpSchemaNegotiationResultKind.CompatibleWarning, "schema-compatible-warning", "schema.compatible-warning", "HFC-SCHEMA-COMPATIBLE-WARNING")]
    [InlineData(McpSchemaNegotiationResultKind.CompatibleAdditive, "schema-compatible-additive", "schema.compatible-additive", "HFC-SCHEMA-COMPATIBLE-ADDITIVE")]
    [InlineData(McpSchemaNegotiationResultKind.Incompatible, "schema-mismatch", "schema.incompatible", "HFC-SCHEMA-MISMATCH")]
    [InlineData(McpSchemaNegotiationResultKind.UnknownClientVersion, "unknown-version", "schema.client-version.unknown", "HFC-SCHEMA-UNKNOWN-CLIENT")]
    [InlineData(McpSchemaNegotiationResultKind.UnknownServerBaseline, "schema-unavailable", "schema.baseline.unknown", "HFC-SCHEMA-UNKNOWN-BASELINE")]
    [InlineData(McpSchemaNegotiationResultKind.HiddenOrUnknown, "unknown_resource", "schema.hidden-or-unknown", "HFC-MCP-UNKNOWN-RESOURCE")]
    [InlineData(McpSchemaNegotiationResultKind.StaleDescriptor, "projection_unavailable", "schema.stale-descriptor", "HFC-MCP-STALE-DESCRIPTOR")]
    [InlineData(McpSchemaNegotiationResultKind.UnsupportedAlgorithm, "unsupported-schema-fingerprint", "schema.algorithm.unsupported", "HFC-SCHEMA-UNSUPPORTED-ALGORITHM")]
    [InlineData(McpSchemaNegotiationResultKind.SchemaIntegrityMismatch, "schema-unavailable", "schema.integrity-mismatch", "HFC-SCHEMA-INTEGRITY-MISMATCH")]
    public void SchemaDecisionKnownTagsPreserveStructuredAndRenderedContract(
        McpSchemaNegotiationResultKind kind,
        string category,
        string messageKey,
        string docsCode)
    {
        CapturingLogger<FrontComposerMcpLogTests> logger = new();

        FrontComposerMcpLog.SchemaNegotiationDecision(logger, category, messageKey, docsCode, kind);

        AssertSchemaDecision(logger, category, messageKey, docsCode, kind.ToString());
    }

    [Fact]
    public void SchemaDecisionTokenShapedInputNeverReachesStructuredOrRenderedLogs()
    {
        CapturingLogger<FrontComposerMcpLogTests> logger = new();

        FrontComposerMcpLog.SchemaNegotiationDecision(
            logger,
            "SyntheticToken123",
            "schema.compatible-warning.SyntheticToken123",
            "HFC-SCHEMA-COMPATIBLE-WARNING-SyntheticToken123",
            McpSchemaNegotiationResultKind.CompatibleWarning);

        AssertSchemaDecision(logger, "unknown", "unknown", "unknown", "CompatibleWarning");
    }

    [Theory]
    [InlineData("schema-compatible-warning", "schema.compatible-additive", "hfc-schema-compatible-warning", true, false, false)]
    [InlineData("schema-compatible-additive", "schema.compatible-warning", "HFC-SCHEMA-COMPATIBLE-WARNING", false, true, true)]
    [InlineData("schema-mismatch", "schema.compatible-warning", "HFC-SCHEMA-MISMATCH", false, true, false)]
    [InlineData("Schema-Compatible-Warning", "schema.compatible-warning", "HFC-SCHEMA-COMPATIBLE-WARNING", false, true, true)]
    [InlineData("schema-compatible-warning", "Schema.Compatible-Warning", "HFC-SCHEMA-COMPATIBLE-WARNING", true, false, true)]
    public void SchemaDecisionMismatchedTagsRetainsOnlyExactKnownFields(
        string category, string messageKey, string docsCode, bool keepCategory, bool keepMessageKey, bool keepDocsCode)
    {
        CapturingLogger<FrontComposerMcpLogTests> logger = new();

        FrontComposerMcpLog.SchemaNegotiationDecision(
            logger, category, messageKey, docsCode, McpSchemaNegotiationResultKind.CompatibleWarning);

        AssertSchemaDecision(
            logger,
            keepCategory ? category : "unknown",
            keepMessageKey ? messageKey : "unknown",
            keepDocsCode ? docsCode : "unknown",
            "CompatibleWarning");
    }

    /// <summary>
    /// Verifies that <see cref="McpSchemaNegotiationResultKind.CompatibleAdditive"/> redacts
    /// the distinct <c>schema-compatible-warning</c> category rather than accepting it.
    /// </summary>
    [Fact]
    public void SchemaDecisionCompatibleAdditiveRejectsWarningCategory()
    {
        CapturingLogger<FrontComposerMcpLogTests> logger = new();

        FrontComposerMcpLog.SchemaNegotiationDecision(
            logger,
            "schema-compatible-warning",
            "schema.compatible-additive",
            "HFC-SCHEMA-COMPATIBLE-ADDITIVE",
            McpSchemaNegotiationResultKind.CompatibleAdditive);

        AssertSchemaDecision(
            logger,
            "unknown",
            "schema.compatible-additive",
            "HFC-SCHEMA-COMPATIBLE-ADDITIVE",
            "CompatibleAdditive");
    }

    [Theory]
    [InlineData(McpSchemaNegotiationResultKind.Unavailable, "Unavailable")]
    [InlineData((McpSchemaNegotiationResultKind)int.MaxValue, "Unknown")]
    public void SchemaDecisionKindWithoutFrameworkTagsRedactsAllTags(
        McpSchemaNegotiationResultKind kind,
        string decisionKind)
    {
        CapturingLogger<FrontComposerMcpLogTests> logger = new();

        FrontComposerMcpLog.SchemaNegotiationDecision(
            logger, "schema-exact", "schema.exact", "HFC-SCHEMA-EXACT", kind);

        AssertSchemaDecision(logger, "unknown", "unknown", "unknown", decisionKind);
    }

    private static void AssertSchemaDecision(
        CapturingLogger<FrontComposerMcpLogTests> logger,
        string category,
        string messageKey,
        string docsCode,
        string decisionKind)
    {
        CapturedLogEntry entry = logger.Entries.ShouldHaveSingleItem();
        entry.EventId.Id.ShouldBe(8318);
        entry.EventId.Name.ShouldBe("McpSchemaDecision");
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Exception.ShouldBeNull();
        entry.State.Count.ShouldBe(5);
        entry.State["Category"].ShouldBe(category);
        entry.State["MessageKey"].ShouldBe(messageKey);
        entry.State["DocsCode"].ShouldBe(docsCode);
        entry.State["DecisionKind"].ShouldBe(decisionKind);
        entry.State["{OriginalFormat}"].ShouldBe(
            "MCP schema negotiation decision {Category} {MessageKey} {DocsCode} {DecisionKind}.");
        entry.Message.ShouldBe($"MCP schema negotiation decision {category} {messageKey} {docsCode} {decisionKind}.");
    }

    /// <summary>
    /// Gets each public wrapper paired with the level and event its generated call declares.
    /// </summary>
    public static TheoryData<string, LogLevel, int> WrapperContracts {
        get {
            TheoryData<string, LogLevel, int> data = [];
            foreach ((string Name, LogLevel Level, int EventId, Action<ILogger> _) wrapper in Wrappers) {
                data.Add(wrapper.Name, wrapper.Level, wrapper.EventId);
            }

            return data;
        }
    }

    /// <summary>
    /// Verifies that each wrapper emits its pinned event when its own declared level is enabled and
    /// stays silent when only another level is enabled. A guard checking the wrong level fails here.
    /// </summary>
    /// <param name="name">The wrapper name under test.</param>
    /// <param name="level">The level the wrapper's generated call declares.</param>
    /// <param name="eventId">The event identifier the wrapper emits.</param>
    [Theory]
    [MemberData(nameof(WrapperContracts))]
    public void Wrapper_EmitsOnlyWhenItsDeclaredLevelIsEnabled(string name, LogLevel level, int eventId)
    {
        Action<ILogger> invoke = Wrappers.Single(entry => string.Equals(entry.Name, name, StringComparison.Ordinal)).Invoke;

        SingleLevelLogger declaredLevel = new(level);
        invoke(declaredLevel);
        declaredLevel.Entries.Select(static entry => entry.EventId.Id).ShouldBe(
            [eventId],
            $"{name} must emit event {eventId} when {level} is enabled");
        declaredLevel.Entries[0].Level.ShouldBe(level);

        foreach (LogLevel other in EmittableLevels.Where(candidate => candidate != level))
        {
            SingleLevelLogger otherLevel = new(other);
            invoke(otherLevel);
            otherLevel.Entries.ShouldBeEmpty($"{name} must stay silent when only {other} is enabled");
        }
    }

    /// <summary>
    /// Verifies that every public wrapper is covered by the level contract table.
    /// </summary>
    [Fact]
    public void WrapperContracts_CoverEveryPublicWrapper()
    {
        string[] declared = [.. typeof(FrontComposerMcpLog)
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(static method => method.Name)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

        declared.ShouldBe(
            [.. Wrappers.Select(static wrapper => wrapper.Name).Order(StringComparer.Ordinal)],
            "every public wrapper must declare its level contract");
    }
}
