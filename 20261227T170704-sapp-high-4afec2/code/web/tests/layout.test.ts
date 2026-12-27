import { describe, expect, it } from 'vitest';
import { layoutRow, type ChartStay, type PlacedStay } from '../src/chart/layout';
import { tideHeight } from '../src/harbour/tide';
import { HOUR } from '../src/time/time';
import { seed } from './harbour';

const WIDTH = 960;
const LETTER = 8;
const scale = { period: { from: 0, to: 48 * HOUR }, width: WIDTH };
const measure = (text: string) => text.length * LETTER;

function stay(vessel: string, arrival: number, hours: number): ChartStay {
  return { callId: vessel, vessel, berth: 'A', arrival: arrival * HOUR, departure: (arrival + hours) * HOUR, transit: HOUR, kind: 'planned' };
}

function boxes({ left, width, label }: PlacedStay) {
  return [{ from: left, to: left + width }, { from: left + label.left, to: left + label.left + label.width }];
}

describe('a row of the chart', () => {
  it('writes the name inside a long stay and beside a short one', () => {
    const { stays } = layoutRow([stay('Aurora', 2, 6), stay('Maria van der Waals de Tweede', 20, 1)], scale, measure);
    expect(stays.map(({ label }) => label.place)).toEqual(['inside', 'after']);
  });

  it('writes the name before a short stay at the end of the period', () => {
    const [last] = layoutRow([stay('Maria van der Waals', 46, 5)], scale, measure).stays;
    expect(last?.label.place).toBe('before');
  });

  it.each([-3, 47.9, 48.5])('keeps bar and name in the chart for a stay from hour %d, cut by the edge', (arrival) => {
    const placed = layoutRow([stay('Constantinopel Express Linie X', arrival, 3)], scale, measure).stays;
    expect(placed).toHaveLength(1);
    for (const box of placed.flatMap(boxes)) {
      expect(box.from).toBeGreaterThanOrEqual(0);
      expect(box.to).toBeLessThanOrEqual(WIDTH);
    }
    expect(placed[0]?.width).toBeGreaterThanOrEqual(12);
  });

  it('gives a name that fits on neither side lines of its own', () => {
    const [long] = layoutRow([stay('x'.repeat(100), 20, 2)], scale, measure).stays;
    expect(long?.label).toMatchObject({ place: 'below', lanes: 2 });
  });

  it('never lets two bars or names touch', () => {
    const names = ['Maria van der Waals de Tweede', 'Tern', 'Kustvaarder Henriette Cornelia', 'Whale', 'Noordster'];
    const { stays: placed, lanes } = layoutRow(names.map((name, index) => stay(name, 2 + index * 4, 1)), scale, measure);
    for (const one of placed) {
      for (const other of placed.filter((candidate) => candidate !== one && candidate.lane === one.lane)) {
        for (const box of boxes(one)) {
          expect(boxes(other).every(({ from, to }) => to <= box.from || from >= box.to)).toBe(true);
        }
      }
    }
    expect(Math.max(...placed.map(({ lane }) => lane))).toBe(lanes - 1);
  });

  it('leaves out stays that the period does not touch', () => {
    expect(layoutRow([stay('Before', -5, 4), stay('After', 49, 4)], scale, measure).stays).toHaveLength(0);
  });
});

describe('the tide', () => {
  it.each([
    ['2027-03-01T06:30:00Z', 4.4],
    ['2027-03-01T08:00:00Z', 3.912],
    ['2027-03-01T09:40:00Z', 2.562],
  ])('at %s is that of the specification', (time, height) => {
    expect(tideHeight(seed.tides, Date.parse(time))).toBeCloseTo(height, 3);
  });

  it('is unknown outside the points', () => {
    expect(tideHeight(seed.tides, Date.parse('2027-03-01T00:19:00Z'))).toBeNull();
    expect(tideHeight(seed.tides, Date.parse('2027-03-03T01:51:00Z'))).toBeNull();
  });
});
