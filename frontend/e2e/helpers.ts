import type { Page } from '@playwright/test';
import { CURRENT_VERSION } from '../src/data/changelog';

/** Marks the "Novidades" dialog as seen; it opens after login and covers the page. */
export async function skipChangelog(page: Page) {
  await page.addInitScript((version) => {
    localStorage.setItem('operix_last_seen_version', version);
  }, CURRENT_VERSION);
}
