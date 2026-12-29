import { describe, expect, it } from 'vitest';
import { limitStart, periodEnd } from '../src/time/period';
import { formatEntry, formatMoment, parseEntry, parseIso, toIso } from '../src/time/time';

const march = Date.parse('2027-03-01T16:45:00Z');

describe('times', () => {
  it('are written in UTC', () => {
    expect(formatMoment(march)).toBe('1 Mar 16:45');
    expect(formatMoment(Date.parse('2027-09-02T00:05:00Z'))).toBe('2 Sep 00:05');
    expect(formatEntry(march)).toBe('2027-03-01 16:45');
  });

  it.each(['2027-03-01T16:45:00Z', '2027-03-01T16:45', '2027-03-01T17:45:00+01:00', '2027-03-01T17:45:00 01:00'])('are read from an address: %s', (text) => {
    expect(parseIso(text)).toBe(march);
  });

  it.each(['', 'March', '2027', '2027-13-01', '2027-03-01T25:00Z'])('are not read from %j', (text) => {
    expect(parseIso(text)).toBeUndefined();
  });

  it('are entered in one format', () => {
    expect(parseEntry(' 2027-03-01 16:45 ')).toBe(march);
    expect(parseEntry('1-3-2027 16:45')).toBeUndefined();
  });

  it('stay within the years the API knows', () => {
    expect(toIso(limitStart(Date.parse('0000-12-31T00:00:00Z')))).toBe('0001-01-01T00:00:00.000Z');
    const last = limitStart(Date.parse('9999-12-31T00:00:00Z') + 1e9);
    expect(toIso(last)).toBe('9999-12-31T00:00:00.000Z');
    expect(toIso(periodEnd(last))).toBe('9999-12-31T23:59:59.000Z');
  });
});
