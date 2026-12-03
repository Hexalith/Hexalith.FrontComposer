---
title: 'DW-1827 Confine trigger skill staging and cleanup'
type: 'bugfix'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The trigger runner stages synthetic skills and removes directories using the adapter's unvalidated skill directory.

**Approach:** Keep skill staging inside the per-run workspace and remove only the synthetic payload the current run created. Reject invalid staging paths before invoking the adapter.

</frozen-after-approval>

## Implementation Notes

- The trigger runner validates the adapter's portable relative discovery path and the skill frontmatter name before creating outputs or dispatching a runtime. Run directories use a random suffix and are opened only when new and outside the selected skill source. Per-query directories and synthetic entries are also created exclusively, with resolved path checks rejecting workspace redirection.
- Each query tracks its exact staged manifest while the adapter runs. Cleanup rechecks ownership and resolved location, removes only the owned manifest, and removes its directory only if empty. A redirected path, a replacement, and any adapter-created sibling files are preserved, including after an adapter exception.
- Regression coverage exercises default and custom discovery, invalid input, workspace reuse and symlink rejection, and cleanup ownership. The script, adapter docs, and tests are synchronized across all three shipped skill mirrors.
- Review tightened cleanup to preserve in-place edits as well as replaced manifests. The runner compares a bounded read of the live manifest to the exact bytes it wrote. It also decodes plain, single-quoted, and double-quoted frontmatter names, safely serializes the generated name, and checks both generated component lengths before creating outputs.

## Review Triage Log

- Maybe-false, rejected as low — staging checks the resolved query path before creation. Bypassing that check would require arbitrary concurrent mutation between filesystem calls in a runner that is not a process sandbox.
- Maybe-false, rejected as low — cleanup rechecks the generated directory and live manifest identities and avoids recursive removal. Concurrent mutation after the final check remains outside the local runner's ownership model.
- High, patched — the live manifest must also match the original bytes before cleanup. In-place edits and same-size changes are preserved.
- Medium, patched — decode supported single-line YAML scalar spellings before path checks and serialize the staged name correctly.
- Medium, patched — validate the generated run ID and synthetic entry byte lengths before creating the run workspace.
