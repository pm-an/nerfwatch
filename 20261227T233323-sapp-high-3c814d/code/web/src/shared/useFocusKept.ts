import { useEffect, useRef } from 'react';

/**
 * A button that is disabled or removed drops the focus to the page. When `busy` ends or changes,
 * the focus then goes to the element that carries the returned ref. It also takes it on first sight.
 */
export function useFocusKept<T extends HTMLElement>(busy: boolean) {
  const ref = useRef<T>(null);
  const seen = useRef(false);
  useEffect(() => {
    if (!busy && (!seen.current || document.activeElement === document.body)) {
      ref.current?.focus();
    }

    seen.current = true;
  }, [busy]);
  return ref;
}
