import { expect, test } from '@playwright/test';

// Approved states: docs/ui/screens/states/admin-01, -02, -03, -11 and -13 (200 % text).
const states = [
	['admin-bread-list', ''],
	['admin-bread-edit-error', ''],
	['admin-bread-empty', ''],
	['admin-bread-long', ''],
	['admin-bread-list', '200']
] as const;
const widths = [390, 768, 1440];

for (const [screen, text] of states) {
	for (const width of widths) {
		const name = `${screen}${text ? '-text200' : ''}-${width}`;
		test(`${name} @visual`, async ({ page }) => {
			await page.setViewportSize({ width, height: 900 });
			await page.goto(`/?screen=${screen}${text ? `&text=${text}` : ''}`);
			await page.evaluate(() => document.fonts.ready);
			await expect(page).toHaveScreenshot(`${name}.png`, { fullPage: true });
		});
	}
}
