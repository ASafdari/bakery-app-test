<script lang="ts">
	import { formatDate, formatPrice, formatTime } from '#lib/format.ts';
	import { dayParts, keepEndTogether, laterPart } from '#lib/order/display.ts';
	import type { Confirmation, CustomerBakery } from './types.ts';

	// Confirmation page after placing an order (approved confirmation-01…04; AC-003).
	let { bakery, order }: { bakery: CustomerBakery; order: Confirmation } = $props();
	const price = (cents: number) => formatPrice(cents, bakery.priceFormat);
	const time = (t: string) => formatTime(t, bakery.timeFormat);
	const [user, domain] = $derived(order.email.split('@'));
	// Keep "27 November," together so the date never splits; the time may wrap at large text (approved confirmation-01).
	const weekdayFirst = $derived(
		bakery.dateFormat === 'weekday-day-month' || bakery.dateFormat === 'short-weekday-day-month'
	);
	const cancelWeekday = $derived(
		weekdayFirst ? `${formatDate(order.cancelUntilDate, bakery.dateFormat).split(' ')[0]} ` : ''
	);
	const cancelRest = $derived(
		weekdayFirst
			? laterPart(order.cancelUntilDate, bakery.dateFormat)
			: formatDate(order.cancelUntilDate, bakery.dateFormat)
	);
	const card = 'grid min-w-0 gap-3 rounded-lg bg-surface p-6 @container';
</script>

<div class="grid gap-5">
	<section class={card}>
		<span
			class="inline-flex items-center justify-self-start rounded-pill bg-success-soft px-3 py-1 text-sm font-bold whitespace-nowrap text-success"
		>
			Reserved
		</span>
		<div class="grid grid-cols-1 gap-4 @min-[30rem]:grid-cols-[minmax(0,1fr)_auto] @min-[30rem]:items-center">
			<div class="grid gap-3">
				<h1
					class="font-display text-[min(var(--text-3xl),15vw)] leading-tight font-bold text-balance break-words min-[720px]:text-4xl"
				>
					See you {dayParts(order.date).weekday} at {time(order.slotStart)}
				</h1>
				<p class="font-display text-lg leading-tight font-bold">{laterPart(order.date, bakery.dateFormat)}</p>
				{#if bakery.address}<p>{bakery.address}</p>{/if}
			</div>
			<div class="px-2 py-3">
				<span
					class="inline-grid -rotate-2 justify-items-start rounded-sm bg-brand px-5 py-3 text-on-brand shadow-(--shadow-slip)"
					aria-label="Order code {order.code.split('').join(' ')}"
				>
					<small class="text-sm font-bold">Order code</small>
					<b class="font-display text-[min(calc(var(--text-4xl)*1.5),18vw)] leading-none font-bold tracking-[.06em]">
						{order.code}
					</b>
				</span>
			</div>
		</div>
		<p>
			Show this code at the counter. It's in your email too, sent to <b class="[overflow-wrap:anywhere]">
				{user}@<wbr />{domain}
			</b>.
		</p>
	</section>

	<section class={card}>
		<h2 class="mb-1 font-display text-xl leading-tight font-bold">Your order</h2>
		<ul class="grid list-none gap-2 p-0">
			{#each order.lines as line, i (i)}
				<li class="flex items-start justify-between gap-3 tabular-nums @max-[14rem]:flex-col @max-[14rem]:gap-0">
					<span class="[overflow-wrap:anywhere]">{line.quantity} × {keepEndTogether(line.name)}</span>
					<span class="whitespace-nowrap @max-[14rem]:self-end">{price(line.unitPriceCents * line.quantity)}</span>
				</li>
			{/each}
		</ul>
		<p
			class="flex items-baseline justify-between gap-3 border-t-(length:--border-thin) border-line-strong pt-3 tabular-nums @max-[14rem]:flex-col @max-[14rem]:gap-0"
		>
			<span>Pay at pickup</span>
			<b class="font-display text-xl leading-tight font-bold whitespace-nowrap normal-nums @max-[14rem]:self-end">
				{price(order.totalCents)}
			</b>
		</p>
	</section>

	<section class="rounded-lg bg-accent p-6 text-on-accent">
		<p>
			Need to cancel? Use the link in your email before <b>
				{cancelWeekday}<span class="whitespace-nowrap">{cancelRest},</span>
				{time(order.cancelUntilTime)}
			</b>.
		</p>
	</section>

	<div>
		<a
			class="inline-flex min-h-(--size-control) w-full items-center justify-center rounded-pill bg-surface px-6 py-3 font-bold text-brand no-underline min-[600px]:w-auto shadow-[inset_0_0_0_var(--border-base)_var(--color-brand)] hover:bg-quiet"
			href="/"
		>
			Order more bread
		</a>
	</div>
</div>
