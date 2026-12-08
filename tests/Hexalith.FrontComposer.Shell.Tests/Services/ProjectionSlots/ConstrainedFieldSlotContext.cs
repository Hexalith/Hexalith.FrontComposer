namespace Hexalith.FrontComposer.Shell.Tests.Services.ProjectionSlots;

/// <summary>
/// Test generic slot context definition with class and struct generic constraints for
/// verifying fail-soft <see cref="Type.MakeGenericType(Type[])"/> constraint handling.
/// </summary>
/// <typeparam name="TProjection">Reference-type projection argument.</typeparam>
/// <typeparam name="TField">Value-type field argument.</typeparam>
internal sealed class ConstrainedFieldSlotContext<TProjection, TField>
    where TProjection : class
    where TField : struct
{
}
