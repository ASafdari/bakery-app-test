import { describe, expect, it, vi } from 'vitest';
import { json, owner, postEvent, sent } from '#lib/server/test-event.ts';
import { actions } from './+page.server.ts';

vi.mock('#lib/server/runtime-config.ts', () => ({ config: () => ({ apiUrl: 'http://api.test' }) }));

const week = Object.fromEntries(
	['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'].flatMap((d) => [
		[`${d}-open`, 'on'],
		[`${d}-opens`, '07:00'],
		[`${d}-closes`, '14:00']
	])
);
const good = { ...week, slotMinutes: '30', capacityPerSlot: '15', cutoffDayBefore: '18:00' };
// The route's action, called the way SvelteKit calls it (the event type is SvelteKit's; the test passes what it reads).
const save = (e: unknown) => (actions.default as (e: unknown) => Promise<unknown>)(e);

describe('hours action', () => {
	it('saves the week through the API and says so', async () => {
		const { event, fetch } = postEvent('/admin/hours', good, owner(['admin.schedule']), json(200, {}));

		await expect(save(event)).resolves.toEqual({ saved: true });
		expect(sent(fetch).method).toBe('PUT');
		expect(sent(fetch).url).toBe('http://api.test/api/admin/schedule');
		expect(await sent(fetch).json()).toMatchObject({
			slotMinutes: 30,
			capacityPerSlot: 15,
			cutoffDayBefore: '18:00:00'
		});
	});

	it('refuses an owner session without the schedule permission before calling the API', async () => {
		const { event, fetch } = postEvent('/admin/hours', good, owner(['admin.catalog']), json(200, {}));

		await expect(save(event)).rejects.toMatchObject({ status: 403 });
		expect(fetch).not.toHaveBeenCalled();
	});

	it('shows the API’s field errors on the day rows, keeping what was typed', async () => {
		const problem = { status: 400, errors: { 'week.monday': ['Closing time must be after opening time.'] } };
		const { event } = postEvent('/admin/hours', good, owner(['admin.schedule']), json(400, problem));

		await expect(save(event)).resolves.toMatchObject({
			status: 400,
			data: { errors: { monday: 'Closing time must be after opening time.' }, values: { cutoffDayBefore: '18:00' } }
		});
	});

	it('answers a form it cannot read without calling the API', async () => {
		const { event, fetch } = postEvent(
			'/admin/hours',
			{ ...good, slotMinutes: '45' },
			owner(['admin.schedule']),
			json(200, {})
		);

		await expect(save(event)).resolves.toMatchObject({
			status: 400,
			data: { errors: { slotMinutes: expect.any(String) } }
		});
		expect(fetch).not.toHaveBeenCalled();
	});

	it('sends the owner to sign in again when the API no longer accepts the token', async () => {
		const { event } = postEvent('/admin/hours', good, owner(['admin.schedule']), new Response(null, { status: 401 }));

		await expect(save(event)).rejects.toMatchObject({ status: 303, location: expect.stringContaining('/auth/login') });
	});
});
