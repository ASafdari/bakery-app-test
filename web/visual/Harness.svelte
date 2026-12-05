<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import BreadForm from '#lib/components/admin/BreadForm.svelte';
	import BreadList from '#lib/components/admin/BreadList.svelte';
	import ClosedDates from '#lib/components/admin/ClosedDates.svelte';
	import DetailsForm from '#lib/components/admin/DetailsForm.svelte';
	import HoursForm from '#lib/components/admin/HoursForm.svelte';
	import {
		BAKERY,
		LONG_BAKERY,
		bread,
		closedDates,
		details,
		hours,
		hoursErrors,
		hoursWithErrors,
		longBread,
		timeZones
	} from './fixtures.ts';

	let { screen }: { screen: string } = $props();
	const edit = {
		name: 'Seeded rye',
		description: 'Sunflower, pumpkin, flax',
		price: '4,8O',
		maxPerOrder: '6',
		onSale: true
	};
</script>

{#if screen === 'admin-bread-list'}
	<AdminShell bakeryName={BAKERY} current="bread"><BreadList products={bread} /></AdminShell>
{:else if screen === 'admin-bread-edit-error'}
	<AdminShell bakeryName={BAKERY} current="bread">
		<BreadForm
			title="Edit Seeded rye"
			submitLabel="Save bread"
			values={edit}
			errors={{ price: 'Use digits with a comma or dot, like 4,80.' }}
		/>
	</AdminShell>
{:else if screen === 'admin-bread-empty'}
	<AdminShell bakeryName={BAKERY} current="bread"><BreadList products={[]} /></AdminShell>
{:else if screen === 'admin-bread-long'}
	<AdminShell bakeryName={LONG_BAKERY} current="bread"><BreadList products={longBread} /></AdminShell>
{:else if screen === 'admin-hours'}
	<AdminShell bakeryName={BAKERY} current="hours"><HoursForm values={hours} /></AdminShell>
{:else if screen === 'admin-closed-dates'}
	<AdminShell bakeryName={BAKERY} current="closed">
		<ClosedDates dates={closedDates} dateFormat="weekday-day-month" values={{ date: '', note: '' }} />
	</AdminShell>
{:else if screen === 'admin-hours-error'}
	<AdminShell bakeryName={BAKERY} current="hours">
		<HoursForm values={hoursWithErrors} errors={hoursErrors} />
	</AdminShell>
{:else if screen === 'admin-closed-dates-error'}
	<AdminShell bakeryName={BAKERY} current="closed">
		<ClosedDates
			dates={closedDates}
			dateFormat="weekday-day-month"
			values={{ date: '2026-11-20', note: '' }}
			errors={{ date: 'Choose today or a later date.' }}
		/>
	</AdminShell>
{:else if screen === 'admin-details-save-error'}
	<AdminShell bakeryName={BAKERY} current="details">
		<DetailsForm values={details} {timeZones} saveFailed />
	</AdminShell>
{:else}
	<p>Unknown screen “{screen}”.</p>
{/if}
