<script lang="ts">
	import type { Snippet } from 'svelte';
	import type { HTMLAnchorAttributes, HTMLButtonAttributes } from 'svelte/elements';

	type Variant = 'primary' | 'secondary' | 'ghost';
	type Props = { variant?: Variant; block?: boolean; children: Snippet } & (
		({ href: string } & HTMLAnchorAttributes) | ({ href?: undefined } & HTMLButtonAttributes)
	);

	let { variant = 'primary', block = false, children, ...rest }: Props = $props();

	const variants: Record<Variant, string> = {
		primary: 'bg-brand text-on-brand hover:bg-brand-hover',
		secondary: 'bg-surface text-brand shadow-[inset_0_0_0_var(--border-base)_var(--color-brand)] hover:bg-quiet',
		ghost: 'bg-transparent text-brand hover:bg-quiet px-4'
	};
	const classes = $derived(
		[
			'inline-flex items-center justify-center gap-2 min-h-(--size-control) px-6 py-3 rounded-pill font-bold no-underline text-center',
			'focus-visible:outline-(length:--border-focus) focus-visible:outline-focus focus-visible:outline-offset-1 focus-visible:outline-solid',
			'disabled:bg-quiet disabled:text-muted disabled:shadow-none disabled:cursor-not-allowed',
			variants[variant],
			block ? 'w-full' : ''
		].join(' ')
	);
</script>

{#if rest.href !== undefined}
	<a class={classes} {...rest as HTMLAnchorAttributes}>{@render children()}</a>
{:else}
	<button class={classes} {...rest as HTMLButtonAttributes}>{@render children()}</button>
{/if}
