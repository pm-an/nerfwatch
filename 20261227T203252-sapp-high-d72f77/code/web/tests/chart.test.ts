import { describe, expect, it } from 'vitest';
import { toLanes, type Bar } from '../src/chart/layout';
import { passingWindows, tideCurve, tideHeight } from '../src/chart/water';
import { hour, parseArrival, parseStart, periodFrom } from '../src/time';
import { seedBoard } from './fakeHarbour';

const start = Date.parse('2027-03-01T00:00:00Z');
const period = periodFrom(start);
const at = (time: string) => Date.parse(`2027-03-01T${time}:00Z`);

describe('the water', () => {
  const points = seedBoard([]).tides.map((point) => ({ at: Date.parse(point.at), height: point.height }));

  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('follows a cosine between tide points at %s', (time, height) => {
    expect(tideHeight(points, at(time))).toBeCloseTo(height, 3);
  });

  it('lets a deep ship pass only around high water', () => {
    const board = seedBoard([]);
    const windows = passingWindows(tideCurve(board.tides, period), board.rules, 8);

    expect(windows).toHaveLength(1);
    expect(windows[0]?.from).toBeGreaterThan(at('04:00'));
    expect(windows[0]?.to).toBeLessThan(at('09:00'));
  });
});

describe('the lanes of a berth', () => {
  const bar = (name: string, from: number, hours: number): Bar => ({
    key: name,
    callId: name,
    name,
    berth: 'A',
    arrival: start + from * hour,
    departure: start + (from + hours) * hour,
    transit: hour,
    kind: 'planned',
  });

  it('puts stays whose names would collide in separate lanes', () => {
    const lanes = toLanes([bar('A rather long ship name here', 1, 1), bar('Another one', 3, 1), bar('Far away', 30, 2)], period);

    expect(lanes.map((lane) => lane.map((placed) => placed.name))).toEqual([
      ['A rather long ship name here', 'Far away'],
      ['Another one'],
    ]);
  });

  it('turns the name of a late stay back into the chart', () => {
    const [lane] = toLanes([bar('A ship with thirty characters.', 47, 4)], period);

    expect(lane?.[0]).toMatchObject({ labelFromLeft: false, right: 1 });
  });
});

describe('reading times', () => {
  it('takes an arrival only in the asked form', () => {
    expect(parseArrival('2027-03-01 16:45')).toBe('2027-03-01T16:45:00.000Z');
    expect(['2027-03-01T16:45', '1 Mar 16:45', '2027-03-01 24:30', ''].map(parseArrival)).toEqual([
      undefined,
      undefined,
      undefined,
      undefined,
    ]);
  });

  it('reads the start of a period as UTC', () => {
    expect(parseStart('2027-03-01T00:00:00')).toBe(start);
    expect(parseStart('soon')).toBeUndefined();
    expect(parseStart('9999-12-31T00:00:00Z')).toBeUndefined();
  });
});
