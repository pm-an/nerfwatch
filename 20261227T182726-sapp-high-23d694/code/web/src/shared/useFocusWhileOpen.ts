import { useEffect, useRef, type RefObject } from 'react';

/**
 * Moves the focus to a region that the planner just opened, and back to where it was when the region closes. Nothing had
 * the focus when a link opened the region with the page, and then the page stays as it is.
 */
export function useFocusWhileOpen<T extends HTMLElement>(): RefObject<T | null> {
  const region = useRef<T>(null);
  useEffect(() => {
    const opener = document.activeElement;
    if (!(opener instanceof HTMLElement) || opener === document.body) {
      return undefined;
    }
    region.current?.focus();
    return () => {
      if (document.activeElement === null || document.activeElement === document.body) {
        opener.focus();
      }
    };
  }, []);
  return region;
}
