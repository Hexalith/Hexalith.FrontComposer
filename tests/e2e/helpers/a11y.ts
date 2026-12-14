import AxeBuilder from '@axe-core/playwright';
import { expect, type Page } from '@playwright/test';
import { createA11yHelpers, WCAG_AA_TAGS, type A11yOptions, type AxeViolationPartition as BaseAxeViolationPartition } from '../../../references/Hexalith.Builds/Tools/e2e/a11y';

type AxeResults = Awaited<ReturnType<AxeBuilder['analyze']>>;
export { WCAG_AA_TAGS, type A11yOptions };
export type AxeViolation = AxeResults['violations'][number];
export type AxeViolationPartition = BaseAxeViolationPartition<AxeViolation>;
export const { analyzeAccessibility, expectNoAxeViolations, expectNoBlockingAxeViolations, partitionAxeViolations } = createA11yHelpers<Page, AxeViolation, AxeResults>({ createBuilder: (page) => new AxeBuilder({ page }), expect });
