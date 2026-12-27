import { describe, expect, it } from 'vitest';
import { periodFrom } from '../board/period';
import { hour } from '../shared/time';
import { laneCount, placeStays, timelineWidth, type PlacedStay, type Stay } from './layout';

const period = periodFrom(0);
const width = 960;
const letter = 9;
const measure = (text: string) => text.length * letter;

function stay(vessel: string, arrival: number, hours: number): Stay {
  return { id: vessel, vessel, berth: 'A', arrival: arrival * hour, departure: (arrival + hours) * hour, transit: hour, isProposal: false };
}

/** The room a bar takes with its name. */
function extent({ bar, label, stay: { vessel } }: PlacedStay): [number, number] {
  const right = bar.left + bar.width;
  return [label === 'left' ? bar.left - measure(vessel) : bar.left, label === 'right' ? right + measure(vessel) : right];
}

describe('placing stays', () => {
  it('writes the name in the bar when it fits and beside it when it does not', () => {
    const placed = placeStays([stay('Meridian', 10, 12), stay('Kittiwake', 30, 0.5), stay('Sandpiper', 45, 1)], period, width, measure);
    expect(Object.fromEntries(placed.map((item) => [item.stay.vessel, item.label]))).toEqual({ Meridian: 'inside', Kittiwake: 'right', Sandpiper: 'left' });
  });

  it('keeps every name in the timeline and off its neighbours', () => {
    const stays = [-1, 2, 5, 20, 23, 44, 46.5].map((arrival, index) => stay(`Wilhelmina van der Waal of Ur ${String(index)}`, arrival, 0.5));
    const placed = placeStays(stays, period, width, measure);
    expect(placed).toHaveLength(stays.length);
    for (const one of placed) {
      const [left, right] = extent(one);
      expect(left).toBeGreaterThanOrEqual(0);
      expect(right).toBeLessThanOrEqual(width);
      for (const other of placed.filter((item) => item !== one && item.lane === one.lane)) {
        const [otherLeft, otherRight] = extent(other);
        expect(right <= otherLeft || otherRight <= left).toBe(true);
      }
    }
  });

  it('uses one lane when nothing touches and leaves out what is not in view', () => {
    const placed = placeStays([stay('One', 1, 4), stay('Two', 10, 4), stay('Gone', 49, 4)], period, width, measure);
    expect(placed.map((item) => item.stay.vessel)).toEqual(['One', 'Two']);
    expect(laneCount(placed)).toBe(1);
  });

  it('widens the timeline only for a name that fits on neither side', () => {
    expect(timelineWidth(width, [stay('Meridian', 24, 1)], period, measure)).toBe(width);
    const long = stay('x'.repeat(100), 24, 1);
    const wide = timelineWidth(width, [long], period, measure);
    expect(wide).toBeGreaterThan(width);
    for (const placed of placeStays([long], period, wide, measure)) {
      expect(extent(placed)[0]).toBeGreaterThanOrEqual(0);
    }
  });
});
