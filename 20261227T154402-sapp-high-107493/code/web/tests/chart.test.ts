import { describe, expect, it } from 'vitest';
import { packLanes, placeText } from '../src/chart/lanes';
import { passableWindows, tideHeight, tideMoments } from '../src/chart/water';
import { parseField, parseIso } from '../src/time';
import { board } from './fakeHarbour';

const at = (clock: string) => Date.parse(`2027-03-01T${clock}:00Z`);

describe('the water on the chart', () => {
  it.each([['06:30', 4.4], ['08:00', 3.912], ['09:40', 2.562]])('has the server height at %s', (clock, height) => {
    expect(tideHeight(tideMoments(board().tides), at(clock))).toBe(height);
  });

  it('passes a ship only while the channel is deep enough for it', () => {
    // Draught 6.4 needs a tide of 2.4 m.
    const [first] = passableWindows(board(), 6.4, { from: at('00:00'), to: at('12:00') });

    expect(first).toEqual({ from: at('03:20'), to: at('09:50') });
  });
});

describe('the chart layout', () => {
  it('puts a text left of a mark that is near the right edge', () => {
    const place = placeText({ start: 0.95, end: 0.97 }, 'A vessel name of thirty chars!');

    expect(place.alignRight).toBe(true);
    expect(place.span.end).toBe(0.97);
    expect(place.span.start).toBeLessThan(0.65);
  });

  it('never lets two extents in one lane meet', () => {
    const extent = (start: number, end: number) => ({ extent: { start, end } });

    const lanes = packLanes([extent(0.5, 0.9), extent(0, 0.4), extent(0.3, 0.6)]);

    expect(lanes).toEqual([[extent(0, 0.4), extent(0.5, 0.9)], [extent(0.3, 0.6)]]);
  });
});

describe('times', () => {
  it('reads the arrival field as UTC and refuses other writing', () => {
    expect(parseField('2027-03-01 16:45')).toBe('2027-03-01T16:45:00.000Z');
    expect(parseField('1 Mar 16:45')).toBeNull();
    expect(parseField('2027-03-01 24:30')).toBeNull();
  });

  it('reads a time without an offset in the URL as UTC', () => {
    expect(parseIso('2027-03-01T00:00')).toBe(at('00:00'));
    expect(parseIso('soon')).toBeNull();
  });
});
