<script lang="ts">
	import Button from '#lib/components/ui/Button.svelte';
	import Checkbox from '#lib/components/ui/Checkbox.svelte';
	import ErrorSummary from '#lib/components/ui/ErrorSummary.svelte';
	import Field from '#lib/components/ui/Field.svelte';
	import { errorSummary, fieldLabels as labels, type FieldErrors } from '#lib/schemas/product.ts';

	export type BreadValues = { name: string; description: string; price: string; maxPerOrder: string; onSale: boolean };
	let {
		title,
		values,
		errors = {},
		submitLabel
	}: { title: string; values: BreadValues; errors?: FieldErrors; submitLabel: string } = $props();
	const summary = $derived(errorSummary(errors));
</script>

<div class="max-w-(--size-measure) pt-2 pb-6">
	<h1
		class="font-display text-[min(var(--text-3xl),15vw)] leading-tight font-bold text-balance break-words min-[720px]:text-4xl"
	>
		{title}
	</h1>
</div>

<div class="@container">
	<div class="grid gap-5 @2xl:grid-cols-[minmax(0,1fr)_var(--size-aside)] @2xl:items-start @2xl:gap-6">
		<section class="min-w-0 rounded-lg bg-surface p-6">
			<form method="POST" class="grid max-w-(--size-measure) gap-5" novalidate>
				{#if summary.length > 0}
					<ErrorSummary title="Check the highlighted fields." items={summary} />
				{/if}
				<Field label={labels.name} name="name" value={values.name} error={errors.name} required maxlength={120} />
				<Field
					label={labels.description}
					name="description"
					optional
					value={values.description}
					error={errors.description}
					maxlength={200}
				/>
				<Field
					label={labels.price}
					name="price"
					value={values.price}
					error={errors.price}
					inputmode="decimal"
					required
				/>
				<Field
					label={labels.maxPerOrder}
					name="maxPerOrder"
					value={values.maxPerOrder}
					error={errors.maxPerOrder}
					inputmode="numeric"
					required
				/>
				<Checkbox label={labels.onSale} name="onSale" checked={values.onSale} />
				<div class="grid gap-3 min-[600px]:flex min-[600px]:flex-wrap min-[600px]:items-center">
					<Button type="submit">{submitLabel}</Button>
					<Button variant="secondary" href="/admin/bread">Cancel</Button>
				</div>
			</form>
		</section>
		<aside class="min-w-0 rounded-lg bg-surface p-6">
			<h2 class="mb-4 font-display text-xl leading-tight font-bold">Old orders don’t change</h2>
			<p class="text-muted">Orders already placed keep the name and price they had when the customer ordered.</p>
		</aside>
	</div>
</div>
