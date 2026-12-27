import { describe, expect, it } from 'vitest';
import { formatEntry, formatTime, parseEntry, parseStart, toIso } from './time';

const time = (iso: string) => Date.parse(iso);

describe('times', () => {
  it.each([
    ['2027-03-01T16:45:00Z', '1 Mar 16:45'],
    ['2027-09-12T00:05:00Z', '12 Sep 00:05'],
  ])('writes %s as %s', (iso, text) => {
    expect(formatTime(time(iso))).toBe(text);
  });

  it('reads what it writes for the planner', () => {
    expect(formatEntry(time('2027-03-01T16:45:00Z'))).toBe('2027-03-01 16:45');
    expect(parseEntry(' 2027-03-01 16:45 ')).toBe(time('2027-03-01T16:45:00Z'));
  });

  it.each(['', '1 Mar 16:45', '2027-03-01', '2027-3-1 16:45', '2027-03-01 16:45:00', '2027-02-30 12:00', '2027-03-01 24:00', '2027-03-01 12:60'])(
    'does not read "%s"',
    (text) => {
      expect(parseEntry(text)).toBeNull();
    },
  );

  it.each([
    ['2027-03-01T00:00:00Z', '2027-03-01T00:00:00Z'],
    ['2027-03-01T02:00:00 02:00', '2027-03-01T00:00:00Z'],
    ['9999-12-31T00:00:00Z', '9999-12-29T00:00:00Z'],
  ])('starts the link %s at %s', (link, start) => {
    expect(toIso(parseStart(link) ?? NaN)).toBe(start);
  });

  it.each([undefined, 'soon'])('has no start in the link %s', (link) => {
    expect(parseStart(link)).toBeUndefined();
  });
});
