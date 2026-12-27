import { describe, expect, it } from 'vitest';
import type { CallResponse } from '../src/api/schema';
import { buildChart, chartWidth, type Row } from '../src/chart/chartModel';
import { textWidth } from '../src/chart/labels';
import { heightAt, readTides } from '../src/chart/tide';
import { makeBoard, makeCall } from './fakeHarbour';

const from = Date.parse('2027-03-01T00:00:00Z');
const period = { from, to: from + 48 * 3_600_000 };
const longName = 'Königin Wilhelmina von Oranje';

function rowOf(calls: CallResponse[]): Row {
  const chart = buildChart({ board: makeBoard(calls), period, now: 0, selected: undefined, previews: [] });
  const row = chart.rows.find((candidate) => candidate.berth.code === 'A');
  if (!row) {
    throw new Error('Berth A is missing.');
  }

  return row;
}

function stay(id: string, vessel: string, plannedArrival: string, stayMinutes: number): CallResponse {
  return makeCall(id, vessel, { status: 'Planned', plannedBerth: 'A', plannedArrival, stayMinutes });
}

describe('chart', () => {
  it.each([
    ['2027-03-01T06:30:00Z', 4.4],
    ['2027-03-01T08:00:00Z', 3.912],
    ['2027-03-01T09:40:00Z', 2.562],
    ['2027-03-05T00:00:00Z', undefined],
  ])('knows the tide at %s', (at, height) => {
    expect(heightAt(readTides(makeBoard().tides), Date.parse(at))).toBe(height);
  });

  it('places a stay between its two transits on the time axis', () => {
    const [bar] = rowOf([stay('a', 'Aurora', '2027-03-01T12:00:00Z', 600)]).bars;

    expect(bar?.whole.left).toBeCloseTo((11 / 48) * 100);
    expect(bar?.whole.width).toBeCloseTo((12 / 48) * 100);
    expect(bar?.stay.left).toBeCloseTo((1 / 12) * 100);
    expect(bar?.stay.width).toBeCloseTo((10 / 12) * 100);
  });

  it('cuts a stay at the edges of the period and leaves out what is not in it', () => {
    const { bars } = rowOf([stay('a', 'Aurora', '2027-02-28T12:00:00Z', 1440), stay('b', 'Fram', '2027-03-05T12:00:00Z', 60)]);

    expect(bars.map((bar) => bar.vessel)).toEqual(['Aurora']);
    expect(bars[0]?.whole.left).toBe(0);
    expect(bars[0]?.stay.left).toBe(0);
  });

  it('gives long names of short stays their own line', () => {
    const { bars, height } = rowOf([stay('a', longName, '2027-03-01T03:00:00Z', 30), stay('b', longName, '2027-03-01T07:00:00Z', 30)]);

    expect(new Set(bars.map((bar) => bar.top)).size).toBe(2);
    expect(height).toBeGreaterThan(Math.max(...bars.map((bar) => bar.top)) + 44);
  });

  it('keeps the name of a stay at the end of the period inside the chart', () => {
    const [bar] = rowOf([stay('a', longName, '2027-03-02T23:00:00Z', 600)]).bars;

    const left = ((bar?.whole.left ?? 0) / 100) * chartWidth - (bar?.labelShift ?? 0);
    expect(left).toBeGreaterThanOrEqual(0);
    expect(Math.round(left + textWidth(longName))).toBeLessThanOrEqual(chartWidth);
  });
});
