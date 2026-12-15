using System.Collections.Frozen;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Registration;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Options;
using Hexalith.FrontComposer.Shell.Routing;
using Hexalith.FrontComposer.Shell.Services;
using Hexalith.FrontComposer.Shell.Services.Authorization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Registration;
/// <summary>
/// Default implementation of <see cref="IFrontComposerRegistry"/>.
/// Stores registered domain manifests and navigation groups for runtime composition.
/// Domain registrations from <see cref="DomainRegistrationAction"/> are applied on construction.
/// </summary>
internal sealed class FrontComposerRegistry : IFrontComposerRegistry, IFrontComposerNavEntryRegistry, IFrontComposerFullPageRouteRegistry, IFrontComposerCommandWriteAccessRegistry, IFrontComposerCommandPolicyRegistry {
    private readonly FrontComposerRouteOptions _routeOptions;
    private readonly object _sync = new();
    private readonly List<DomainManifest> _manifests = [];
    private readonly List<(string Name, string BoundedContext)> _navGroups = [];
    private readonly List<FrontComposerNavEntry> _navEntries = [];
    private readonly ILogger<FrontComposerRegistry> _logger;
    private bool _collectingStartupManifests = true;
    private string? _startupRegistrationError;
    private readonly string? _startupCommandOwnershipError;
    private ((FrozenSet<string> Policies, bool Strict) Settings, ILogger Logger)? _policyCatalog;

    public FrontComposerRegistry(
        IEnumerable<DomainRegistrationAction> registrationActions,
        IEnumerable<DomainRegistrationWarning> warnings,
        ILogger<FrontComposerRegistry> logger,
        IOptions<FrontComposerRouteOptions>? routeOptions = null) {
        _routeOptions = routeOptions?.Value ?? new();
        _logger = logger;
        foreach (DomainRegistrationWarning warning in warnings) {
            FrontComposerWarningLog.RegistryRegistrationSkipped(
                logger,
                warning.RegistrationType,
                warning.HasManifest,
                warning.HasRegisterMethod);
        }

        foreach (DomainRegistrationAction action in registrationActions) {
            action.Apply(this);
        }

        lock (_sync) {
            _startupCommandOwnershipError = GetCommandOwnershipError(_manifests);
            _collectingStartupManifests = false;
        }
    }

    /// <summary>Validates existing registrations and activates the frozen catalog for later registrations.</summary>
    internal FrontComposerAuthorizationPolicyCatalogResult ValidateStartupPolicyCatalog(
        (FrozenSet<string> Policies, bool Strict) settings,
        ILogger<FrontComposerAuthorizationPolicyCatalogValidator> logger,
        CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if ((_startupRegistrationError ?? _startupCommandOwnershipError) is { } message)
            {
                throw new InvalidOperationException(message);
            }

            settings = _policyCatalog?.Settings ?? settings;
            FrontComposerAuthorizationPolicyCatalogResult result =
                FrontComposerAuthorizationPolicyCatalogValidator.Classify(_manifests, settings);
            if (!result.CatalogIsEmpty)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            result.ThrowIfRejected();
            _policyCatalog ??= (settings, logger);
            return result;
        }
    }

    /// <summary>Validates that each command has one owning bounded context.</summary>
    internal static void ValidateCommandOwnership(IEnumerable<DomainManifest> manifests) {
        if (GetCommandOwnershipError(manifests) is { } message) {
            throw new InvalidOperationException(message);
        }
    }

    private static string? GetCommandOwnershipError(IEnumerable<DomainManifest> manifests) {
        string[] conflicts = [.. manifests
            .SelectMany(static manifest => manifest.Commands
                .Where(static command => !string.IsNullOrWhiteSpace(command))
                .Select(command => (Command: command, manifest.BoundedContext)))
            .GroupBy(static entry => entry.Command, StringComparer.Ordinal)
            .Select(static group => (Command: group.Key, Contexts: group
                .Select(static entry => entry.BoundedContext)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray()))
            .Where(static entry => entry.Contexts.Length > 1)
            .OrderBy(static entry => entry.Command, StringComparer.Ordinal)
            .Select(static entry => $"{entry.Command} [{string.Join(", ", entry.Contexts)}]")];

        return conflicts.Length == 0
            ? null
            : $"{FcDiagnosticIds.HFC1601_ManifestInvalid}: Command type names must belong to a single bounded context. Conflicting entries are {string.Join(", ", conflicts)}.";
    }

    private void EnsureCommandOwnership() {
        if (_startupCommandOwnershipError is { } message) {
            throw new InvalidOperationException(message);
        }
    }

    /// <inheritdoc />
    public void AddNavGroup(string name, string boundedContext) {
        lock (_sync) {
            _navGroups.Add((name, boundedContext));
        }
    }

    /// <inheritdoc />
    public void AddNavEntry(FrontComposerNavEntry entry) {
        ArgumentNullException.ThrowIfNull(entry);
        lock (_sync) {
            if (!ModuleRouteCatalog.IsValidSegment(entry.BoundedContext)) {
                RejectRegistration("a navigation entry requires a route-safe bounded context.");
                return;
            }

            _navEntries.Add(entry);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<FrontComposerNavEntry> GetNavEntries() {
        lock (_sync) {
            return [.. _navEntries.OrderBy(static e => e.Order).ThenBy(static e => e.Title, StringComparer.Ordinal)];
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<DomainManifest> GetManifests() => SnapshotManifests();

    /// <summary>
    /// Story 4-6 / Pass-3 review DN1-c — default heuristic: a command is treated as writable
    /// (eligible for empty-state CTA) unless its simple type name ends with "Query" /
    /// "Queries" / "Reader" (read-only suffix conventions). Adopters who need finer control
    /// override this by registering a custom <see cref="IFrontComposerRegistry"/> implementation
    /// that also implements <see cref="IFrontComposerCommandWriteAccessRegistry"/>.
    /// </summary>
    public bool IsCommandWritable(string commandTypeName) {
        if (string.IsNullOrWhiteSpace(commandTypeName)) {
            return false;
        }

        int lastDot = commandTypeName.LastIndexOf('.');
        string simple = lastDot >= 0 ? commandTypeName[(lastDot + 1)..] : commandTypeName;
        return !simple.EndsWith("Query", StringComparison.Ordinal)
            && !simple.EndsWith("Queries", StringComparison.Ordinal)
            && !simple.EndsWith("Reader", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public bool HasFullPageRoute(string commandTypeName) {
        if (string.IsNullOrWhiteSpace(commandTypeName)) {
            return false;
        }

        EnsureCommandOwnership();
        foreach (DomainManifest manifest in SnapshotManifestReferences()) {
            if (!manifest.Commands.Contains(commandTypeName, StringComparer.Ordinal)) {
                continue;
            }

            if (manifest.FullPageCommands is null
                || manifest.FullPageCommands.Contains(commandTypeName, StringComparer.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public bool TryGetCommandPolicy(string commandTypeName, out string policyName, out string? boundedContext) {
        policyName = string.Empty;
        boundedContext = null;
        if (string.IsNullOrWhiteSpace(commandTypeName)) {
            return false;
        }

        EnsureCommandOwnership();
        string trimmedKey = commandTypeName.Trim();

        // Snapshot the manifest list to a local array so a concurrent RegisterDomain call cannot
        // throw InvalidOperationException("Collection was modified") mid-enumeration. The
        // dispatch gate, palette filter, and CTA resolver all call this on the hot path, and
        // RegisterDomain runs during host startup hosted-service execution.
        DomainManifest[] snapshot = SnapshotManifestReferences();

        foreach (DomainManifest manifest in snapshot) {
            if (!manifest.CommandPolicies.TryGetValue(trimmedKey, out string? candidate)
                || string.IsNullOrWhiteSpace(candidate)) {
                continue;
            }

            string trimmedCandidate = candidate.Trim();
            if (policyName.Length > 0
                && !string.Equals(policyName, trimmedCandidate, StringComparison.Ordinal)) {
                FrontComposerWarningLog.RegistryPolicyConflict(
                    _logger,
                    trimmedKey,
                    policyName,
                    trimmedCandidate);
            }

            policyName = trimmedCandidate;
            boundedContext = manifest.BoundedContext;
        }

        return policyName.Length > 0;
    }

    /// <inheritdoc />
    public void RegisterDomain(DomainManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        DomainManifest incoming = Clone(manifest);
        List<Action>? diagnostics = null;
        lock (_sync)
        {
            if (GetManifestValidationError(incoming) is { } incomingError)
            {
                RejectRegistration(incomingError);
                return;
            }

            // Startup collects all contexts so diagnostics can report every owner in one pass.
            if (!_collectingStartupManifests)
            {
                ValidateCommandOwnership(_manifests.Append(incoming));
            }

            int existingIndex = _manifests.FindIndex(m => string.Equals(m.BoundedContext, incoming.BoundedContext, StringComparison.Ordinal));
            DomainManifest candidate = incoming;
            if (existingIndex < 0)
            {
                if (_manifests.Any(m => string.Equals(m.BoundedContext, incoming.BoundedContext, StringComparison.OrdinalIgnoreCase)))
                {
                    RejectRegistration("Module aliases must be unique regardless of case.");
                    return;
                }
            }
            else
            {
                candidate = MergeManifests(_manifests[existingIndex], incoming, ref diagnostics);
                if (GetManifestValidationError(candidate) is { } mergedError)
                {
                    RejectRegistration(mergedError);
                    return;
                }
            }

            if (_policyCatalog is { } validation)
            {
                FrontComposerAuthorizationPolicyCatalogResult catalogResult =
                    FrontComposerAuthorizationPolicyCatalogValidator.Classify([candidate], validation.Settings);
                catalogResult.ThrowIfRejected();
                if (catalogResult.PolicyCount > 0)
                {
                    (diagnostics ??= []).Add(() =>
                        FrontComposerAuthorizationPolicyCatalogValidator.LogAdvisory(catalogResult, validation.Logger));
                }
            }

            if (existingIndex < 0)
            {
                _manifests.Add(candidate);
            }
            else
            {
                _manifests[existingIndex] = candidate;
            }
        }

        if (diagnostics is null)
        {
            return;
        }

        foreach (Action diagnostic in diagnostics)
        {
            try
            {
                diagnostic();
            }
            catch (Exception ex) when (!ExceptionGuard.IsFatal(ex))
            {
                // Publication is complete. A failing logger cannot undo it or block later diagnostics.
            }
        }
    }

    private DomainManifest MergeManifests(
        DomainManifest existing,
        DomainManifest incoming,
        ref List<Action>? diagnostics)
    {
        DomainManifest displayManifest = ChooseDisplayManifest(existing, incoming, ref diagnostics);

        // Keep existing display metadata and let later registrations fill unset values.
        return existing with
        {
            Name = displayManifest.Name,
            HasExplicitDisplayLabel = displayManifest.HasExplicitDisplayLabel,
            Projections = [.. existing.Projections.Concat(incoming.Projections).Distinct(StringComparer.Ordinal)],
            Commands = [.. existing.Commands.Concat(incoming.Commands).Distinct(StringComparer.Ordinal)],
            CommandPolicies = MergeCommandPolicies(existing.CommandPolicies, incoming.CommandPolicies, ref diagnostics),
            FullPageCommands = MergeFullPageCommands(existing, incoming),
            CanonicalRouteAliases = existing.CanonicalRouteAliases.Concat(incoming.CanonicalRouteAliases).GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.Last().Value, StringComparer.OrdinalIgnoreCase),
            Icon = existing.Icon ?? incoming.Icon,
            NameKey = existing.NameKey ?? incoming.NameKey,
            Resource = existing.Resource ?? incoming.Resource,
        };
    }

    private void RejectRegistration(string reason) {
        string message = $"{FcDiagnosticIds.HFC1601_ManifestInvalid}: {reason}";
        if (_collectingStartupManifests) {
            _startupRegistrationError ??= message;
            return;
        }

        throw new InvalidOperationException(message);
    }

    private DomainManifest[] SnapshotManifests() {
        lock (_sync) {
            return [.. _manifests.Select(Clone)];
        }
    }

    private DomainManifest[] SnapshotManifestReferences() {
        lock (_sync) {
            return [.. _manifests];
        }
    }

    private static DomainManifest Clone(DomainManifest manifest)
        => manifest with {
            Projections = manifest.Projections is null ? [] : [.. manifest.Projections],
            Commands = manifest.Commands is null ? [] : [.. manifest.Commands],
            CommandPolicies = manifest.CommandPolicies is null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(manifest.CommandPolicies, StringComparer.Ordinal),
            FullPageCommands = manifest.FullPageCommands is null ? null : [.. manifest.FullPageCommands],
            CanonicalRouteAliases = new Dictionary<string, string>(manifest.CanonicalRouteAliases, StringComparer.OrdinalIgnoreCase),
        };

    private static IReadOnlyList<string>? MergeFullPageCommands(DomainManifest existing, DomainManifest incoming) {
        if (existing.FullPageCommands is null && incoming.FullPageCommands is null) {
            return null;
        }

        HashSet<string> explicitlyDescribedCommands = new(StringComparer.Ordinal);
        HashSet<string> explicitlyReachable = new(StringComparer.Ordinal);
        HashSet<string> legacyCommands = new(StringComparer.Ordinal);

        AddExplicitMetadata(existing, explicitlyDescribedCommands, explicitlyReachable);
        AddExplicitMetadata(incoming, explicitlyDescribedCommands, explicitlyReachable);
        AddLegacyCommands(existing, legacyCommands);
        AddLegacyCommands(incoming, legacyCommands);

        return [.. existing.Commands
            .Concat(incoming.Commands)
            .Distinct(StringComparer.Ordinal)
            .Where(command => explicitlyReachable.Contains(command)
                || (!explicitlyDescribedCommands.Contains(command) && legacyCommands.Contains(command)))];
    }

    private static void AddExplicitMetadata(
        DomainManifest manifest,
        HashSet<string> explicitlyDescribedCommands,
        HashSet<string> reachable) {
        if (manifest.FullPageCommands is null) {
            return;
        }

        explicitlyDescribedCommands.UnionWith(manifest.Commands);
        reachable.UnionWith(manifest.FullPageCommands);
    }

    private static void AddLegacyCommands(DomainManifest manifest, HashSet<string> legacyCommands) {
        if (manifest.FullPageCommands is not null) {
            return;
        }

        legacyCommands.UnionWith(manifest.Commands);
    }

    private string? GetManifestValidationError(DomainManifest manifest) {
        if (!ModuleRouteCatalog.IsValidSegment(manifest.BoundedContext)) {
            return "a route-safe bounded context is required for a Module route.";
        }

        // Generic Module landings use /{module}. These paths already belong to host
        // routes or route families, so accepting them would make a registered tile
        // lead to an unrelated page instead of its Overview tab.
        string alias = manifest.BoundedContext.ToLowerInvariant();
        if (alias is "home" or "commands" or "__frontcomposer"
            || _routeOptions.ReservedSegments.Contains(alias)) {
            return $"bounded context '{manifest.BoundedContext}' collides with a host route.";
        }

        foreach (KeyValuePair<string, string> routeAlias in manifest.CanonicalRouteAliases) {
            string source = routeAlias.Key.Split('?', 2)[0].TrimEnd('/');
            string target = routeAlias.Value;
            if ((source.Length != 0 && !source.Equals("/" + alias, StringComparison.OrdinalIgnoreCase))
                || !target.StartsWith("/" + alias + "/", StringComparison.OrdinalIgnoreCase)
                || !ModuleRouteCatalog.IsValidSegment(target[(alias.Length + 2)..])) {
                return "canonical aliases must resolve to a child of their Module.";
            }
        }

        if (manifest.FullPageCommands is not null) {
            foreach (string command in manifest.FullPageCommands) {
                if (!manifest.Commands.Contains(command, StringComparer.Ordinal)) {
                    return $"full-page command '{command}' in bounded context '{manifest.BoundedContext}' is not present in the manifest command membership.";
                }
            }
        }

        return null;
    }

    private Dictionary<string, string> MergeCommandPolicies(
        IReadOnlyDictionary<string, string> existing,
        IReadOnlyDictionary<string, string> incoming,
        ref List<Action>? diagnostics)
    {
        Dictionary<string, string> merged = new(existing, StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> pair in incoming)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(pair.Value))
            {
                (diagnostics ??= []).Add(LogSkippedCommandPolicyEntry);
                continue;
            }

            // Trim both key (command FQN) and value (policy name). The source generator emits
            // un-padded FullName keys but hand-rolled manifests may carry stray whitespace; the
            // catalog validator and palette filter compare ordinally so a single trailing space
            // would otherwise produce a phantom missing-policy entry.
            string keyTrimmed = pair.Key.Trim();
            string incomingTrimmed = pair.Value.Trim();
            if (merged.TryGetValue(keyTrimmed, out string? prior)
                && !string.Equals(prior, incomingTrimmed, StringComparison.Ordinal))
            {
                (diagnostics ??= []).Add(() => FrontComposerWarningLog.RegistryPolicyOverwritten(
                    _logger, keyTrimmed, prior, incomingTrimmed));
            }

            merged[keyTrimmed] = incomingTrimmed;
        }

        return merged;
    }

    private void LogSkippedCommandPolicyEntry()
        => FrontComposerDiagnosticLog.RegistryCommandPolicyEntrySkipped(_logger);

    private DomainManifest ChooseDisplayManifest(
        DomainManifest existing,
        DomainManifest incoming,
        ref List<Action>? diagnostics)
    {
        bool existingExplicit = HasDisplayLabel(existing);
        bool incomingExplicit = HasDisplayLabel(incoming);
        if (!existingExplicit && (incomingExplicit || string.IsNullOrWhiteSpace(existing.Name)))
        {
            return incoming;
        }

        if (existingExplicit && incomingExplicit && !string.Equals(existing.Name, incoming.Name, StringComparison.Ordinal))
        {
            (diagnostics ??= []).Add(() => FrontComposerWarningLog.RegistryDisplayLabelConflict(
                _logger, existing.BoundedContext, existing.Name, incoming.Name));
        }

        return existing;
    }

    private static bool HasDisplayLabel(DomainManifest manifest)
        => !string.IsNullOrWhiteSpace(manifest.Name)
            && (manifest.HasExplicitDisplayLabel || !string.Equals(manifest.Name, manifest.BoundedContext, StringComparison.Ordinal));
}
