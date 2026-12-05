<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import BreadForm from '#lib/components/admin/BreadForm.svelte';

	let { data, form } = $props();
	const empty = { name: '', description: '', price: '', maxPerOrder: '6', onSale: true };
</script>

<svelte:head><title>Add bread · Admin</title></svelte:head>

<AdminShell bakeryName={data.bakery.name} current="bread">
	<BreadForm title="Add bread" submitLabel="Add bread" values={form?.values ?? empty} errors={form?.errors} />
</AdminShell>
