<script lang="ts">
	import { untrack } from 'svelte';
	import type { Action } from 'svelte/action';
	import Alert from '#lib/components/ui/Alert.svelte';
	import Button from '#lib/components/ui/Button.svelte';
	import Field from '#lib/components/ui/Field.svelte';
	import { focusRing } from '#lib/components/ui/control.ts';
	import { focusOnMount } from '#lib/components/ui/focus.ts';
	import { formatDate, formatPrice, formatTime } from '#lib/format.ts';
	import {
		addDays,
		defaultDate,
		dayState,
		nextOpenAfter,
		slotLabel,
		type BookingDay,
		type Slot
	} from '#lib/order/booking.ts';
	import { countItems, dayParts, hhmm, keepEndTogether } from '#lib/order/display.ts';
	import { orderSummary, step, type OrderErrors, type OrderValues } from '#lib/schemas/order.ts';
	import { radioKeys } from './radio-keys.ts';
	import type { CustomerBakery, Product, PublicSchedule } from './types.ts';

	// The customer order page (approved order-01…10; AC-001–AC-006). Works without JavaScript: every stepper,
	// day and time button posts its own form action and the page comes back with the choice made. With
	// JavaScript those buttons change the form in place and only Reserve posts.
	type Props = {
		bakery: CustomerBakery;
		schedule: PublicSchedule;
		products: Product[];
		days: BookingDay[];
		slots: Record<string, Slot[]>;
		values?: OrderValues;
		errors?: OrderErrors;
		slotTaken?: string;
		sendFailed?: boolean;
		rateLimited?: boolean;
		enhance?: Action<HTMLFormElement>;
	};
	let {
		bakery,
		schedule,
		products,
		days,
		slots,
		values,
		errors = {},
		slotTaken,
		sendFailed = false,
		rateLimited = false,
		enhance = () => {}
	}: Props = $props();

	// The page remounts this component after each post (the route keys it on the action result), so the
	// props are only the starting point.
	let v: OrderValues = $state(
		untrack(() => {
			const start = values ?? { quantities: {}, date: '', slotStart: '', name: '', email: '', phone: '' };
			const date = days.some((d) => d.date === start.date && (d.state === 'open' || d.state === 'full'))
				? start.date
				: (defaultDate(days) ?? '');
			return {
				...start,
				quantities: { ...start.quantities },
				date,
				slotStart: date === start.date ? start.slotStart : ''
			};
		})
	);

	const price = (cents: number) => formatPrice(cents, bakery.priceFormat);
	const time = (t: string) => formatTime(t, bakery.timeFormat);
	const date = (d: string) => formatDate(d, bakery.dateFormat);

	const daySlots = $derived(slots[v.date] ?? []);
	const chosenDay = $derived(days.find((d) => d.date === v.date));
	const nextOpen = $derived(v.date ? nextOpenAfter(days, v.date) : undefined);
	const lines = $derived(
		products.flatMap((p) => {
			const quantity = v.quantities[p.id] ?? 0;
			return quantity > 0 ? [{ product: p, quantity }] : [];
		})
	);
	const total = $derived(lines.reduce((sum, l) => sum + l.product.priceCents * l.quantity, 0));
	const firstDay = $derived(days[0]);
	const firstOpen = $derived(days.find((d) => d.state === 'open'));
	const summary = $derived(Object.keys(errors).length > 0 ? orderSummary(errors, products) : undefined);
	const cancelUntil = $derived(v.date ? `${date(addDays(v.date, -1))}, ${time(schedule.cutoffDayBefore)}` : undefined);
	const cta = $derived(
		sendFailed ? 'Try again' : v.slotStart ? `Reserve for ${time(v.slotStart)}` : 'Pick a pickup time'
	);

	// Roving tabindex: Tab reaches each group once, on the chosen option, else on the first choosable one.
	const choosableDays = $derived(days.filter((d) => d.state === 'open' || d.state === 'full'));
	const dayTab = $derived(choosableDays.some((d) => d.date === v.date) ? v.date : choosableDays[0]?.date);
	const openSlots = $derived(daySlots.filter((s) => s.state === 'open').map((s) => hhmm(s.start)));
	const slotTab = $derived(openSlots.includes(v.slotStart) ? v.slotStart : openSlots[0]);

	function change(event: MouseEvent, update: () => void) {
		event.preventDefault(); // with JavaScript the choice is made here, not by posting the form
		update();
	}

	const card = 'min-w-0 rounded-lg bg-surface p-6 @container';
	const h2 = 'mb-4 font-display text-xl leading-tight font-bold';
	const option = `${focusRing} grid justify-items-center rounded-pill border-(length:--border-base) border-line-strong bg-surface aria-checked:border-brand aria-checked:bg-accent aria-disabled:cursor-not-allowed aria-disabled:border-dashed aria-disabled:bg-transparent aria-disabled:text-muted`;
	const roundBtn = `${focusRing} grid size-(--size-target) place-items-center rounded-pill text-xl leading-none font-bold disabled:cursor-not-allowed disabled:text-muted`;
	const ctaClass = `${focusRing} inline-flex min-h-(--size-control) items-center justify-center rounded-pill px-6 py-3 text-center font-bold bg-brand text-on-brand shadow-(--shadow-cta) hover:bg-brand-hover disabled:cursor-not-allowed disabled:bg-quiet disabled:text-text disabled:shadow-[inset_0_0_0_var(--border-base)_var(--color-line-strong)]`;
</script>

{#snippet orderAlert()}
	{#if summary}
		<div role="alert" class="grid max-w-(--size-measure) gap-1 rounded-sm bg-danger-soft p-4">
			<b class="font-bold text-danger">{summary.title}</b>
			<span>
				Check your
				{#each summary.fields as field, i (field.href)}{#if i > 0}{i === summary.fields.length - 1
							? ' and '
							: ', '}{/if}<a class="{focusRing} font-bold underline underline-offset-4" href={field.href}>
						{field.label}
					</a>{/each}, then reserve again.
			</span>
		</div>
	{:else if sendFailed}
		<Alert title="Your order wasn't sent.">Check your connection, then try again. Nothing was reserved yet.</Alert>
	{:else if rateLimited}
		<Alert title="Your order wasn't sent.">
			Too many orders from this connection. Try again in a few minutes. Nothing was reserved.
		</Alert>
	{/if}
{/snippet}

<div class="max-w-(--size-measure) pt-2 pb-6">
	<h1
		class="font-display text-[min(var(--text-3xl),15vw)] leading-tight font-bold text-balance break-words min-[720px]:text-4xl"
	>
		Reserve your bread
	</h1>
	<p class="mt-2 text-muted">Pick your loaves and a pickup time. Pay when you collect.</p>
</div>

{#if products.length === 0}
	<!-- In the main column, where the bread would be (approved order-09). -->
	<div class="grid @min-[42rem]:grid-cols-[minmax(0,1fr)_var(--size-aside)] @min-[42rem]:gap-6">
		<div class="grid justify-items-start gap-2 rounded-lg bg-surface p-6">
			<p class="font-display text-xl leading-tight font-bold text-balance">Nothing to reserve right now</p>
			<p>
				The bakery hasn't put bread up for pre‑order yet. {#if bakery.phone}Call {bakery.phone} to order by phone.{/if}
			</p>
			{#if bakery.phone}
				<Button variant="secondary" href="tel:{bakery.phone.replace(/[^\d+]/g, '')}">Call {bakery.phone}</Button>
			{/if}
		</div>
	</div>
{:else}
	<form method="POST" action="?/reserve" use:enhance>
		<!-- Enter in a text field submits with the first submit button: make that Reserve, not a stepper. -->
		<button hidden> Reserve </button>
		{#each Object.entries(v.quantities) as [id, quantity] (id)}
			<input type="hidden" name="qty-{id}" value={quantity} />
		{/each}
		<input type="hidden" name="date" value={v.date} />
		<input type="hidden" name="slotStart" value={v.slotStart} />

		<div
			class="grid gap-5 @min-[42rem]:grid-cols-[minmax(0,1fr)_var(--size-aside)] @min-[42rem]:items-start @min-[42rem]:gap-6"
		>
			<div class="grid min-w-0 gap-5">
				<section class={card} id="bread" tabindex="-1">
					<h2 class={h2}>Bread</h2>
					{#if errors.lines}<p class="mb-4 font-bold text-danger">{errors.lines}</p>{/if}
					<ul class="list-none p-0">
						{#each products as p (p.id)}
							{@const quantity = v.quantities[p.id] ?? 0}
							{@const error = errors[`qty-${p.id}`]}
							<li
								class="grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-3 gap-y-2 py-3 not-first:border-t-(length:--border-thin) not-first:border-line @max-[440px]:grid-cols-1"
							>
								<div class="min-w-0">
									<span class="font-bold [overflow-wrap:anywhere]">{keepEndTogether(p.name)}</span>
									{#if p.description}<span class="block text-muted">{p.description}</span>{/if}
								</div>
								<div class="flex items-center gap-3 @max-[440px]:justify-between">
									<span class="font-bold tabular-nums">{price(p.priceCents)}</span>
									<div
										id="qty-{p.id}"
										class="flex min-w-[calc(var(--size-target)*2+var(--spacing-8)+var(--spacing-2))] items-center justify-end gap-1"
									>
										{#if quantity === 0}
											<button
												class="{roundBtn} bg-brand text-on-brand"
												name="step"
												value="{p.id}:1"
												formaction="?/step"
												aria-label="Add {p.name}"
												onclick={(e) => change(e, () => (v = step(v, p, 1)))}
											>
												+
											</button>
										{:else}
											<button
												class="{roundBtn} bg-quiet text-brand"
												name="step"
												value="{p.id}:-1"
												formaction="?/step"
												aria-label="One fewer {p.name}"
												onclick={(e) => change(e, () => (v = step(v, p, -1)))}
											>
												−
											</button>
											<output
												class="min-w-8 text-center font-bold tabular-nums"
												aria-label="{p.name} quantity"
												aria-live="polite"
											>
												{quantity}
											</output>
											<button
												class="{roundBtn} bg-quiet text-brand"
												name="step"
												value="{p.id}:1"
												formaction="?/step"
												aria-label="One more {p.name}"
												disabled={quantity >= p.maxPerOrder}
												onclick={(e) => change(e, () => (v = step(v, p, 1)))}
											>
												+
											</button>
										{/if}
									</div>
								</div>
								{#if error}
									<p class="col-span-full font-bold text-danger">{error}</p>
								{:else if quantity >= p.maxPerOrder}
									<p class="col-span-full text-muted">That's the most you can order of this loaf.</p>
								{/if}
							</li>
						{/each}
					</ul>
				</section>

				<section class={card}>
					<h2 class={h2}>Pickup day</h2>
					{#if firstDay?.state === 'too_late'}
						{@const parts = dayParts(firstDay.date)}
						<div class="mb-4">
							<Alert tone="warn" title="Orders for {parts.weekday} closed at {time(schedule.cutoffDayBefore)} today.">
								{#if firstOpen}The first day you can still order for is {date(firstOpen.date)}.{/if}
							</Alert>
						</div>
					{/if}
					{#if errors.date}<p class="mb-4 font-bold text-danger">{errors.date}</p>{/if}
					<div class="flex flex-wrap gap-2" role="radiogroup" aria-label="Pickup day" id="field-date" tabindex="-1">
						{#each days as d (d.date)}
							{@const parts = dayParts(d.date)}
							{@const off = d.state === 'closed' || d.state === 'too_late'}
							{@const checked = d.date === v.date}
							<button
								class="{option} min-w-16 flex-none px-3 py-2"
								role="radio"
								aria-checked={checked}
								aria-disabled={off ? 'true' : undefined}
								tabindex={d.date === dayTab ? 0 : -1}
								type={off ? 'button' : 'submit'}
								name={off ? undefined : 'pick-date'}
								value={d.date}
								formaction={off ? undefined : '?/day'}
								onclick={(e) =>
									change(e, () => {
										if (!off) v = { ...v, date: d.date, slotStart: '' };
									})}
								onkeydown={radioKeys}
							>
								<span class="text-sm">{parts.short}</span>
								<b class="font-display text-lg leading-tight font-bold tabular-nums">{parts.day}</b>
								{#if d.state === 'closed'}<i class="text-sm not-italic">Closed</i>
								{:else if d.state === 'too_late'}<i class="text-sm not-italic">Too late</i>{/if}
							</button>
						{/each}
					</div>
				</section>

				{#if chosenDay}
					<section class={card}>
						<h2 class={h2}>
							Pickup time<span class="mt-1 block font-body text-base font-normal text-muted">{date(v.date)}</span>
						</h2>
						{#if slotTaken}
							<div class="{focusRing} mb-4" tabindex="-1" use:focusOnMount>
								<Alert title="{time(slotTaken)} just filled up.">
									Your bread is still in your order. Pick another time to reserve it.
								</Alert>
							</div>
						{/if}
						{#if errors.slotStart}<p class="mb-4 font-bold text-danger">{errors.slotStart}</p>{/if}
						{#if dayState(daySlots) === 'full'}
							{@const parts = dayParts(v.date)}
							<div
								class="grid justify-items-start gap-2 rounded-lg border-(length:--border-base) border-line-strong bg-surface p-6"
							>
								<p class="font-display text-xl leading-tight font-bold">{parts.weekday} is full</p>
								<p>
									Every pickup time is taken. {#if nextOpen}{dayParts(nextOpen.date).weekday}
										{dayParts(nextOpen.date).day} still has times free.{/if}
								</p>
								{#if nextOpen}
									{@const next = nextOpen}
									<Button
										variant="secondary"
										name="pick-date"
										value={next.date}
										formaction="?/day"
										onclick={(e: MouseEvent) => change(e, () => (v = { ...v, date: next.date, slotStart: '' }))}
									>
										Show {dayParts(next.date).weekday}
									</Button>
								{/if}
							</div>
						{:else}
							<div
								class="grid grid-cols-3 gap-2 @max-[15rem]:grid-cols-2 @max-[15rem]:gap-3 @min-[34rem]:grid-cols-5"
								role="radiogroup"
								aria-label="Pickup time"
								id="field-slotStart"
								tabindex="-1"
							>
								{#each daySlots as s (s.start)}
									{@const start = hhmm(s.start)}
									{@const off = s.state !== 'open'}
									{@const checked = start === v.slotStart}
									<button
										class="{option} group min-w-0 px-1 py-2"
										role="radio"
										aria-checked={checked}
										aria-disabled={off ? 'true' : undefined}
										tabindex={start === slotTab ? 0 : -1}
										type={off ? 'button' : 'submit'}
										name={off ? undefined : 'pick-slot'}
										value={start}
										formaction={off ? undefined : '?/slot'}
										onclick={(e) =>
											change(e, () => {
												if (!off) v = { ...v, slotStart: start };
											})}
										onkeydown={radioKeys}
									>
										<b
											class="font-display text-lg leading-tight font-bold tabular-nums group-aria-disabled:line-through group-aria-disabled:decoration-(length:--border-base)"
										>
											{time(start)}
										</b>
										<i class="text-sm text-muted not-italic group-aria-checked:text-on-accent">
											{slotLabel(s, checked)}
										</i>
									</button>
								{/each}
							</div>
						{/if}
					</section>
				{/if}

				<section class={card}>
					<h2 class={h2}>Your details</h2>
					<div class="grid max-w-(--size-measure) gap-5">
						<Field label="Name" name="name" value={v.name} error={errors.name} autocomplete="name" maxlength={80} />
						<Field
							label="Email"
							name="email"
							type="email"
							value={v.email}
							error={errors.email}
							hint="We send your order code and a cancel link here."
							autocomplete="email"
						/>
						<Field
							label="Phone"
							name="phone"
							optional
							type="tel"
							inputmode="tel"
							value={v.phone}
							error={errors.phone}
							placeholder="In case we need to reach you"
							autocomplete="tel"
						/>
					</div>
					<p class="mt-3 text-muted">
						We keep your details for 30 days after pickup. <a
							class="{focusRing} font-bold underline underline-offset-4"
							href="/privacy"
						>
							Privacy notice
						</a>
					</p>
				</section>
			</div>

			<aside class="{card} @min-[42rem]:sticky @min-[42rem]:top-4" aria-label="Your order">
				<h2 class="mb-4">
					<span class="inline-grid -rotate-2 rounded-sm bg-brand px-3 py-1 text-on-brand shadow-(--shadow-slip)">
						<b class="font-display text-xl leading-tight font-bold">Your order</b>
					</span>
				</h2>
				{#if summary || sendFailed || rateLimited}
					<!-- Focus moves to the message after a failed submit (design: Accessibility). -->
					<div class="{focusRing} mb-4" tabindex="-1" use:focusOnMount>{@render orderAlert()}</div>
				{/if}
				<ul class="grid list-none gap-2 p-0">
					{#each lines as l (l.product.id)}
						<li class="flex items-start justify-between gap-3 tabular-nums @max-[14rem]:flex-col @max-[14rem]:gap-0">
							<span class="[overflow-wrap:anywhere]">{l.quantity} × {keepEndTogether(l.product.name)}</span>
							<span class="whitespace-nowrap @max-[14rem]:self-end">{price(l.product.priceCents * l.quantity)}</span>
						</li>
					{/each}
				</ul>
				<p
					class="mt-3 flex items-baseline justify-between gap-3 border-t-(length:--border-thin) border-line-strong pt-3 tabular-nums @max-[14rem]:flex-col @max-[14rem]:gap-0"
				>
					<span>Pay at pickup</span>
					<b class="font-display text-xl leading-tight font-bold whitespace-nowrap normal-nums @max-[14rem]:self-end">
						{price(total)}
					</b>
				</p>
				{#if v.date}
					<p class="my-3 font-bold">
						{date(v.date)}{#if v.slotStart}, {time(v.slotStart)}{/if}
					</p>
				{/if}
				<button class="{ctaClass} mt-2 min-h-16 w-full text-lg max-[719px]:hidden" disabled={!v.slotStart}>
					{cta}
				</button>
				{#if cancelUntil}
					<p class="mt-3 text-muted">Cancel from your confirmation email until {cancelUntil}.</p>
				{/if}
			</aside>
		</div>

		<div
			class="sticky bottom-0 z-10 -mx-5 flex items-center justify-between gap-3 bg-surface px-5 py-3 shadow-(--shadow-raised) min-[720px]:hidden"
			aria-label="Order summary"
			role="group"
		>
			<span class="grid">
				<span class="text-muted">{countItems(v.quantities)}</span>
				<b class="font-display text-xl leading-tight font-bold">{price(total)}</b>
			</span>
			<button class={ctaClass} disabled={!v.slotStart}>{cta}</button>
		</div>
	</form>
{/if}
