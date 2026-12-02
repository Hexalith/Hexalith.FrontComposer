---
title: 'DW-1515'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A flat list of evidence references cannot tell release-evidence consumers which stakeholder roles have signed, what they signed, or which roles are still pending.

**Approach:** Add structured per-gate sign-off records to the accessibility evidence pack. Preserve the flat references for existing consumers and preserve the historical blocked classification and absence of stakeholder approval.

</frozen-after-approval>

## Implementation Notes

The pack's Stakeholder Acceptance table supplies the four gate IDs, canonical role labels, and intended scope. There is no repository checker or release consumer for the flat sign-off field.

The YAML now records one structured entry per canonical stakeholder gate. All four entries are pending with null dates and approval references. The acceptance table, candidate coordinates, residual gates, and blocked classification retain their original values. The authoring README documents signed dates and evidence, synchronization with the acceptance table, and the retained flat compatibility list.

The focused PyYAML check verified three scenarios: all former YAML fields retain their values, every pending record matches the historical table, and a synthetic three-of-four state round-trips with the exact missing role and compatibility references intact. No synthetic evidence is written to the pack. `git diff --check` passed.


## Review Triage Log

- Medium, patched: structured statuses are authoritative per gate, the acceptance table is required corroboration, and legacy references are display-only. Hold the pack as blocked when the evidence or records disagree.
- Medium, patched: sign-off must prove the named gate, role, and scope on the exact candidate commit. An approval does not carry over on rebinding without revalidation.
- Low, patched: record a reproducible YAML check here. The engineering unittest suites do not currently use a YAML dependency, so this check does not add one to CI.

## Verification

Run from the repository root with PyYAML 6.0.3 available to the verifier. The check compares with the original pack at an immutable revision, so it remains usable after this change is committed.

```bash
run-with-temp python3 - <<'PY_VERIFY'
from copy import deepcopy
from datetime import date
from pathlib import Path
import re
import subprocess
import yaml

path = "docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md"
base = "4a038668fd3ce5af63f78f34df1698ccbc3006dd"
read_yaml = lambda text: yaml.safe_load(re.search(r"```yaml\n(.*?)\n```", text, re.S)[1])
source = Path(path).read_text()
previous = subprocess.check_output(["git", "show", f"{base}:{path}"], text=True)
pack = read_yaml(source)
records = pack["stakeholder_sign_offs"]
assert {key: value for key, value in pack.items() if key != "stakeholder_sign_offs"} == read_yaml(previous)
assert pack["final_classification"] == "blocked" and pack["sign_off_refs"] == []
print("PASS: prior machine-readable fields and blocked classification unchanged")

table_rows = lambda text: re.findall(r"^\| STAKEHOLDER-.*$", text, re.M)
assert table_rows(source) == table_rows(previous)
assert len(records) == len(table_rows(source)) == 4
for line in table_rows(source):
    gate, _, _, role, status, approver, when, scope, ref, *_ = [cell.strip() for cell in line.strip("|").split("|")]
    assert gate in pack["residual_gates"]
    assert records[gate] == dict(role=role, status="pending", date=None, scope=scope, evidence_ref=None)
    assert (status, approver, when, ref) == ("blocked", "unassigned", "pending", "None")
print("PASS: four pending gate records agree with the historical table, no approval evidence added")

partial = deepcopy(pack)
missing = "STAKEHOLDER-RELEASE-OWNER"
for gate, record in partial["stakeholder_sign_offs"].items():
    if gate != missing:
        ref = f"synthetic-approval#{gate.lower()}"
        record.update(status="signed", date="2026-01-02", evidence_ref=ref)
        partial["sign_off_refs"].append(ref)
partial = yaml.safe_load(yaml.safe_dump(partial, sort_keys=False))
signed = [record for record in partial["stakeholder_sign_offs"].values() if record["status"] == "signed"]
assert len(signed) == 3 and all(date.fromisoformat(record["date"]) for record in signed)
assert [record["evidence_ref"] for record in signed] == partial["sign_off_refs"]
assert partial["stakeholder_sign_offs"][missing] == records[missing] and partial["final_classification"] == "blocked"
print("PASS: synthetic 3-of-4 approval round-trips with exact missing role and legacy refs")
PY_VERIFY
```
