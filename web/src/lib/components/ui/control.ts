/** Shared look of text inputs, selects and text areas (mockup `.input`, `.select`). */
export function controlClass(error: boolean, width = 'w-full'): string {
	return [
		`${width} min-h-(--size-control) rounded-md border-(length:--border-base) bg-surface px-4 py-3 text-text`,
		'placeholder:text-muted focus-visible:outline-(length:--border-focus) focus-visible:outline-focus focus-visible:outline-solid',
		error ? 'border-danger' : 'border-line-strong'
	].join(' ');
}

/** The token focus ring every control shows for keyboard focus (WCAG 2.4.7). */
export const focusRing =
	'focus-visible:outline-(length:--border-focus) focus-visible:outline-focus focus-visible:outline-offset-1 focus-visible:outline-solid';
