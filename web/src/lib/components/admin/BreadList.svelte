<script lang="ts">
	import Badge from '#lib/components/ui/Badge.svelte';
	import Button from '#lib/components/ui/Button.svelte';
	import { formatPrice, type PriceFormat } from '#lib/format.ts';

	export type BreadRow = { id: string; name: string; priceCents: number; maxPerOrder: number; onSale: boolean };
	let { products, priceFormat = 'euro-dot' }: { products: BreadRow[]; priceFormat?: PriceFormat } = $props();
	// Breakpoints are in px on purpose, like the approved mockups: at 200 % text a 768 px screen keeps its layout.
</script>

<div class="max-w-(--size-measure) pt-2 pb-6">
	<h1 class="font-display text-[min(var(--text-3xl),15vw)] leading-tight font-bold text-balance min-[720px]:text-4xl">
		Bread
	</h1>
	{#if products.length > 0}
		<p class="mt-2 text-pretty text-muted">What customers can reserve. Hidden bread stays on orders already placed.</p>
	{/if}
</div>

{#if products.length === 0}
	<div
		class="grid max-w-[calc(var(--size-list)+var(--spacing-12))] justify-items-start gap-2 rounded-lg bg-surface p-6"
	>
		<p class="font-display text-xl leading-tight font-bold">No bread on sale yet</p>
		<p>Add your first loaf and customers can start reserving it.</p>
		<Button href="/admin/bread/new">Add bread</Button>
	</div>
{:else}
	<section class="max-w-[calc(var(--size-list)+var(--spacing-12))] rounded-lg bg-surface p-6">
		<div class="mb-2 flex flex-wrap items-center justify-between gap-3">
			<h2 class="font-display text-xl leading-tight font-bold">
				{products.length}
				{products.length === 1 ? 'product' : 'products'}
			</h2>
			<Button href="/admin/bread/new">Add bread</Button>
		</div>
		<ul class="list-none p-0">
			{#each products as p (p.id)}
				<li
					class="grid grid-cols-1 items-center gap-x-4 gap-y-1 border-line py-3 not-first:border-t-(length:--border-thin) min-[600px]:grid-cols-[minmax(0,1fr)_auto]"
				>
					<span class="font-bold break-words min-[600px]:max-[959px]:max-w-[25rem]">{p.name}</span>
					<span class="text-muted tabular-nums min-[600px]:col-start-1">
						{formatPrice(p.priceCents, priceFormat)} · up to&nbsp;{p.maxPerOrder} per&nbsp;order
					</span>
					<span
						class="flex items-center justify-end gap-2 min-[600px]:col-start-2 min-[600px]:row-span-2 min-[600px]:row-start-1"
					>
						{#if p.onSale}<Badge tone="ok">On sale</Badge>{:else}<Badge tone="off">Hidden</Badge>{/if}
						<Button variant="secondary" href="/admin/bread/{p.id}" aria-label="Edit {p.name}">Edit</Button>
					</span>
				</li>
			{/each}
		</ul>
	</section>
{/if}
