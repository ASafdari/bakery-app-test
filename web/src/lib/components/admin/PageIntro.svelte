<script lang="ts">
	let { title, lead }: { title: string; lead?: string } = $props();
</script>

<div class="max-w-(--size-measure) pt-2 pb-6">
	<h1
		class="font-display text-[min(var(--text-3xl),15vw)] leading-tight font-bold text-balance break-words min-[720px]:text-4xl"
	>
		{title}
	</h1>
	{#if lead}<p class="mt-2 text-muted">{lead}</p>{/if}
</div>
