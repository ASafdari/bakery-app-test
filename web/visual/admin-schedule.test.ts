import { expect, test } from '@playwright/test';

// Approved states: docs/ui/screens/states/admin-04 (hours and slots), admin-05 (closed dates; its
// affected-orders part arrives with Ordering) and admin-09 (bakery details, save error).
// Plus the validation-error states and 200 % text the brief asks for (no mockup of their own).
const states = [
	['admin-hours', ''],
	['admin-hours-error', ''],
	['admin-hours', '200'],
	['admin-closed-dates', ''],
	['admin-closed-dates-error', ''],
	['admin-details-save-error', '']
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
