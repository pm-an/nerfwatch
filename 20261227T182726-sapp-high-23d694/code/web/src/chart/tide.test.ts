import { describe, expect, it } from 'vitest';
import { makeBoard } from '../../tests/fakeHarbour';
import { formatMoment } from '../time/time';
import { nextHighWater, passageWindows, readTides, tideHeight } from './tide';

const { tides: points, rules } = makeBoard([]);
const tides = readTides(points);
const at = (time: string) => Date.parse(`2027-03-01T${time}:00Z`);

describe('the tide', () => {
  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('follows the cosine of the specification at %s', (time, height) => {
    expect(tideHeight(tides, at(time))).toBeCloseTo(height, 3);
  });

  it('is unknown outside the points', () => {
    expect(tideHeight(tides, at('00:19'))).toBeUndefined();
    expect(tideHeight(tides, Date.parse('2027-03-03T00:00:00Z'))).toBeUndefined();
  });

  it('has its next high water at or after a moment', () => {
    expect(nextHighWater(tides, at('06:30'))?.height).toBe(4.4);
    expect(nextHighWater(tides, at('06:31'))?.height).toBe(4.2);
    expect(nextHighWater(tides, at('19:00'))).toBeUndefined();
  });

  it('lets a deep ship pass around high water only', () => {
    const windows = passageWindows(tides, rules, 6.4, { from: at('00:00'), to: at('12:00') });

    expect(windows.map((window) => `${formatMoment(window.from)} - ${formatMoment(window.to)}`)).toEqual(['1 Mar 03:20 - 1 Mar 09:50']);
  });

  it('follows the rules that start within the period', () => {
    const stricter = rules.map((version) => ({ ...version, validFrom: '2027-03-01T06:00:00Z', underKeelClearance: 9 }));

    const windows = passageWindows(tides, [...rules, ...stricter], 6.4, { from: at('00:00'), to: at('12:00') });

    expect(windows.map((window) => window.to)).toEqual([at('05:55')]);
  });
});
