import { describe, expect, it, vi } from 'vitest';
import { json, owner, postEvent, sent } from '#lib/server/test-event.ts';
import { actions } from './+page.server.ts';

vi.mock('#lib/server/runtime-config.ts', () => ({ config: () => ({ apiUrl: 'http://api.test' }) }));

const run = (name: 'close' | 'reopen', e: unknown) => (actions[name] as (e: unknown) => Promise<unknown>)(e);
const schedule = owner(['admin.schedule']);

describe('close action', () => {
	it('closes the date through the API and reloads the list', async () => {
		const { event, fetch } = postEvent(
			'/admin/closed-dates',
			{ date: '2026-12-31', note: 'New Year' },
			schedule,
			json(200, {})
		);

		await expect(run('close', event)).rejects.toMatchObject({ status: 303, location: '/admin/closed-dates' });
		expect(sent(fetch).method).toBe('POST');
		expect(await sent(fetch).json()).toEqual({ date: '2026-12-31', note: 'New Year' });
	});

	it('shows the API’s error for a past date next to the date field', async () => {
		const problem = { status: 400, errors: { date: ['Choose today or a later date.'] } };
		const { event } = postEvent('/admin/closed-dates', { date: '2020-01-01', note: '' }, schedule, json(400, problem));

		await expect(run('close', event)).resolves.toMatchObject({
			status: 400,
			data: { errors: { date: 'Choose today or a later date.' }, values: { date: '2020-01-01' } }
		});
	});

	it('refuses a session without the schedule permission', async () => {
		const { event, fetch } = postEvent(
			'/admin/closed-dates',
			{ date: '2026-12-31', note: '' },
			owner([]),
			json(200, {})
		);

		await expect(run('close', event)).rejects.toMatchObject({ status: 403 });
		expect(fetch).not.toHaveBeenCalled();
	});
});

describe('reopen action', () => {
	it('reopens the posted date through the API', async () => {
		const { event, fetch } = postEvent(
			'/admin/closed-dates',
			{ date: '2026-12-25' },
			schedule,
			new Response(null, { status: 204 })
		);

		await expect(run('reopen', event)).rejects.toMatchObject({ status: 303, location: '/admin/closed-dates' });
		expect(sent(fetch).method).toBe('DELETE');
		expect(sent(fetch).url).toBe('http://api.test/api/admin/closed-dates/2026-12-25');
	});

	it('refuses a posted value that is not a date without calling the API', async () => {
		const { event, fetch } = postEvent(
			'/admin/closed-dates',
			{ date: '25-12-2026' },
			schedule,
			new Response(null, { status: 204 })
		);

		await expect(run('reopen', event)).resolves.toMatchObject({ status: 400 });
		expect(fetch).not.toHaveBeenCalled();
	});
});
