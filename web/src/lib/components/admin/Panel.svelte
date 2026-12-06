<script lang="ts">
	import type { Snippet } from 'svelte';

	let { title, class: extra = '', children }: { title?: string; class?: string; children: Snippet } = $props();
</script>

<section class="@container min-w-0 rounded-lg bg-surface p-6 {extra}">
	{#if title}<h2 class="mb-4 font-display text-xl leading-tight font-bold">{title}</h2>{/if}
	{@render children()}
</section>
