import { expect, test } from '@playwright/test';

// Needs the Compose stack. E2E_OWNER_PASSWORD / E2E_SHOP_PASSWORD are the users' current passwords
// (after the first-login change that Keycloak asks for).
const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};
const ownerPassword = env.E2E_OWNER_PASSWORD ?? '';
const shopPassword = env.E2E_SHOP_PASSWORD ?? '';

test('the owner signs in through Keycloak and reaches the admin area', async ({ page, context }) => {
	await page.goto('/admin');
	await page.getByLabel('Username', { exact: true }).fill('owner');
	await page.getByLabel('Password', { exact: true }).fill(ownerPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();

	await expect(page).toHaveURL(/\/admin\/bread$/);
	await expect(page.getByRole('heading', { name: 'Bread', level: 1 })).toBeVisible();
	const cookie = (await context.cookies()).find((c) => c.name === 'bakery_session');
	expect(cookie?.httpOnly).toBe(true);
	expect(await page.evaluate(() => document.cookie)).not.toContain('bakery_session');
});

test('the shop account cannot open the admin area', async ({ page }) => {
	await page.goto('/counter');
	await page.getByLabel('Username', { exact: true }).fill('shop');
	await page.getByLabel('Password', { exact: true }).fill(shopPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();
	await expect(page.getByRole('heading', { name: 'Counter signed in' })).toBeVisible();

	// A counter session never opens admin pages: the BFF asks for the owner's sign-in instead (design Q3).
	await page.goto('/admin');
	await expect(page.getByLabel('Username', { exact: true })).toBeVisible();

	// Signing in there with the shop account still doesn't get in: it lacks admin.catalog (AC-023).
	await page.getByLabel('Username', { exact: true }).fill('shop');
	await page.getByLabel('Password', { exact: true }).fill(shopPassword);
	const refused = page.waitForResponse((r) => new URL(r.url()).pathname === '/admin/bread');
	await page.getByRole('button', { name: 'Sign In' }).click();
	expect((await refused).status()).toBe(403);
});
