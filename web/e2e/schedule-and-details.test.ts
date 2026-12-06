import { expect, test, type Page } from '@playwright/test';

// Needs the Compose stack. E2E_OWNER_PASSWORD is the owner's current password (see sign-in.test.ts).
// These tests change the bakery's real settings, so each one puts back what it changed.
const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};
const ownerPassword = env.E2E_OWNER_PASSWORD ?? '';

async function signInAsOwner(page: Page, path: string) {
	await page.goto(path);
	await page.getByLabel('Username', { exact: true }).fill('owner');
	await page.getByLabel('Password', { exact: true }).fill(ownerPassword);
	await page.getByRole('button', { name: 'Sign In' }).click();
	await expect(page).toHaveURL(new RegExp(`${path}$`));
}

test('the owner sets hours, slot length, capacity and cutoff (AC-021)', async ({ page }) => {
	await signInAsOwner(page, '/admin/hours');
	const capacity = page.getByLabel('Orders per slot');
	const before = await capacity.inputValue();

	await page.getByRole('checkbox', { name: 'Open on Monday' }).check();
	await page.getByLabel('Monday opens').fill('07:00');
	await page.getByLabel('Monday closes').fill('14:00');
	await page.getByLabel('Slot length').selectOption('20');
	await capacity.fill('12');
	await page.getByLabel('Order by, the day before').fill('17:30');
	await page.getByRole('button', { name: 'Save hours and slots' }).click();

	await expect(page.getByRole('status')).toContainText('Hours saved.');
	await page.reload();
	await expect(page.getByLabel('Monday closes')).toHaveValue('14:00');
	await expect(page.getByLabel('Slot length')).toHaveValue('20');
	await expect(capacity).toHaveValue('12');

	await capacity.fill(before);
	await page.getByRole('button', { name: 'Save hours and slots' }).click();
	await expect(page.getByRole('status')).toContainText('Hours saved.');
});

test('hours that close before they open are refused with a message on the day (AC-021)', async ({ page }) => {
	await signInAsOwner(page, '/admin/hours');

	await page.getByRole('checkbox', { name: 'Open on Monday' }).check();
	await page.getByLabel('Monday opens').fill('14:00');
	await page.getByLabel('Monday closes').fill('07:00');
	await page.getByRole('button', { name: 'Save hours and slots' }).click();

	const summary = page.getByRole('alert');
	await expect(summary).toBeFocused();
	await expect(summary.getByRole('link', { name: /^Monday:/ })).toBeVisible();
});

test('the owner closes a date and reopens it (AC-024)', async ({ page }) => {
	await signInAsOwner(page, '/admin/closed-dates');
	// A date a few weeks out that this test owns; the API refuses past dates.
	const day = new Date(Date.now() + 40 * 24 * 3600 * 1000).toISOString().slice(0, 10);

	await page.getByLabel('Date').fill(day);
	await page.getByLabel('Note for you').fill('E2E closed date');
	await page.getByRole('button', { name: 'Close this date' }).click();

	const row = page.getByRole('listitem').filter({ hasText: 'E2E closed date' });
	await expect(row).toBeVisible();
	await row.getByRole('button', { name: /^Reopen/ }).click();
	await expect(page.getByText('E2E closed date')).toHaveCount(0);
});

test('a new bakery name shows in the admin header (AC-026)', async ({ page }) => {
	await signInAsOwner(page, '/admin/details');
	const name = page.getByLabel('Bakery name');
	const before = await name.inputValue();

	await name.fill('E2E Test Bakery');
	await page.getByRole('button', { name: 'Save details' }).click();
	await expect(page.getByRole('status')).toContainText('Details saved.');
	await expect(page.getByRole('banner')).toContainText('E2E Test Bakery');

	await name.fill(before);
	await page.getByRole('button', { name: 'Save details' }).click();
	await expect(page.getByRole('banner')).toContainText(before);
});
