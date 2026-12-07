namespace Hexalith.FrontComposer.Mcp.Rendering;

/// <summary>
/// Represents an empty-state command suggestion pairing a human-readable title with its invocable MCP protocol identifier.
/// </summary>
/// <param name="Title">The human-readable command title, or empty when unavailable.</param>
/// <param name="ProtocolName">The invocable MCP command protocol identifier.</param>
public sealed record McpCommandSuggestion(string Title, string ProtocolName);
