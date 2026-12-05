<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import BreadForm from '#lib/components/admin/BreadForm.svelte';

	let { data, form } = $props();
</script>

<svelte:head><title>Edit {data.name} · Admin</title></svelte:head>

<AdminShell bakeryName={data.bakery.name} current="bread">
	<BreadForm
		title="Edit {data.name}"
		submitLabel="Save bread"
		values={form?.values ?? data.values}
		errors={form?.errors}
	/>
</AdminShell>
