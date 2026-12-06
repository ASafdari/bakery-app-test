/** Moves focus to the element when it appears: a message after a failed submit (design: Accessibility). */
export function focusOnMount(node: HTMLElement): void {
	node.focus();
}
