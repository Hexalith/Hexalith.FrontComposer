# Story 12.3 pending-status inventory replay

DW-1446 concerns whether the four row IDs in the [historical Story 12.3
record][story] were actually collected from the ledger. This replay reads the
old ledger directly from Git at story creation, immediately before the first
committed Story 12.3 dispositions, and at story completion. It does not change
the archived record, verify a release, or infer the current state of these rows.

Each snapshot contains 666 unique numbered reconciliation rows. In source
order, each contains `DW-0232`, `DW-0461`, `DW-0465`, and `DW-0469`. Hashing the
IDs extracted from each snapshot, joined by LF without a trailing LF, produces
`sha256:0dab7c485e56f0637271be6e1b6af8c15037e48a209a3886d3e22e7269846702`.
That verifies the historical membership and order. The hash does not cover
contents, dispositions, unnumbered prose, or the exact commands run in May.
For interpretation of the separate disposition totals, see the
[historical reconciliation crosswalk](../../../deferred-work-historical-outcomes.md).

| Snapshot | Source | Why this revision |
| --- | --- | --- |
| Created | [30754960912c2d49641dd813b8ea5e0b65666dc5][created] | Adds the Story 12.3 record and its original inventory expectation. |
| Before dispositions | [3d9b73693076f7b4ff0977d71f9384444428e8d0][before] | Direct parent of the first committed Story 12.3 dispositions (`fd47b9cac8a823da4de144fc31d931911fe6250a`). |
| Done | [431021b1871180bcd4589cf8bd3bb7c19ce8cb2b][done] | Records Story 12.3 as `done` after review. |

## Replay from the repository root

The ordered expectation validates the extracted rows. It is not the fingerprint
input. This check is for the pinned May 2026 legacy bullet format, not a parser
for the live ledger. It ignores the preamble and inline examples that quote
the marker. The four negative controls modify only an in-memory copy.

```bash
run-with-temp python3 - <<'PYCODE'
import hashlib
import re
import subprocess

path = "_bmad-output/implementation-artifacts/deferred-work.md"
commits = {
    "created": "30754960912c2d49641dd813b8ea5e0b65666dc5",
    "before dispositions": "3d9b73693076f7b4ff0977d71f9384444428e8d0",
    "done": "431021b1871180bcd4589cf8bd3bb7c19ce8cb2b",
}
expected = ("DW-0232", "DW-0461", "DW-0465", "DW-0469")
expected_digest = "0dab7c485e56f0637271be6e1b6af8c15037e48a209a3886d3e22e7269846702"
marker_start = re.compile(r"(?<!`)Reconciliation: Row:")
marker = re.compile(r"Reconciliation: Row: (DW-[0-9]{4});")

def inventory(lines):
    first = next((i for i, line in enumerate(lines) if line.startswith("## Deferred from:")), None)
    if first is None:
        raise ValueError("missing detailed ledger sections")
    seen = set()
    targets = []
    for i, line in enumerate(lines[first:], start=first):
        starts = list(marker_start.finditer(line)) if line.startswith("- ") else []
        if not starts:
            continue
        row = marker.match(line, starts[0].start())
        if len(starts) != 1 or row is None:
            raise ValueError(f"malformed row marker at line {i + 1}")
        row_id = row[1]
        if row_id in seen:
            raise ValueError(f"duplicate row: {row_id}")
        seen.add(row_id)
        if row_id in expected:
            targets.append((row_id, i))
    if missing := set(expected) - seen:
        raise ValueError(f"missing target rows: {', '.join(sorted(missing))}")
    if tuple(row_id for row_id, _ in targets) != expected:
        raise ValueError("reordered target rows")
    return len(seen), targets

for label, commit in commits.items():
    lines = subprocess.check_output(
        ["git", "--no-replace-objects", "show", f"{commit}:{path}"], encoding="utf-8"
    ).splitlines()
    count, targets = inventory(lines)
    digest = hashlib.sha256("\n".join(row_id for row_id, _ in targets).encode("ascii")).hexdigest()
    if count != 666 or digest != expected_digest:
        raise ValueError(f"{label}: unexpected count or digest: {count}, {digest}")
    print(f"{label}: {count} unique rows, sha256:{digest}")

first, second = targets[0][1], targets[1][1]  # Completed snapshot.
malformed = lines.copy()
malformed[first] = malformed[first].replace("Reconciliation: Row: DW-0232;", "Reconciliation: Row: DW-023X;")
reordered = lines.copy()
reordered[first], reordered[second] = reordered[second], reordered[first]
for label, mutation in {
    "missing": lines[:first] + lines[first + 1:],
    "duplicate": lines + [lines[first]],
    "malformed": malformed,
    "reordered": reordered,
}.items():
    try:
        inventory(mutation)
    except ValueError as exc:
        if not str(exc).startswith(label):
            raise
        print(f"negative control rejected: {exc}")
    else:
        raise RuntimeError(f"negative control did not reject {label}")
PYCODE
```

[story]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/431021b1871180bcd4589cf8bd3bb7c19ce8cb2b/_bmad-output/implementation-artifacts/12-3-eventstore-pending-command-provider-release-gate.md#release-gate-inventory
[created]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/30754960912c2d49641dd813b8ea5e0b65666dc5/_bmad-output/implementation-artifacts/deferred-work.md
[before]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/3d9b73693076f7b4ff0977d71f9384444428e8d0/_bmad-output/implementation-artifacts/deferred-work.md
[done]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/431021b1871180bcd4589cf8bd3bb7c19ce8cb2b/_bmad-output/implementation-artifacts/deferred-work.md
