<script lang="ts">
	import { resolve } from '$app/paths';
	import CustomerShell from '#lib/components/order/CustomerShell.svelte';

	// The order page links here (AC-026): the owner's privacy notice text, as written on Bakery details.
	let { data } = $props();
</script>

<svelte:head><title>Privacy notice · {data.bakery.name}</title></svelte:head>

<CustomerShell bakeryName={data.bakery.name} narrow>
	<div class="grid gap-5 rounded-lg bg-surface p-6">
		<h1 class="font-display text-3xl leading-tight font-bold">Privacy notice</h1>
		<p class="whitespace-pre-line">{data.bakery.privacyNotice}</p>
		<a class="font-bold underline underline-offset-4" href={resolve('/(customer)')}>Back to ordering</a>
	</div>
</CustomerShell>
