using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services.DevMode;
using Hexalith.FrontComposer.Shell.Services.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.FrontComposer.Shell.Extensions;

/// <summary>
/// Registers development-only FrontComposer overlay services.
/// </summary>
public static class AddFrontComposerDevModeExtensions {
    /// <summary>
    /// Adds the FrontComposer development overlay services when the host environment is Development.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddFrontComposerDevMode(this IServiceCollection services) {
        ArgumentNullException.ThrowIfNull(services);

        bool? isDevelopment = FindRegisteredDevelopmentEnvironment(services);
        return isDevelopment is bool development ? RegisterDevModeServices(services, development) : services;
    }

    /// <summary>
    /// Adds the FrontComposer development overlay services for an explicit host environment.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="environment">The host environment used to gate dev-mode registration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddFrontComposerDevMode(this IServiceCollection services, IHostEnvironment environment) {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(environment);

        return RegisterDevModeServices(services, environment.IsDevelopment());
    }

    private static IServiceCollection RegisterDevModeServices(IServiceCollection services, bool isDevelopment) {
        if (isDevelopment) {
#if DEBUG
            services.TryAddScoped<IDevModeOverlayController, DevModeOverlayController>();
            services.TryAddScoped<IRazorEmitter>(provider => new RazorEmitter(
                provider.GetService<IOptions<FcShellOptions>>(),
                provider.GetService<ILogger<RazorEmitter>>(),
                provider.GetRequiredService<IDevModeAnnotationSnapshotTraversal>()));
            services.TryAddScoped<IClipboardJSModule, ClipboardJSModule>();
            services.TryAddScoped<IDevModeAnnotationSnapshotVisitor, DevModeAnnotationSnapshotVisitor>();
            services.TryAddScoped<IDevModeAnnotationSnapshotTraversal, DevModeAnnotationSnapshotVisitor>();
            services.TryAddScoped<ICustomizationContractMismatchDiagnosticProvider, CustomizationContractMismatchDiagnosticProvider>();
            services.TryAddSingleton<DevModeRegistrationLogMarker>();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DevModeRegistrationLogger>());
#endif
        }
        else {
            // HFC2010 — defensive log: AddFrontComposerDevMode invoked outside Development.
            // Should not fire in practice; production callers should not reach this overload.
            services.TryAddSingleton<DevModeNonDevelopmentMarker>();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DevModeNonDevelopmentLogger>());
        }
        return services;
    }

    private static bool? FindRegisteredDevelopmentEnvironment(IServiceCollection services) {
        for (int i = services.Count - 1; i >= 0; i--) {
            ServiceDescriptor descriptor = services[i];
            if (descriptor.ServiceType != typeof(IHostEnvironment) || descriptor.IsKeyedService) {
                continue;
            }

            if (descriptor.ImplementationInstance is IHostEnvironment environment) {
                return environment.IsDevelopment();
            }

            // Resolve factory and implementation-type registrations with their dependencies.
            using ServiceProvider provider = services.BuildServiceProvider();
            return provider.GetService<IHostEnvironment>()?.IsDevelopment();
        }

        return null;
    }

    private sealed class DevModeRegistrationLogMarker {
        public int Logged;
    }

    private sealed class DevModeRegistrationLogger(
        ILogger<DevModeRegistrationLogger> logger,
        DevModeRegistrationLogMarker marker,
        IHostEnvironment environment) : IHostedService {
        public Task StartAsync(CancellationToken cancellationToken) {
            if (Interlocked.Exchange(ref marker.Logged, 1) == 0) {
                FrontComposerDiagnosticLog.DevModeOverlayRegistered(
                    logger,
                    environment.EnvironmentName,
                    "6.5",
                    "Default,Level1,Level2,Level3,Level4");
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class DevModeNonDevelopmentMarker {
        public int Logged;
    }

    private sealed class DevModeNonDevelopmentLogger(
        ILogger<DevModeNonDevelopmentLogger> logger,
        DevModeNonDevelopmentMarker marker,
        IHostEnvironment environment) : IHostedService {
        public Task StartAsync(CancellationToken cancellationToken) {
            if (Interlocked.Exchange(ref marker.Logged, 1) == 0) {
                FrontComposerDiagnosticLog.DevModeOverlaySkippedOutsideDevelopment(
                    logger,
                    environment.EnvironmentName);
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
