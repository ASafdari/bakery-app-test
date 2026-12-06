import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Browser, type Page } from '@playwright/test';

// Needs the Compose stack with its seeded opening hours. E2E_OWNER_PASSWORD is the owner's current password
// (see sign-in.test.ts). Each test places one order: the API allows 10 per 10 minutes per address.
const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};
const ownerPassword = env.E2E_OWNER_PASSWORD ?? '';

/** The owner puts a bread of this run on sale, so the test doesn't depend on what earlier runs left. */
async function putBreadOnSale(browser: Browser, name: string) {
	const page = await browser.newPage();
	await page.goto('/admin/bread/new');
	await page.getByLabel('Username', { exact: true }).fill('owner');
	await page.getByLabel('Password', { exact: true }).fill(ownerPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();
	await page.getByLabel('Name').fill(name);
	await page.getByLabel('Price in €').fill('4,80');
	await page.getByLabel('Most per order').fill('3');
	await page.getByRole('button', { name: 'Add bread' }).click();
	await expect(page).toHaveURL(/\/admin\/bread$/);
	await page.close();
}

async function noAxeViolations(page: Page) {
	const { violations } = await new AxeBuilder({ page })
		.withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'])
		.analyze();
	expect(violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)).toEqual([]);
}

const pickupTimes = (page: Page) => page.getByRole('radiogroup', { name: 'Pickup time' });

test('a customer reserves bread for a pickup time and gets an order code (AC-001–AC-003, QS-007)', async ({
	browser,
	page
}) => {
	const bread = `Seeded rye ${Date.now()}`;
	await putBreadOnSale(browser, bread);

	await page.goto('/');
	await expect(page.getByRole('heading', { name: 'Reserve your bread' })).toBeVisible();
	await noAxeViolations(page);

	await page.getByRole('button', { name: `Add ${bread}` }).click();
	await page.getByRole('button', { name: `One more ${bread}` }).click();
	await expect(page.getByLabel(`${bread} quantity`)).toHaveText('2');

	// Arrow keys move through the times and choose, as with native radios (design: Accessibility).
	const first = pickupTimes(page).locator('[role="radio"]:not([aria-disabled="true"])').first();
	await first.focus();
	await page.keyboard.press('ArrowRight');
	await expect(pickupTimes(page).locator('[aria-checked="true"]')).toBeFocused();

	await page.getByLabel('Name').fill('Ana Ruiz');
	await page.getByLabel('Email').fill('ana.ruiz@example.com');
	await page.getByLabel('Email').press('Enter'); // Enter reserves; it doesn't press a stepper

	await expect(page).toHaveURL(/\/orders\/[0-9a-f-]+\?t=/);
	await expect(page.getByText('Reserved', { exact: true })).toBeVisible();
	await expect(page.getByText(`2 × ${bread}`)).toBeVisible();
	await expect(page.getByText('€9.60').first()).toBeVisible();
	await expect(page.getByLabel(/^Order code [A-Z2-9]( [A-Z2-9]){3}$/)).toBeVisible();
	await noAxeViolations(page);
});

test('the customer is told what to fix, next to each field (AC-006)', async ({ browser, page }) => {
	const bread = `Baguette ${Date.now()}`;
	await putBreadOnSale(browser, bread);

	await page.goto('/');
	await page.getByRole('button', { name: `Add ${bread}` }).click();
	await pickupTimes(page).locator('[role="radio"]:not([aria-disabled="true"])').first().click();
	await page.getByLabel('Email').fill('ana.ruiz@');
	await page.getByRole('button', { name: /^Reserve for/ }).click();

	await expect(page.getByText('Two details need fixing.')).toBeVisible();
	await expect(page.getByText('Enter your name so we can find your order')).toBeVisible();
	await expect(page.getByText('Enter a full email address, like ana@example.com')).toBeVisible();
	await expect(page.getByLabel(`${bread} quantity`)).toHaveText('1'); // the choices survive the round trip
	await noAxeViolations(page);
});

test.describe('without JavaScript', () => {
	test.use({ javaScriptEnabled: false });

	test('a customer still adds bread, picks a time and reserves', async ({ browser, page }) => {
		const bread = `Spelt loaf ${Date.now()}`;
		await putBreadOnSale(browser, bread);

		await page.goto('/');
		await page.getByRole('button', { name: `Add ${bread}` }).click();
		await expect(page.getByLabel(`${bread} quantity`)).toHaveText('1');
		await pickupTimes(page).locator('[role="radio"]:not([aria-disabled="true"])').first().click();
		await expect(pickupTimes(page).locator('[aria-checked="true"]')).toHaveCount(1);
		await page.getByLabel('Name').fill('Ana Ruiz');
		await page.getByLabel('Email').fill('ana.ruiz@example.com');
		await page
			.getByRole('button', { name: /^Reserve for/ })
			.last()
			.click();

		await expect(page).toHaveURL(/\/orders\/[0-9a-f-]+\?t=/);
		await expect(page.getByText(`1 × ${bread}`)).toBeVisible();
	});
});
