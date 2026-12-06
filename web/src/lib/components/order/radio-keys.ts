/**
 * Arrow keys inside a `role="radiogroup"` of buttons (design: Accessibility): move to the next or previous
 * choosable option and choose it, as native radios do. Disabled options (aria-disabled) are skipped.
 */
export function radioKeys(event: KeyboardEvent): void {
	const forward = event.key === 'ArrowRight' || event.key === 'ArrowDown';
	const back = event.key === 'ArrowLeft' || event.key === 'ArrowUp';
	if (!forward && !back) return;
	const group = (event.currentTarget as HTMLElement | null)?.closest('[role="radiogroup"]');
	if (!group) return;
	const options = [...group.querySelectorAll<HTMLButtonElement>('[role="radio"]:not([aria-disabled="true"])')];
	if (options.length === 0) return;
	event.preventDefault();
	const at = options.indexOf(event.currentTarget as HTMLButtonElement);
	const next = options[(at + (forward ? 1 : -1) + options.length) % options.length];
	next?.focus();
	next?.click();
}
