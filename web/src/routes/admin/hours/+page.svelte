<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import HoursForm from '#lib/components/admin/HoursForm.svelte';

	let { data, form } = $props();
</script>

<svelte:head><title>Hours and slots · Admin</title></svelte:head>

<AdminShell bakeryName={data.bakery.name} current="hours">
	<HoursForm values={form?.values ?? data.values} errors={form?.errors} saved={form?.saved} />
</AdminShell>
