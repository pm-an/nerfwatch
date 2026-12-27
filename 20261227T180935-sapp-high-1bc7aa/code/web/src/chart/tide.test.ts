import { describe, expect, it } from 'vitest';
import type { RulesResponse, TidePoint } from '../api/schema';
import { formatMoment } from '../shared/time';
import { nextHighWater, passableWindows, sampleTide, tideHeight } from './tide';

const tides: TidePoint[] = [
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
  { at: '2027-03-01T18:55:00Z', height: 4.2 },
];
const rules: RulesResponse = {
  validFrom: '2027-01-01T00:00:00Z',
  channelDepth: 5,
  underKeelClearance: 1,
  berthClearance: 0.3,
  turnaroundMinutes: 30,
  transitMinutes: 60,
};
const period = { from: Date.parse('2027-03-01T00:00:00Z'), to: Date.parse('2027-03-03T00:00:00Z') };

describe('the tide', () => {
  it.each([
    ['2027-03-01T06:30:00Z', 4.4],
    ['2027-03-01T08:00:00Z', 3.912],
    ['2027-03-01T09:40:00Z', 2.562],
    ['2027-03-01T00:19:00Z', null],
    ['2027-03-01T18:56:00Z', null],
  ])('at %s is %s', (at, height) => {
    expect(tideHeight(tides, Date.parse(at))).toBe(height);
  });

  it('finds the next high water, also when it is the last point known', () => {
    expect(nextHighWater(tides, period.from)?.at).toBe('2027-03-01T06:30:00Z');
    expect(nextHighWater(tides, Date.parse('2027-03-01T06:31:00Z'))?.at).toBe('2027-03-01T18:55:00Z');
    expect(nextHighWater(tides, period.to)).toBeUndefined();
  });

  it('knows when the channel is deep enough, also when the rules change', () => {
    const windowsWith = (versions: RulesResponse[]) =>
      passableWindows(sampleTide(tides, period), versions, 6.4).map((window) => [formatMoment(window.from), formatMoment(window.to)]);
    expect(windowsWith([rules])).toEqual([
      ['1 Mar 03:20', '1 Mar 09:50'],
      ['1 Mar 15:45', '1 Mar 18:55'],
    ]);
    expect(windowsWith([rules, { ...rules, validFrom: '2027-03-01T08:00:00Z', channelDepth: 3 }])).toEqual([['1 Mar 03:20', '1 Mar 07:55']]);
  });
});
