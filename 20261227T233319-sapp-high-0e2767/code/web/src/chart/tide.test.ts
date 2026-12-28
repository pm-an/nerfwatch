import { expect, test } from 'vitest';
import { rules, tides } from '../../tests/harbour';
import { formatMoment, spanOf } from '../shared/time';
import { heightAt, nextHighWater, openWater } from './tide';

const period = spanOf('2027-03-01T00:00:00Z', 48);

test.each([
  ['2027-03-01T06:30:00Z', 4.4],
  ['2027-03-01T08:00:00Z', 3.912],
  ['2027-03-01T09:40:00Z', 2.562],
])('the tide at %s is %d metres', (time, height) => {
  expect(heightAt(tides, Date.parse(time))).toBeCloseTo(height, 3);
});

test.each(['2027-03-01T00:19:00Z', '2027-03-03T01:51:00Z'])('the tide at %s is unknown', (time) => {
  expect(heightAt(tides, Date.parse(time))).toBeNull();
});

test('the next high water counts from now while now is in the period', () => {
  expect(nextHighWater(tides, period, Date.parse('2026-12-01T00:00:00Z'))?.at).toBe('2027-03-01T06:30:00Z');
  expect(nextHighWater(tides, period, Date.parse('2027-03-01T07:00:00Z'))?.at).toBe('2027-03-01T18:55:00Z');
});

test('the water is open while the channel leaves room below the keel', () => {
  const windows = openWater(tides, rules, 6.4, period).map(({ from, to }) => [formatMoment(from), formatMoment(to)]);

  expect(windows[1]).toEqual(['1 Mar 15:45', '1 Mar 22:05']);
  expect(windows).toHaveLength(4);
  expect(openWater(tides, rules, 9, period)).toEqual([]);
});
