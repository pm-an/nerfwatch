/** For the heading of a region that opens on request: keyboard and screen reader continue there. */
export const focusWhenShown = (heading: HTMLElement | null) => {
  heading?.focus();
};
