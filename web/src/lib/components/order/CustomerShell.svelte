<script lang="ts">
	import type { Snippet } from 'svelte';

	// Customer page frame (approved order-01, confirmation-01): bakery name, today's hours, one column.
	let {
		bakeryName,
		hours,
		narrow = false,
		children
	}: { bakeryName: string; hours?: string; narrow?: boolean; children: Snippet } = $props();
	const column = $derived(
		narrow
			? 'mx-auto w-full max-w-[calc(var(--size-measure)+var(--spacing-10))] px-5'
			: 'mx-auto w-full max-w-(--size-content) px-5 min-[960px]:px-8'
	);
</script>

<header class="{column} flex flex-wrap items-baseline justify-between gap-3 py-4">
	<span class="font-display text-lg leading-tight font-bold [overflow-wrap:anywhere] text-brand">{bakeryName}</span>
	{#if hours}<span class="text-muted">{hours}</span>{/if}
</header>
<main
	class="{column} @container pb-12 [&_li]:[text-wrap-style:pretty] [&_p]:[text-wrap-style:pretty] [&_span]:[text-wrap-style:pretty]"
>
	{@render children()}
</main>
