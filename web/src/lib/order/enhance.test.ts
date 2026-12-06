import { describe, expect, it } from 'vitest';
import { refreshOnFailure } from './enhance.ts';

type Result = { type: 'failure' | 'success' | 'redirect' | 'error' };

async function submit(type: Result['type']) {
	const steps: string[] = [];
	const after = refreshOnFailure(async () => {
		steps.push('reload page data');
	})();
	await after({ result: { type }, update: async () => void steps.push('show the result') });
	return steps;
}

describe('refreshOnFailure', () => {
	it('reloads the days and times before showing a refused order, so a slot that just filled shows Full (AC-002, AC-004)', async () => {
		expect(await submit('failure')).toEqual(['reload page data', 'show the result']);
	});

	it.each(['success', 'redirect', 'error'] as const)('leaves %s results to SvelteKit as usual', async (type) => {
		expect(await submit(type)).toEqual(['show the result']);
	});
});
