import { describe, expect, it } from 'vitest';
import { HOUR } from '../time/time';
import { placeLabels, toLanes, type ChartStay } from './layout';

const period = { from: 0, to: 48 * HOUR };
const scale = { width: 960, widthOf: (text: string) => text.length * 10 };

function stay(vesselName: string, arrival: number, hours: number): ChartStay {
  const start = arrival * HOUR;
  return {
    callId: vesselName,
    vesselName,
    berth: 'A',
    arrival: start,
    departure: start + hours * HOUR,
    transit: HOUR,
    isProposed: false,
  };
}

describe('the lanes of a berth', () => {
  it('keep ships side by side while their names fit', () => {
    const lanes = toLanes([stay('One', 1, 2), stay('Two', 10, 2)], period, scale);

    expect(lanes.map((lane) => lane.map((placed) => placed.box))).toEqual([
      [
        { left: 0, width: 80 },
        { left: 180, width: 80 },
      ],
    ]);
  });

  it('put a ship below when a name would run into it', () => {
    const lanes = toLanes([stay('A name of thirty letters long..', 1, 0.5), stay('Two', 5, 2)], period, scale);

    expect(lanes.map((lane) => lane.map((placed) => placed.stay.vesselName))).toEqual([
      ['A name of thirty letters long..'],
      ['Two'],
    ]);
  });

  it('keep a name inside the chart when its ship leaves after the period', () => {
    const [lane] = toLanes([stay('Twenty letters long.', 47, 10)], period, scale);

    expect(lane?.[0]?.box).toEqual({ left: 760, width: 200 });
    expect(lane?.[0]?.hull).toEqual({ left: 180, width: 20 });
  });

  it('leave out ships that are not there in the period', () => {
    expect(toLanes([stay('Gone', -10, 5), stay('Later', 49, 5)], period, scale)).toEqual([]);
  });
});

describe('labels', () => {
  it('are left out when there is no room', () => {
    const labels = [
      { x: 0, text: 'aaaa' },
      { x: 30, text: 'bbbb' },
      { x: 100, text: 'cccc' },
    ];

    expect(placeLabels(labels, scale).map((label) => label.text)).toEqual(['aaaa', 'cccc']);
  });
});
