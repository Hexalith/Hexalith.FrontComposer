namespace Hexalith.FrontComposer.Testing;

/// <summary>A caller-observed speech event; identifiers remain machine identities even when copy is shared.</summary>
/// <param name="RowId">Canonical AM-01 through AM-32 row.</param>
/// <param name="Copy">Observed localized message.</param>
/// <param name="Channel">Observed speech path.</param>
/// <param name="OperationId">Opaque operation, load, or palette session identity. For AM-32 use a surface-scoped connection epoch.</param>
/// <param name="StateIdentity">Opaque state/result identity used to detect duplicate events.</param>
public sealed record UxAnnouncement(string RowId, string Copy, UxAnnouncementChannel Channel, string OperationId, string StateIdentity);
