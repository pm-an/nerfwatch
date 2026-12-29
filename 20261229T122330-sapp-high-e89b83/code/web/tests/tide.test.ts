import { describe, expect, it } from 'vitest';
import { findPassages, nextHighWater, sampleTide, tideAt, toWaters } from '../src/tide/tide';

const at = (time: string) => Date.parse(`2027-03-01T${time}:00Z`);
const waters = toWaters([
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
]);
const rules = { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 };

describe('the tide', () => {
  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('follows the harbour rules at %s', (time, height) => {
    expect(tideAt(waters, at(time))).toBeCloseTo(height, 3);
  });

  it('is unknown outside its points', () => {
    expect(tideAt(waters, at('00:19'))).toBeUndefined();
    expect(tideAt(waters, at('12:46'))).toBeUndefined();
  });

  it('knows the next high water, and that there is none left', () => {
    expect(nextHighWater(waters, at('00:00'))?.at).toBe(at('06:30'));
    expect(nextHighWater(waters, at('06:31'))).toBeUndefined();
  });

  it('lets a ship pass around high water, under the rules of that moment', () => {
    const samples = sampleTide(waters, at('00:00'), at('12:45'));
    const shallower = { ...rules, validFrom: '2027-03-01T07:00:00Z', channelDepth: 1 };

    expect(findPassages(samples, [rules], 6.4)).toEqual([{ from: at('03:20'), to: at('09:50') }]);
    expect(findPassages(samples, [rules, shallower], 6.4)).toEqual([{ from: at('03:20'), to: at('06:55') }]);
    expect(findPassages(samples, [rules], 9)).toEqual([]);
  });

  it('compares depths in whole millimetres', () => {
    const moment = at('06:30');

    expect(findPassages([{ at: moment, height: 2.3996 }], [rules], 6.4)).toHaveLength(1);
    expect(findPassages([{ at: moment, height: 2.3994 }], [rules], 6.4)).toHaveLength(0);
  });
});
