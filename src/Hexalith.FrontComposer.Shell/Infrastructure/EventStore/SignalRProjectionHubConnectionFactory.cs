using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Shell.Infrastructure.Telemetry;
using Hexalith.FrontComposer.Shell.Services;

using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

internal sealed class SignalRProjectionHubConnectionFactory : IProjectionHubConnectionFactory {
    private readonly Action<HubConnectionBuilder, Func<Task<string?>>?>? _configurationObserver;
    private readonly ILogger _logger;

    public SignalRProjectionHubConnectionFactory(
        ILogger<SignalRProjectionHubConnectionFactory>? logger = null)
        : this(logger, configurationObserver: null) {
    }

    internal SignalRProjectionHubConnectionFactory(
        ILogger<SignalRProjectionHubConnectionFactory>? logger,
        Action<HubConnectionBuilder, Func<Task<string?>>?>? configurationObserver) {
        _logger = (ILogger?)logger ?? NullLogger.Instance;
        _configurationObserver = configurationObserver;
    }

    public IProjectionHubConnection Create(Uri hubUri, Func<CancellationToken, ValueTask<string?>>? accessTokenProvider)
    {
        CancellationTokenSource? connectionCts = null;
        try
        {
            HubConnectionBuilder builder = new();
            Func<Task<string?>>? signalRAccessTokenProvider = null;
            if (accessTokenProvider is not null)
            {
                connectionCts = new CancellationTokenSource();
                CancellationToken connectionToken = connectionCts.Token;
                signalRAccessTokenProvider = async () => await accessTokenProvider(connectionToken).ConfigureAwait(false);
            }

            _ = builder.WithUrl(hubUri, options =>
            {
                if (signalRAccessTokenProvider is not null)
                {
                    options.AccessTokenProvider = signalRAccessTokenProvider;
                }
            });
            _ = builder.WithAutomaticReconnect(new ProjectionHubRetryPolicy());
            _configurationObserver?.Invoke(builder, signalRAccessTokenProvider);
            SignalRProjectionHubConnection connection = new(builder.Build(), connectionCts, _logger);
            connectionCts = null;
            return connection;
        }
        finally
        {
            connectionCts?.Dispose();
        }
    }

    internal static ProjectionHubConnectionPhase MapConnectionPhase(HubConnectionState state)
        => state switch {
            HubConnectionState.Disconnected => ProjectionHubConnectionPhase.Disconnected,
            HubConnectionState.Connecting => ProjectionHubConnectionPhase.Connecting,
            HubConnectionState.Connected => ProjectionHubConnectionPhase.Connected,
            HubConnectionState.Reconnecting => ProjectionHubConnectionPhase.Reconnecting,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unsupported SignalR connection state."),
        };

    internal static string SelectGroupMethod(bool join, string? scope)
        => (join, string.IsNullOrWhiteSpace(scope)) switch {
            (true, true) => ProjectionHubWireContract.JoinGroup,
            (true, false) => ProjectionHubWireContract.JoinGroupScoped,
            (false, true) => ProjectionHubWireContract.LeaveGroup,
            (false, false) => ProjectionHubWireContract.LeaveGroupScoped,
        };

    private sealed class SignalRProjectionHubConnection : IProjectionHubConnection {
        private readonly HubConnection _connection;
        private readonly CancellationTokenSource? _connectionCts;
        private readonly ILogger _logger;
        private readonly object _sync = new();
        private readonly List<Func<ProjectionHubConnectionStateChanged, Task>> _stateHandlers = [];
        private int _disposed;

        public SignalRProjectionHubConnection(
            HubConnection connection,
            CancellationTokenSource? connectionCts,
            ILogger logger)
        {
            _connection = connection;
            _connectionCts = connectionCts;
            _logger = logger;
            _connection.Reconnecting += exception => PublishAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Reconnecting,
                exception));
            _connection.Reconnected += connectionId => PublishAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Reconnected,
                ConnectionId: connectionId));
            _connection.Closed += exception => PublishAsync(new ProjectionHubConnectionStateChanged(
                ProjectionHubConnectionState.Closed,
                exception));
        }

        public bool IsConnected => _connection.State == HubConnectionState.Connected;

        public ProjectionHubConnectionPhase Phase => MapConnectionPhase(_connection.State);

        public IDisposable OnProjectionChanged(Func<string, string, Task> handler)
            => _connection.On(ProjectionHubWireContract.ProjectionChanged, handler);

        public IDisposable OnProjectionChangedDetail(Func<ProjectionChangedDetail, Task> handler) {
            ArgumentNullException.ThrowIfNull(handler);

            // Deserialize the metadata map to a concrete Dictionary (always supported by STJ) and
            // surface it as the FrontComposer-local DTO. The wire shape matches EventStore's
            // IProjectionChangedClient.ProjectionChangedDetail(type, tenant, scope, metadata).
            return _connection.On<string, string, string?, Dictionary<string, string>>(
                ProjectionHubWireContract.ProjectionChangedDetail,
                (projectionType, tenantId, scope, metadata) => handler(
                    new ProjectionChangedDetail(
                        projectionType,
                        tenantId,
                        scope,
                        metadata ?? new Dictionary<string, string>(StringComparer.Ordinal))));
        }

        public IDisposable OnConnectionStateChanged(Func<ProjectionHubConnectionStateChanged, Task> handler) {
            ArgumentNullException.ThrowIfNull(handler);
            lock (_sync) {
                _stateHandlers.Add(handler);
            }

            return new Registration(() => {
                lock (_sync) {
                    _ = _stateHandlers.Remove(handler);
                }
            });
        }

        public async Task StartAsync(CancellationToken cancellationToken) {
            await _connection.StartAsync(cancellationToken).ConfigureAwait(false);
            await PublishAsync(new ProjectionHubConnectionStateChanged(ProjectionHubConnectionState.Connected)).ConfigureAwait(false);
        }

        public Task JoinGroupAsync(string projectionType, string tenantId, CancellationToken cancellationToken)
            => _connection.InvokeAsync(SelectGroupMethod(join: true, scope: null), projectionType, tenantId, cancellationToken);

        public Task JoinGroupAsync(string projectionType, string tenantId, string? scope, CancellationToken cancellationToken)
            => string.IsNullOrWhiteSpace(scope)
                ? _connection.InvokeAsync(SelectGroupMethod(join: true, scope), projectionType, tenantId, cancellationToken)
                : _connection.InvokeAsync(SelectGroupMethod(join: true, scope), projectionType, tenantId, scope, cancellationToken);

        public Task LeaveGroupAsync(string projectionType, string tenantId, CancellationToken cancellationToken)
            => _connection.InvokeAsync(SelectGroupMethod(join: false, scope: null), projectionType, tenantId, cancellationToken);

        public Task LeaveGroupAsync(string projectionType, string tenantId, string? scope, CancellationToken cancellationToken)
            => string.IsNullOrWhiteSpace(scope)
                ? _connection.InvokeAsync(SelectGroupMethod(join: false, scope), projectionType, tenantId, cancellationToken)
                : _connection.InvokeAsync(SelectGroupMethod(join: false, scope), projectionType, tenantId, scope, cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken)
            => _connection.StopAsync(cancellationToken);

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            try
            {
                if (_connectionCts is not null)
                {
                    await _connectionCts.CancelAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                try
                {
                    await _connection.DisposeAsync().ConfigureAwait(false);
                }
                finally
                {
                    _connectionCts?.Dispose();
                }
            }
        }

        private async Task PublishAsync(ProjectionHubConnectionStateChanged change) {
            Func<ProjectionHubConnectionStateChanged, Task>[] handlers;
            lock (_sync) {
                handlers = [.. _stateHandlers];
            }

            // P7 — isolate per-handler failures so a buggy subscriber does not skip the rest of
            // the handler chain or escalate up the SignalR dispatcher (Closed-event delegate
            // throws otherwise become AppDomain unhandled exceptions). Logged with redacted
            // exception type only — no payload/tenant data.
            foreach (Func<ProjectionHubConnectionStateChanged, Task> handler in handlers) {
                try {
                    await handler(change).ConfigureAwait(false);
                }
                catch (Exception ex) when (!ExceptionGuard.IsFatal(ex)) {
                    FrontComposerHotPathLog.ProjectionHubStateSubscriberFailed(
                        _logger,
                        change.State,
                        ex.GetType().Name);
                }
            }
        }

        private sealed class Registration(Action dispose) : IDisposable {
            public void Dispose() => dispose();
        }
    }
}
