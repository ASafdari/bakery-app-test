<script lang="ts">
	import type { Snippet } from 'svelte';

	type Section = 'bread' | 'hours' | 'closed' | 'orders' | 'details' | 'staff';
	let { bakeryName, current, children }: { bakeryName: string; current: Section; children: Snippet } = $props();

	const sections: { id: Section; label: string; href: string }[] = [
		{ id: 'bread', label: 'Bread', href: '/admin/bread' },
		{ id: 'hours', label: 'Hours and slots', href: '/admin/hours' },
		{ id: 'closed', label: 'Closed dates', href: '/admin/closed-dates' },
		{ id: 'orders', label: 'Orders', href: '/admin/orders' },
		{ id: 'details', label: 'Bakery details', href: '/admin/details' },
		{ id: 'staff', label: 'Staff devices', href: '/admin/staff' }
	];
	const column = 'mx-auto w-full max-w-(--size-content) px-5 min-[960px]:px-8';
</script>

<header class="{column} grid grid-cols-[minmax(0,1fr)_auto] items-start gap-3 py-4">
	<span class="font-display text-lg leading-tight font-bold break-words text-brand">{bakeryName}</span>
	<form method="POST" action="/auth/logout">
		<button class="min-h-(--size-target) font-bold underline underline-offset-4">Sign out</button>
	</form>
</header>
<nav aria-label="Admin" class="{column} flex flex-wrap gap-2 pb-3">
	{#each sections as s (s.id)}
		<a
			href={s.href}
			aria-current={s.id === current ? 'page' : undefined}
			class="inline-flex min-h-(--size-target) items-center rounded-pill px-4 font-bold no-underline {s.id === current
				? 'bg-brand text-on-brand'
				: 'bg-surface text-text hover:bg-quiet'}"
		>
			{s.label}
		</a>
	{/each}
</nav>
<main class="{column} pb-12">
	{@render children()}
</main>
