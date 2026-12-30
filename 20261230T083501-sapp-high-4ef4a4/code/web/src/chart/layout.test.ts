import { expect, it } from 'vitest';
import { periodFrom } from '../harbour/period';
import type { Stay } from '../harbour/stays';
import { HOUR } from '../shared/time';
import { createScale, layOutBars, nameWidth } from './layout';

const period = periodFrom(Date.parse('2027-03-01T00:00:00Z'));
const scale = createScale(period, 72);
const LONG_NAME = 'Wilhelmina Magdalena van Hamme';

function makeStay(arrivalHour: number, hours: number, vessel = LONG_NAME): Stay {
  const arrival = period.from + arrivalHour * HOUR;
  return {
    callId: `${vessel} ${arrivalHour.toFixed(1)}`,
    vessel,
    berth: 'A',
    arrival,
    departure: arrival + hours * HOUR,
    transit: HOUR,
    isProposed: false,
  };
}

it('keeps short stays with long names apart', () => {
  const bars = layOutBars([makeStay(1, 0.5), makeStay(3.5, 0.5), makeStay(6, 0.5)], period, scale);

  expect(new Set(bars.map((bar) => bar.lane)).size).toBe(3);
  expect(bars[0]?.width).toBeGreaterThanOrEqual(nameWidth(LONG_NAME));
});

it('uses one lane for stays with room between them', () => {
  const bars = layOutBars([makeStay(2, 10, 'Aurora'), makeStay(20, 10, 'Borealis')], period, scale);

  expect(bars.map((bar) => bar.lane)).toEqual([0, 0]);
});

it.each([-3, 47.5])('keeps the name inside the chart for a stay at hour %d', (hour) => {
  const [bar] = layOutBars([makeStay(hour, 4)], period, scale);

  expect(bar?.left).toBeGreaterThanOrEqual(0);
  expect((bar?.left ?? 0) + nameWidth(LONG_NAME)).toBeLessThanOrEqual(scale.width);
});

it('leaves out stays that ended before the period', () => {
  expect(layOutBars([makeStay(-6, 5)], period, scale)).toEqual([]);
});
