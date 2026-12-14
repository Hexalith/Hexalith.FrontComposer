using System.Collections.Frozen;

namespace Hexalith.FrontComposer.Shell.Options;

/// <summary>
/// Adopter-configurable settings for FrontComposer command authorization.
/// </summary>
public sealed class FrontComposerAuthorizationOptions {
    /// <summary>
    /// Gets or sets the catalog of host-registered authorization policy names. Used by
    /// <see cref="Hexalith.FrontComposer.Shell.Services.Authorization.FrontComposerAuthorizationPolicyCatalogValidator"/>
    /// at startup to surface generated command policies that the host has not registered.
    /// </summary>
    /// <remarks>
    /// Implemented as a settable <see cref="IList{T}"/> so the .NET <c>IConfiguration</c>
    /// binder can populate it from <c>appsettings.json</c>. The validator and registry
    /// compare ordinally; adopters must spell entries exactly as declared in
    /// <c>[RequiresPolicy]</c> attribute usage. Trailing/leading whitespace is trimmed by
    /// the validator before comparison.
    /// <para>
    /// Policy names appear in startup warnings and (under <see cref="StrictPolicyCatalogValidation"/>)
    /// in <see cref="System.InvalidOperationException"/> messages emitted by the validator. They must
    /// not embed personally-identifiable information. Use stable PascalCase identifiers
    /// (e.g., <c>"OrderApprover"</c>, <c>"InvoiceReader"</c>); never embed customer / tenant / user
    /// IDs in policy names.
    /// </para>
    /// <para>
    /// The Shell snapshots the catalog and strictness when the options are materialized,
    /// after post-configuration. Later mutations cannot change startup validation.
    /// To change the catalog at runtime, restart the host.
    /// </para>
    /// </remarks>
    public IList<string> KnownPolicies { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether missing policy catalog entries should fail host startup.
    /// When false (default), missing entries log a warning. When true, the catalog validator throws
    /// during <c>StartAsync</c> and aborts host startup.
    /// </summary>
    public bool StrictPolicyCatalogValidation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to log successful named-policy evaluations at
    /// Information level. The default is <see langword="false"/>.
    /// </summary>
    public bool LogAllowedDecisions { get; set; }

    private (FrozenSet<string> Policies, bool Strict)? _startupCatalog;

    /// <summary>Captures the configured catalog before the options instance is published.</summary>
    internal void CaptureStartupCatalog() => _startupCatalog ??= GetStartupCatalog();

    /// <summary>Gets the snapshot, deriving it on demand for options supplied outside the Shell options pipeline.</summary>
    internal (FrozenSet<string> Policies, bool Strict) GetStartupCatalog() =>
        _startupCatalog ?? ((KnownPolicies ?? [])
            .Where(static policy => !string.IsNullOrWhiteSpace(policy))
            .Select(static policy => policy.Trim())
            .ToFrozenSet(StringComparer.Ordinal), StrictPolicyCatalogValidation);
}
