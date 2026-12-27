import { useMemo } from 'react';
import type { Measure } from './layout';

const NOTE_SIZE_REM = 0.8125;
const LABEL_WEIGHT = 600;
const WIDEST_SHARE = 1;

/** The width in pixels of a label in the chart, as the browser will draw it. */
export function useTextMeasure(): Measure {
  return useMemo(() => {
    const context = document.createElement('canvas').getContext('2d');
    const size = NOTE_SIZE_REM * (parseFloat(getComputedStyle(document.documentElement).fontSize) || 16);
    if (!context) {
      return (text) => text.length * size * WIDEST_SHARE;
    }
    context.font = `${String(LABEL_WEIGHT)} ${String(size)}px ${getComputedStyle(document.body).fontFamily}`;
    return (text) => context.measureText(text).width;
  }, []);
}
