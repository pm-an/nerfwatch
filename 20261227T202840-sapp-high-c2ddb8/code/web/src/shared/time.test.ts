import { describe, expect, it } from 'vitest';
import { formatMoment, formatTyped, parseIso, parseTyped, startOfDay, toIso, withinCalendar } from './time';

const moment = Date.parse('2027-03-01T16:45:00Z');

describe('times', () => {
  it('are written in UTC', () => {
    expect(formatMoment(moment)).toBe('1 Mar 16:45');
    expect(formatTyped(moment)).toBe('2027-03-01 16:45');
    expect(toIso(startOfDay(moment))).toBe('2027-03-01T00:00:00Z');
  });

  it.each(['2027-03-01T16:45:00Z', '2027-03-01T17:45+01:00', '2027-03-01T16:45'])('are read from %s', (text) => {
    expect(parseIso(text)).toBe(moment);
  });

  it.each(['', '1', 'tomorrow', '2027-13-01T00:00:00Z'])('are not read from "%s"', (text) => {
    expect(parseIso(text)).toBeNull();
  });

  it('are typed in one format', () => {
    expect(parseTyped(' 2027-03-01 16:45 ')).toBe(moment);
    expect(parseTyped('2027-02-29 16:45')).toBeNull();
    expect(parseTyped('2027-03-01 24:00')).toBeNull();
  });

  it('stay within the years the API knows', () => {
    expect(toIso(withinCalendar(Date.parse('0001-01-01T00:00:00Z') - 1))).toBe('0001-01-01T00:00:00Z');
    expect(withinCalendar(moment)).toBe(moment);
  });
});
