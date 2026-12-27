import { useEffect, type RefObject } from 'react';

/** Moves the focus to a part of the page when it opens, and back to where it was when that part goes away with the focus in it. */
export function useFocusOnOpen(target: RefObject<HTMLElement | null>): void {
  useEffect(() => {
    const opener = document.activeElement;
    target.current?.focus();
    return () => {
      if (document.activeElement === document.body && opener instanceof HTMLElement) {
        opener.focus();
      }
    };
  }, [target]);
}
