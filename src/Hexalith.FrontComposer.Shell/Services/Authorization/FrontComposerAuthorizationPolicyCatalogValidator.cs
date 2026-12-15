using System.Collections.Frozen;

using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Registration;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Services.Authorization;

/// <summary>
/// Checks registered command policies against the configured catalog at host startup and enables
/// the same catalog validation for subsequent registrations in the built-in registry.
/// </summary>
public sealed class FrontComposerAuthorizationPolicyCatalogValidator(
    IFrontComposerRegistry registry,
    IOptions<FrontComposerAuthorizationOptions> options,
    ILogger<FrontComposerAuthorizationPolicyCatalogValidator> logger) : IHostedService {
    // Options.Create bypasses the Shell options pipeline, so detach its values at construction.
    private readonly (FrozenSet<string> Policies, bool Strict) _startupCatalog = options.Value.GetStartupCatalog();

    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        FrontComposerAuthorizationPolicyCatalogResult result;
        if (registry is FrontComposerRegistry builtInRegistry)
        {
            result = builtInRegistry.ValidateStartupPolicyCatalog(_startupCatalog, logger, cancellationToken);
        }
        else
        {
            DomainManifest[] manifests = [.. registry.GetManifests()];
            FrontComposerRegistry.ValidateCommandOwnership(manifests);
            result = Classify(manifests, _startupCatalog);
            if (!result.CatalogIsEmpty)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            result.ThrowIfRejected();
        }

        LogAdvisory(result, logger);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Classifies normalized policy names against the catalog without invoking the logger.</summary>
    internal static FrontComposerAuthorizationPolicyCatalogResult Classify(
        IEnumerable<DomainManifest> manifests,
        (FrozenSet<string> Policies, bool Strict) settings)
    {
        var (catalog, strict) = settings;
        bool catalogIsEmpty = catalog.Count == 0;
        HashSet<string> missing = new(StringComparer.Ordinal);
        foreach (DomainManifest manifest in manifests)
        {
            foreach (KeyValuePair<string, string> policy in manifest.CommandPolicies)
            {
                if (string.IsNullOrWhiteSpace(policy.Value))
                {
                    continue;
                }

                string trimmed = policy.Value.Trim();
                if (catalogIsEmpty || !catalog.Contains(trimmed))
                {
                    _ = missing.Add(trimmed);
                }
            }
        }

        // An empty catalog is advisory even in strict mode. Rejection names only missing policies.
        string? rejectedPolicies = strict && !catalogIsEmpty && missing.Count > 0
            ? string.Join(", ", missing.Order(StringComparer.Ordinal))
            : null;
        return new FrontComposerAuthorizationPolicyCatalogResult(catalogIsEmpty, missing.Count, rejectedPolicies);
    }

    /// <summary>Emits the established count-only advisory for an accepted catalog result.</summary>
    internal static void LogAdvisory(FrontComposerAuthorizationPolicyCatalogResult result, ILogger logger)
    {
        if (result.PolicyCount == 0)
        {
            return;
        }

        if (result.CatalogIsEmpty)
        {
            FrontComposerSecurityLog.AuthorizationPolicyCatalogEmpty(logger, result.PolicyCount);
        }
        else
        {
            FrontComposerSecurityLog.AuthorizationPolicyCatalogMissing(logger, result.PolicyCount);
        }
    }
}
