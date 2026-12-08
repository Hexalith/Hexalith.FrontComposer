using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Hexalith.FrontComposer.Mcp.Skills;

public sealed class FrontComposerSkillMcpResource : McpServerResource, IMcpServerPrimitive
{
    private readonly SkillResourceDescriptor _fallbackDescriptor;
    private readonly string _resourceUri;
    private readonly FrontComposerSkillResourceProvider _provider;
    private MaterializedProjection _projection;

    public FrontComposerSkillMcpResource(
        SkillResourceDescriptor descriptor,
        FrontComposerSkillResourceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(provider);

        _fallbackDescriptor = descriptor;
        _resourceUri = descriptor.ResourceUri;
        _provider = provider;
        SkillResourceDescriptor initial = provider.TryGetDescriptor(_resourceUri, out SkillResourceDescriptor? live)
            ? live
            : descriptor;
        _projection = Materialize(initial);
    }

    public SkillResourceDescriptor Descriptor => ResolveProjection().Descriptor;

    public override Resource ProtocolResource => ResolveProjection().ProtocolResource;

    string IMcpServerPrimitive.Id => _resourceUri;

    public override ResourceTemplate ProtocolResourceTemplate => ResolveProjection().ProtocolResourceTemplate;

    public override IReadOnlyList<object> Metadata => ResolveProjection().Metadata;

    // P-37: URIs are canonical lowercase Ordinal — match exactly.
    public override bool IsMatch(string uri)
        => string.Equals(uri, _resourceUri, StringComparison.Ordinal);

    public override ValueTask<ReadResourceResult> ReadAsync(
        RequestContext<ReadResourceRequestParams> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string? uri = request.Params?.Uri;
        SkillResourceReadResult result = string.IsNullOrWhiteSpace(uri)
            ? SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.MalformedRequest)
            : _provider.Read(uri, cancellationToken);

        // P-12: echo the requested URI when present so the response Uri matches the request,
        // not the descriptor (which would lie about the routed URI for a malformed/missing
        // request). Fall back to the descriptor's URI only when the caller supplied none.
        string responseUri = string.IsNullOrWhiteSpace(uri) ? _resourceUri : uri;

        return ValueTask.FromResult(new ReadResourceResult
        {
            Contents =
            [
                new TextResourceContents
                {
                    Uri = responseUri,
                    MimeType = result.ContentType,
                    Text = result.Markdown,
                },
            ],
        });
    }

    private MaterializedProjection ResolveProjection()
    {
        SkillResourceDescriptor current = _provider.TryGetDescriptor(_resourceUri, out SkillResourceDescriptor? live)
            ? live
            : _fallbackDescriptor;

        MaterializedProjection cached = Volatile.Read(ref _projection);
        if (ReferenceEquals(current, cached.Descriptor) || current.Equals(cached.Descriptor))
        {
            return cached;
        }

        MaterializedProjection updated = Materialize(current);
        MaterializedProjection previous = Interlocked.CompareExchange(ref _projection, updated, cached);
        if (ReferenceEquals(previous, cached))
        {
            return updated;
        }

        return ReferenceEquals(current, previous.Descriptor) || current.Equals(previous.Descriptor)
            ? previous
            : updated;
    }

    private static MaterializedProjection Materialize(SkillResourceDescriptor descriptor)
    {
        Resource resource = new()
        {
            Uri = descriptor.ResourceUri,
            Name = descriptor.Id,
            Title = descriptor.Title,
            Description = descriptor.Description,
            MimeType = descriptor.ContentType,
        };

        ResourceTemplate template = new()
        {
            UriTemplate = descriptor.ResourceUri,
            Name = descriptor.Id,
            Title = descriptor.Title,
            Description = descriptor.Description,
            MimeType = descriptor.ContentType,
        };

        IReadOnlyList<object> metadata = [descriptor];
        return new MaterializedProjection(descriptor, resource, template, metadata);
    }

    private sealed record MaterializedProjection(
        SkillResourceDescriptor Descriptor,
        Resource ProtocolResource,
        ResourceTemplate ProtocolResourceTemplate,
        IReadOnlyList<object> Metadata);
}
