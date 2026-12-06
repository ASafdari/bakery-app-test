import { expect, test } from '@playwright/test';

// Approved states: docs/ui/screens/states/order-01…10 and confirmation-01…04.
// order-04 (loading pickup times) has no app state: every day's times load with the page.
const states = [
	['order-default', ''], // order-01
	['order-errors', ''], // order-02
	['order-slot-taken', ''], // order-03
	['order-day-full', ''], // order-05
	['order-cutoff', ''], // order-06
	['order-send-failed', ''], // order-07
	['order-long', ''], // order-08
	['order-empty', ''], // order-09
	['order-default', '200'], // order-10
	['confirmation-default', ''], // confirmation-01
	['confirmation-many', ''], // confirmation-02
	['confirmation-long', ''], // confirmation-03
	['confirmation-default', '200'] // confirmation-04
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
