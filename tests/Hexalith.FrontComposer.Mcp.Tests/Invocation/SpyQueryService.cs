using System.Collections.Concurrent;

using Hexalith.FrontComposer.Contracts.Communication;

namespace Hexalith.FrontComposer.Mcp.Tests.Invocation;

/// <summary>
/// Projection query service spy recording every <see cref="IQueryService.QueryAsync{T}"/> invocation.
/// </summary>
internal sealed class SpyQueryService : IQueryService
{
    private readonly ConcurrentQueue<QueryRequest> _requests = new();
    private int _queryCount;

    /// <summary>Gets the number of query executions observed.</summary>
    internal int QueryCount => Volatile.Read(ref _queryCount);

    /// <summary>Gets the captured query requests in observation order.</summary>
    internal IReadOnlyList<QueryRequest> CapturedRequests => _requests.ToArray();

    /// <summary>Resets recorded query counts and captured requests.</summary>
    internal void Reset()
    {
        Interlocked.Exchange(ref _queryCount, 0);
        while (_requests.TryDequeue(out _))
        {
        }
    }

    /// <inheritdoc />
    public Task<QueryResult<T>> QueryAsync<T>(QueryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        _ = Interlocked.Increment(ref _queryCount);
        _requests.Enqueue(request);

        if (typeof(T) == typeof(SpyInvoiceProjection))
        {
            object[] items = [new SpyInvoiceProjection { Number = "INV-100", Amount = 42 }];
            return Task.FromResult(new QueryResult<T>(items.Cast<T>().ToArray(), 1, null));
        }

        return Task.FromResult(new QueryResult<T>([], 0, null));
    }
}
