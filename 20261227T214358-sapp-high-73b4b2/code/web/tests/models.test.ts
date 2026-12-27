import { describe, expect, it } from 'vitest';
import { defaultFrom } from '../src/board/period';
import { toLanes, type Stay } from '../src/chart/lanes';
import { heightAt, passingWindows, toPoints } from '../src/chart/tide';
import { formatShort, parseInput } from '../src/shared/time';
import { call } from './fakeHarbour';

const at = (text: string) => Date.parse(text);
const period = { start: at('2027-03-01T00:00:00Z'), end: at('2027-03-03T00:00:00Z') };
const tides = [
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
];
const rules = [{
  validFrom: '2027-01-01T00:00:00Z',
  channelDepth: 5,
  underKeelClearance: 1,
  berthClearance: 0.3,
  turnaroundMinutes: 30,
  transitMinutes: 60,
}];
const stay = (vessel: string, arrival: string, minutes = 30): Stay => ({
  callId: vessel, vessel, berth: 'A', arrival: at(arrival), minutes, proposed: false,
});

describe('time', () => {
  it('writes moments in UTC', () => {
    expect(formatShort(at('2027-09-01T16:05:00Z'))).toBe('1 Sep 16:05');
  });

  it.each(['2027-03-01 4:45', '2027-02-30 10:00', '2027-03-01T16:45', ''])('refuses %j as an arrival', (text) => {
    expect(parseInput(text)).toBeUndefined();
  });

  it('reads an arrival as UTC', () => {
    expect(parseInput(' 2027-03-01 16:45 ')).toBe(at('2027-03-01T16:45:00Z'));
  });

  it('opens on today when no ship needs a plan', () => {
    const settled = call({ id: 'c', vesselName: 'Gone', status: 'Planned', requestedArrival: '2027-01-01T00:00:00Z' });

    expect(defaultFrom([settled], at('2027-03-05T14:00:00Z'))).toBe(at('2027-03-05T00:00:00Z'));
  });
});

describe('tide', () => {
  it('follows the cosine of the harbour rules', () => {
    expect(heightAt(toPoints(tides), at('2027-03-01T08:00:00Z'))).toBeCloseTo(3.912, 3);
  });

  it('finds when the channel lets a ship pass', () => {
    const windows = passingWindows(tides, rules, 6.4, period);

    expect(windows.map((window) => [formatShort(window.start), formatShort(window.end)])).toEqual([['1 Mar 03:20', '1 Mar 09:50']]);
  });
});

describe('lanes', () => {
  const names = (stays: Stay[]) => toLanes(stays, rules, period).map((lane) => lane.bars.map((bar) => bar.vessel));

  it('keeps short stays whose names would meet in lanes of their own', () => {
    const stays = [stay('A ship with a very long name', '2027-03-01T06:00:00Z'), stay('Its neighbour', '2027-03-01T09:00:00Z')];

    expect(names(stays)).toHaveLength(2);
  });

  it('shares a lane when there is room', () => {
    expect(names([stay('Tern', '2027-03-01T06:00:00Z'), stay('Skua', '2027-03-02T06:00:00Z')])).toEqual([['Tern', 'Skua']]);
  });

  it('hangs a name from the end of a bar near the right edge', () => {
    const [lane] = toLanes([stay('A ship with a very long name', '2027-03-02T23:00:00Z')], rules, period);

    expect(lane?.bars[0]?.nameAt).toBe('end');
  });

  it('leaves out a stay whose visit is outside the period', () => {
    expect(names([stay('Later', '2027-03-03T01:00:00Z')])).toEqual([]);
  });
});
