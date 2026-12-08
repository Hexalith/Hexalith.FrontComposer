using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace Hexalith.FrontComposer.Mcp.Skills;

public sealed class FrontComposerSkillResourceProvider
{
    private readonly SkillResourceReadOptions _readOptions;
    private CompiledCorpus _corpus;

    public FrontComposerSkillResourceProvider(SkillCorpusSnapshot snapshot)
        : this(snapshot, SkillResourceReadOptions.Default)
    {
    }

    public FrontComposerSkillResourceProvider(SkillCorpusSnapshot snapshot, SkillResourceReadOptions readOptions)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(readOptions);

        _readOptions = readOptions;
        _corpus = Compile(snapshot);
    }

    public IReadOnlyList<SkillResourceDescriptor> ListResources()
    {
        CompiledCorpus corpus = Volatile.Read(ref _corpus);
        List<SkillResourceDescriptor> descriptors = [.. corpus.Descriptors];
        return descriptors;
    }

    public SkillCorpusAggregateManifest AggregateManifest => Volatile.Read(ref _corpus).AggregateManifest;

    public SkillResourceReadResult Read(string uri, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uri);

        if (cancellationToken.IsCancellationRequested)
        {
            return SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.Canceled);
        }

        CompiledCorpus corpus = Volatile.Read(ref _corpus);

        // P-43: aggregate manifest is served as a deterministic synthetic resource. Its size is
        // bounded by the per-resource cap so consumers cannot trigger an oversized payload via
        // the manifest URI either.
        if (string.Equals(uri, SkillCorpusAggregateManifestBuilder.ManifestResourceUri, StringComparison.Ordinal))
        {
            return corpus.AggregateMarkdown.Length > _readOptions.MaxCharacters
                ? SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.SkillResourceTooLarge)
                : SkillResourceReadResult.Success(corpus.AggregateMarkdown);
        }

        if (!corpus.ByUri.TryGetValue(uri, out SkillCorpusResource? resource))
        {
            return SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.UnknownResource);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.Canceled);
        }

        return resource.Markdown.Length > _readOptions.MaxCharacters
            ? SkillResourceReadResult.Failure(FrontComposerMcpFailureCategory.SkillResourceTooLarge)
            : SkillResourceReadResult.Success(resource.Markdown);
    }

    public IReadOnlyList<FrontComposerSkillMcpResource> CreateMcpResources()
    {
        CompiledCorpus corpus = Volatile.Read(ref _corpus);
        List<FrontComposerSkillMcpResource> result = [.. corpus.Descriptors.Select(descriptor => new FrontComposerSkillMcpResource(descriptor, this))];
        return result;
    }

    /// <summary>
    /// P-24: callers must verify that skill resource URIs do not collide with manifest projection
    /// resource URIs at registration time. This method exposes the raw URI set for that check.
    /// </summary>
    public IReadOnlyCollection<string> ResourceUris
    {
        get
        {
            CompiledCorpus corpus = Volatile.Read(ref _corpus);
            HashSet<string> set = new(StringComparer.Ordinal);
            foreach (SkillCorpusResource r in corpus.Resources)
            {
                _ = set.Add(r.ResourceUri);
            }

            _ = set.Add(SkillCorpusAggregateManifestBuilder.ManifestResourceUri);
            return set;
        }
    }

    /// <summary>
    /// Resolves the live descriptor for <paramref name="uri"/> from the active corpus snapshot.
    /// </summary>
    /// <param name="uri">The canonical skill resource URI.</param>
    /// <param name="descriptor">When this method returns <see langword="true"/>, contains the live descriptor.</param>
    /// <returns><see langword="true"/> when <paramref name="uri"/> exists in the active corpus; otherwise <see langword="false"/>.</returns>
    internal bool TryGetDescriptor(string uri, [NotNullWhen(true)] out SkillResourceDescriptor? descriptor)
    {
        ArgumentNullException.ThrowIfNull(uri);

        return Volatile.Read(ref _corpus).DescriptorsByUri.TryGetValue(uri, out descriptor);
    }

    /// <summary>
    /// Atomically replaces the active skill corpus snapshot after validating it.
    /// </summary>
    /// <param name="snapshot">The replacement skill corpus snapshot.</param>
    internal void Reload(SkillCorpusSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        CompiledCorpus compiled = Compile(snapshot);
        Volatile.Write(ref _corpus, compiled);
    }

    private static CompiledCorpus Compile(SkillCorpusSnapshot snapshot)
    {
        // P-45: fail fast with a structured exception that carries the diagnostics list, so an
        // operator can triage which file failed without rebuilding under a debugger.
        var validation = new SkillCorpusValidationResult(snapshot.Diagnostics);
        if (!validation.IsValid)
        {
            throw new InvalidSkillCorpusException(snapshot.Diagnostics);
        }

        SkillCorpusResource[] resources = [.. snapshot.Resources.Select(resource => resource with
        {
            PublicApiReferences = [.. resource.PublicApiReferences],
            SamplePaths = [.. resource.SamplePaths],
        })];

        // P-37: URIs are canonicalized to lowercase at parse time, so all lookups use Ordinal.
        FrozenDictionary<string, SkillCorpusResource> byUri = resources.ToFrozenDictionary(r => r.ResourceUri, StringComparer.Ordinal);

        List<SkillResourceDescriptor> descriptors = new(resources.Length + 1);
        Dictionary<string, SkillResourceDescriptor> descriptorsByUri = new(resources.Length + 1, StringComparer.Ordinal);
        foreach (SkillCorpusResource resource in resources)
        {
            SkillResourceDescriptor descriptor = ToDescriptor(resource);
            descriptors.Add(descriptor);
            descriptorsByUri[descriptor.ResourceUri] = descriptor;
        }

        descriptors.Add(AggregateDescriptor);
        descriptorsByUri[AggregateDescriptor.ResourceUri] = AggregateDescriptor;

        SkillCorpusAggregateManifest aggregateManifest = SkillCorpusAggregateManifestBuilder.Build(snapshot with { Resources = resources });
        string aggregateMarkdown = SkillCorpusAggregateManifestBuilder.Render(aggregateManifest);

        return new CompiledCorpus(
            resources,
            byUri,
            descriptors,
            descriptorsByUri.ToFrozenDictionary(StringComparer.Ordinal),
            aggregateManifest,
            aggregateMarkdown);
    }

    private static SkillResourceDescriptor ToDescriptor(SkillCorpusResource resource)
        => new(
            resource.Id,
            resource.Title,
            "FrontComposer framework skill reference.",
            resource.ResourceUri,
            resource.ContentType,
            resource.Order,
            resource.Fingerprint);

    private static readonly SkillResourceDescriptor AggregateDescriptor = new(
        SkillCorpusAggregateManifestBuilder.ManifestResourceId,
        "FrontComposer skill corpus manifest",
        "Aggregate index of all FrontComposer skill resources with manifestSchemaVersion.",
        SkillCorpusAggregateManifestBuilder.ManifestResourceUri,
        "text/markdown",
        int.MaxValue,
        null);

    private sealed record CompiledCorpus(
        IReadOnlyList<SkillCorpusResource> Resources,
        FrozenDictionary<string, SkillCorpusResource> ByUri,
        IReadOnlyList<SkillResourceDescriptor> Descriptors,
        FrozenDictionary<string, SkillResourceDescriptor> DescriptorsByUri,
        SkillCorpusAggregateManifest AggregateManifest,
        string AggregateMarkdown);
}
