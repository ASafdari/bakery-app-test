<script lang="ts">
	import type { Snippet } from 'svelte';

	let { tone = 'neutral', children }: { tone?: 'neutral' | 'ok' | 'off'; children: Snippet } = $props();

	const tones = {
		neutral: 'bg-quiet text-text',
		ok: 'bg-success-soft text-success',
		off: 'bg-transparent text-muted shadow-[inset_0_0_0_var(--border-thin)_var(--color-line-strong)]'
	};
</script>

<span class="inline-flex items-center rounded-pill px-3 py-1 text-sm font-bold whitespace-nowrap {tones[tone]}">
	{@render children()}
</span>
