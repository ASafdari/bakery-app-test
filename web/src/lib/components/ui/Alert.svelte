<script lang="ts">
	import type { Snippet } from 'svelte';

	// Approved `.alert` messages: danger (default), warn and ok.
	let {
		tone = 'danger',
		title,
		children
	}: { tone?: 'danger' | 'warn' | 'ok'; title: string; children?: Snippet } = $props();
	const tones = {
		danger: ['bg-danger-soft', 'text-danger'],
		warn: ['bg-warn-soft', 'text-warn'],
		ok: ['bg-success-soft', 'text-success']
	};
</script>

<div
	role={tone === 'ok' ? 'status' : 'alert'}
	class="grid max-w-(--size-measure) gap-1 rounded-sm p-4 text-text {tones[tone][0]}"
>
	<b class="font-bold {tones[tone][1]}">{title}</b>
	{#if children}<span>{@render children()}</span>{/if}
</div>
