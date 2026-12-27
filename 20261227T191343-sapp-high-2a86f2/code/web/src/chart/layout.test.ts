import { describe, expect, it } from 'vitest';
import { hour } from '../shared/time';
import { layOutBerth, type Bar, type ChartStay } from './layout';

const scale = { period: { from: 0, to: 48 * hour }, width: 960 };
const widthOf = (name: string) => name.length * 10;

const stay = (arrivalHour: number, hours: number, vessel = 'Aurora'): ChartStay => ({
  key: `${vessel}-${String(arrivalHour)}`,
  callId: vessel,
  vessel,
  berth: 'A',
  arrival: arrivalHour * hour,
  stayMinutes: hours * 60,
  transit: hour,
  isProposed: false,
});

const layOut = (...stays: ChartStay[]) => layOutBerth(stays, scale, widthOf);

const nameOf = ({ box, name, stay: { vessel } }: Bar) => ({ from: box.left + name.left, to: box.left + name.left + widthOf(vessel) });

describe('the bars of a berth', () => {
  it('span the stay with a transit at both ends', () => {
    const [bar] = layOut(stay(10, 6)).bars;
    expect(bar?.box).toEqual({ left: 180, width: 160 });
    expect(bar?.hull).toEqual({ left: 20, width: 120 });
  });

  it('carry the name in a long hull, behind a short one, and before one at the end of the period', () => {
    expect(layOut(stay(10, 6)).bars.map(({ name }) => name.isInside)).toEqual([true]);
    expect(layOut(stay(10, 0.5)).bars.map((bar) => nameOf(bar).from > 230)).toEqual([true]);
    expect(layOut(stay(46, 0.5)).bars.map((bar) => nameOf(bar).to < 900)).toEqual([true]);
  });

  it('keep the name within the period when the stay begins or ends outside it', () => {
    const names = [stay(-20, 22), stay(47, 30)].flatMap((one) => layOut(one).bars).map(nameOf);
    expect(names).toHaveLength(2);
    expect(names.every(({ from, to }) => from >= 0 && to <= scale.width)).toBe(true);
  });

  it('use another lane only when bars or names would touch', () => {
    const { laneCount, bars } = layOut(stay(5, 1, 'A ship with a very long name'), stay(9, 1, 'Next'), stay(40, 1, 'Far'));
    expect(laneCount).toBe(2);
    expect(bars.map(({ stay: { vessel }, lane }) => [vessel, lane])).toEqual([
      ['A ship with a very long name', 0],
      ['Next', 1],
      ['Far', 0],
    ]);
  });

  it('leave out stays outside the period but keep an empty lane', () => {
    expect(layOut(stay(-10, 2), stay(50, 2))).toEqual({ laneCount: 1, bars: [] });
  });
});
