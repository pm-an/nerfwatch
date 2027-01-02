import { describe, expect, it } from 'vitest';
import { heightAt, nextHighWater, passableSpans, toMarks } from './tide';

const at = (time: string) => Date.parse(`2027-03-${time}:00Z`);
const marks = toMarks([
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
]);
const rules = (validFrom: string, underKeelClearance: number) => ({
  validFrom,
  channelDepth: 5,
  underKeelClearance,
  berthClearance: 0.3,
  turnaroundMinutes: 30,
  transitMinutes: 60,
});

describe('heightAt', () => {
  it.each([
    ['01T06:30', 4.4],
    ['01T08:00', 3.912],
    ['01T09:40', 2.562],
    ['01T12:45', 0.8],
  ])('follows the water at %s', (time, height) => {
    expect(heightAt(marks, at(time))).toBe(height);
  });

  it.each(['01T00:19', '01T12:46'])('knows nothing at %s', (time) => {
    expect(heightAt(marks, at(time))).toBeUndefined();
  });
});

describe('nextHighWater', () => {
  it('skips low water and high water that has passed', () => {
    expect(nextHighWater(marks, at('01T00:00'))?.at).toBe(at('01T06:30'));
    expect(nextHighWater(marks, at('01T06:31'))).toBeUndefined();
  });
});

describe('passableSpans', () => {
  const period = { from: at('01T00:00'), to: at('02T00:00') };

  it('is open around high water only', () => {
    const [span, ...others] = passableSpans(marks, [rules('2027-01-01T00:00:00Z', 1)], 6.562, period);

    expect(others).toEqual([]);
    expect(span?.to).toBe(at('01T09:41'));
  });

  it('follows a change of the rules', () => {
    const versions = [rules('2027-03-01T05:00:00Z', 9), rules('2027-01-01T00:00:00Z', 1)];

    expect(passableSpans(marks, versions, 3, period)).toEqual([{ from: at('01T00:20'), to: at('01T05:00') }]);
  });
});
