import { useCallback, useState } from 'react';
import type { Scale } from './layout';

/** Used until the chart is on the screen: narrow enough for any screen, and wide letters. */
const unmeasured: Scale = { width: 768, widthOf: (text) => text.length * 9 };

const ROOM_AROUND_TEXT = 6;

function scaleOf(chart: HTMLElement): Scale {
  const pen = document.createElement('canvas').getContext('2d');
  if (!pen) {
    return { ...unmeasured, width: chart.clientWidth };
  }
  pen.font = getComputedStyle(chart).font;
  return { width: chart.clientWidth, widthOf: (text) => Math.ceil(pen.measureText(text).width) + ROOM_AROUND_TEXT };
}

/** Measures the chart it is attached to, again whenever its width changes. Names on it use the font of the chart. */
export function useScale() {
  const [scale, setScale] = useState(unmeasured);
  const chartRef = useCallback((chart: HTMLElement | null) => {
    if (!chart || !('ResizeObserver' in globalThis)) {
      return undefined;
    }
    const observer = new ResizeObserver(() => {
      setScale(scaleOf(chart));
    });
    observer.observe(chart);
    return () => {
      observer.disconnect();
    };
  }, []);
  return { scale, chartRef };
}
