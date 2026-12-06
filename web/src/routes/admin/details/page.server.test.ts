import { describe, expect, it, vi } from 'vitest';
import { json, owner, postEvent, sent } from '#lib/server/test-event.ts';
import { actions } from './+page.server.ts';

vi.mock('#lib/server/runtime-config.ts', () => ({ config: () => ({ apiUrl: 'http://api.test' }) }));

const details = {
	bakeryName: 'Mill Lane Bakery',
	address: 'Mill Lane 14, Amsterdam',
	phone: '020 555 0134',
	senderEmail: 'orders@example.com',
	timeZone: 'Europe/Amsterdam',
	dateFormat: 'weekday-day-month',
	timeFormat: '24h',
	priceFormat: 'euro-dot',
	privacyNotice: 'We delete your details 30 days after pickup.'
};
const save = (e: unknown) => (actions.default as (e: unknown) => Promise<unknown>)(e);
const settings = owner(['admin.settings']);

describe('details action', () => {
	it('saves the details through the API and says so', async () => {
		const { event, fetch } = postEvent('/admin/details', details, settings, json(200, details));

		await expect(save(event)).resolves.toEqual({ saved: true });
		expect(sent(fetch).method).toBe('PUT');
		expect(await sent(fetch).json()).toEqual(details);
	});

	it.each([
		['the connection drops', new TypeError('fetch failed')],
		['the API fails', new Response(null, { status: 500 })]
	])('keeps what the owner typed and offers to save again when %s', async (_, api) => {
		const { event } = postEvent('/admin/details', { ...details, bakeryName: 'New name' }, settings, api);

		await expect(save(event)).resolves.toMatchObject({
			status: 503,
			data: { saveFailed: true, values: { bakeryName: 'New name' } }
		});
	});

	it('shows the API’s field errors', async () => {
		const problem = { status: 400, errors: { timeZone: ['Choose a time zone from the list.'] } };
		const { event } = postEvent('/admin/details', details, settings, json(400, problem));

		await expect(save(event)).resolves.toMatchObject({
			status: 400,
			data: { errors: { timeZone: 'Choose a time zone from the list.' } }
		});
	});

	it('explains on the time zone why it can’t change while orders are reserved (AC-028)', async () => {
		const message = "2 reserved orders are after today. Change the time zone once they've been collected or cancelled.";
		const problem = { status: 409, code: 'settings.time_zone_locked', detail: message };
		const { event } = postEvent(
			'/admin/details',
			{ ...details, timeZone: 'Europe/London' },
			settings,
			json(409, problem)
		);

		await expect(save(event)).resolves.toMatchObject({
			status: 409,
			data: { errors: { timeZone: message }, values: { timeZone: 'Europe/London' } }
		});
	});

	it('refuses a session without the settings permission', async () => {
		const { event, fetch } = postEvent('/admin/details', details, owner(['admin.schedule']), json(200, details));

		await expect(save(event)).rejects.toMatchObject({ status: 403 });
		expect(fetch).not.toHaveBeenCalled();
	});
});
