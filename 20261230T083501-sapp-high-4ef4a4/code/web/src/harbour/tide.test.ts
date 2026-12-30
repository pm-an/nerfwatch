import { expect, it } from 'vitest';
import type { Rules } from '../api/client';
import { makeBoard, makeCall } from '../../tests/harbour';
import { periodFrom } from './period';
import { heightAt, movableWindows, nextHighWater } from './tide';

const { tides, rules } = makeBoard();
const at = (time: string) => Date.parse(time);
const period = periodFrom(at('2027-03-01T00:00:00Z'));

it.each([
  ['2027-03-01T06:30:00Z', 4.4],
  ['2027-03-01T08:00:00Z', 3.912],
  ['2027-03-01T09:40:00Z', 2.562],
  ['2027-03-01T00:00:00Z', null],
])('knows the tide at %s', (time, height) => {
  expect(heightAt(tides, at(time))).toBe(height);
});

it('finds the next high water from now on while now is in the period', () => {
  expect(nextHighWater(tides, period, at('2026-12-01T00:00:00Z'))?.at).toBe('2027-03-01T06:30:00Z');
  expect(nextHighWater(tides, period, at('2027-03-01T07:00:00Z'))?.at).toBe('2027-03-01T18:55:00Z');
});

it('uses the rules in force at each moment', () => {
  const dredged: Rules = {
    validFrom: '2027-03-01T12:00:00Z',
    channelDepth: 20,
    underKeelClearance: 1,
    berthClearance: 0.3,
    turnaroundMinutes: 30,
    transitMinutes: 60,
  };
  const windows = movableWindows(makeCall(), tides, [...rules, dredged], period);

  expect(windows).toHaveLength(2);
  expect(windows[1]).toEqual({ from: at('2027-03-01T12:00:00Z'), to: at('2027-03-02T01:05:00Z') });
});
