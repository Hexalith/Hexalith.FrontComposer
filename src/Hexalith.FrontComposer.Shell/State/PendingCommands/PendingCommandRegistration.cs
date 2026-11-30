namespace Hexalith.FrontComposer.Shell.State.PendingCommands;

/// <summary>
/// Registration metadata for an accepted command. This intentionally excludes raw command payloads,
/// form values, tenant IDs, user IDs, and validation messages.
/// </summary>
/// <remarks>
/// The correlation ID, message ID, and command type name must contain a non-whitespace value.
/// This requirement applies when creating or copying the record.
/// </remarks>
public sealed record PendingCommandRegistration
{
    /// <summary>Initializes registration metadata using the pre-Story-9.4 public shape.</summary>
    public PendingCommandRegistration(
        string CorrelationId,
        string MessageId,
        string CommandTypeName,
        string? ProjectionTypeName = null,
        string? LaneKey = null,
        string? EntityKey = null,
        string? ExpectedStatusSlot = null,
        string? PriorStatusSlot = null,
        DateTimeOffset? SubmittedAt = null)
    {
        this.CorrelationId = CorrelationId;
        this.MessageId = MessageId;
        this.CommandTypeName = CommandTypeName;
        this.ProjectionTypeName = ProjectionTypeName;
        this.LaneKey = LaneKey;
        this.EntityKey = EntityKey;
        this.ExpectedStatusSlot = ExpectedStatusSlot;
        this.PriorStatusSlot = PriorStatusSlot;
        this.SubmittedAt = SubmittedAt;
    }

    /// <summary>Gets the correlation identifier for the accepted command.</summary>
    public string CorrelationId
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(CorrelationId));
            field = value;
        }
    }

    /// <summary>Gets the message identifier for the accepted command.</summary>
    public string MessageId
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(MessageId));
            field = value;
        }
    }

    /// <summary>Gets the type name of the accepted command.</summary>
    public string CommandTypeName
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(CommandTypeName));
            field = value;
        }
    }

    public string? ProjectionTypeName { get; init; }

    public string? LaneKey { get; init; }

    public string? EntityKey { get; init; }

    public string? ExpectedStatusSlot { get; init; }

    public string? PriorStatusSlot { get; init; }

    public DateTimeOffset? SubmittedAt { get; init; }

    /// <summary>Gets the explicit pre-dispatch target snapshot associated with acceptance.</summary>
    public CommandTargetSnapshot? TargetSnapshot { get; init; }

    /// <summary>Gets the validated scope captured before the command was dispatched.</summary>
    public (string TenantId, string UserId)? OriginScope { get; init; }

    /// <summary>Gets whether registration requires a captured origin scope.</summary>
    public bool RequireOriginScope { get; init; }
}
