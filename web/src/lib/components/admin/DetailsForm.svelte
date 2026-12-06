<script lang="ts">
	import Alert from '#lib/components/ui/Alert.svelte';
	import Button from '#lib/components/ui/Button.svelte';
	import ErrorSummary from '#lib/components/ui/ErrorSummary.svelte';
	import Field from '#lib/components/ui/Field.svelte';
	import Select from '#lib/components/ui/Select.svelte';
	import TextArea from '#lib/components/ui/TextArea.svelte';
	import { dateFormats, priceFormats, timeFormats } from '#lib/format.ts';
	import {
		detailsLabels as labels,
		detailsSummary,
		type DetailsErrors,
		type DetailsValues
	} from '#lib/schemas/settings.ts';
	import PageIntro from './PageIntro.svelte';

	let {
		values,
		timeZones,
		errors = {},
		saveFailed = false,
		saved = false
	}: {
		values: DetailsValues;
		timeZones: string[];
		errors?: DetailsErrors;
		saveFailed?: boolean;
		saved?: boolean;
	} = $props();
	const summary = $derived(detailsSummary(errors));
	const options = (list: readonly { key: string; label: string }[]) =>
		list.map((f) => ({ value: f.key, label: f.label }));
</script>

<PageIntro title="Bakery details" lead="Shown on the order page, in emails and on the cancel page." />

<section class="max-w-[calc(var(--size-list)+var(--spacing-12))] min-w-0 rounded-lg bg-surface p-6">
	<form method="POST" novalidate>
		<div class="grid max-w-(--size-measure) gap-5">
			{#if summary.length > 0}
				<ErrorSummary title="Check the highlighted fields." items={summary} />
			{:else if saveFailed}
				<Alert title="Details weren't saved.">The connection dropped. Your changes are still here. Save again.</Alert>
			{:else if saved}
				<Alert tone="ok" title="Details saved.">The order page, emails and cancel page use them from now on.</Alert>
			{/if}
			<Field
				label={labels.bakeryName}
				name="bakeryName"
				value={values.bakeryName}
				error={errors.bakeryName}
				required
				maxlength={80}
			/>
			<Field label={labels.address} name="address" value={values.address} error={errors.address} maxlength={200} />
			<Field label={labels.phone} name="phone" value={values.phone} error={errors.phone} type="tel" maxlength={30} />
			<Field
				label={labels.senderEmail}
				name="senderEmail"
				value={values.senderEmail}
				error={errors.senderEmail}
				type="email"
				maxlength={254}
			/>
			<Select
				label={labels.timeZone}
				name="timeZone"
				value={values.timeZone}
				error={errors.timeZone}
				options={timeZones.map((z) => ({ value: z, label: z.replaceAll('_', ' ') }))}
			/>
			<Select
				label={labels.dateFormat}
				name="dateFormat"
				value={values.dateFormat}
				error={errors.dateFormat}
				options={options(dateFormats)}
			/>
			<Select
				label={labels.timeFormat}
				name="timeFormat"
				value={values.timeFormat}
				error={errors.timeFormat}
				options={options(timeFormats)}
			/>
			<Select
				label={labels.priceFormat}
				name="priceFormat"
				value={values.priceFormat}
				error={errors.priceFormat}
				options={options(priceFormats)}
			/>
			<TextArea
				label={labels.privacyNotice}
				name="privacyNotice"
				value={values.privacyNotice}
				error={errors.privacyNotice}
				maxlength={5000}
			/>
		</div>
		<!-- Sticky save bar (approved admin-09): the button stays in reach on a long form. -->
		<div class="sticky bottom-0 -mx-6 mt-8 -mb-6 rounded-b-lg bg-surface px-6 py-4 shadow-raised">
			<Button type="submit">Save details</Button>
		</div>
	</form>
</section>
