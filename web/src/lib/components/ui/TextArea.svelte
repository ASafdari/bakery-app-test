<script lang="ts">
	import { controlClass } from './control.ts';

	let {
		label,
		name,
		value,
		error,
		maxlength
	}: { label: string; name: string; value: string; error?: string; maxlength?: number } = $props();
	const id = $derived(`field-${name}`);
</script>

<div class="grid gap-1">
	<label for={id} class="font-bold">{label}</label>
	<textarea
		{id}
		{name}
		{maxlength}
		rows="4"
		aria-invalid={error ? 'true' : undefined}
		aria-describedby={error ? `${id}-error` : undefined}
		class="{controlClass(!!error)} min-h-32 resize-y">{value}</textarea
	>
	{#if error}<span id="{id}-error" class="font-bold text-danger">{error}</span>{/if}
</div>
