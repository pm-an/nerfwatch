import { useEffect, useRef } from 'react';

/** Focus follows the region when it opens and returns to its button when it closes or fails. */
export function useRegionFocus(open: boolean, busy: boolean, used: boolean, content: unknown) {
  const openRef = useRef<HTMLButtonElement>(null);
  const headingRef = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (open && !busy) {
      headingRef.current?.focus();
    } else if (used && !busy) {
      // With nothing left to plan the button cannot take the focus; the page title can.
      (openRef.current?.disabled ? document.querySelector('h1') : openRef.current)?.focus();
    }
  }, [open, busy, used, content]);
  return { openRef, headingRef };
}
