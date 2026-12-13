---
title: 'Add structural equality and order-independent hash code for ProjectionContext.Fields (DW-1126)'
type: fix
ticket: 'DW-1126'
created: '2026-12-13'
status: built
baseline_revision: '080ab7edade13289134087625e09c4133d6df9d6'
route: oneshot
route_source: auto
risk: low
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['AGENTS.md', '_bmad-output/initiative-frontcomposer/deferred-work.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `ProjectionContext` is a `sealed record` whose `Fields` property is typed as `IImmutableDictionary<string, object?>`. Because `IImmutableDictionary<TKey, TValue>` uses reference equality by default, the compiler-synthesized record equality treats two `ProjectionContext` instances with logically identical `Fields` stored in distinct dictionary instances as unequal (DW-1126), deviating from the sibling `GridViewSnapshot` contract in the same namespace.

**Approach:** Override structural equality on `ProjectionContext` following the `GridViewSnapshot` pattern while supporting nullable `object?` values across both `net11.0` and `netstandard2.0`:
1. Implement `public bool Equals(ProjectionContext? other)` with null/reference fast paths, `StringComparison.Ordinal` comparison for `ProjectionTypeFqn`, `BoundedContext`, and `AggregateId`, and structural comparison of `Fields`.
2. In `FieldsEqual`, fast-path reference equality, count mismatch, and empty dictionaries; for ordinal-keyed `ImmutableDictionary<string, object?>` instances compare via `TryGetValue` and `EqualityComparer<object?>.Default`; for non-ordinal or custom `IImmutableDictionary` implementations compare stored `(key, value)` entries symmetrically with `StringComparer.Ordinal` keys and `EqualityComparer<object?>.Default` values while preserving duplicate-key multiplicity.
3. Implement `public override int GetHashCode()` using `netstandard2.0`-compatible unchecked integer hashing with ordinal string hashes and an order-independent commutative accumulator over `Fields` entries (handling `null` values safely).
4. Add focused regression tests in `ProjectionContextTypeTests` covering distinct dictionaries, insertion-order independence, null values vs missing keys, mismatched counts/keys/values/scalars, `with` expressions, null/self equality, cross-comparer symmetry, and duplicate ordinal keys.

</frozen-after-approval>

## Code Map

- `src/Hexalith.FrontComposer.Contracts/Rendering/ProjectionContext.cs` (multi-targets `net11.0;netstandard2.0`, zero public API additions beyond overriding synthesized record `Equals`/`GetHashCode`):
  - Documented structural equality semantics in `<remarks>` on `ProjectionContext`.
  - Implemented `Equals(ProjectionContext? other)` and `override int GetHashCode()` with `/// <inheritdoc />` XML docs.
  - Added private helpers `FieldsEqual`, `HasOrdinalFieldKeys`, and `FieldsEqualByEntries` for symmetric ordinal-key / default-value structural comparison across both standard and custom `IImmutableDictionary<string, object?>` comparers.
- `tests/Hexalith.FrontComposer.Contracts.Tests/ProjectionContext/ProjectionContextTypeTests.cs`:
  - Added 9 focused regression tests:
    - `ProjectionContext_IdenticalFieldsInDistinctDictionaries_AreStructurallyEqualWithMatchingHashCode`
    - `ProjectionContext_IdenticalFieldsInsertedInDifferentOrder_AreEqualWithMatchingHashCode`
    - `ProjectionContext_NullFieldValues_DistinguishNullFromNonNullAndMissingKey`
    - `ProjectionContext_DifferentFieldsCountsKeysOrValues_CompareUnequal`
    - `ProjectionContext_DifferentScalarPropertiesWithIdenticalFields_CompareUnequal`
    - `ProjectionContext_WithExpressionUpdatingFields_PreservesStructuralEqualitySemantics`
    - `ProjectionContext_NullAndSelfEquality_FollowEquatableContract`
    - `ProjectionContext_FieldsAcrossKeyComparers_UseSymmetricOrdinalEquality`
    - `ProjectionContext_FieldsWithDuplicateOrdinalKeys_PreservesMultiplicityAndNulls`

## Review Triage Log

- Self-review verified:
  1. Equality is reflexive, symmetric, and transitive across identical/distinct dictionaries, insertion orders, null values, scalar properties, `Ordinal` vs `OrdinalIgnoreCase` key comparers, and `ReferenceEqualityComparer` duplicate ordinal keys.
  2. `GetHashCode()` satisfies the hash-code contract (`a.Equals(b)` implies `a.GetHashCode() == b.GetHashCode()`) using `unchecked` commutative entry-hash accumulation plus `Fields.Count` and handles `null` values without triggering nullable warnings on `net11.0` or missing APIs on `netstandard2.0`.
  3. Zero new public API symbols were introduced (only overriding record-synthesized `Equals(ProjectionContext?)` and `GetHashCode()` with `/// <inheritdoc />` satisfying CS1591).
  4. All modified/created files use pure CRLF line endings, zero UTF-8 BOMs, Allman braces on new code, and build with `0 Warning(s), 0 Error(s)` on both `net11.0` and `netstandard2.0`.
  5. Note for coordinator: 9 new underscore-named test methods (`Subject_Scenario_Expectation`) were added to `ProjectionContextTypeTests.cs`; re-seal `_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json` after staging in the coordinating commit.

## Verification

- `dotnet build src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj --configuration Release`: `0 Warning(s), 0 Error(s)` (`net11.0` and `netstandard2.0`).
- `dotnet build tests/Hexalith.FrontComposer.Contracts.Tests/Hexalith.FrontComposer.Contracts.Tests.csproj --configuration Release`: `0 Warning(s), 0 Error(s)`.
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.Tests -class Hexalith.FrontComposer.Contracts.Tests.ProjectionContext.ProjectionContextTypeTests`: `12/12` passed (`0` errors, `0` failed, `0` skipped, `0.100s`).
- `DiffEngine_Disabled=true ./tests/Hexalith.FrontComposer.Contracts.Tests/bin/Release/net11.0/Hexalith.FrontComposer.Contracts.Tests`: `294/294` passed (`0` errors, `0` failed, `0` skipped, `19.638s`, including `Cs1591DocumentationPolicyTests` and `ContractsPackageBoundaryTests`).
