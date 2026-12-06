import { error, fail, redirect } from '@sveltejs/kit';
import { bookingDates, dayState, todayIn, type Slot } from '#lib/order/booking.ts';
import { orderApiErrors, orderFrom, step, valuesFrom, type OrderErrors, type OrderValues } from '#lib/schemas/order.ts';
import { apiClient } from '#lib/server/api.ts';
import type { Actions, PageServerLoad } from './$types';

/** Every action answers in this shape, so the page reads one type. */
type OrderResult = {
	values: OrderValues;
	errors?: OrderErrors;
	slotTaken?: string;
	sendFailed?: boolean;
	rateLimited?: boolean;
};
const answer = (r: OrderResult) => r;

const unavailable = 'The bakery’s ordering service is not answering. Try again in a moment.';

/** The menu, today's hours and every offered day's slots: picking a day needs no further request (AC-001, AC-002). */
export const load: PageServerLoad = async (event) => {
	const api = apiClient(event);
	const [products, schedule] = await Promise.all([api.GET('/api/products'), api.GET('/api/schedule/public')]);
	const { bakery } = await event.parent();
	if (!products.data || !schedule.data) error(502, unavailable);

	const dates = bookingDates(todayIn(bakery.timeZone, new Date()));
	const slotLists = await Promise.all(dates.map((date) => api.GET('/api/slots', { params: { query: { date } } })));
	const slots: Record<string, Slot[]> = {};
	dates.forEach((date, i) => (slots[date] = slotLists[i]?.data ?? []));

	return {
		products: products.data,
		schedule: schedule.data,
		days: dates.map((date) => ({ date, state: dayState(slots[date] ?? []) })),
		slots
	};
};

async function menu(event: Parameters<typeof apiClient>[0]) {
	const { data } = await apiClient(event).GET('/api/products');
	if (!data) error(502, unavailable);
	return data;
}

export const actions: Actions = {
	reserve: async (event) => {
		const products = await menu(event);
		const parsed = orderFrom(await event.request.formData(), products);
		if (!parsed.ok) return fail(400, answer({ values: parsed.values, errors: parsed.errors }));
		const { values } = parsed;

		let result;
		try {
			// The API rate-limits per customer address (design, Slice 3 rules); it only sees the BFF's own.
			result = await apiClient(event).POST('/api/orders', {
				body: parsed.input,
				headers: { 'X-Forwarded-For': event.getClientAddress() }
			});
		} catch (err) {
			console.error('Placing an order failed', { reason: err instanceof Error ? err.message : String(err) });
			return fail(503, answer({ values, sendFailed: true })); // approved state order-07
		}

		const { data, error: problem, response } = result;
		if (data) redirect(303, `/orders/${data.orderId}?t=${encodeURIComponent(data.confirmationToken)}`);
		const code = problem && 'code' in problem ? String(problem.code) : '';
		if (response.status === 400)
			return fail(
				400,
				answer({ values, errors: orderApiErrors(problem && 'errors' in problem ? problem : undefined) })
			);
		if (code === 'ordering.slot_full')
			return fail(409, answer({ values: { ...values, slotStart: '' }, slotTaken: values.slotStart }));
		// The day closed or passed its cutoff since the page loaded: the reloaded days show why (order-06).
		if (response.status === 409) return fail(409, answer({ values: { ...values, date: '', slotStart: '' } }));
		if (response.status === 429) return fail(429, answer({ values, rateLimited: true }));
		return fail(503, answer({ values, sendFailed: true }));
	},

	// Without JavaScript each stepper, day and time button posts here and the page comes back with the choice made.
	step: async (event) => {
		const form = await event.request.formData();
		const [id = '', delta] = String(form.get('step') ?? '').split(':');
		const product = (await menu(event)).find((p) => p.id === id);
		const values = valuesFrom(form);
		return answer({ values: product ? step(values, product, delta === '-1' ? -1 : 1) : values });
	},
	day: async (event) => {
		const form = await event.request.formData();
		return answer({ values: { ...valuesFrom(form), date: String(form.get('pick-date') ?? ''), slotStart: '' } });
	},
	slot: async (event) => {
		const form = await event.request.formData();
		return answer({ values: { ...valuesFrom(form), slotStart: String(form.get('pick-slot') ?? '') } });
	}
};
