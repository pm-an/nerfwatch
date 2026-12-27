import { describe, expect, it } from 'vitest';
import { FakeApi, makeCall } from '../../tests/fakeApi';
import { formatTime } from '../shared/time';
import { heightAt, nextHighWater, passableSpans, rulesAt, toWater } from './tide';

const { tides, rules } = new FakeApi().board;
const tide = toWater(tides);
const at = (iso: string) => Date.parse(`2027-03-0${iso}:00Z`);
const period = { from: at('1T00:00'), to: at('3T00:00') };

describe('tide', () => {
  it.each([
    ['1T06:30', 4.4],
    ['1T08:00', 3.912],
    ['1T09:40', 2.562],
    ['1T00:19', null],
    ['2T01:06', null],
  ])('is at %s %s metres high', (time, height) => {
    expect(heightAt(tide, at(time))).toBe(height);
  });

  it('finds the next high water and skips the low one', () => {
    expect(nextHighWater(tide, at('1T06:31'))).toEqual({ at: at('1T18:55'), height: 4.2 });
    expect(nextHighWater(tide, at('1T19:00'))).toBeUndefined();
  });

  it('lets a deep ship move only around high water', () => {
    const spans = passableSpans(makeCall({ draught: 6.4 }), tide, rules, period);
    expect(spans.map(({ from, to }) => `${formatTime(from)} - ${formatTime(to)}`)).toEqual([
      '1 Mar 03:20 - 1 Mar 09:50',
      '1 Mar 15:45 - 1 Mar 22:00',
    ]);
  });

  it('lets no ship move where no tide is known', () => {
    expect(passableSpans(makeCall({ draught: 1 }), [], rules, period)).toEqual([]);
  });

  it('uses the rules in force at the time', () => {
    const versions = [...rules.map((version) => ({ ...version, validFrom: '2027-03-01T12:00:00Z', transitMinutes: 90 })), ...rules];
    expect(rulesAt(versions, at('1T11:59'))?.transitMinutes).toBe(60);
    expect(rulesAt(versions, at('1T12:00'))?.transitMinutes).toBe(90);
  });
});
