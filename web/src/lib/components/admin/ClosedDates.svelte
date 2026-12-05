<script lang="ts">
	import Button from '#lib/components/ui/Button.svelte';
	import ErrorSummary from '#lib/components/ui/ErrorSummary.svelte';
	import Field from '#lib/components/ui/Field.svelte';
	import { formatDate, type DateFormat } from '#lib/format.ts';
	import { closedDateLabels, type ClosedDateErrors, type ClosedDateValues } from '#lib/schemas/schedule.ts';
	import { summarize } from '#lib/schemas/form.ts';
	import PageIntro from './PageIntro.svelte';
	import Panel from './Panel.svelte';

	export type ClosedDate = { date: string; note: string | null };
	let {
		dates,
		dateFormat,
		values = { date: '', note: '' },
		errors = {}
	}: { dates: ClosedDate[]; dateFormat: DateFormat; values?: ClosedDateValues; errors?: ClosedDateErrors } = $props();
	const summary = $derived(summarize(errors, closedDateLabels));
</script>

<PageIntro title="Closed dates" lead="No slots are offered on these dates." />

<div class="@container">
	<div class="grid gap-5 @2xl:grid-cols-[minmax(0,1fr)_var(--size-aside)] @2xl:items-start @2xl:gap-6">
		<Panel title="Coming up">
			{#if dates.length === 0}
				<p class="text-muted">No dates are closed. Customers can book every open day.</p>
			{:else}
				<ul class="list-none p-0">
					{#each dates as d (d.date)}
						{@const label = formatDate(d.date, dateFormat)}
						<li
							class="grid grid-cols-1 items-center gap-x-4 gap-y-3 border-line py-3 not-first:border-t-(length:--border-thin) min-[600px]:grid-cols-[minmax(0,1fr)_auto]"
						>
							<div class="grid min-w-0 gap-1">
								<span class="font-bold break-words">{label}</span>
								{#if d.note}<span class="break-words text-muted">{d.note}</span>{/if}
							</div>
							<form method="POST" action="?/reopen" class="flex justify-end">
								<input type="hidden" name="date" value={d.date} />
								<Button variant="secondary" type="submit" aria-label="Reopen {label}">Reopen</Button>
							</form>
						</li>
					{/each}
				</ul>
			{/if}
		</Panel>
		<Panel title="Close a date">
			<form method="POST" action="?/close" novalidate class="grid gap-5">
				{#if summary.length > 0}
					<ErrorSummary title="Check the highlighted fields." items={summary} />
				{/if}
				<Field label="Date" name="date" type="date" value={values.date} error={errors.date} required />
				<Field
					label="Note for you"
					name="note"
					optional
					value={values.note}
					error={errors.note}
					placeholder="New Year's Eve"
					maxlength={100}
				/>
				<Button type="submit" block>Close this date</Button>
			</form>
		</Panel>
	</div>
</div>
