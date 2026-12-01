<script lang="ts">
	let { data } = $props();
</script>

<svelte:head><title>Admin</title></svelte:head>

<main class="mx-auto max-w-[var(--size-measure)] p-5">
	<h1 class="font-display text-3xl font-bold">Signed in</h1>
	<p>Permissions: {data.me?.permissions.join(', ') ?? 'unknown'}</p>
	<form method="POST" action="/auth/logout"><button class="underline">Sign out</button></form>
</main>
