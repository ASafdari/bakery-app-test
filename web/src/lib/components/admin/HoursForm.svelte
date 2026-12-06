<script lang="ts">
	import Alert from '#lib/components/ui/Alert.svelte';
	import Button from '#lib/components/ui/Button.svelte';
	import ErrorSummary from '#lib/components/ui/ErrorSummary.svelte';
	import Field from '#lib/components/ui/Field.svelte';
	import Select from '#lib/components/ui/Select.svelte';
	import { controlClass } from '#lib/components/ui/control.ts';
	import { dayLabels, hoursSummary, slotLengths, type HoursErrors, type HoursValues } from '#lib/schemas/schedule.ts';
	import PageIntro from './PageIntro.svelte';
	import Panel from './Panel.svelte';

	let { values, errors = {}, saved = false }: { values: HoursValues; errors?: HoursErrors; saved?: boolean } = $props();
	const summary = $derived(hoursSummary(errors));
</script>

<PageIntro title="Hours and slots" lead="Customers see slots inside these hours, up to 7 days ahead." />

<form method="POST" novalidate class="@container grid gap-6">
	{#if summary.length > 0}
		<ErrorSummary title="Check the highlighted fields." items={summary} />
	{:else if saved}
		<Alert tone="ok" title="Hours saved.">Customers see the new slots now.</Alert>
	{/if}
	<div class="grid gap-5 @2xl:grid-cols-[minmax(0,1fr)_var(--size-aside)] @2xl:items-start @2xl:gap-6">
		<Panel title="Opening hours">
			<ul class="max-w-(--size-list) list-none p-0">
				{#each values.days as d (d.day)}
					{@const error = errors[d.day]}
					<li
						class="group flex max-w-[36rem] flex-wrap items-center justify-between gap-x-4 gap-y-1 border-line py-3 not-first:border-t-(length:--border-thin) @[30rem]:grid @[30rem]:grid-cols-[8rem_auto_minmax(0,1fr)]"
					>
						<span class="font-bold break-words">{dayLabels[d.day]}</span>
						<label class="flex min-h-(--size-target) items-center gap-3">
							<input
								type="checkbox"
								name="{d.day}-open"
								checked={d.open}
								aria-label="Open on {dayLabels[d.day]}"
								class="size-6 accent-brand"
							/>
							Open
						</label>
						<span class="col-span-full flex basis-full flex-wrap items-center gap-2 text-muted @[30rem]:col-span-1">
							<span class="hidden flex-wrap items-center gap-2 group-has-[:checked]:flex">
								<input
									id="field-{d.day}-opens"
									name="{d.day}-opens"
									value={d.opens}
									aria-label="{dayLabels[d.day]} opens"
									aria-invalid={error ? 'true' : undefined}
									aria-describedby={error ? `field-${d.day}-error` : undefined}
									autocomplete="off"
									class="{controlClass(!!error, 'w-28')} text-center"
								/>
								<span>to</span>
								<input
									id="field-{d.day}-closes"
									name="{d.day}-closes"
									value={d.closes}
									aria-label="{dayLabels[d.day]} closes"
									aria-invalid={error ? 'true' : undefined}
									aria-describedby={error ? `field-${d.day}-error` : undefined}
									autocomplete="off"
									class="{controlClass(!!error, 'w-28')} text-center"
								/>
							</span>
							<span class="group-has-[:checked]:hidden">Closed all day</span>
						</span>
						{#if error}
							<span id="field-{d.day}-error" class="col-span-full basis-full font-bold text-danger">{error}</span>
						{/if}
					</li>
				{/each}
			</ul>
		</Panel>
		<Panel title="Slots">
			<div class="grid gap-5">
				<Select
					label="Slot length"
					name="slotMinutes"
					value={values.slotMinutes}
					error={errors.slotMinutes}
					options={slotLengths.map((m) => ({ value: String(m), label: `${m} minutes` }))}
				/>
				<Field
					label="Orders per slot"
					name="capacityPerSlot"
					value={values.capacityPerSlot}
					error={errors.capacityPerSlot}
					hint="Lowering this never cancels orders already placed."
					inputmode="numeric"
				/>
				<Field
					label="Order by, the day before"
					name="cutoffDayBefore"
					value={values.cutoffDayBefore}
					error={errors.cutoffDayBefore}
					autocomplete="off"
				/>
			</div>
		</Panel>
	</div>
	<div class="grid min-[600px]:flex">
		<Button type="submit">Save hours and slots</Button>
	</div>
</form>
