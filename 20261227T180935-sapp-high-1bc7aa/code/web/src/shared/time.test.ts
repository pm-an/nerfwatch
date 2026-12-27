import { describe, expect, it } from 'vitest';
import { formatMoment, parseInput } from './time';

describe('times', () => {
  it('are written in UTC as on the chart', () => {
    expect(formatMoment('2027-03-01T18:45:00+02:00')).toBe('1 Mar 16:45');
    expect(formatMoment('2027-09-10T06:05:00Z')).toBe('10 Sep 06:05');
  });

  it.each([
    ['2027-03-01 16:45', '2027-03-01T16:45:00Z'],
    [' 2027-03-01 16:45 ', '2027-03-01T16:45:00Z'],
    ['2027-02-30 16:45', null],
    ['2027-03-01 24:00', null],
    ['2027-03-01T16:45', null],
    ['2027-3-1 16:45', null],
    ['', null],
  ])('typed as "%s" are read as %s', (text, iso) => {
    expect(parseInput(text)).toBe(iso);
  });
});
