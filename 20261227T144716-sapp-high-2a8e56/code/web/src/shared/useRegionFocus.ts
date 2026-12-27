import { useEffect, useRef, type RefObject } from 'react';

function giveFocus(element: Element | null): boolean {
  if (element instanceof HTMLElement && element !== document.body) {
    element.focus();
  }

  return document.activeElement !== document.body;
}

/**
 * Moves the focus to the heading of a region when it opens. When the region closes with the focus in it,
 * the focus goes back to where it was, or to the first fallback that can take it.
 */
export function useRegionFocus(...fallbackIds: string[]): RefObject<HTMLHeadingElement | null> {
  const heading = useRef<HTMLHeadingElement>(null);
  const fallbacks = useRef(fallbackIds);
  useEffect(() => {
    const before = document.activeElement;
    const ids = fallbacks.current;
    heading.current?.focus();
    return () => {
      if (document.activeElement === document.body) {
        [before, ...ids.map((id) => document.getElementById(id))].some(giveFocus);
      }
    };
  }, []);
  return heading;
}
