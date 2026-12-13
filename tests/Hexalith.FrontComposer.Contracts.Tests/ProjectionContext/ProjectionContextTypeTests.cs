using System.Collections.Immutable;
using System.Reflection;

using Shouldly;

using Xunit;

using ProjectionContextRecord = Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext;

namespace Hexalith.FrontComposer.Contracts.Tests.ProjectionContext;

/// <summary>
/// Story 4-1 T3.12 / C2 — documentation gate for the
/// <see cref="Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext"/> shape
/// inherited from Story 2-2 D27.
/// </summary>
/// <remarks>
/// <para>The original story text expected a <c>readonly record struct</c> shape so the
/// per-row cascade (D14) would be allocation-free. Story 2-2 actually shipped
/// <see cref="Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext"/> as a
/// <c>sealed record</c> (class) — value-equatable via record semantics (so the
/// <c>IsFixed="true"</c> cascade still suppresses unnecessary re-renders) but one
/// allocation per row per render pass rather than zero.</para>
/// <para>Per D14 guidance: 4-1 does NOT change the Story 2-2 contract. The
/// <c>IsFixed="true"</c> cascade is still correct; the allocation cost is acceptable
/// for v1. A Story 2-2 follow-up is filed under Known Gaps to convert
/// <see cref="Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext"/> to a
/// <c>readonly record struct</c> once Story 4.4 virtualization has profiled the actual
/// per-row cost. This test documents that state so a future drift toward a mutable
/// class is caught.</para>
/// </remarks>
public class ProjectionContextTypeTests {
    [Fact]
    public void IsValueEquatableViaRecordSemantics() {
        // Records (class or struct) provide structural equality.
        Type t = typeof(Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext);
        bool hasEqualityContract = t.GetProperty(
            "EqualityContract",
            BindingFlags.NonPublic | BindingFlags.Instance) is not null;

        hasEqualityContract.ShouldBeTrue(
            "ProjectionContext must preserve record semantics for structural equality — see Story 4-1 D14.");
    }

    [Fact]
    public void IsSealedToProhibitSubclassing() =>
        // Story 2-2 D27 — the cascading-parameter shape is frozen; adopter subclassing
        // would break value equality invariants and the incremental cache contract.
        typeof(Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext).IsSealed.ShouldBeTrue();

    [Fact]
    public void CurrentShapeIsSealedRecordClassNotStruct_DocumentsDeferralToStory2_2Followup() {
        // Story 4-1 T3.12 — documents the current Story 2-2 shape for Story 4-1's dev
        // agent. Expected state: ProjectionContext is a sealed record (reference type).
        // A follow-up may convert it to readonly record struct; the D14 cascade is
        // correct under either shape.
        Type t = typeof(Hexalith.FrontComposer.Contracts.Rendering.ProjectionContext);
        t.IsValueType.ShouldBeFalse(
            "ProjectionContext is currently a sealed record (class). If this ever becomes a "
            + "struct, update Story 4-1 D14 to celebrate the zero-allocation cascade.");
    }

    [Fact]
    public void ProjectionContext_IdenticalFieldsInDistinctDictionaries_AreStructurallyEqualWithMatchingHashCode()
    {
        ImmutableDictionary<string, object?> firstFields = ImmutableDictionary<string, object?>.Empty
            .Add("Name", "Alpha")
            .Add("Count", 42);
        ImmutableDictionary<string, object?> secondFields = ImmutableDictionary<string, object?>.Empty
            .Add("Name", "Alpha")
            .Add("Count", 42);

        ProjectionContextRecord first = new("Counter.Domain.CounterProjection", "Counter", "agg-1", firstFields);
        ProjectionContextRecord second = new("Counter.Domain.CounterProjection", "Counter", "agg-1", secondFields);

        ReferenceEquals(first.Fields, second.Fields).ShouldBeFalse();
        first.Equals(second).ShouldBeTrue();
        second.Equals(first).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        (first == second).ShouldBeTrue();
        (first != second).ShouldBeFalse();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void ProjectionContext_IdenticalFieldsInsertedInDifferentOrder_AreEqualWithMatchingHashCode()
    {
        ImmutableDictionary<string, object?> firstFields = ImmutableDictionary<string, object?>.Empty
            .Add("Alpha", 1)
            .Add("Beta", "two")
            .Add("Gamma", true);
        ImmutableDictionary<string, object?> secondFields = ImmutableDictionary<string, object?>.Empty
            .Add("Gamma", true)
            .Add("Alpha", 1)
            .Add("Beta", "two");

        ProjectionContextRecord first = new("Counter.Domain.CounterProjection", "Counter", "agg-1", firstFields);
        ProjectionContextRecord second = new("Counter.Domain.CounterProjection", "Counter", "agg-1", secondFields);

        first.Equals(second).ShouldBeTrue();
        second.Equals(first).ShouldBeTrue();
        (first == second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void ProjectionContext_NullFieldValues_DistinguishNullFromNonNullAndMissingKey()
    {
        ProjectionContextRecord nullFieldFirst = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty.Add("Optional", null));
        ProjectionContextRecord nullFieldSecond = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty.Add("Optional", null));
        ProjectionContextRecord nonNullField = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty.Add("Optional", "value"));
        ProjectionContextRecord missingKey = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty);
        ProjectionContextRecord differentNullKey = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty.Add("Other", null));

        nullFieldFirst.Equals(nullFieldSecond).ShouldBeTrue();
        nullFieldSecond.Equals(nullFieldFirst).ShouldBeTrue();
        nullFieldFirst.GetHashCode().ShouldBe(nullFieldSecond.GetHashCode());

        nullFieldFirst.Equals(nonNullField).ShouldBeFalse();
        nonNullField.Equals(nullFieldFirst).ShouldBeFalse();
        nullFieldFirst.Equals(missingKey).ShouldBeFalse();
        missingKey.Equals(nullFieldFirst).ShouldBeFalse();
        nullFieldFirst.Equals(differentNullKey).ShouldBeFalse();
        differentNullKey.Equals(nullFieldFirst).ShouldBeFalse();
    }

    [Fact]
    public void ProjectionContext_DifferentFieldsCountsKeysOrValues_CompareUnequal()
    {
        ProjectionContextRecord baseline = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty.Add("Count", 1));
        ProjectionContextRecord extraEntry = baseline with
        {
            Fields = ImmutableDictionary<string, object?>.Empty.Add("Count", 1).Add("Extra", 2),
        };
        ProjectionContextRecord differentKey = baseline with
        {
            Fields = ImmutableDictionary<string, object?>.Empty.Add("Total", 1),
        };
        ProjectionContextRecord differentValue = baseline with
        {
            Fields = ImmutableDictionary<string, object?>.Empty.Add("Count", 2),
        };
        ProjectionContextRecord differentValueType = baseline with
        {
            Fields = ImmutableDictionary<string, object?>.Empty.Add("Count", "1"),
        };

        baseline.Equals(extraEntry).ShouldBeFalse();
        extraEntry.Equals(baseline).ShouldBeFalse();
        (baseline != extraEntry).ShouldBeTrue();

        baseline.Equals(differentKey).ShouldBeFalse();
        differentKey.Equals(baseline).ShouldBeFalse();
        (baseline == differentKey).ShouldBeFalse();

        baseline.Equals(differentValue).ShouldBeFalse();
        differentValue.Equals(baseline).ShouldBeFalse();

        baseline.Equals(differentValueType).ShouldBeFalse();
        differentValueType.Equals(baseline).ShouldBeFalse();
    }

    [Fact]
    public void ProjectionContext_DifferentScalarPropertiesWithIdenticalFields_CompareUnequal()
    {
        ImmutableDictionary<string, object?> sharedFields = ImmutableDictionary<string, object?>.Empty
            .Add("Count", 7);
        ProjectionContextRecord baseline = new("Counter.Domain.CounterProjection", "Counter", "agg-1", sharedFields);
        ProjectionContextRecord differentType = baseline with { ProjectionTypeFqn = "Counter.Domain.OtherProjection" };
        ProjectionContextRecord differentContext = baseline with { BoundedContext = "Orders" };
        ProjectionContextRecord differentAggregate = baseline with { AggregateId = "agg-2" };
        ProjectionContextRecord differentAggregateCase = baseline with { AggregateId = "AGG-1" };
        ProjectionContextRecord nullAggregate = baseline with { AggregateId = null };

        baseline.Equals(differentType).ShouldBeFalse();
        differentType.Equals(baseline).ShouldBeFalse();

        baseline.Equals(differentContext).ShouldBeFalse();
        differentContext.Equals(baseline).ShouldBeFalse();

        baseline.Equals(differentAggregate).ShouldBeFalse();
        differentAggregate.Equals(baseline).ShouldBeFalse();

        baseline.Equals(differentAggregateCase).ShouldBeFalse();
        differentAggregateCase.Equals(baseline).ShouldBeFalse();

        baseline.Equals(nullAggregate).ShouldBeFalse();
        nullAggregate.Equals(baseline).ShouldBeFalse();
    }

    [Fact]
    public void ProjectionContext_WithExpressionUpdatingFields_PreservesStructuralEqualitySemantics()
    {
        ProjectionContextRecord original = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            "agg-1",
            ImmutableDictionary<string, object?>.Empty.Add("Count", 10).Add("Label", "Ready"));

        ProjectionContextRecord withEquivalentFields = original with
        {
            Fields = ImmutableDictionary<string, object?>.Empty.Add("Label", "Ready").Add("Count", 10),
        };
        ProjectionContextRecord withUpdatedField = original with
        {
            Fields = original.Fields.SetItem("Count", 11),
        };
        ProjectionContextRecord restored = withUpdatedField with
        {
            Fields = withUpdatedField.Fields.SetItem("Count", 10),
        };

        original.Equals(withEquivalentFields).ShouldBeTrue();
        withEquivalentFields.GetHashCode().ShouldBe(original.GetHashCode());
        original.Equals(withUpdatedField).ShouldBeFalse();
        (original != withUpdatedField).ShouldBeTrue();
        original.Equals(restored).ShouldBeTrue();
        restored.GetHashCode().ShouldBe(original.GetHashCode());
    }

    [Fact]
    public void ProjectionContext_NullAndSelfEquality_FollowEquatableContract()
    {
        ProjectionContextRecord context = new(
            "Counter.Domain.CounterProjection",
            "Counter",
            null,
            ImmutableDictionary<string, object?>.Empty.Add("Count", 1));
        ProjectionContextRecord? nullContext = null;

        context.Equals(nullContext).ShouldBeFalse();
        context.Equals((object?)null).ShouldBeFalse();
        context.Equals("not-a-projection-context").ShouldBeFalse();
        (context == nullContext).ShouldBeFalse();
        (nullContext == context).ShouldBeFalse();
        (context != nullContext).ShouldBeTrue();

        ProjectionContextRecord sameReference = context;
        context.Equals(sameReference).ShouldBeTrue();
        context.Equals((object)sameReference).ShouldBeTrue();
        (context == sameReference).ShouldBeTrue();
        (context != sameReference).ShouldBeFalse();
    }

    [Fact]
    public void ProjectionContext_FieldsAcrossKeyComparers_UseSymmetricOrdinalEquality()
    {
        ImmutableDictionary<string, object?> ordinal = ImmutableDictionary<string, object?>.Empty
            .Add("Name", "Active");
        ImmutableDictionary<string, object?> caseInsensitiveSameCase = ImmutableDictionary
            .Create<string, object?>(StringComparer.OrdinalIgnoreCase)
            .Add("Name", "Active");
        ImmutableDictionary<string, object?> caseInsensitiveDifferentCase = ImmutableDictionary
            .Create<string, object?>(StringComparer.OrdinalIgnoreCase)
            .Add("name", "Active");

        ProjectionContextRecord original = new("Counter.Domain.CounterProjection", "Counter", "agg-1", ordinal);
        ProjectionContextRecord equivalent = original with { Fields = caseInsensitiveSameCase };
        ProjectionContextRecord differentKeyCasing = original with { Fields = caseInsensitiveDifferentCase };

        original.Equals(equivalent).ShouldBeTrue();
        equivalent.Equals(original).ShouldBeTrue();
        original.GetHashCode().ShouldBe(equivalent.GetHashCode());

        original.Equals(differentKeyCasing).ShouldBeFalse();
        differentKeyCasing.Equals(original).ShouldBeFalse();
        equivalent.Equals(differentKeyCasing).ShouldBeFalse();
        differentKeyCasing.Equals(equivalent).ShouldBeFalse();
    }

    [Fact]
    public void ProjectionContext_FieldsWithDuplicateOrdinalKeys_PreservesMultiplicityAndNulls()
    {
        ImmutableDictionary<string, object?> repeatedKey = ImmutableDictionary
            .Create<string, object?>(ReferenceEqualityComparer.Instance)
            .Add(new string('N', 1), 1)
            .Add(new string('N', 1), null);
        ImmutableDictionary<string, object?> repeatedKeyReversed = ImmutableDictionary
            .Create<string, object?>(ReferenceEqualityComparer.Instance)
            .Add(new string('N', 1), null)
            .Add(new string('N', 1), 1);
        ImmutableDictionary<string, object?> repeatedKeyDifferentMultiplicity = ImmutableDictionary
            .Create<string, object?>(ReferenceEqualityComparer.Instance)
            .Add(new string('N', 1), 1)
            .Add(new string('N', 1), 1);
        ImmutableDictionary<string, object?> distinctKeys = ImmutableDictionary<string, object?>.Empty
            .Add("N", 1)
            .Add("Other", null);

        ProjectionContextRecord original = new("Counter.Domain.CounterProjection", "Counter", "agg-1", repeatedKey);
        ProjectionContextRecord equivalent = original with { Fields = repeatedKeyReversed };
        ProjectionContextRecord differentMultiplicity = original with { Fields = repeatedKeyDifferentMultiplicity };
        ProjectionContextRecord differentShape = original with { Fields = distinctKeys };

        original.Fields.Count.ShouldBe(2);
        original.Equals(equivalent).ShouldBeTrue();
        equivalent.Equals(original).ShouldBeTrue();
        original.GetHashCode().ShouldBe(equivalent.GetHashCode());

        original.Equals(differentMultiplicity).ShouldBeFalse();
        differentMultiplicity.Equals(original).ShouldBeFalse();
        original.Equals(differentShape).ShouldBeFalse();
        differentShape.Equals(original).ShouldBeFalse();
    }
}
