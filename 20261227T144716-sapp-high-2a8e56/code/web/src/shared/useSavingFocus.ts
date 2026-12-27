import { useLayoutEffect, useRef } from 'react';

/** A button that is disabled while its action runs loses the focus. This gives it back when the button can be used again. */
export function useSavingFocus(isSaving: boolean): void {
  const before = useRef<Element | null>(null);
  useLayoutEffect(() => {
    if (isSaving) {
      before.current = document.activeElement;
      return;
    }

    if (document.activeElement === document.body && before.current instanceof HTMLElement) {
      before.current.focus();
    }

    before.current = null;
  }, [isSaving]);
}
