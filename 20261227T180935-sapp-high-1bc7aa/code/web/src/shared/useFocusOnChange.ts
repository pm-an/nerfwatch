import { useEffect, useRef } from 'react';

/** Takes the keyboard to a heading when its region opens for something else, and to a fallback when it closes. */
export function useFocusOnChange(key: string | undefined, fallback?: { current: HTMLElement | null }) {
  const heading = useRef<HTMLHeadingElement>(null);
  const previous = useRef(key);
  useEffect(() => {
    if (previous.current !== key) {
      previous.current = key;
      (heading.current ?? fallback?.current)?.focus();
    }
  }, [key, fallback]);
  return heading;
}
