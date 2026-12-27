import { describe, expect, it } from 'vitest';
import { makeBoard, makePlanned } from '../../tests/fakeHarbour';
import type { CallResponse } from '../api/schema';
import { periodFrom } from '../board/period';
import { buildChart, plannedStays } from './chartModel';

const period = periodFrom(Date.parse('2027-03-01T00:00:00Z'));

function draw(...calls: CallResponse[]) {
  return buildChart(makeBoard(calls), period, plannedStays(calls), undefined);
}

describe('buildChart', () => {
  it('draws a stay over its whole visit with both transits', () => {
    const [bar] = draw(makePlanned('Aurora', 'A', '2027-03-01T12:00:00Z', { stayMinutes: 600 })).rows[0]?.bars ?? [];

    expect(bar).toMatchObject({ startsEarlier: false, endsLater: false });
    expect(bar?.left).toBeCloseTo((11 / 48) * 100);
    expect(bar?.width).toBeCloseTo(25);
    expect(bar?.inbound).toBeCloseTo(100 / 12);
    expect(bar?.outbound).toBeCloseTo(100 / 12);
  });

  it('cuts a stay at the edges of the period and leaves out one beyond them', () => {
    const { rows } = draw(
      makePlanned('Early', 'A', '2027-02-28T20:00:00Z', { stayMinutes: 360 }),
      makePlanned('Late', 'B', '2027-03-02T22:00:00Z', { stayMinutes: 600 }),
      makePlanned('Gone', 'B', '2027-02-28T10:00:00Z'),
    );

    expect(rows[0]?.bars).toMatchObject([{ left: 0, startsEarlier: true, inbound: 0 }]);
    expect(rows[1]?.bars).toMatchObject([{ endsLater: true, outbound: 0 }]);
  });

  it('gives ships whose names would touch a lane of their own', () => {
    const [row] = draw(
      makePlanned('A name of nearly thirty letters', 'A', '2027-03-01T04:00:00Z', { stayMinutes: 30 }),
      makePlanned('Next', 'A', '2027-03-01T07:00:00Z', { stayMinutes: 30 }),
      makePlanned('Much later', 'A', '2027-03-02T07:00:00Z', { stayMinutes: 30 }),
    ).rows;

    expect(row?.bars.map((bar) => bar.lane)).toEqual([0, 1, 0]);
    expect(row?.laneCount).toBe(2);
  });

  it('shows deeper water where the berth is deeper and the tide higher', () => {
    const { rows } = draw();
    const depthAt = (row: number, hour: number) => rows[row]?.tones.find((tone) => tone.left === (hour / 48) * 100)?.depth ?? 0;

    expect(depthAt(0, 6)).toBeGreaterThan(depthAt(0, 12));
    expect(depthAt(0, 6)).toBeGreaterThan(depthAt(1, 6));
  });
});
