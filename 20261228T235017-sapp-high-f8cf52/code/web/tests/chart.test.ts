import { expect, test } from 'vitest';
import { layoutStays, PLOT_WIDTH, type Stay } from '../src/chart/layout';
import { heightAt, toTides } from '../src/tide';
import { HOUR, parseInputValue, PERIOD } from '../src/time';
import { harbour } from './fakeApi';

const from = Date.parse('2027-03-01T00:00:00Z');

const stay = (vessel: string, hour: number, hours = 0.5): Stay => ({
  key: vessel,
  callId: vessel,
  vessel,
  berth: 'A',
  arrival: from + hour * HOUR,
  departure: from + (hour + hours) * HOUR,
  transit: HOUR,
  kind: 'planned',
});

test('puts short stays with long names in separate lanes', () => {
  const { bars, lanes } = layoutStays([stay('The Very Long Ship Name Number 1', 6), stay('Second', 9)], from);

  expect(lanes).toBe(2);
  expect(bars.map((bar) => bar.lane)).toEqual([0, 1]);
});

test('shares a lane between stays that are far enough apart', () => {
  expect(layoutStays([stay('One', 6), stay('Two', 20)], from).lanes).toBe(1);
});

test('keeps the name of a stay at the end of the period on the plot', () => {
  const [bar] = layoutStays([stay('Thirty characters in this name', 47)], from).bars;

  expect(bar?.alignRight).toBe(true);
  expect((bar?.left ?? 0) + (bar?.width ?? 0)).toBeCloseTo(100);
  expect(((bar?.width ?? 0) / 100) * PLOT_WIDTH).toBeGreaterThan(200);
});

test('leaves out stays outside the period', () => {
  expect(layoutStays([stay('Before', -5), stay('After', PERIOD / HOUR + 2)], from).bars).toEqual([]);
});

test.each([
  ['06:30', 4.4],
  ['08:00', 3.912],
  ['09:40', 2.562],
])('draws the tide of the rules at %s', (time, height) => {
  expect(heightAt(toTides(harbour([]).tides), Date.parse(`2027-03-01T${time}:00Z`))).toBe(height);
});

test.each(['2027-02-30 10:00', '2027-03-01T16:45', '2027-03-01 24:00', '2027-3-1 6:00', ''])(
  'does not take %j as a time',
  (text) => {
    expect(parseInputValue(text)).toBeUndefined();
  },
);
