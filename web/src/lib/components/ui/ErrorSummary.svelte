<script lang="ts">
	type Item = { href: string; label: string; message: string };
	let { title, items }: { title: string; items: Item[] } = $props();
	let box: HTMLElement | undefined = $state();

	// Design (Accessibility): focus moves to the summary after a failed submit, which reloads the page.
	$effect(() => {
		box?.focus();
	});
</script>

<div
	bind:this={box}
	tabindex="-1"
	role="alert"
	aria-labelledby="error-summary-title"
	class="grid max-w-(--size-measure) gap-1 rounded-sm bg-danger-soft p-4 text-text focus-visible:outline-(length:--border-focus) focus-visible:outline-focus focus-visible:outline-solid"
>
	<b id="error-summary-title" class="font-bold text-danger">{title}</b>
	<ul class="grid list-none gap-1 p-0">
		{#each items as item (item.href)}
			<li><a class="underline" href={item.href}>{item.label}: {item.message}</a></li>
		{/each}
	</ul>
</div>
