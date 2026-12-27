import { chartRem } from './scale';

const noteFontRem = 0.8125;
const gapRem = 0.75;

/** A width that no usual font exceeds. Labels must never touch, so guessing too wide is right and too narrow is not. */
export function labelRem(text: string): number {
  const widths = Array.from(text, (character) => {
    if (/[mwMW@%]/.test(character)) {
      return 1.05;
    }
    if (/[A-Z&]/.test(character)) {
      return 0.82;
    }
    return /[ -~]/.test(character) ? 0.66 : 1.4;
  });
  return widths.reduce((sum, width) => sum + width, 0) * noteFontRem;
}

export interface Labelled {
  /** Left edge and width of the thing itself in percent of the chart. */
  left: number;
  width: number;
  label: string;
}

/**
 * Spreads things with a label below them over as few lanes as possible, so that neither they nor their labels touch.
 * This is decided for the narrowest chart. On a wider one things move apart while labels stay as wide as they are.
 */
export function assignLanes(items: readonly Labelled[]): number[] {
  const lanes: { start: number; end: number }[][] = [];
  return items.map((item) => {
    const left = (item.left / 100) * chartRem;
    const label = labelRem(item.label);
    const start = Math.max(Math.min(left, chartRem - label), 0);
    const end = Math.max(left + (item.width / 100) * chartRem, start + label) + gapRem;
    const free = lanes.findIndex((lane) => lane.every((taken) => end <= taken.start || taken.end <= start));
    const lane = free === -1 ? lanes.length : free;
    (lanes[lane] ??= []).push({ start, end });
    return lane;
  });
}
