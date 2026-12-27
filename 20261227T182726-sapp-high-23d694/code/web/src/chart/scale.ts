import type { Period } from '../board/period';

/** The chart is never narrower than this. On a smaller screen it scrolls inside its own frame. */
export const chartRem = 78;

/** Where a moment is on the time axis, in percent of the width. Moments outside the period are at its edges. */
export function toPercent(time: number, period: Period): number {
  const percent = ((time - period.from) / (period.to - period.from)) * 100;
  return Math.min(Math.max(percent, 0), 100);
}

export function overlaps(a: Period, b: Period): boolean {
  return a.from < b.to && b.from < a.to;
}
