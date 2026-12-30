import { describe, expect, it } from 'vitest';
import { labelWidth, lanes, TRACK_WIDTH, type Ship } from '../src/chart/layout';
import { heightAt, waterWindows } from '../src/chart/tide';
import { formatTime, HOUR, parseTypedTime } from '../src/shared/time';

const from = Date.parse('2027-03-01T00:00:00Z');
const tides = [
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
];

function ship(name: string, startHour: number, hours: number): Ship {
  const arrival = from + startHour * HOUR;
  return { key: name, kind: 'planned', berth: 'A', vessel: name, callId: name, arrival, departure: arrival + hours * HOUR, transit: HOUR };
}

describe('lanes', () => {
  it('keep every name and bar clear of the others and inside the chart', () => {
    const ships = [
      ship('A very long name of thirty ltr', 1, 0.5),
      ship('WWWWWWWWWWWWWWWWWWWWWWWWWWWWWW', 3, 0.5),
      ship('Begins before the period', -30, 32),
      ship('Ends after the period', 47, 40),
      ship('Far later', 30, 2),
    ];

    const result = lanes(ships, from);

    expect(result.flat()).toHaveLength(5);
    for (const lane of result) {
      lane.forEach((placed, index) => {
        const before = lane[index - 1];
        expect(placed.item.left).toBeGreaterThanOrEqual(before ? before.item.left + before.item.width : 0);
        expect(placed.item.left + placed.item.width).toBeLessThanOrEqual(TRACK_WIDTH + 0.001);
        expect(placed.labelLeft + labelWidth(placed.ship.vessel)).toBeLessThanOrEqual(TRACK_WIDTH + 0.001);
      });
    }
  });

  it('leave out ships that are not in the period', () => {
    expect(lanes([ship('Next week', 200, 2)], from)).toEqual([]);
  });
});

describe('the water', () => {
  it('follows the cosine of the specification', () => {
    expect(heightAt(tides, Date.parse('2027-03-01T08:00:00Z'))).toBeCloseTo(3.912, 3);
    expect(heightAt(tides, Date.parse('2027-03-02T00:00:00Z'))).toBeNull();
  });

  it('lets a deep ship move only around high water', () => {
    const rules = [
      { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 },
    ];

    const windows = waterWindows(tides, rules, 6.4, from, from + 48 * HOUR);

    expect(windows.map((window) => [formatTime(window.from), formatTime(window.to)])).toEqual([['1 Mar 03:20', '1 Mar 09:50']]);
  });
});

describe('typed times', () => {
  it.each(['2027-02-30 10:00', '2027-03-01 24:00', '2027-03-01T16:45', '1 Mar 16:45', ''])('refuses %j', (text) => {
    expect(parseTypedTime(text)).toBeNull();
  });

  it('reads the format of the field as UTC', () => {
    expect(parseTypedTime('2027-03-01 16:45')).toBe(Date.parse('2027-03-01T16:45:00Z'));
  });
});
