# Historical reconciliation outcome vocabulary

Use this crosswalk when reading the aggregate Reconciliation Summary in the
[Story 12.3 ledger snapshot](https://github.com/Hexalith/Hexalith.FrontComposer/blob/fd47b9cac8a823da4de144fc31d931911fe6250a/_bmad-output/implementation-artifacts/deferred-work.md#reconciliation-summary).
It explains DW-1452 without rewriting the historical evidence. The [live ledger](deferred-work.md)
still owns each item's current status and any decision to implement or close it.

| Primary historical row marker | Aggregate bucket | Rows in the snapshot |
| --- | --- | ---: |
| `Final classification YYYY-MM-DD: accepted-with-risk` | `accepted-constraint` | 62 |
| `Final classification YYYY-MM-DD: accepted-constraint` | `accepted-constraint` | 38 |
| `Accepted constraint YYYY-MM-DD` | `accepted-constraint` | 50 |

An `accepted-with-risk` row contributes once to the aggregate acceptance bucket,
not to both an acceptance bucket and a risk bucket. Preserve its original label,
owner, rationale, and revalidation trigger when reporting an individual row. Only
the primary marker immediately after `Reconciliation: Row: DW-####;` selects a
bucket. For example, `DW-0205` has a dated `accepted-with-risk` marker, while
`DW-0476` has an older `Accepted constraint` marker followed by a secondary
`Disposition: accepted-with-risk` note. Both count once, in different rows of the
crosswalk above. Prose summaries do not count as rows.

The snapshot's printed table reports **147 accepted** and **379 split** rows.
Replaying unique primary markers produces **150 accepted** and **376 split**
rows. Both pairs total 526 inside the same 666-row inventory. The difference is
not a separate classification for those 62 rows. The printed figures are
preserved as historical evidence, not treated as marker-derived totals or used
as a basis to reclassify any current item.

## Replay the pinned snapshot

Run this from a checkout with the historical Git object available. The command
reads via `git show` and does not edit the source or ledger.

```bash
python3 - <<'PYCODE'
from collections import Counter
import re
import subprocess

source = "fd47b9cac8a823da4de144fc31d931911fe6250a:_bmad-output/implementation-artifacts/deferred-work.md"
ledger = subprocess.check_output(["git", "show", source], text=True, encoding="utf-8")
summary, entries = ledger.split("\n## Deferred from:", 1)
rows = re.findall(r"(?m)^- .*?Reconciliation: Row: (DW-\d{4}); ([^;\r\n]+);", entries)
assert len(rows) == len({row_id for row_id, _ in rows}) == 666

patterns = {
    "accepted-with-risk": r"Final classification \d{4}-\d{2}-\d{2}: accepted-with-risk",
    "final accepted-constraint": r"Final classification \d{4}-\d{2}-\d{2}: accepted-constraint",
    "older Accepted constraint": r"Accepted constraint \d{4}-\d{2}-\d{2}",
    "split-to-named-story": r"Final classification \d{4}-\d{2}-\d{2}: split-to-named-story|Split(?: to .+)? \d{4}-\d{2}-\d{2}",
}
counts = Counter()
for row_id, primary in rows:
    matches = [label for label, pattern in patterns.items() if re.fullmatch(pattern, primary)]
    assert len(matches) <= 1, row_id
    counts.update(matches)
assert counts == {
    "accepted-with-risk": 62,
    "final accepted-constraint": 38,
    "older Accepted constraint": 50,
    "split-to-named-story": 376,
}, counts
assert "| `accepted-constraint` | 147 |" in summary
assert "| `split-to-named-story` | 379 |" in summary
print("666 distinct rows. Accepted: 62 + 38 + 50 = 150; split: 376. Printed: 147 and 379.")
PYCODE
```
