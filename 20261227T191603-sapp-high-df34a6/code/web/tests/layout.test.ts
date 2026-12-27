import { describe, expect, it } from 'vitest';
import type { Berth, RulesResponse } from '../src/api/schema';
import {
  Scale,
  layOutClosures,
  layOutLanes,
  layOutTicks,
  packRows,
  spansBetween,
  type Bar,
  type Measure,
  type Ship,
  type Span,
} from '../src/chart/layout';
import { HOUR } from '../src/shared/time';

const WIDTH = 960;
const start = Date.parse('2027-03-01T00:00:00Z');
const scale = new Scale({ from: start, to: start + 48 * HOUR }, WIDTH);
const berth: Berth = { code: 'A', length: 120, depth: 6.5, hasShorePower: true };
const rules: RulesResponse[] = [
  {
    validFrom: '2027-01-01T00:00:00Z',
    channelDepth: 5,
    underKeelClearance: 1,
    berthClearance: 0.3,
    turnaroundMinutes: 30,
    transitMinutes: 60,
  },
];

function ship(hour: number, hours: number, vessel = 'Aurora'): Ship {
  return {
    callId: `${vessel} ${String(hour)}`,
    vessel,
    berth: 'A',
    arrival: start + hour * HOUR,
    stayMinutes: hours * 60,
    kind: 'planned',
  };
}

function barsOf(ships: Ship[], measure: Measure = (text) => text.length * 8): Bar[] {
  return layOutLanes([berth], ships, rules, [], scale, measure).flatMap((lane) => lane.bars);
}

function touches(one: Span, other: Span): boolean {
  return one.left < other.left + other.width && other.left < one.left + one.width;
}

describe('bars', () => {
  it('stand at their time with a transit at both ends', () => {
    const [bar] = barsOf([ship(10, 5)]);

    expect(bar?.stay).toEqual({ left: 200, width: 100 });
    expect(bar?.transits).toEqual([
      { left: 180, width: 20 },
      { left: 300, width: 20 },
    ]);
    expect(bar?.label).toEqual({ left: 200, width: 100, place: 'inside' });
  });

  it('are left out when they are not in view', () => {
    expect(barsOf([ship(-5, 4), ship(49, 4)])).toEqual([]);
    expect(barsOf([ship(-4.5, 4), ship(48.5, 4)])).toHaveLength(2);
  });

  it.each([
    ['short', 10, 2],
    ['beginning before the period', -1, 2],
    ['ending after the period', 47, 9],
    ['only leaving in view', -4.5, 4],
    ['longer than the room beside them but shorter than the name', 16, 15],
  ])('have room for a name of 30 wide letters when they are %s', (_, hour, hours) => {
    const letter = 13;
    const [bar] = barsOf([ship(hour, hours, 'W'.repeat(30))], (text) => text.length * letter);

    const { left = -1, width = 0, place } = bar?.label ?? {};
    expect(width).toBeGreaterThanOrEqual(30 * letter);
    expect(left).toBeGreaterThanOrEqual(0);
    expect(left + width).toBeLessThanOrEqual(WIDTH);
    const parts = [bar?.stay, ...(bar?.transits ?? [])].filter((part) => part !== null && part !== undefined);
    expect(place === 'beside' && parts.some((part) => touches(part, { left, width }))).toBe(false);
  });

  it('never share a row with a box they touch', () => {
    const bars = barsOf(Array.from({ length: 12 }, (_, index) => ship(index * 3.5, 2, `Long name of ship ${String(index)}`)));

    const collisions = bars.flatMap((one, index) =>
      bars.slice(index + 1).filter((other) => one.row === other.row && touches(one.box, other.box)),
    );
    expect(collisions).toEqual([]);
    expect(new Set(bars.map((bar) => bar.row)).size).toBeGreaterThan(1);
  });
});

it('a box of two rows takes both', () => {
  const box = { left: 0, width: 10 };
  const placed = packRows([
    { box, rows: 1 },
    { box, rows: 2 },
    { box, rows: 1 },
  ]);

  expect(placed.map((item) => item.row)).toEqual([0, 1, 3]);
});

it('closures are clipped to the period, and one of minutes still has a mark that can be read', () => {
  const marks = layOutClosures(
    [
      { id: 'long', from: '0001-01-01T00:00:00Z', to: '2027-03-01T03:00:00Z', reason: 'Ice' },
      { id: 'short', from: '2027-03-02T23:50:00Z', to: '2027-03-02T23:55:00Z', reason: 'Tow' },
      { id: 'later', from: '2027-03-03T00:00:00Z', to: '2027-03-04T00:00:00Z', reason: 'Fog' },
    ],
    scale,
  );

  expect(marks.map((mark) => [mark.number, mark.box])).toEqual([
    [1, { left: 0, width: 60 }],
    [2, { left: 932, width: 28 }],
  ]);
  expect(marks[1]?.band.width).toBeCloseTo(5 / 3);
});

it('ticks stand at every sixth hour, with the day at midnight', () => {
  const ticks = layOutTicks(new Scale({ from: start + HOUR, to: start + 49 * HOUR }, WIDTH));

  expect(ticks.map((tick) => tick.text)).toEqual(['06:00', '12:00', '18:00', '2 Mar', '06:00', '12:00', '18:00', '3 Mar']);
  expect(ticks.at(-1)?.hasRoom).toBe(false);
});

it('finds what spans leave open', () => {
  const spans = [
    { left: 0, width: 10 },
    { left: 30, width: 20 },
  ];

  expect(spansBetween(spans, 100)).toEqual([
    { left: 10, width: 20 },
    { left: 50, width: 50 },
  ]);
  expect(spansBetween([], 100)).toEqual([{ left: 0, width: 100 }]);
});
