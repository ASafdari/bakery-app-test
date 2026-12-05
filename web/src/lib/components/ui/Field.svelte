<script lang="ts">
	import type { HTMLInputAttributes } from 'svelte/elements';

	type Props = { label: string; name: string; optional?: boolean; error?: string; hint?: string } & HTMLInputAttributes;
	let { label, name, optional = false, error, hint, ...input }: Props = $props();
	const id = $derived(`field-${name}`);
	const describedBy = $derived(error ? `${id}-error` : hint ? `${id}-hint` : undefined);
</script>

<div class="grid gap-1">
	<label for={id} class="font-bold">
		{label}
		{#if optional}<span class="font-regular text-muted">optional</span>{/if}
	</label>
	<input
		{id}
		{name}
		aria-invalid={error ? 'true' : undefined}
		aria-describedby={describedBy}
		class="w-full min-h-(--size-control) rounded-md border-(length:--border-base) bg-surface px-4 py-3 text-text placeholder:text-muted focus-visible:outline-(length:--border-focus) focus-visible:outline-focus focus-visible:outline-solid {error
			? 'border-danger'
			: 'border-line-strong'}"
		{...input}
	/>
	{#if error}
		<span id="{id}-error" class="font-bold text-danger">{error}</span>
	{:else if hint}
		<span id="{id}-hint" class="text-muted">{hint}</span>
	{/if}
</div>
