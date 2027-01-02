import { describe, expect, it } from 'vitest';
import { hour } from '../shared/time';
import { placeInLanes } from './layout';

const scale = { period: { from: 0, to: 48 * hour }, width: 960 };
const ship = (name: string, from: number, to: number) => ({
  key: name,
  name,
  stay: { from: from * hour, to: to * hour },
  whole: { from: (from - 1) * hour, to: (to + 1) * hour },
});

describe('placeInLanes', () => {
  it('writes a name in the bar when it fits and beside it when it does not', () => {
    const placed = placeInLanes([ship('Tern', 2, 12), ship('Aurora Borealis of Hammerfest', 20, 21)], scale).flatMap((lane) => lane.items);

    expect(placed.map(({ label }) => label.isInside)).toEqual([true, false]);
  });

  it.each([
    ['begins before the period', -6, 0.5],
    ['ends just before the end', 46, 47],
    ['ends after the period', 47.5, 90],
    ['lies outside except for a transit', 48.5, 60],
  ])('keeps the name within the chart for a stay that %s', (_, from, to) => {
    const placed = placeInLanes([ship('Maersk Wilhelmshaven Expressway', from, to)], scale)[0]?.items[0];

    const left = (placed?.outer.left ?? NaN) + (placed?.label.left ?? NaN);
    expect(left).toBeGreaterThanOrEqual(0);
    expect(left + (placed?.label.width ?? NaN)).toBeLessThanOrEqual(scale.width);
  });

  it('never lets ships or names in one lane touch', () => {
    const fleet = Array.from({ length: 12 }, (_, index) => ship(`Short Stay Ship Number ${index.toString()}`, 2 + index * 2, 2.5 + index * 2));
    const lanes = placeInLanes(fleet, scale);

    expect(lanes.flatMap((lane) => lane.items)).toHaveLength(12);
    for (const { items } of lanes) {
      items.slice(1).forEach(({ outer }, index) => {
        const before = items[index]?.outer;
        expect(outer.left).toBeGreaterThan((before?.left ?? NaN) + (before?.width ?? NaN));
      });
    }
  });

  it('makes room for a name that wraps', () => {
    expect(placeInLanes([ship('W'.repeat(60), 2, 3)], scale)[0]?.height).toBeGreaterThan(50);
  });
});
