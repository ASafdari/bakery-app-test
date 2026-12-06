<script lang="ts">
	import { enhance } from '$app/forms';
	import { invalidateAll } from '$app/navigation';
	import { refreshOnFailure } from '#lib/order/enhance.ts';
	import CustomerShell from '#lib/components/order/CustomerShell.svelte';
	import OrderForm from '#lib/components/order/OrderForm.svelte';
	import { formatTime } from '#lib/format.ts';

	let { data, form } = $props();
	const today = $derived(data.schedule.today);
	const afterSubmit = refreshOnFailure(invalidateAll);
	const reserve = (form: HTMLFormElement) => enhance(form, afterSubmit);
</script>

<svelte:head><title>Reserve your bread · {data.bakery.name}</title></svelte:head>

<CustomerShell
	bakeryName={data.bakery.name}
	hours={today
		? `Open today ${formatTime(today.opens, data.bakery.timeFormat)}–${formatTime(today.closes, data.bakery.timeFormat)}`
		: undefined}
>
	<!-- Remount after each post so the form starts from what the server sent back. -->
	{#key form}
		<OrderForm
			bakery={data.bakery}
			schedule={data.schedule}
			products={data.products}
			days={data.days}
			slots={data.slots}
			values={form?.values}
			errors={form?.errors}
			slotTaken={form?.slotTaken}
			sendFailed={form?.sendFailed ?? false}
			rateLimited={form?.rateLimited ?? false}
			enhance={reserve}
		/>
	{/key}
</CustomerShell>
