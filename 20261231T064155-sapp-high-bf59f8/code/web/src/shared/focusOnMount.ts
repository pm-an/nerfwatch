/** A ref that moves the focus to an element when it appears, so that keyboard users follow along. */
export const focusOnMount = (element: HTMLElement | null) => {
  element?.focus();
};
