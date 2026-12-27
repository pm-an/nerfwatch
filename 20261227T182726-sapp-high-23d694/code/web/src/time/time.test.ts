import { describe, expect, it } from 'vitest';
import { formatMoment, parseIso, parseTyped } from './time';

const moment = Date.parse('2027-09-01T06:05:00Z');

describe('times', () => {
  it('are written short and in UTC', () => {
    expect(formatMoment(moment)).toBe('1 Sep 06:05');
  });

  it('are read as a planner types them', () => {
    expect(parseTyped(' 2027-09-01 06:05 ')).toBe(moment);
    expect(parseTyped('2027-09-31 06:05')).toBeUndefined();
    expect(parseTyped('2027-09-01 24:00')).toBeUndefined();
    expect(parseTyped('')).toBeUndefined();
  });

  it.each(['2027-09-01T06:05:00Z', '2027-09-01T08:05:00+02:00', '2027-09-01T06:05'])('are read from the link %s', (text) => {
    expect(parseIso(text)).toBe(moment);
  });

  it('are ignored in a link that has none', () => {
    expect(parseIso('soon')).toBeUndefined();
  });
});
