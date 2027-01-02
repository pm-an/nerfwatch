/** A ref that moves focus to an element when it appears, so that the keyboard follows. */
export const focusOnArrival = (element: HTMLElement | null) => {
  element?.focus();
};
