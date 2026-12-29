/** A ref callback that moves the keyboard to an element when it appears. It must keep its identity between renders. */
export function focusOnMount(element: HTMLElement | null): void {
  element?.focus();
}
