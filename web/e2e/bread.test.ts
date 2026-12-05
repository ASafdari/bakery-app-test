import { expect, test, type Page } from '@playwright/test';

// Needs the Compose stack. E2E_OWNER_PASSWORD is the owner's current password (see sign-in.test.ts).
const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};
const ownerPassword = env.E2E_OWNER_PASSWORD ?? '';

async function signInAsOwner(page: Page) {
	await page.goto('/admin/bread');
	await page.getByLabel('Username', { exact: true }).fill('owner');
	await page.getByLabel('Password', { exact: true }).fill(ownerPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();
	await expect(page).toHaveURL(/\/admin\/bread$/);
}

const row = (page: Page, name: string) => page.getByRole('listitem').filter({ hasText: name });

test('the owner adds bread with a comma price, edits it, hides it and puts it back on sale (AC-020, AC-027)', async ({
	page
}) => {
	// The database outlives test runs, so each run adds its own bread.
	const name = `Seeded rye ${Date.now()}`;
	await signInAsOwner(page);

	await page.getByRole('link', { name: 'Add bread' }).first().click();
	await page.getByLabel('Name').fill(name);
	await page.getByLabel('Price in €').fill('4,80');
	await page.getByLabel('Most per order').fill('6');
	await page.getByRole('button', { name: 'Add bread' }).click();

	await expect(page).toHaveURL(/\/admin\/bread$/);
	await expect(row(page, name)).toContainText('4.80');
	await expect(row(page, name)).toContainText('On sale');

	await page.getByRole('link', { name: `Edit ${name}` }).click();
	await expect(page.getByLabel('Price in €')).toHaveValue('4.80');
	await page.getByLabel('Price in €').fill('5,10');
	await page.getByLabel('On sale to customers').uncheck();
	await page.getByRole('button', { name: 'Save bread' }).click();

	await expect(row(page, name)).toContainText('5.10');
	await expect(row(page, name)).toContainText('Hidden');

	await page.getByRole('link', { name: `Edit ${name}` }).click();
	await page.getByLabel('On sale to customers').check();
	await page.getByRole('button', { name: 'Save bread' }).click();

	await expect(row(page, name)).toContainText('On sale');
});

test('the owner is told what to fix when the price is not a price (AC-027)', async ({ page }) => {
	await signInAsOwner(page);

	await page.goto('/admin/bread/new');
	await page.getByLabel('Name').fill('Rye');
	await page.getByLabel('Price in €').fill('4,8O');
	await page.getByLabel('Most per order').fill('6');
	await page.getByRole('button', { name: 'Add bread' }).click();

	// The error summary takes focus and links to the field (design: Accessibility).
	const summary = page.getByRole('alert');
	await expect(summary).toBeFocused();
	await summary.getByRole('link', { name: 'Price in €: Use digits with a comma or dot, like 4,80.' }).click();
	await expect(page).toHaveURL(/#field-price$/);
	await expect(page.getByLabel('Price in €')).toHaveValue('4,8O');
});
