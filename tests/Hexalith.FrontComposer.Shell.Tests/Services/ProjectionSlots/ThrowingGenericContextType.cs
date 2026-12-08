using System.Reflection;

using Hexalith.FrontComposer.Contracts.Rendering;

namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Generic context type delegator whose <see cref="MakeGenericType(Type[])"/> throws a
/// caller-supplied exception for testing defensive reflection error handling.
/// </summary>
internal sealed class ThrowingGenericContextType : TypeDelegator
{
    private readonly Func<Exception> _exceptionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThrowingGenericContextType"/> class.
    /// </summary>
    /// <param name="exceptionFactory">Factory producing the exception thrown by <see cref="MakeGenericType(Type[])"/>.</param>
    public ThrowingGenericContextType(Func<Exception> exceptionFactory)
        : base(typeof(FieldSlotContext<,>))
    {
        ArgumentNullException.ThrowIfNull(exceptionFactory);
        _exceptionFactory = exceptionFactory;
    }

    /// <inheritdoc />
    public override bool IsGenericTypeDefinition => typeImpl.IsGenericTypeDefinition;

    /// <inheritdoc />
    public override Type[] GetGenericArguments() => typeImpl.GetGenericArguments();

    /// <inheritdoc />
    public override Type MakeGenericType(params Type[] typeArguments)
        => throw _exceptionFactory();
}
