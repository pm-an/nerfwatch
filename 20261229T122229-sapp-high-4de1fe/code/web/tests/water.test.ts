import { describe, expect, it } from 'vitest';
import { movingWindows } from '../src/shared/water';
import { parseEntry } from '../src/shared/time';

const at = (time: string) => Date.parse(`2027-03-01T${time}:00Z`);
const tides = [
  { at: at('00:00'), height: 1 },
  { at: at('06:00'), height: 5 },
  { at: at('12:00'), height: 1 },
];
const rules = [
  { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 },
];
const day = { from: at('00:00'), to: at('12:00') };

describe('the water windows', () => {
  it('lie around high water, where the tide makes up what the channel lacks', () => {
    // A draught of 7 needs 3 m of tide: halfway up, at 03:00, and halfway down, at 09:00.
    expect(movingWindows(tides, rules, 7, day)).toEqual([{ from: at('03:00'), to: at('09:00') }]);
  });

  it('are the whole time for a shallow ship and none for a deep one', () => {
    expect(movingWindows(tides, rules, 2, day)).toEqual([day]);
    expect(movingWindows(tides, rules, 12, day)).toEqual([]);
  });
});

describe('the arrival field', () => {
  it('takes a real time in its format only', () => {
    expect(parseEntry('2027-03-01 16:45')).toBe(at('16:45'));
    expect(parseEntry('2027-02-30 16:45')).toBeUndefined();
    expect(parseEntry('2027-03-01T16:45')).toBeUndefined();
  });
});
