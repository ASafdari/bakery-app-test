<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import BreadList from '#lib/components/admin/BreadList.svelte';

	let { data } = $props();
</script>

<svelte:head><title>Bread · Admin</title></svelte:head>

<AdminShell bakeryName={data.bakeryName} current="bread">
	<BreadList products={data.products} />
</AdminShell>
