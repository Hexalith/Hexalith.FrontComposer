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
