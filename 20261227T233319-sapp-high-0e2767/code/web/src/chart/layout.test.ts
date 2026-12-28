import { expect, test } from 'vitest';
import { berths, planned, rules, tides } from '../../tests/harbour';
import { spanOf } from '../shared/time';
import { chartWidth, layOutBerths, plannedStay } from './layout';

const period = spanOf('2027-03-01T00:00:00Z', 48);

function layOut(...ships: [name: string, arrival: string][]) {
  const calls = ships.map(([name, arrival], index) => planned(String(index), name, 'B', arrival));
  const rows = layOutBerths({ berths, calls, closures: [], tides, rules }, calls.flatMap(plannedStay), period);
  return rows.find((row) => row.berth.code === 'B')?.bars ?? [];
}

test('ships share a line while their names have room and take the next line when they do not', () => {
  const [first, crowded, free] = layOut(
    ['Marguerite van der Westhuizen', '2027-03-01T02:00:00Z'],
    ['Tern', '2027-03-01T08:00:00Z'],
    ['Kestrel', '2027-03-02T10:00:00Z'],
  );

  expect(crowded?.top).toBeGreaterThan(first?.top ?? Infinity);
  expect(free?.top).toBe(first?.top);
});

test('a name that would run off the chart ends where its bar ends', () => {
  const [bar] = layOut(['Marguerite van der Westhuizen', '2027-03-02T20:00:00Z']);

  expect(bar?.namedFrom).toBe('end');
  expect(bar && (bar.stay.left + bar.stay.width) * (chartWidth / 100) - bar.nameWidth).toBeGreaterThan(0);
});

test('a stay that began before the period is drawn from the edge, with only its last transit', () => {
  const [bar] = layOut(['Tern', '2027-02-28T22:00:00Z']);

  expect(bar).toMatchObject({ stay: { left: 0 }, startsBefore: true, endsAfter: false });
  expect(bar?.transits).toHaveLength(1);
  expect(bar?.transits[0]?.left).toBeCloseTo(100 / 48);
});

test('a ship is in view from the start of its first transit to the end of its last', () => {
  expect(layOut(['Tern', '2027-02-28T20:01:00Z'])).toHaveLength(1);
  expect(layOut(['Tern', '2027-02-28T20:00:00Z'])).toHaveLength(0);
  expect(layOut(['Tern', '2027-03-03T00:59:00Z'])).toHaveLength(1);
  expect(layOut(['Tern', '2027-03-03T01:00:00Z'])).toHaveLength(0);
});
