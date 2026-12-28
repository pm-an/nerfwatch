import { describe, expect, it } from 'vitest';
import { toLanes, type ChartStay } from '../src/board/layout';
import { heightAt, movementWindows, nextHighWater, toPoints } from '../src/harbour/tide';
import { HOUR, parseArrival, parseIso, toIso } from '../src/harbour/time';
import { harbour } from './fakeHarbour';

const at = (text: string) => Date.parse(text);
const board = harbour([]);
const points = toPoints(board.tides);

describe('times', () => {
  it('reads an arrival as UTC', () => {
    expect(parseArrival('2027-03-01 16:45')).toBe('2027-03-01T16:45:00Z');
    expect(parseArrival('2027-03-01 24:30')).toBeUndefined();
    expect(parseArrival('1 March')).toBeUndefined();
  });

  it('reads the start of the period from the URL', () => {
    expect(parseIso('2027-03-01T00:00:00')).toBe(at('2027-03-01T00:00:00Z'));
    expect(parseIso('2027-03-01T01:00:00+01:00')).toBe(at('2027-03-01T00:00:00Z'));
    expect(parseIso('yesterday')).toBeUndefined();
    expect(toIso(parseIso('9999-12-31T23:00:00Z') ?? 0)).toBe('9999-12-29T00:00:00.000Z');
  });
});

describe('the tide', () => {
  it('follows the cosine between two points', () => {
    expect(heightAt(points, at('2027-03-01T08:00:00Z'))).toBeCloseTo(3.912, 3);
    expect(heightAt(points, at('2027-03-01T00:00:00Z'))).toBeUndefined();
  });

  it('finds the next high water', () => {
    expect(nextHighWater(points, at('2027-03-01T07:00:00Z'))?.at).toBe(at('2027-03-01T18:55:00Z'));
  });

  it('lets a deep ship pass only around high water', () => {
    const windows = movementWindows(points, board.rules, 6.4, { from: at('2027-03-01T00:00:00Z'), to: at('2027-03-01T12:00:00Z') });

    expect(windows).toHaveLength(1);
    expect(heightAt(points, windows[0]?.from ?? 0)).toBeGreaterThanOrEqual(2.4);
    expect(heightAt(points, (windows[0]?.from ?? 0) - 5 * 60_000)).toBeLessThan(2.4);
  });
});

describe('the lanes of a berth', () => {
  const period = { from: at('2027-03-01T00:00:00Z'), to: at('2027-03-03T00:00:00Z') };
  const stay = (vessel: string, fromHour: number, hours: number): ChartStay => ({
    callId: vessel,
    vessel,
    berth: 'A',
    arrival: period.from + fromHour * HOUR,
    departure: period.from + (fromHour + hours) * HOUR,
    transit: HOUR,
    kind: 'planned',
  });

  it('keeps stays apart whose names would touch, and shares a lane otherwise', () => {
    expect(toLanes([stay('A long name of thirty letters.', 2, 1), stay('Next', 6, 1)], period)).toHaveLength(2);
    expect(toLanes([stay('Skua', 2, 3), stay('Tern', 30, 3)], period)).toHaveLength(1);
  });

  it('keeps the name of a late stay inside the chart and leaves out what is not in view', () => {
    const [lane] = toLanes([stay('A long name of thirty letters.', 47, 5), stay('Gone', 60, 3)], period);

    expect(lane).toHaveLength(1);
    expect((lane?.[0]?.box.left ?? 0) + (lane?.[0]?.box.width ?? 0)).toBeCloseTo(100);
    expect(lane?.[0]?.offset).toBeGreaterThan(0);
  });
});
