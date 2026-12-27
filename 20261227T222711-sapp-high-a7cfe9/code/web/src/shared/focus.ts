import { useEffect, useRef } from 'react';

/** For when what had the focus goes away with its panel: the focus goes to the top of the page. */
export function focusTop(): void {
  document.querySelector('h1')?.focus();
}

/** As the ref of a panel's heading, moves the focus to it when the panel opens. */
export function focusOnMount(element: HTMLElement | null): void {
  element?.focus();
}

/**
 * A button that is disabled while something runs drops the focus. Call the result when it is
 * pressed, and the focus comes back to it once `busy` is over.
 */
export function useFocusReturn(busy: boolean): () => void {
  const pressed = useRef<Element | null>(null);
  useEffect(() => {
    if (!busy && pressed.current instanceof HTMLElement && document.activeElement === document.body) {
      pressed.current.focus();
    }
  }, [busy]);
  return () => {
    pressed.current = document.activeElement;
  };
}
