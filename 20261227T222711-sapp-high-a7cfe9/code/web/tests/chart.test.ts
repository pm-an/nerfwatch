import { describe, expect, it } from 'vitest';
import { intoLanes, placeLabel } from '../src/chart/layout';
import { channelWindows, tideHeight } from '../src/chart/water';
import { parseFieldValue } from '../src/shared/time';
import { harbour } from './harbour';

const at = (moment: string) => Date.parse(`2027-03-01T${moment}:00Z`);

describe('the water', () => {
  it('follows a cosine between two tide points', () => {
    const { tides } = harbour([]);

    expect(tideHeight(tides, at('08:00'))).toBeCloseTo(3.912, 3);
    expect(tideHeight(tides, at('09:40'))).toBeCloseTo(2.562, 3);
  });

  it('lets a deep ship through only around high water', () => {
    const windows = channelWindows(harbour([]), 7.9, { from: at('00:00'), to: at('12:00') });

    expect(windows).toHaveLength(1);
    expect(windows[0]?.from).toBeGreaterThan(at('04:00'));
    expect(windows[0]?.to).toBeLessThan(at('09:00'));
  });
});

describe('the lanes', () => {
  it('keeps the room of names apart, also for short stays at either end', () => {
    const short = [10, 11, 12, 70, 97].map((left) => placeLabel({ left, right: left + 1 }, 'Wren'));

    const lanes = intoLanes(short);

    expect(lanes).toHaveLength(3);
    for (const lane of lanes) {
      lane.slice(1).forEach((item, index) => {
        expect(item.extent.left).toBeGreaterThan(lane[index]?.extent.right ?? Infinity);
      });
    }
    expect(short.every((item) => item.extent.left >= 0 && item.extent.right <= 100)).toBe(true);
  });
});

describe('a typed time', () => {
  it.each(['2027-02-30 10:00', '2027-03-01 24:00', '2027-03-01T16:45', '16:45', ''])('is refused when it is %j', (typed) => {
    expect(parseFieldValue(typed)).toBeUndefined();
  });

  it('is read as UTC', () => {
    expect(parseFieldValue('2027-03-01 16:45')).toBe('2027-03-01T16:45:00.000Z');
  });
});
