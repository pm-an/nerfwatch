import { describe, expect, it } from 'vitest';
import type { Bar } from '../src/chart/bars';
import { CHART_WIDTH, layoutRows, type PlacedBar } from '../src/chart/layout';
import { HOUR } from '../src/time/time';

const berth = { code: 'A', length: 120, depth: 6.5, hasShorePower: true };
const END = 48 * HOUR;

function bar(vessel: string, arrivalHour: number, hours: number, isPreview = false): Bar {
  const arrival = arrivalHour * HOUR;
  return { callId: vessel, vessel, berth: 'A', arrival, departure: arrival + hours * HOUR, transit: HOUR, isPreview };
}

const layout = (...bars: Bar[]) => layoutRows([berth], bars, 0, END)[0]?.lanes ?? [];

/** Where a label lies when every letter is as wide as a W. */
function labelBox({ bar: { vessel }, left, width, label }: PlacedBar, chartWidth: number) {
  const textWidth = Math.min(vessel.length * 0.8125, 21);
  const from = label.isAtEnd ? (left + width) * chartWidth - textWidth : left * chartWidth;
  return { from, to: from + textWidth, first: label.line, last: label.line + label.lines - 1 };
}

describe('the bars of a berth', () => {
  it('cover the visit and show the stay between two transits', () => {
    const [placed] = layout(bar('Alba', 12, 2))[0]?.bars ?? [];

    expect(placed).toMatchObject({ left: 11 / 48, width: 4 / 48, stayLeft: 0.25, stayWidth: 0.5, startsBefore: false, endsAfter: false });
  });

  it('are cut at the edges of the period', () => {
    const [before, after] = layout(bar('Alba', -5, 10), bar('Brita', 40, 20))[0]?.bars ?? [];

    expect(before).toMatchObject({ left: 0, width: 6 / 48, stayLeft: 0, startsBefore: true });
    expect(after).toMatchObject({ left: 39 / 48, width: 9 / 48, endsAfter: true });
    expect(layout(bar('Gone', -6, 5), bar('Later', 49, 5))).toEqual([]);
  });

  it('get a lane of their own when a preview covers a planned stay', () => {
    const lanes = layout(bar('Alba', 10, 5), bar('Preview', 12, 5, true), bar('Brita', 30, 5));

    expect(lanes.map((lane) => lane.bars.map((placed) => placed.bar.vessel))).toEqual([['Alba', 'Brita'], ['Preview']]);
  });

  it('never let two names touch, however wide the chart is', () => {
    const bars = Array.from({ length: 16 }, (_, index) => bar('W'.repeat(30 - index), index * 3, 0.5));
    const labels = layout(...bars).flatMap((lane) => lane.bars);

    expect(labels).toHaveLength(bars.length);
    for (const chartWidth of [CHART_WIDTH, 70, 110]) {
      const boxes = labels.map((placed) => labelBox(placed, chartWidth));
      const touching = boxes.flatMap((one, index) =>
        boxes.slice(index + 1).filter((other) => one.from < other.to && other.from < one.to && one.first <= other.last && other.first <= one.last),
      );
      expect(touching).toEqual([]);
      expect(boxes.every(({ from, to }) => from >= 0 && to <= chartWidth)).toBe(true);
    }
  });
});
