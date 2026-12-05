<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import ClosedDates from '#lib/components/admin/ClosedDates.svelte';

	let { data, form } = $props();
</script>

<svelte:head><title>Closed dates · Admin</title></svelte:head>

<AdminShell bakeryName={data.bakery.name} current="closed">
	<ClosedDates dates={data.dates} dateFormat={data.bakery.dateFormat} values={form?.values} errors={form?.errors} />
</AdminShell>
