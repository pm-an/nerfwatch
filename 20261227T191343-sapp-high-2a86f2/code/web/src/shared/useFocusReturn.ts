import { useLayoutEffect, useRef } from 'react';

/** A browser drops the focus from a button that gets disabled. This gives it back when the work is done. */
export function useFocusReturn(isBusy: boolean) {
  const focused = useRef<Element | null>(null);
  useLayoutEffect(() => {
    if (isBusy) {
      focused.current = document.activeElement;
      return;
    }
    if (focused.current instanceof HTMLElement && document.activeElement === document.body) {
      focused.current.focus();
    }
    focused.current = null;
  }, [isBusy]);
}
