---
title: 'DW-1813 Type the commitlint configuration'
type: 'chore'
created: '2026-12-03'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Editors infer the commitlint configuration as an untyped object instead of using commitlint's input schema for suggestions and checking.

**Approach:** Annotate the existing default export with the installed package's public `UserConfig` type while leaving the effective lint configuration unchanged.

</frozen-after-approval>

## Implementation Notes

- `@commitlint/types` 21.2.3 exports `UserConfig` from its package entry point via `load.d.ts`. No dependencies or lint rules changed.
- In one isolated directory created by `run-with-temp`, the installed commitlint 21.2.4 CLI ran `node_modules/.bin/commitlint --cwd "$TMPDIR/dw1813" --print-config json` on the prior and annotated files. `cmp "$TMPDIR/before.json" "$TMPDIR/after.json"` passed, and `node --check "$TMPDIR/dw1813/commitlint.config.mjs"` passed.
- `tests/e2e/node_modules/.bin/tsc --allowJs --checkJs --noEmit --target es2022 --module nodenext --skipLibCheck commitlint.config.mjs` passed. The same check rejected a disposable copy with numeric `extends` with TS2322, confirming the annotation is active.

## Review Triage Log

- **False:** The annotation does not depend on an internal type export. The pinned compiler resolves it via the public package entry point and rejects a deliberately invalid typed copy.
- **False:** No effective configuration drift. Pinned commitlint resolved byte-identical config before and after the edit.
