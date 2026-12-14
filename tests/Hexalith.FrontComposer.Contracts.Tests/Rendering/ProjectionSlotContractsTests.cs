using System.Linq.Expressions;
using System.Reflection;

using Hexalith.FrontComposer.Contracts.Diagnostics;
using Hexalith.FrontComposer.Contracts.Rendering;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Contracts.Tests.Rendering;

public sealed class ProjectionSlotContractsTests {
    private const string ExpectedHfc1038HelpLink = "https://hexalith.github.io/FrontComposer/diagnostics/HFC1038";

    [Fact]
    public void ProjectionSlotContractVersion_Current_PacksMajorMinorBuild() {
        ProjectionSlotContractVersion.Current.ShouldBe(1_000_000);
        ProjectionSlotContractVersion.Current.ShouldBe(
            (ProjectionSlotContractVersion.Major * 1_000_000)
            + (ProjectionSlotContractVersion.Minor * 1_000)
            + ProjectionSlotContractVersion.Build);
    }

    [Fact]
    public void ProjectionSlotDescriptor_StructuralEqualityAndValidation() {
        ProjectionSlotDescriptor descriptor = new(typeof(Projection), "Priority", typeof(int), null, typeof(string), ProjectionSlotContractVersion.Current);
        ProjectionSlotDescriptor copy = new(typeof(Projection), "Priority", typeof(int), null, typeof(string), ProjectionSlotContractVersion.Current);

        descriptor.ShouldBe(copy);
        _ = Should.Throw<ArgumentException>(() => new ProjectionSlotDescriptor(typeof(Projection), " ", typeof(int), null, typeof(string), 1));
    }

    [Fact]
    public void ProjectionSlotSelector_DirectProperty_ReturnsIdentity()
        => ProjectionSlotSelector.Parse<Projection, int>(projection => projection.Priority)
            .ShouldBe(new ProjectionSlotFieldIdentity("Priority", typeof(int)));

    [Fact]
    public void InvalidProjectionSlotSelectorPublishesCanonicalHelpLink()
    {
        ProjectionSlotSelectorException exception = Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse<Projection, int>(projection => projection.Priority + 1));

        AssertHfc1038Exception(exception);
    }

    [Fact]
    public void ProjectionSlotSelectorRejectsWriteOnlyProperty()
    {
        PropertyInfo realWriteOnly = typeof(SelectorProjection).GetProperty(
            nameof(SelectorProjection.WriteOnly),
            BindingFlags.Instance | BindingFlags.Public)!;
        ParameterExpression realParameter = Expression.Parameter(typeof(SelectorProjection), "projection");
        _ = Should.Throw<ArgumentException>(() => Expression.Lambda<Func<SelectorProjection, string>>(
            Expression.Property(realParameter, realWriteOnly),
            realParameter));

        // Defense in depth: even if a custom PropertyInfo bypasses Expression.Lambda's CanRead check
        // (either missing a getter or reporting CanRead == false at parse time), ParseCore rejects it with HFC1038.
        DelegatingPropertyInfo missingGetterProperty = new(realWriteOnly, canRead: true);
        ParameterExpression missingGetterParam = Expression.Parameter(typeof(SelectorProjection), "projection");
        Expression<Func<SelectorProjection, string>> missingGetterTyped = Expression.Lambda<Func<SelectorProjection, string>>(
            Expression.Property(missingGetterParam, missingGetterProperty),
            missingGetterParam);
        Expression<Func<SelectorProjection, object?>> missingGetterBoxed = Expression.Lambda<Func<SelectorProjection, object?>>(
            Expression.Convert(Expression.Property(missingGetterParam, missingGetterProperty), typeof(object)),
            missingGetterParam);

        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(missingGetterTyped)));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(missingGetterBoxed)));

        PropertyInfo readableProperty = typeof(SelectorProjection).GetProperty(
            nameof(SelectorProjection.ReadOnlyLabel),
            BindingFlags.Instance | BindingFlags.Public)!;
        DelegatingPropertyInfo unreadableProperty = new(readableProperty, canRead: true);
        ParameterExpression unreadableParam = Expression.Parameter(typeof(SelectorProjection), "projection");
        Expression<Func<SelectorProjection, string>> unreadableTyped = Expression.Lambda<Func<SelectorProjection, string>>(
            Expression.Property(unreadableParam, unreadableProperty),
            unreadableParam);
        Expression<Func<SelectorProjection, object?>> unreadableBoxed = Expression.Lambda<Func<SelectorProjection, object?>>(
            Expression.Convert(Expression.Property(unreadableParam, unreadableProperty), typeof(object)),
            unreadableParam);
        unreadableProperty.SetCanRead(false);

        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(unreadableTyped)));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(unreadableBoxed)));
    }

    [Fact]
    public void ProjectionSlotSelectorRejectsPublicPropertyWithNonPublicGetter()
    {
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(SelectorProjection.CreatePrivateGetterSelector())));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(SelectorProjection.CreatePrivateGetterBoxedSelector())));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse<SelectorProjection, string>(projection => projection.InternalGetter)));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse<SelectorProjection>(projection => projection.InternalGetter)));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(DerivedSelectorProjection.CreateProtectedGetterSelector())));
    }

    [Fact]
    public void ProjectionSlotSelectorRejectsNonPublicProperties()
    {
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse<SelectorProjection, int>(projection => projection.InternalValue)));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse<SelectorProjection>(projection => projection.InternalValue)));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(SelectorProjection.CreatePrivatePropertySelector())));
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(DerivedSelectorProjection.CreateProtectedPropertySelector())));
    }

    [Fact]
    public void ProjectionSlotSelectorRejectsExplicitInterfaceImplementationOnClass()
    {
        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse<SelectorProjection, string>(
                projection => ((IExplicitProjectionContract)projection).ExplicitCode)));

        PropertyInfo explicitProperty = typeof(SelectorProjection)
            .GetProperties(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single(static property => property.Name.EndsWith(
                "." + nameof(IExplicitProjectionContract.ExplicitCode),
                StringComparison.Ordinal));
        ParameterExpression parameter = Expression.Parameter(typeof(SelectorProjection), "projection");
        Expression<Func<SelectorProjection, string>> reflectionSelector = Expression.Lambda<Func<SelectorProjection, string>>(
            Expression.Property(parameter, explicitProperty),
            parameter);

        AssertHfc1038Exception(Should.Throw<ProjectionSlotSelectorException>(() =>
            ProjectionSlotSelector.Parse(reflectionSelector)));
    }

    [Fact]
    public void ProjectionSlotSelectorAcceptsPublicReadableGetOnlyInitOnlyInheritedAndInterfaceProperties()
    {
        ProjectionSlotSelector.Parse<DerivedSelectorProjection, string>(projection => projection.ReadOnlyLabel)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(SelectorProjection.ReadOnlyLabel), typeof(string)));
        ProjectionSlotSelector.Parse<DerivedSelectorProjection, int>(projection => projection.InitOnlyPriority)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(SelectorProjection.InitOnlyPriority), typeof(int)));
        ProjectionSlotSelector.Parse<DerivedSelectorProjection, string>(projection => projection.PrivateSetterValue)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(SelectorProjection.PrivateSetterValue), typeof(string)));
        ProjectionSlotSelector.Parse<DerivedSelectorProjection, string>(projection => projection.InheritedTitle)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(BaseSelectorProjection.InheritedTitle), typeof(string)));
        ProjectionSlotSelector.Parse<DerivedSelectorProjection>(projection => projection.InitOnlyPriority)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(SelectorProjection.InitOnlyPriority), typeof(int)));
        ProjectionSlotSelector.Parse<DerivedSelectorProjection, int?>(projection => projection.InitOnlyPriority)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(SelectorProjection.InitOnlyPriority), typeof(int)));
        ProjectionSlotSelector.Parse<IExplicitProjectionContract, string>(projection => projection.ExplicitCode)
            .ShouldBe(new ProjectionSlotFieldIdentity(nameof(IExplicitProjectionContract.ExplicitCode), typeof(string)));
    }

    private static void AssertHfc1038Exception(ProjectionSlotSelectorException exception)
    {
        exception.HelpLink.ShouldBe(ExpectedHfc1038HelpLink);
        exception.Message.ShouldContain(ExpectedHfc1038HelpLink);
        exception.Message.ShouldStartWith(FcDiagnosticIds.HFC1038_ProjectionSlotSelectorInvalid);
    }

    private sealed class DelegatingPropertyInfo(PropertyInfo inner, bool canRead) : PropertyInfo
    {
        private bool _canRead = canRead;

        public void SetCanRead(bool value) => _canRead = value;

        public override PropertyAttributes Attributes => inner.Attributes;

        public override bool CanRead => _canRead;

        public override bool CanWrite => inner.CanWrite;

        public override Type? DeclaringType => inner.DeclaringType;

        public override string Name => inner.Name;

        public override Type PropertyType => inner.PropertyType;

        public override Type? ReflectedType => inner.ReflectedType;

        public override MethodInfo[] GetAccessors(bool nonPublic) => inner.GetAccessors(nonPublic);

        public override object[] GetCustomAttributes(bool inherit) => inner.GetCustomAttributes(inherit);

        public override object[] GetCustomAttributes(Type attributeType, bool inherit) => inner.GetCustomAttributes(attributeType, inherit);

        public override MethodInfo? GetGetMethod(bool nonPublic) => inner.GetGetMethod(nonPublic);

        public override ParameterInfo[] GetIndexParameters() => inner.GetIndexParameters();

        public override MethodInfo? GetSetMethod(bool nonPublic) => inner.GetSetMethod(nonPublic);

        public override object? GetValue(object? obj, BindingFlags invokeAttr, Binder? binder, object?[]? index, System.Globalization.CultureInfo? culture)
            => inner.GetValue(obj, invokeAttr, binder, index, culture);

        public override bool IsDefined(Type attributeType, bool inherit) => inner.IsDefined(attributeType, inherit);

        public override void SetValue(object? obj, object? value, BindingFlags invokeAttr, Binder? binder, object?[]? index, System.Globalization.CultureInfo? culture)
            => inner.SetValue(obj, value, invokeAttr, binder, index, culture);
    }

    public sealed record Projection(int Priority);

    public interface IExplicitProjectionContract
    {
        string ExplicitCode { get; }
    }

    public class BaseSelectorProjection
    {
        public string InheritedTitle { get; init; } = "Base";
    }

    public class SelectorProjection : BaseSelectorProjection, IExplicitProjectionContract
    {
        private string _writeOnly = string.Empty;

        public string ReadOnlyLabel => _writeOnly;

        public int InitOnlyPriority { get; init; }

        public string PrivateSetterValue { get; private set; } = "Readable";

        public string WriteOnly
        {
            set => _writeOnly = value;
        }

        public string PrivateGetter { private get; set; } = "Secret";

        public string InternalGetter { internal get; set; } = "Internal";

        public string ProtectedGetter { protected get; set; } = "Protected";

        internal int InternalValue { get; init; }

        protected int ProtectedValue { get; init; }

        private int PrivateValue { get; init; }

        string IExplicitProjectionContract.ExplicitCode => PrivateSetterValue;

        public static Expression<Func<SelectorProjection, string>> CreatePrivateGetterSelector()
            => projection => projection.PrivateGetter;

        public static Expression<Func<SelectorProjection, object?>> CreatePrivateGetterBoxedSelector()
            => projection => projection.PrivateGetter;

        public static Expression<Func<SelectorProjection, int>> CreatePrivatePropertySelector()
            => projection => projection.PrivateValue;
    }

    public sealed class DerivedSelectorProjection : SelectorProjection
    {
        public static Expression<Func<DerivedSelectorProjection, string>> CreateProtectedGetterSelector()
            => projection => projection.ProtectedGetter;

        public static Expression<Func<DerivedSelectorProjection, int>> CreateProtectedPropertySelector()
            => projection => projection.ProtectedValue;
    }
}
