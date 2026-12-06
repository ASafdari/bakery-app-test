<script lang="ts">
	import CustomerShell from '#lib/components/order/CustomerShell.svelte';
	import OrderConfirmation from '#lib/components/order/OrderConfirmation.svelte';

	let { data } = $props();
</script>

<svelte:head>
	<title>Order {data.order.code} · {data.bakery.name}</title>
	<!-- The link carries the order's token: don't pass it on to other sites. -->
	<meta name="referrer" content="no-referrer" />
</svelte:head>

<CustomerShell bakeryName={data.bakery.name} narrow>
	<OrderConfirmation bakery={data.bakery} order={data.order} />
</CustomerShell>
