using System.Collections.Concurrent;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Multi-interface command dispatch spy covering <see cref="ICommandService"/>,
/// <see cref="ICommandServiceWithLifecycle"/>, and <see cref="ICommandServiceWithLifecycleObservations"/>.
/// </summary>
internal sealed class SpyCommandService : ICommandServiceWithLifecycle, ICommandServiceWithLifecycleObservations
{
    private const string FallbackMessageId = "01JZ0R5K9N8W4Y7V3Q2P6C1A01";
    private const string FallbackCorrelationId = "01JZ0R5K9N8W4Y7V3Q2P6C1A02";
    private readonly ConcurrentQueue<object> _dispatched = new();
    private int _dispatchCount;

    /// <summary>Gets the number of command dispatch calls observed across all dispatch overloads.</summary>
    internal int DispatchCount => Volatile.Read(ref _dispatchCount);

    /// <summary>Gets the snapshot of dispatched command payloads in observation order.</summary>
    internal IReadOnlyList<object> DispatchedCommands => _dispatched.ToArray();

    /// <summary>Gets or sets a value indicating whether dispatch emits synchronous terminal confirmation.</summary>
    internal bool CompleteSynchronously { get; set; } = true;

    /// <summary>Resets recorded dispatch counts and captured command payloads.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _dispatchCount, 0);
        while (_dispatched.TryDequeue(out _))
        {
        }
    }

    /// <inheritdoc />
    public Task<CommandResult> DispatchAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(command);
        return RecordDispatch(command, onLifecycleChange: null);
    }

    /// <inheritdoc />
    public Task<CommandResult> DispatchAsync<TCommand>(
        TCommand command,
        Action<CommandLifecycleState, string?>? onLifecycleChange,
        CancellationToken cancellationToken = default)
        where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(command);
        return RecordDispatch(command, onLifecycleChange);
    }

    /// <inheritdoc />
    public Task<CommandResult> DispatchAsync<TCommand>(
        TCommand command,
        Action<CommandLifecycleObservation>? onLifecycleObservation,
        CancellationToken cancellationToken = default)
        where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(command);
        Action<CommandLifecycleState, string?>? callback = onLifecycleObservation is null
            ? null
            : (state, messageId) => onLifecycleObservation(
                new CommandLifecycleObservation(state, messageId, CommandMateriality.Unknown));
        return RecordDispatch(command, callback);
    }

    private Task<CommandResult> RecordDispatch<TCommand>(
        TCommand command,
        Action<CommandLifecycleState, string?>? onLifecycleChange)
        where TCommand : class
    {
        _ = Interlocked.Increment(ref _dispatchCount);
        _dispatched.Enqueue(command);

        string messageId = ReadStringProperty(command, "MessageId") ?? FallbackMessageId;
        string correlationId = ReadStringProperty(command, "CorrelationId") ?? FallbackCorrelationId;
        onLifecycleChange?.Invoke(CommandLifecycleState.Syncing, messageId);
        if (CompleteSynchronously)
        {
            onLifecycleChange?.Invoke(CommandLifecycleState.Confirmed, messageId);
        }

        return Task.FromResult(new CommandResult(messageId, CommandResultStatus.Accepted, correlationId));
    }

    private static string? ReadStringProperty<TCommand>(TCommand command, string propertyName)
        where TCommand : class
    {
        string? value = command.GetType().GetProperty(propertyName)?.GetValue(command) as string;
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
