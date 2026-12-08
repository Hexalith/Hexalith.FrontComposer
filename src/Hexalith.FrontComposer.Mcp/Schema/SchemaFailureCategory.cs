namespace Hexalith.FrontComposer.Mcp.Schema;

/// <summary>
/// Closed set of schema-negotiation failure categories that map to structured MCP schema
/// failure envelopes.
/// </summary>
internal enum SchemaFailureCategory
{
    /// <summary>The client schema fingerprint is incompatible with the server schema.</summary>
    SchemaMismatch,

    /// <summary>No trusted server schema baseline is available for comparison.</summary>
    UnknownSchemaBaseline,

    /// <summary>The declared schema fingerprint algorithm is not supported.</summary>
    UnsupportedSchemaAlgorithm,

    /// <summary>The declared client schema version is not supported.</summary>
    UnsupportedSchema,

    /// <summary>Schema metadata failed an integrity verification check.</summary>
    SchemaIntegrityMismatch,
}
