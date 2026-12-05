<script lang="ts">
	import { controlClass } from './control.ts';

	type Option = { value: string; label: string };
	let {
		label,
		name,
		value,
		options,
		error
	}: { label: string; name: string; value: string; options: Option[]; error?: string } = $props();
	const id = $derived(`field-${name}`);
</script>

<div class="grid gap-1">
	<label for={id} class="font-bold">{label}</label>
	<select
		{id}
		{name}
		aria-invalid={error ? 'true' : undefined}
		aria-describedby={error ? `${id}-error` : undefined}
		class={controlClass(!!error)}
	>
		{#each options as option (option.value)}
			<option value={option.value} selected={option.value === value}>{option.label}</option>
		{/each}
	</select>
	{#if error}<span id="{id}-error" class="font-bold text-danger">{error}</span>{/if}
</div>
