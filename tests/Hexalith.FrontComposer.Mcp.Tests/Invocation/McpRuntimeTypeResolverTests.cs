using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Mcp;
using Hexalith.FrontComposer.Mcp.Invocation;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Regression tests for DW-1307 verifying runtime type resolution across explicitly configured
/// manifest assemblies, <see cref="AppDomain.CurrentDomain"/>, and collectible plugin
/// <see cref="AssemblyLoadContext"/> instances without leaking strong references.
/// </summary>
public sealed class McpRuntimeTypeResolverTests
{
    private static readonly MetadataReference[] CoreMetadataReferences = CreateCoreMetadataReferences();

    /// <summary>
    /// Verifies that a type loaded into a custom collectible <see cref="AssemblyLoadContext"/>
    /// not listed in <see cref="FrontComposerMcpOptions.ManifestAssemblies"/> is resolved and
    /// that the context can unload cleanly afterward.
    /// </summary>
    [Fact]
    public void ResolveOrThrowFindsTypeLoadedInCollectibleAssemblyLoadContextAndAllowsUnload()
    {
        string typeName = $"PluginCollectibleDirect.OrderCommand_{Guid.NewGuid():N}";
        WeakReference loadContextRef = ResolveInCollectibleContext(
            assemblyName: $"PluginCollectibleDirect_{Guid.NewGuid():N}",
            typeName: typeName);

        WaitForUnload(loadContextRef);
    }

    /// <summary>
    /// Verifies that <see cref="AssemblyLoadContext.All"/> resolves a plugin type even when
    /// <see cref="AppDomain.CurrentDomain"/> assembly enumeration does not include it, and that
    /// no strong reference prevents unloading.
    /// </summary>
    [Fact]
    public void TryResolveFindsPluginTypeViaAssemblyLoadContextAllWhenAppDomainMissesIt()
    {
        string typeName = $"PluginBlindSpot.InvoiceCommand_{Guid.NewGuid():N}";
        WeakReference loadContextRef = ResolveViaLoadContextsOnly(
            assemblyName: $"PluginBlindSpot_{Guid.NewGuid():N}",
            typeName: typeName);

        WaitForUnload(loadContextRef);
    }

    /// <summary>
    /// Verifies that <see cref="FrontComposerMcpCommandInvoker"/> resolves and dispatches a command
    /// loaded in a collectible <see cref="AssemblyLoadContext"/> outside <see cref="FrontComposerMcpOptions.ManifestAssemblies"/>
    /// while preserving server-side identity injection and collectible context unloadability.
    /// </summary>
    [Fact]
    public async Task InvokeAsyncResolvesAndDispatchesCommandFromCollectibleAssemblyLoadContextAndAllowsUnloadAsync()
    {
        string typeName = $"PluginCommandDispatch.ApproveOrderCommand_{Guid.NewGuid():N}";
        WeakReference loadContextRef = await InvokeCommandInCollectibleContextAsync(
            assemblyName: $"PluginCommandDispatch_{Guid.NewGuid():N}",
            typeName: typeName,
            cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        WaitForUnload(loadContextRef);
    }

    /// <summary>
    /// Verifies that <see cref="FrontComposerMcpCommandInvoker"/> enforces DataAnnotations validation
    /// on commands loaded in a collectible <see cref="AssemblyLoadContext"/> without pinning the
    /// context in <see cref="System.ComponentModel.DataAnnotations.Validator"/> static caches.
    /// </summary>
    [Fact]
    public async Task InvokeAsyncValidatesDataAnnotationsOnCollectibleCommandAndAllowsUnloadAsync()
    {
        string typeName = $"PluginValidation.BoundedAmountCommand_{Guid.NewGuid():N}";
        WeakReference loadContextRef = await InvokeInvalidCollectibleCommandAsync(
            assemblyName: $"PluginValidation_{Guid.NewGuid():N}",
            typeName: typeName,
            cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        WaitForUnload(loadContextRef);
    }

    /// <summary>
    /// Verifies that <see cref="FrontComposerMcpProjectionReader"/> resolves and queries a projection
    /// loaded in a collectible <see cref="AssemblyLoadContext"/> outside <see cref="FrontComposerMcpOptions.ManifestAssemblies"/>
    /// while preserving collectible context unloadability.
    /// </summary>
    [Fact]
    public async Task ReadAsyncResolvesAndQueriesProjectionFromCollectibleAssemblyLoadContextAndAllowsUnloadAsync()
    {
        string typeName = $"PluginProjectionRead.OrderSummaryProjection_{Guid.NewGuid():N}";
        WeakReference loadContextRef = await ReadProjectionInCollectibleContextAsync(
            assemblyName: $"PluginProjectionRead_{Guid.NewGuid():N}",
            typeName: typeName,
            cancellationToken: TestContext.Current.CancellationToken).ConfigureAwait(true);

        WaitForUnload(loadContextRef);
    }

    /// <summary>
    /// Verifies that <see cref="FrontComposerMcpOptions.ManifestAssemblies"/> takes precedence over
    /// ambient <see cref="AppDomain"/> and <see cref="AssemblyLoadContext.All"/> assemblies when
    /// multiple assemblies define the same full type name.
    /// </summary>
    [Fact]
    public void TryResolvePrefersManifestAssembliesOverAppDomainAndLoadContexts()
    {
        string sharedTypeName = $"PluginPrecedence.SharedCommand_{Guid.NewGuid():N}";
        (WeakReference manifestContextRef, WeakReference ambientContextRef) = VerifyManifestPrecedence(sharedTypeName);

        WaitForUnload(manifestContextRef);
        WaitForUnload(ambientContextRef);
    }

    /// <summary>
    /// Verifies that duplicate assembly instances appearing across manifest and ambient sources
    /// are probed at most once per resolution call.
    /// </summary>
    [Fact]
    public void TryResolveDeduplicatesVisitedAssembliesAcrossAllSources()
    {
        ProbeTrackingAssembly trackingAssembly = new();

        bool resolved = McpRuntimeTypeResolver.TryResolve(
            "NonExistent.DuplicateProbe.Command",
            manifestAssemblies: [trackingAssembly, trackingAssembly],
            appDomainAssembliesProvider: () => [trackingAssembly],
            loadContextsProvider: static () => [],
            out Type? resolvedType);

        resolved.ShouldBeFalse();
        resolvedType.ShouldBeNull();
        trackingAssembly.ProbeCount.ShouldBe(1);
    }

    /// <summary>
    /// Verifies that transient unloading or load errors in earlier assembly sources or contexts
    /// are skipped gracefully so healthy <see cref="AssemblyLoadContext"/> instances still resolve.
    /// </summary>
    /// <param name="exceptionKind">The exception kind thrown by faulting assembly sources.</param>
    [Theory]
    [InlineData("InvalidOperationException")]
    [InlineData("FileLoadException")]
    [InlineData("BadImageFormatException")]
    public void TryResolveSkipsFaultingAssembliesAndProvidersWithoutFailingHealthyLoadContext(string exceptionKind)
    {
        string typeName = $"PluginFaultTolerance.RecoveredCommand_{Guid.NewGuid():N}";
        WeakReference loadContextRef = ResolveAfterFaultingSources(
            assemblyName: $"PluginFaultTolerance_{Guid.NewGuid():N}",
            typeName: typeName,
            exceptionKind: exceptionKind);

        WaitForUnload(loadContextRef);
    }

    /// <summary>
    /// Verifies that an already-unloading collectible <see cref="AssemblyLoadContext"/> ahead of a
    /// healthy context does not break resolution.
    /// </summary>
    [Fact]
    public void TryResolveSkipsUnloadingCollectibleContextAndFindsTypeInHealthyContext()
    {
        string typeName = $"PluginUnloadingOrder.HealthyCommand_{Guid.NewGuid():N}";
        (WeakReference unloadingRef, WeakReference healthyRef) = ResolveAcrossUnloadingAndHealthyContexts(typeName);

        WaitForUnload(unloadingRef);
        WaitForUnload(healthyRef);
    }

    /// <summary>
    /// Verifies that null, whitespace, unknown, or syntactically invalid type names fail closed
    /// with <see cref="FrontComposerMcpFailureCategory.UnsupportedSchema"/>.
    /// </summary>
    /// <param name="typeName">The invalid or unresolved type name.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("NonExistent.Plugin.UnknownCommand")]
    [InlineData("Malformed[TypeName")]
    public void ResolveOrThrowFailsClosedWithUnsupportedSchemaForUnknownOrInvalidTypeNames(string? typeName)
    {
        FrontComposerMcpException ex = Should.Throw<FrontComposerMcpException>(
            () => McpRuntimeTypeResolver.ResolveOrThrow(typeName, manifestAssemblies: []));

        ex.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
    }

    /// <summary>
    /// Verifies that both <see cref="FrontComposerMcpCommandInvoker"/> and
    /// <see cref="FrontComposerMcpProjectionReader"/> fail closed with
    /// <see cref="FrontComposerMcpFailureCategory.UnsupportedSchema"/> when a descriptor references
    /// an unresolved runtime type.
    /// </summary>
    [Fact]
    public async Task InvokerAndProjectionReaderFailClosedWithUnsupportedSchemaForUnknownTypeAsync()
    {
        McpManifest manifest = new(
            "frontcomposer.mcp.v1",
            [
                new McpCommandDescriptor(
                    "Plugins.MissingCommand.Execute",
                    "MissingPlugin.NonExistentCommand",
                    "Plugins",
                    "Missing",
                    null,
                    null,
                    [],
                    []),
            ],
            [
                new McpResourceDescriptor(
                    "frontcomposer://Plugins/projections/MissingProjection",
                    "MissingProjection",
                    "MissingPlugin.NonExistentProjection",
                    "Plugins",
                    "Missing",
                    "Missing",
                    []),
            ]);

        using ServiceProvider provider = BuildServices(manifest, new SpyCommandService(), new SpyQueryService()).BuildServiceProvider();
        FrontComposerMcpCommandInvoker invoker = provider.GetRequiredService<FrontComposerMcpCommandInvoker>();
        FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

        FrontComposerMcpResult commandResult = await invoker.InvokeAsync(
            "Plugins.MissingCommand.Execute",
            arguments: null,
            TestContext.Current.CancellationToken).ConfigureAwait(true);
        FrontComposerMcpResult projectionResult = await reader.ReadAsync(
            "frontcomposer://Plugins/projections/MissingProjection",
            TestContext.Current.CancellationToken).ConfigureAwait(true);

        commandResult.IsError.ShouldBeTrue();
        commandResult.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
        projectionResult.IsError.ShouldBeTrue();
        projectionResult.Category.ShouldBe(FrontComposerMcpFailureCategory.UnsupportedSchema);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ResolveInCollectibleContext(string assemblyName, string typeName)
    {
        byte[] assemblyBytes = CompilePluginAssembly(assemblyName, typeName);
        AssemblyLoadContext loadContext = new(assemblyName, isCollectible: true);
        WeakReference loadContextRef = new(loadContext);
        try
        {
            using MemoryStream stream = new(assemblyBytes);
            Assembly loaded = loadContext.LoadFromStream(stream);

            Type resolved = McpRuntimeTypeResolver.ResolveOrThrow(typeName, manifestAssemblies: []);

            resolved.FullName.ShouldBe(typeName);
            resolved.Assembly.ShouldBeSameAs(loaded);
            AssemblyLoadContext.GetLoadContext(resolved.Assembly).ShouldBeSameAs(loadContext);
        }
        finally
        {
            loadContext.Unload();
        }

        return loadContextRef;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ResolveViaLoadContextsOnly(string assemblyName, string typeName)
    {
        byte[] assemblyBytes = CompilePluginAssembly(assemblyName, typeName);
        AssemblyLoadContext loadContext = new(assemblyName, isCollectible: true);
        WeakReference loadContextRef = new(loadContext);
        try
        {
            using MemoryStream stream = new(assemblyBytes);
            Assembly loaded = loadContext.LoadFromStream(stream);

            bool found = McpRuntimeTypeResolver.TryResolve(
                typeName,
                manifestAssemblies: [],
                appDomainAssembliesProvider: static () => [],
                loadContextsProvider: static () => AssemblyLoadContext.All,
                out Type? resolved);

            found.ShouldBeTrue();
            resolved.ShouldNotBeNull();
            resolved.FullName.ShouldBe(typeName);
            resolved.Assembly.ShouldBeSameAs(loaded);
            AssemblyLoadContext.GetLoadContext(resolved.Assembly).ShouldBeSameAs(loadContext);
        }
        finally
        {
            loadContext.Unload();
        }

        return loadContextRef;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> InvokeCommandInCollectibleContextAsync(
        string assemblyName,
        string typeName,
        CancellationToken cancellationToken)
    {
        byte[] assemblyBytes = CompilePluginAssembly(assemblyName, typeName);
        AssemblyLoadContext loadContext = new(assemblyName, isCollectible: true);
        WeakReference loadContextRef = new(loadContext);
        try
        {
            using MemoryStream stream = new(assemblyBytes);
            _ = loadContext.LoadFromStream(stream);

            McpManifest manifest = new(
                "frontcomposer.mcp.v1",
                [
                    new McpCommandDescriptor(
                        "Plugins.ApproveOrder.Execute",
                        typeName,
                        "Plugins",
                        "Approve Order",
                        null,
                        null,
                        [
                            new McpParameterDescriptor("Amount", "Int32", "integer", true, false, "Amount", null, [], false),
                        ],
                        []),
                ],
                []);

            SpyCommandService commandService = new();
            using ServiceProvider provider = BuildServices(manifest, commandService, new SpyQueryService()).BuildServiceProvider();
            FrontComposerMcpCommandInvoker invoker = provider.GetRequiredService<FrontComposerMcpCommandInvoker>();
            Dictionary<string, JsonElement> args = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"Amount":77}""")!;

            FrontComposerMcpResult result = await invoker.InvokeAsync(
                "Plugins.ApproveOrder.Execute",
                args,
                cancellationToken).ConfigureAwait(true);

            result.IsError.ShouldBeFalse(result.Category.ToString());
            commandService.DispatchCount.ShouldBe(1);
            object dispatched = commandService.DispatchedCommands.ShouldHaveSingleItem();
            dispatched.GetType().FullName.ShouldBe(typeName);
            dispatched.GetType().GetProperty("Amount")!.GetValue(dispatched).ShouldBe(77);
            dispatched.GetType().GetProperty("TenantId")!.GetValue(dispatched).ShouldBe("tenant-a");
            dispatched.GetType().GetProperty("UserId")!.GetValue(dispatched).ShouldBe("agent-a");
            FrontComposerMcpUlid.IsCanonical((string)dispatched.GetType().GetProperty("MessageId")!.GetValue(dispatched)!).ShouldBeTrue();
            FrontComposerMcpUlid.IsCanonical((string)dispatched.GetType().GetProperty("CorrelationId")!.GetValue(dispatched)!).ShouldBeTrue();
            commandService.Reset();
        }
        finally
        {
            loadContext.Unload();
        }

        return loadContextRef;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> InvokeInvalidCollectibleCommandAsync(
        string assemblyName,
        string typeName,
        CancellationToken cancellationToken)
    {
        byte[] assemblyBytes = CompilePluginAssembly(assemblyName, typeName, requirePositiveAmount: true);
        AssemblyLoadContext loadContext = new(assemblyName, isCollectible: true);
        WeakReference loadContextRef = new(loadContext);
        try
        {
            using MemoryStream stream = new(assemblyBytes);
            _ = loadContext.LoadFromStream(stream);

            McpManifest manifest = new(
                "frontcomposer.mcp.v1",
                [
                    new McpCommandDescriptor(
                        "Plugins.BoundedAmount.Execute",
                        typeName,
                        "Plugins",
                        "Bounded Amount",
                        null,
                        null,
                        [
                            new McpParameterDescriptor("Amount", "Int32", "integer", true, false, "Amount", null, [], false),
                        ],
                        []),
                ],
                []);

            SpyCommandService commandService = new();
            using ServiceProvider provider = BuildServices(manifest, commandService, new SpyQueryService()).BuildServiceProvider();
            FrontComposerMcpCommandInvoker invoker = provider.GetRequiredService<FrontComposerMcpCommandInvoker>();
            Dictionary<string, JsonElement> args = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"Amount":0}""")!;

            FrontComposerMcpResult result = await invoker.InvokeAsync(
                "Plugins.BoundedAmount.Execute",
                args,
                cancellationToken).ConfigureAwait(true);

            result.IsError.ShouldBeTrue();
            result.Category.ShouldBe(FrontComposerMcpFailureCategory.ValidationFailed);
            commandService.DispatchCount.ShouldBe(0);
        }
        finally
        {
            loadContext.Unload();
        }

        return loadContextRef;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference> ReadProjectionInCollectibleContextAsync(
        string assemblyName,
        string typeName,
        CancellationToken cancellationToken)
    {
        byte[] assemblyBytes = CompilePluginAssembly(assemblyName, typeName);
        AssemblyLoadContext loadContext = new(assemblyName, isCollectible: true);
        WeakReference loadContextRef = new(loadContext);
        try
        {
            using MemoryStream stream = new(assemblyBytes);
            _ = loadContext.LoadFromStream(stream);

            McpManifest manifest = new(
                "frontcomposer.mcp.v1",
                [],
                [
                    new McpResourceDescriptor(
                        "frontcomposer://Plugins/projections/OrderSummary",
                        "OrderSummary",
                        typeName,
                        "Plugins",
                        "Order Summary",
                        "Order Summary",
                        [
                            new McpParameterDescriptor("Number", "String", "string", true, false, "Number", null, [], false),
                            new McpParameterDescriptor("Amount", "Int32", "number", true, false, "Amount", null, [], false),
                        ]),
                ]);

            SpyQueryService queryService = new();
            using ServiceProvider provider = BuildServices(manifest, new SpyCommandService(), queryService).BuildServiceProvider();
            FrontComposerMcpProjectionReader reader = provider.GetRequiredService<FrontComposerMcpProjectionReader>();

            FrontComposerMcpResult result = await reader.ReadAsync(
                "frontcomposer://Plugins/projections/OrderSummary",
                cancellationToken).ConfigureAwait(true);

            result.IsError.ShouldBeFalse(result.Category.ToString());
            queryService.QueryCount.ShouldBe(1);
            queryService.CapturedRequests[0].TenantId.ShouldBe("tenant-a");
            queryService.CapturedRequests[0].Criteria.ProjectionType.ShouldBe(typeName);
            queryService.Reset();
        }
        finally
        {
            loadContext.Unload();
        }

        return loadContextRef;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference ManifestContextRef, WeakReference AmbientContextRef) VerifyManifestPrecedence(string sharedTypeName)
    {
        byte[] manifestBytes = CompilePluginAssembly($"PluginManifestWinner_{Guid.NewGuid():N}", sharedTypeName);
        byte[] ambientBytes = CompilePluginAssembly($"PluginAmbientShadow_{Guid.NewGuid():N}", sharedTypeName);

        AssemblyLoadContext manifestContext = new("PluginManifestWinner", isCollectible: true);
        AssemblyLoadContext ambientContext = new("PluginAmbientShadow", isCollectible: true);
        WeakReference manifestRef = new(manifestContext);
        WeakReference ambientRef = new(ambientContext);
        try
        {
            using MemoryStream manifestStream = new(manifestBytes);
            using MemoryStream ambientStream = new(ambientBytes);
            Assembly manifestAssembly = manifestContext.LoadFromStream(manifestStream);
            Assembly ambientAssembly = ambientContext.LoadFromStream(ambientStream);

            bool found = McpRuntimeTypeResolver.TryResolve(
                sharedTypeName,
                manifestAssemblies: [manifestAssembly],
                appDomainAssembliesProvider: () => [ambientAssembly],
                loadContextsProvider: () => [ambientContext, manifestContext],
                out Type? resolved);

            found.ShouldBeTrue();
            resolved.ShouldNotBeNull();
            resolved.Assembly.ShouldBeSameAs(manifestAssembly);
            resolved.Assembly.ShouldNotBeSameAs(ambientAssembly);
        }
        finally
        {
            manifestContext.Unload();
            ambientContext.Unload();
        }

        return (manifestRef, ambientRef);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ResolveAfterFaultingSources(
        string assemblyName,
        string typeName,
        string exceptionKind)
    {
        byte[] assemblyBytes = CompilePluginAssembly(assemblyName, typeName);
        AssemblyLoadContext loadContext = new(assemblyName, isCollectible: true);
        WeakReference loadContextRef = new(loadContext);
        try
        {
            using MemoryStream stream = new(assemblyBytes);
            Assembly loaded = loadContext.LoadFromStream(stream);
            Exception fault = CreateFaultException(exceptionKind);
            ProbeTrackingAssembly faultingAssembly = new(exceptionToThrow: fault);

            bool found = McpRuntimeTypeResolver.TryResolve(
                typeName,
                manifestAssemblies: [faultingAssembly],
                appDomainAssembliesProvider: () => throw CreateFaultException(exceptionKind),
                loadContextsProvider: () => [loadContext],
                out Type? resolved);

            found.ShouldBeTrue();
            resolved.ShouldNotBeNull();
            resolved.Assembly.ShouldBeSameAs(loaded);
            faultingAssembly.ProbeCount.ShouldBe(1);
        }
        finally
        {
            loadContext.Unload();
        }

        return loadContextRef;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference UnloadingRef, WeakReference HealthyRef) ResolveAcrossUnloadingAndHealthyContexts(string typeName)
    {
        byte[] unloadingBytes = CompilePluginAssembly($"PluginUnloading_{Guid.NewGuid():N}", $"PluginUnloading.Other_{Guid.NewGuid():N}");
        byte[] healthyBytes = CompilePluginAssembly($"PluginHealthy_{Guid.NewGuid():N}", typeName);

        AssemblyLoadContext unloadingContext = new("PluginUnloading", isCollectible: true);
        AssemblyLoadContext healthyContext = new("PluginHealthy", isCollectible: true);
        WeakReference unloadingRef = new(unloadingContext);
        WeakReference healthyRef = new(healthyContext);
        try
        {
            using MemoryStream unloadingStream = new(unloadingBytes);
            using MemoryStream healthyStream = new(healthyBytes);
            _ = unloadingContext.LoadFromStream(unloadingStream);
            Assembly healthyAssembly = healthyContext.LoadFromStream(healthyStream);

            unloadingContext.Unload();

            bool found = McpRuntimeTypeResolver.TryResolve(
                typeName,
                manifestAssemblies: [],
                appDomainAssembliesProvider: static () => [],
                loadContextsProvider: () => [unloadingContext, healthyContext],
                out Type? resolved);

            found.ShouldBeTrue();
            resolved.ShouldNotBeNull();
            resolved.Assembly.ShouldBeSameAs(healthyAssembly);
        }
        finally
        {
            healthyContext.Unload();
        }

        return (unloadingRef, healthyRef);
    }

    private static Exception CreateFaultException(string exceptionKind)
        => exceptionKind switch
        {
            "InvalidOperationException" => new InvalidOperationException("Simulated unloading ALC."),
            "FileLoadException" => new FileLoadException("Simulated unloading assembly."),
            "BadImageFormatException" => new BadImageFormatException("Simulated corrupt plugin image."),
            _ => throw new ArgumentOutOfRangeException(nameof(exceptionKind), exceptionKind, "Unexpected exception kind."),
        };

    private static ServiceCollection BuildServices(
        McpManifest manifest,
        ICommandService commandService,
        IQueryService queryService)
    {
        ServiceCollection services = [];
        _ = services.AddLogging();
        _ = services.AddSingleton(commandService);
        _ = services.AddSingleton(queryService);
        _ = services.AddSingleton<IUlidFactory, SpyUlidFactory>();
        _ = services.AddSingleton<IFrontComposerMcpTenantToolGate, AllowAllMcpTenantToolGate>();
        _ = services.AddSingleton<IFrontComposerMcpResourceVisibilityGate, AllowAllResourceVisibilityGate>();
        _ = services.Configure<FrontComposerMcpOptions>(options => options.Manifests.Add(manifest));
        _ = services.AddSingleton<FrontComposerMcpDescriptorRegistry>();
        _ = services.AddScoped<IFrontComposerMcpAgentContextAccessor>(_ => new SpyAgentContextAccessor());
        _ = services.AddScoped<FrontComposerMcpToolAdmissionService>();
        _ = services.AddScoped<FrontComposerMcpCommandInvoker>();
        _ = services.AddScoped<FrontComposerMcpProjectionReader>();
        return services;
    }

    private static byte[] CompilePluginAssembly(string assemblyName, string fullTypeName, bool requirePositiveAmount = false)
    {
        int split = fullTypeName.LastIndexOf('.');
        split.ShouldBeGreaterThan(0);
        string typeNamespace = fullTypeName[..split];
        string typeSimpleName = fullTypeName[(split + 1)..];
        string amountAttribute = requirePositiveAmount
            ? "    [System.ComponentModel.DataAnnotations.Range(1, 100)]" + Environment.NewLine
            : string.Empty;

        string source = $$"""
            namespace {{typeNamespace}};

            public sealed class {{typeSimpleName}}
            {
                public string Number { get; set; } = string.Empty;

            {{amountAttribute}}    public int Amount { get; set; }

                public string TenantId { get; set; } = string.Empty;

                public string UserId { get; set; } = string.Empty;

                public string MessageId { get; set; } = string.Empty;

                public string CommandId { get; set; } = string.Empty;

                public string CorrelationId { get; set; } = string.Empty;
            }
            """;

        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);
        CSharpCompilation compilation = CSharpCompilation.Create(
            assemblyName,
            [syntaxTree],
            CoreMetadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        using MemoryStream peStream = new();
        EmitResult emitResult = compilation.Emit(peStream);
        emitResult.Success.ShouldBeTrue(
            string.Join(Environment.NewLine, emitResult.Diagnostics.Select(static d => d.ToString())));
        return peStream.ToArray();
    }

    private static MetadataReference[] CreateCoreMetadataReferences()
    {
        HashSet<string> locations = new(StringComparer.OrdinalIgnoreCase);
        List<MetadataReference> references = [];

        Assembly[] guaranteedAssemblies =
        [
            typeof(object).Assembly,
            typeof(System.ComponentModel.DataAnnotations.RangeAttribute).Assembly,
        ];

        foreach (Assembly assembly in guaranteedAssemblies.Concat(AppDomain.CurrentDomain.GetAssemblies()))
        {
            if (assembly.IsDynamic || string.IsNullOrWhiteSpace(assembly.Location))
            {
                continue;
            }

            string? simpleName = assembly.GetName().Name;
            if (simpleName is "System.Private.CoreLib" or "System.Runtime" or "netstandard" or "System.ComponentModel.Annotations")
            {
                if (locations.Add(assembly.Location))
                {
                    references.Add(MetadataReference.CreateFromFile(assembly.Location));
                }
            }
        }

        references.ShouldNotBeEmpty();
        return [.. references];
    }

    private static void WaitForUnload(WeakReference loadContextReference)
    {
        for (int attempt = 0; loadContextReference.IsAlive && attempt < 20; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        loadContextReference.IsAlive.ShouldBeFalse(
            "The collectible AssemblyLoadContext must unload cleanly with no retained strong references.");
    }
}
