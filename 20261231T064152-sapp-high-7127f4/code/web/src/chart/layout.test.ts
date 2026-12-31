import { expect, it } from 'vitest';
import { seedBoard } from '../../tests/harbour';
import { placeStays, type Stay } from './layout';

const { rules } = seedBoard();
const from = new Date('2027-03-01T00:00:00Z');
const stay = (vesselName: string, arrival: string, stayMinutes: number): Stay => ({
  callId: vesselName,
  vesselName,
  berth: 'A',
  arrival: new Date(`2027-03-${arrival}:00Z`),
  stayMinutes,
  kind: 'planned',
});

it('draws the stay between its two transits', () => {
  const [placed] = placeStays([stay('Vega', '01T06:00', 120)], rules, from);

  expect(placed).toMatchObject({
    box: { start: 5, end: 9 },
    inbound: { start: 5, end: 6 },
    hull: { start: 6, end: 8 },
    outbound: { start: 8, end: 9 },
    label: { side: 'left', at: 6 },
  });
});

it('gives a ship another lane when its bar would meet the long name of the one before', () => {
  const stays = [stay('Sint Maarten van der Westhuizen', '01T06:00', 30), stay('Vega', '01T10:00', 30), stay('Titan', '02T10:00', 30)];

  expect(placeStays(stays, rules, from).map(({ lane }) => lane)).toEqual([0, 1, 0]);
});

it('cuts a stay off at the ends of the period and keeps its name inside', () => {
  const placed = placeStays([stay('Early', '01T00:00', 60), stay('Sint Maarten', '02T22:00', 600)], rules, from);

  expect(placed.map(({ box, label, leavesView }) => [box.start, box.end, label.side, leavesView])).toEqual([
    [0, 2, 'left', false],
    [45, 48, 'right', true],
  ]);
});

it('leaves out a stay outside the period', () => {
  expect(placeStays([stay('Gone', '05T00:00', 60)], rules, from)).toEqual([]);
});
