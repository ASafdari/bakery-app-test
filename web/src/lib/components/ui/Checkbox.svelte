<script lang="ts">
	let { label, name, checked = false }: { label: string; name: string; checked?: boolean } = $props();
</script>

<label class="flex min-h-(--size-target) items-center gap-3">
	<input type="checkbox" {name} {checked} class="size-6 accent-brand" />
	{label}
</label>
