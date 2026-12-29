import { describe, expect, it } from 'vitest';
import { aBoard } from '../../tests/harbour';
import { heightAt, nextHighWater, passableWindows, rulesAt, toWaters } from './tide';

const { tides, rules } = aBoard();
const waters = toWaters(tides);
const at = (time: string) => Date.parse(`2027-03-01T${time}:00Z`);

describe('the tide', () => {
  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('at %s is %d m', (time, height) => {
    expect(heightAt(waters, at(time))).toBeCloseTo(height, 3);
  });

  it('is unknown outside the points', () => {
    expect(heightAt(waters, at('00:19'))).toBeNull();
    expect(heightAt(waters, Date.parse('2027-03-03T00:00:00Z'))).toBeNull();
  });

  it('is next high after the last one', () => {
    expect(nextHighWater(waters, at('06:31'))?.height).toBe(4.2);
  });
});

describe('the water a ship needs', () => {
  it('leaves out windows shorter than a transit', () => {
    const period = { from: at('00:00'), to: at('12:00') };

    expect(passableWindows(waters, rules, 6.4, period)).toEqual([{ from: at('03:20'), to: at('09:55') }]);
    expect(passableWindows(waters, rules, 8.39, period)).toEqual([]);
  });

  it('follows the rules in force', () => {
    const [first] = rules;
    const stricter = first ? [{ ...first, validFrom: '2027-03-01T06:00:00Z', underKeelClearance: 3 }, first] : [];

    expect(rulesAt(stricter, at('05:59'))?.underKeelClearance).toBe(1);
    expect(rulesAt(stricter, at('06:00'))?.underKeelClearance).toBe(3);
  });
});
