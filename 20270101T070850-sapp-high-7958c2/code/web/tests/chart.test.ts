import { describe, expect, it } from 'vitest';
import { CHART_WIDTH, placeInLanes } from '../src/chart/lanes';
import { nextHighWater, passableWindows, tideHeight } from '../src/chart/tide';
import { DAY, HOUR, MINUTE } from '../src/shared/time';

const from = Date.parse('2027-03-01T00:00:00Z');
const period = { from, to: from + 2 * DAY };
const tides = [
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
];

describe('tide', () => {
  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
    ['00:20', 0.6],
    ['00:19', null],
    ['12:46', null],
  ])('at %s is %s', (clock, height) => {
    expect(tideHeight(tides, Date.parse(`2027-03-01T${clock}:00Z`))).toBe(height);
  });

  it('finds the next high water, not a low one', () => {
    expect(nextHighWater(tides, from)?.height).toBe(4.4);
    expect(nextHighWater(tides, from + 7 * HOUR)).toBeNull();
  });

  it('uses the rules in force to find when a ship can pass', () => {
    const rules = {
      validFrom: '2027-01-01T00:00:00Z',
      channelDepth: 5,
      underKeelClearance: 1,
      berthClearance: 0,
      turnaroundMinutes: 30,
      transitMinutes: 60,
    };
    const stricter = { ...rules, validFrom: '2027-03-01T07:00:00Z', underKeelClearance: 9 };

    expect(passableWindows(tides, [rules], 4, period)).toEqual([{ from: from + 20 * MINUTE, to: from + 12 * HOUR + 50 * MINUTE }]);
    expect(passableWindows(tides, [rules, stricter], 4, period)).toEqual([{ from: from + 20 * MINUTE, to: from + 7 * HOUR }]);
  });
});

describe('lanes', () => {
  const bar = (text: string, start: number, hours: number) => ({
    text,
    body: { from: from + start * HOUR, to: from + (start + hours) * HOUR },
    transit: HOUR,
  });

  const extent = ({ shape, label }: ReturnType<typeof placeInLanes>['placed'][number]) => {
    const edges = [shape.entry, shape.body, shape.exit].flatMap((box) => (box ? [box.left, box.left + box.width] : []));
    const start = label.place === 'left' ? CHART_WIDTH - label.offset - label.width : label.offset;
    return { start: Math.min(start, ...edges), end: Math.max(start + label.width, ...edges) };
  };

  it('keeps every bar and name inside the chart and clear of the others', () => {
    const starts = [-2, 0, 2.5, 5, 7.5, 20, 30, 41, 44, 46.5];

    const { placed, height } = placeInLanes(
      starts.map((start) => bar('Nightwatch of the Northern Sea', start, 1.5)),
      period,
    );

    expect(placed).toHaveLength(starts.length);
    for (const one of placed) {
      const { start, end } = extent(one);
      expect(start).toBeGreaterThanOrEqual(0);
      expect(end).toBeLessThanOrEqual(CHART_WIDTH);
      expect(one.lane.top + one.lane.height).toBeLessThanOrEqual(height);
      for (const other of placed.filter((candidate) => candidate !== one && candidate.lane.top === one.lane.top)) {
        expect(extent(other).start >= end || extent(other).end <= start).toBe(true);
      }
    }
  });

  it('puts a name inside its bar when it fits', () => {
    expect(placeInLanes([bar('Ostara', 8, 10)], period).placed[0]?.label.place).toBe('inside');
  });

  it('draws no body for a ship that is only leaving', () => {
    const [leaving] = placeInLanes([bar('Ostara', -4, 4)], period).placed;

    expect(leaving?.shape).toMatchObject({ entry: null, body: null, exit: { left: 0 } });
  });
});
