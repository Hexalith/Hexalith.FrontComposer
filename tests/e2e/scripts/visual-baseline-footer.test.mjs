import assert from 'node:assert/strict';
import test from 'node:test';
import {
  VISUAL_BASELINE_COPYRIGHT_YEAR,
  formatFooterCopyright,
  normalizeVisualBaselineFooterCopyright,
} from './visual-baseline-footer.mjs';

test('normalizes the live copyright year to the pinned baseline year and preserves whitespace', () => {
  assert.equal(VISUAL_BASELINE_COPYRIGHT_YEAR, '2026');
  assert.equal(
    normalizeVisualBaselineFooterCopyright('  Hexalith FrontComposer \u00a9 2027\n', '2027'),
    '  Hexalith FrontComposer \u00a9 2026\n',
  );
  assert.equal(
    normalizeVisualBaselineFooterCopyright('Hexalith FrontComposer \u00a9 2026', '2026'),
    'Hexalith FrontComposer \u00a9 2026',
  );
});

test('fails closed when the live copyright year does not match the rendered footer text', () => {
  assert.throws(
    () => normalizeVisualBaselineFooterCopyright('Hexalith FrontComposer \u00a9 2025', '2027'),
    /Expected live shell footer copyright "Hexalith FrontComposer © 2027"/u,
  );
  assert.throws(
    () => normalizeVisualBaselineFooterCopyright('Hexalith FrontComposer 2027', '2027'),
    /Expected live shell footer copyright/u,
  );
  assert.throws(
    () => normalizeVisualBaselineFooterCopyright('', '2027'),
    /Expected live shell footer copyright/u,
  );
});

test('rejects non-4-digit year formats instead of broadening input coercion', () => {
  for (const invalidYear of ['', '27', '2027 ', ' 2027', '2027a', '2027.0', '20270']) {
    assert.throws(() => formatFooterCopyright(invalidYear), /four-digit ASCII copyright year/u);
    assert.throws(
      () => normalizeVisualBaselineFooterCopyright('Hexalith FrontComposer \u00a9 2027', invalidYear),
      /four-digit ASCII copyright year/u,
    );
    assert.throws(
      () => normalizeVisualBaselineFooterCopyright('Hexalith FrontComposer \u00a9 2027', '2027', invalidYear),
      /four-digit ASCII copyright year/u,
    );
  }
});
