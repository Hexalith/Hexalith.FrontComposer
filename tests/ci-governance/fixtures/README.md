# Release readiness fixtures

`release-readiness-cases.json` gives the offline `classify-fixtures` command a shared
`base_evidence` object and optional overrides for each case. Omitting `override` or
passing `{}` at the override root preserves the whole base. Within an override,
non-empty objects merge recursively, `null` retains the inherited value, and an
explicit `{}` replaces the inherited value with an empty object. Arrays overlay by
index, retaining untargeted base elements. An explicit `[]` clears an array.

Set an object member to exactly `{"$delete": true}` to remove it. Removal is a no-op
if the member is absent. The marker is recognized only as an override object member's
value, and does not remove a list element. For example, this leaves all other evidence
intact while removing one required check and replacing a separate object with `{}`.

```json
{
  "override": {
    "checks": {"test_count": {"$delete": true}},
    "approval": {}
  }
}
```

This syntax is fixture-only. The ordinary `classify-release --evidence` command
reads input JSON as-is and does not expand fixture overrides.

## Sealed manifest fixtures

`release-manifest-structure-valid.json` is a historical v2 fixture for
`verify-manifest --no-root`. Its seal is valid, but its helper SHA-256 and other
evidence values are synthetic. It cannot verify against a live repository or
authorize publication.

For live verification tests, `../stage_release_state.py publish` stages a
self-contained repository with artifacts and re-seals the manifest with the
running helper's actual version and byte digest. The v2 round-trip tests in
`../../eng/test_release_evidence_v2.py` also construct and seal their own live
fixture.
