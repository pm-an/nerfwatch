import { describe, expect, it } from 'vitest';
import { CHART_WIDTH, toLanes, type Bar } from '../src/chart/model';
import { tideHeight, toMoments } from '../src/chart/tide';
import { parseArrival } from '../src/shared/time';

const bar = (vessel: string, left: number, width: number): Bar => ({
  callId: vessel, vessel, berth: 'A', arrival: left, stayMinutes: 60, kind: 'planned', extent: { left, width }, transits: [],
});

describe('the chart', () => {
  it('shares a lane only between bars whose names cannot touch', () => {
    const lanes = toLanes([bar('First', 0, 5), bar('Close behind', 8, 5), bar('Far off', 50, 5)]);

    expect(lanes.map((lane) => lane.map((item) => item.vessel))).toEqual([['First', 'Far off'], ['Close behind']]);
  });

  it('keeps room for a name that has to start before its bar', () => {
    const long = 'W'.repeat(30);
    expect(long.length * 14).toBeLessThan(CHART_WIDTH);

    expect(toLanes([bar('Earlier', 50, 2), bar(long, 96, 4)])).toHaveLength(2);
  });

  it('draws the tide the specification describes', () => {
    const points = toMoments([
      { at: '2027-03-01T06:30:00Z', height: 4.4 },
      { at: '2027-03-01T12:45:00Z', height: 0.8 },
    ]);

    expect(tideHeight(points, Date.parse('2027-03-01T08:00:00Z'))).toBe(3.912);
    expect(tideHeight(points, Date.parse('2027-03-01T13:00:00Z'))).toBeNull();
  });

  it.each(['2027-03-01T16:45', '1 Mar 16:45', '2027-02-30 10:00', '2027-03-01 24:00'])('refuses the arrival %s', (text) => {
    expect(parseArrival(text)).toBeNull();
  });
});
