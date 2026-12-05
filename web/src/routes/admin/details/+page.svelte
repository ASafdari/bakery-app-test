<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import DetailsForm from '#lib/components/admin/DetailsForm.svelte';

	let { data, form } = $props();
</script>

<svelte:head><title>Bakery details · Admin</title></svelte:head>

<AdminShell bakeryName={data.bakery.name} current="details">
	<DetailsForm
		values={form?.values ?? data.values}
		timeZones={data.timeZones}
		errors={form && 'errors' in form ? form.errors : undefined}
		saveFailed={form && 'saveFailed' in form ? form.saveFailed : false}
		saved={form && 'saved' in form ? form.saved : false}
	/>
</AdminShell>
