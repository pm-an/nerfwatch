import { expect, it } from 'vitest';
import type { RulesResponse } from '../src/api/schema';
import { heightAt, nextHighWater, passableWindows, rulesAt, toWater } from '../src/chart/water';
import { momentText } from '../src/shared/time';

const at = (text: string) => Date.parse(`2027-03-01T${text}:00Z`);
const tide = toWater([
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
  { at: '2027-03-01T18:55:00Z', height: 4.2 },
]);
const rules: RulesResponse = {
  validFrom: '2027-01-01T00:00:00Z',
  channelDepth: 5,
  underKeelClearance: 1,
  berthClearance: 0.3,
  turnaroundMinutes: 30,
  transitMinutes: 60,
};

it.each([
  ['06:30', 4.4],
  ['08:00', 3.912],
  ['09:40', 2.562],
])('the tide at %s is %f', (time, height) => {
  expect(heightAt(tide, at(time))).toBeCloseTo(height, 3);
});

it('the tide is unknown outside its points', () => {
  expect(heightAt(tide, at('00:19'))).toBeNull();
  expect(heightAt(tide, at('18:56'))).toBeNull();
});

it('the next high water is the first peak from a moment on', () => {
  expect(nextHighWater(tide, at('00:00'))?.height).toBe(4.4);
  expect(nextHighWater(tide, at('06:31'))?.height).toBe(4.2);
  expect(nextHighWater(tide, at('19:00'))).toBeUndefined();
});

it('a deep ship passes around high water, by the rules in force', () => {
  const dredged = { ...rules, validFrom: '2027-03-01T12:00:00Z', channelDepth: 20 };

  const windows = passableWindows(tide, [dredged, rules], 6.4, { from: at('00:00'), to: at('14:00') });

  expect(windows.map((window) => [momentText(window.from), momentText(window.to)])).toEqual([
    ['1 Mar 03:20', '1 Mar 09:50'],
    ['1 Mar 12:00', '1 Mar 14:00'],
  ]);
});

it('the oldest rules also hold before they begin', () => {
  expect(rulesAt([rules], Date.parse('2020-01-01T00:00:00Z'))).toBe(rules);
});
