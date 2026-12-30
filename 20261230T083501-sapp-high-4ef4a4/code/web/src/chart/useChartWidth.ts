import { useCallback, useState } from 'react';
import { chart } from './layout';

const ROOT_FONT_SIZE = 16;

/** The width of the drawing in rem: that of its frame, but never too narrow to read. */
export function useChartWidth() {
  const [width, setWidth] = useState(chart.minWidth);
  const frame = useCallback((element: HTMLElement | null) => {
    if (!element || !('ResizeObserver' in window)) {
      return undefined;
    }
    const observer = new ResizeObserver(() => {
      const rem = Number.parseFloat(getComputedStyle(document.documentElement).fontSize) || ROOT_FONT_SIZE;
      setWidth(Math.max(chart.minWidth, element.clientWidth / rem));
    });
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, []);
  return { width, frame };
}
