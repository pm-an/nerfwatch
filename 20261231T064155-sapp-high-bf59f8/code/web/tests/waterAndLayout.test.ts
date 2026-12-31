import { describe, expect, it } from 'vitest';
import { CHART_MIN_WIDTH, labelPixels, layoutRow, type StayInput, type StayMark } from '../src/chart/layout';
import { HOUR, parseTyped } from '../src/shared/time';
import { heightAt, passableWindows } from '../src/tide/tide';

const from = Date.parse('2027-03-01T00:00:00Z');
const tides = [
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
];

describe('the tide', () => {
  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('stands at %s as the rules say', (time, height) => {
    expect(heightAt(tides, Date.parse(`2027-03-01T${time}:00Z`))).toBe(height);
  });

  it('lets a ship pass only while the channel is deep enough', () => {
    const rules = [
      { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 },
    ];

    const [window, ...others] = passableWindows(tides, rules, 7.9, { from, to: from + 24 * HOUR });

    expect(others).toEqual([]);
    expect(heightAt(tides, window?.from ?? 0)).toBeGreaterThanOrEqual(3.9);
    expect(heightAt(tides, window?.to ?? 0)).toBeGreaterThanOrEqual(3.9);
    expect(heightAt(tides, (window?.to ?? 0) + HOUR / 12)).toBeLessThan(3.9);
  });
});

describe('a typed time', () => {
  it.each(['2027-03-01T16:45', '2027-3-1 16:45', '2027-02-29 10:00', '2027-03-01 24:00', ''])('refuses "%s"', (text) => {
    expect(parseTyped(text)).toBeNull();
  });

  it('is read as UTC', () => {
    expect(parseTyped(' 2027-03-01 16:45 ')).toBe('2027-03-01T16:45:00Z');
  });
});

/** The space a mark's name and bar take on the narrowest chart. */
function reach(mark: StayMark) {
  const pixels = (percent: number) => (percent / 100) * CHART_MIN_WIDTH;
  const [left, right] = [pixels(mark.bar.left), pixels(mark.bar.left + mark.bar.width)];
  const label = mark.labelSide === 'left' ? [left, left + mark.labelWidth] : [right - mark.labelWidth, right];
  return { left: Math.min(left, label[0] ?? 0), right: Math.max(right, label[1] ?? 0) };
}

describe('the chart', () => {
  it('keeps the names of short neighbouring stays apart and inside the chart', () => {
    const stays: StayInput[] = [-1, 1, 2, 3, 46, 47.5].map((hour) => ({
      key: String(hour),
      callId: String(hour),
      vessel: 'A rather long name of a ship 30',
      berth: 'A',
      arrival: from + hour * HOUR,
      stayMinutes: 30,
      transitMinutes: 60,
      proposed: false,
    }));

    const { marks, height } = layoutRow(stays, from);

    for (const mark of marks) {
      expect(mark.labelWidth).toBe(labelPixels(mark.vessel));
      expect(reach(mark).left).toBeGreaterThanOrEqual(0);
      expect(reach(mark).right).toBeLessThanOrEqual(CHART_MIN_WIDTH);
      for (const other of marks.filter((candidate) => candidate !== mark && candidate.top === mark.top)) {
        expect(reach(mark).right <= reach(other).left || reach(other).right <= reach(mark).left).toBe(true);
      }
    }
    expect(height).toBeGreaterThan(marks[0]?.height ?? 0);
  });
});
