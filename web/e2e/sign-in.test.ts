import { expect, test } from '@playwright/test';

// Needs the Compose stack with Keycloak and the E2E_OWNER_PASSWORD / E2E_SHOP_PASSWORD it was seeded with.
const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};
const ownerPassword = env.E2E_OWNER_PASSWORD ?? '';
const shopPassword = env.E2E_SHOP_PASSWORD ?? '';

test('the owner signs in through Keycloak and reaches the admin area', async ({ page, context }) => {
	await page.goto('/admin');
	await page.getByLabel('Username or email').fill('owner');
	await page.getByLabel('Password', { exact: true }).fill(ownerPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();

	await expect(page.getByRole('heading', { name: 'Signed in' })).toBeVisible();
	await expect(page.getByText('admin.catalog')).toBeVisible();
	const cookie = (await context.cookies()).find((c) => c.name === 'bakery_session');
	expect(cookie?.httpOnly).toBe(true);
	expect(await page.evaluate(() => document.cookie)).not.toContain('bakery_session');
});

test('the shop account cannot open the admin area', async ({ page }) => {
	await page.goto('/counter');
	await page.getByLabel('Username or email').fill('shop');
	await page.getByLabel('Password', { exact: true }).fill(shopPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();
	await expect(page.getByRole('heading', { name: 'Counter signed in' })).toBeVisible();

	const response = await page.goto('/admin');
	expect(response?.status()).toBe(403);
});
