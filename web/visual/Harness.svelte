<script lang="ts">
	import AdminShell from '#lib/components/admin/AdminShell.svelte';
	import BreadForm from '#lib/components/admin/BreadForm.svelte';
	import BreadList from '#lib/components/admin/BreadList.svelte';
	import { BAKERY, LONG_BAKERY, bread, longBread } from './fixtures.ts';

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
{:else}
	<p>Unknown screen “{screen}”.</p>
{/if}
