import { useLayoutEffect, useState, type RefObject } from 'react';

/** The width of an element, kept up to date when it is resized. Zero until it is known. */
export function useElementWidth(element: RefObject<HTMLElement | null>): number {
  const [width, setWidth] = useState(0);
  useLayoutEffect(() => {
    const target = element.current;
    if (!target) {
      return;
    }
    const update = () => {
      setWidth(target.clientWidth);
    };
    update();
    if (!('ResizeObserver' in window)) {
      return;
    }
    const observer = new ResizeObserver(update);
    observer.observe(target);
    return () => {
      observer.disconnect();
    };
  }, [element]);
  return width;
}
