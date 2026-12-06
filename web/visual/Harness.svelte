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
	import CustomerShell from '#lib/components/order/CustomerShell.svelte';
	import OrderConfirmation from '#lib/components/order/OrderConfirmation.svelte';
	import OrderForm from '#lib/components/order/OrderForm.svelte';
	import * as o from './order-fixtures.ts';

	let { screen }: { screen: string } = $props();
	const openToday = 'Open today 07:00–18:00';
	const page = (bakery = o.customerBakery) => ({ bakery, schedule: o.schedule, products: o.products, ...o.week() });
	const edit = {
		name: 'Seeded rye',
		description: 'Sunflower, pumpkin, flax',
		price: '4,8O',
		maxPerOrder: '6',
		onSale: true
	};
</script>

{#if screen.startsWith('order-')}
	{@const long = screen === 'order-long'}
	<CustomerShell bakeryName={long ? o.longCustomerBakery.name : o.customerBakery.name} hours={openToday}>
		{#if screen === 'order-default'}
			<OrderForm {...page()} values={o.chosen} />
		{:else if screen === 'order-errors'}
			<OrderForm
				{...page()}
				values={{ ...o.chosen, name: '', email: 'ana.ruiz@' }}
				errors={{
					name: 'Enter your name so we can find your order',
					email: 'Enter a full email address, like ana@example.com'
				}}
			/>
		{:else if screen === 'order-slot-taken'}
			<OrderForm
				{...page()}
				{...o.week({ '2026-11-28': o.saturdayTaken })}
				values={{ ...o.chosen, slotStart: '' }}
				slotTaken="09:30"
			/>
		{:else if screen === 'order-day-full'}
			<OrderForm
				{...page()}
				{...o.week({ '2026-11-24': o.allFull })}
				values={{ ...o.chosen, date: '2026-11-24', slotStart: '' }}
			/>
		{:else if screen === 'order-cutoff'}
			<OrderForm
				{...page()}
				{...o.week({ '2026-11-24': o.tooLate, '2026-11-25': o.fewLeft })}
				values={{ ...o.chosen, date: '2026-11-25', slotStart: '' }}
			/>
		{:else if screen === 'order-send-failed'}
			<OrderForm {...page()} values={o.chosen} sendFailed />
		{:else if screen === 'order-long'}
			<OrderForm {...page(o.longCustomerBakery)} products={o.longProducts} values={o.longChosen} />
		{:else if screen === 'order-empty'}
			<OrderForm {...page()} products={[]} />
		{/if}
	</CustomerShell>
{:else if screen.startsWith('confirmation-')}
	<CustomerShell bakeryName={screen === 'confirmation-long' ? o.longCustomerBakery.name : o.customerBakery.name} narrow>
		<OrderConfirmation
			bakery={o.customerBakery}
			order={screen === 'confirmation-many'
				? o.manyConfirmation
				: screen === 'confirmation-long'
					? o.longConfirmation
					: o.confirmation}
		/>
	</CustomerShell>
{:else if screen === 'admin-bread-list'}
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
