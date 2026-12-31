import { describe, expect, it } from 'vitest';
import { seedBoard } from '../../tests/harbour';
import { heightAt, moveWindows, nextHighWater } from './tide';

const { tides, rules } = seedBoard();
const at = (time: string) => new Date(`2027-03-${time}:00Z`);

describe('heightAt', () => {
  it.each([
    ['01T06:30', 4.4],
    ['01T08:00', 3.912],
    ['01T09:40', 2.562],
    ['01T00:19', undefined],
    ['02T01:06', undefined],
  ])('at %s is %s', (time, height) => {
    expect(heightAt(tides, at(time))).toBe(height);
  });
});

describe('nextHighWater', () => {
  it('counts from now when now is in the period and from its start otherwise', () => {
    expect(nextHighWater(tides, at('01T00:00'), at('01T07:00'))?.height).toBe(4.2);
    expect(nextHighWater(tides, at('01T00:00'), new Date('2026-12-31T07:00:00Z'))?.height).toBe(4.4);
  });
});

describe('moveWindows', () => {
  it('uses the rules valid at the time', () => {
    const deeper = rules.map((version) => ({ ...version, validFrom: '2027-03-01T12:00:00Z', channelDepth: 20 }));

    expect(moveWindows(tides, [...rules, ...deeper], 6.4, at('01T00:00'))).toEqual([
      { from: at('01T03:20'), to: at('01T09:50') },
      { from: at('01T12:00'), to: at('02T01:05') },
    ]);
  });

  it('is empty when the ship never floats', () => {
    expect(moveWindows(tides, rules, 9, at('01T00:00'))).toEqual([]);
  });
});
