// The order form's `use:enhance` callback. SvelteKit reloads page data only after a successful post; a refused
// order (slot full, day closed, rate limited) must also reload, or the page keeps showing the old free times.

type After = (opts: { result: { type: string }; update: () => Promise<void> }) => Promise<void>;

export function refreshOnFailure(reload: () => Promise<void>): () => After {
	return () =>
		async ({ result, update }) => {
			if (result.type === 'failure') await reload();
			await update();
		};
}
