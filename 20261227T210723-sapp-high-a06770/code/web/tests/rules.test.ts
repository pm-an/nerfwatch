import { describe, expect, it } from 'vitest';
import { inLanes } from '../src/board/lanes';
import { heightAt, movableWindows, toPoints } from '../src/board/tide';
import { parseEntry } from '../src/time';
import { harbour } from './fakeHarbour';

const at = (time: string) => Date.parse(`2027-03-01T${time}:00Z`);

describe('the tide on the board', () => {
  const { tides, rules } = harbour();
  const points = toPoints(tides);

  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('is at %s what the specification says', (time, height) => {
    expect(heightAt(points, at(time))).toBe(height);
  });

  it('is unknown beyond its points', () => {
    expect(heightAt(points, at('00:00'))).toBeUndefined();
    expect(heightAt(points, at('13:00'))).toBeUndefined();
  });

  it('lets a ship move only around high water', () => {
    const windows = movableWindows(points, rules, 6.4, { from: at('00:00'), to: at('23:00') });

    expect(windows).toHaveLength(1);
    expect(heightAt(points, windows[0]?.from ?? 0)).toBeGreaterThanOrEqual(2.4);
    expect(heightAt(points, (windows[0]?.from ?? 0) - 300_000)).toBeLessThan(2.4);
    expect(heightAt(points, windows[0]?.to ?? 0)).toBeGreaterThanOrEqual(2.4);
  });
});

describe('the chart layout', () => {
  it('never puts two things with their labels on one place', () => {
    const items = Array.from({ length: 40 }, (_, index) => {
      const start = ((index * 37) % 100) / 100;
      return { start, end: Math.min(1, start + (index % 5) / 40), label: 'x'.repeat(1 + ((index * 7) % 30)) };
    });

    const placed = inLanes(items);

    for (const one of placed) {
      const clashes = placed.filter(
        (other) => other !== one && other.lane === one.lane && other.column.from < one.column.to && one.column.from < other.column.to,
      );
      expect(clashes).toEqual([]);
      expect(one.column.from).toBeGreaterThanOrEqual(0);
      expect(one.column.to).toBeLessThanOrEqual(576);
    }
  });
});

describe('an entered arrival', () => {
  it('is read as UTC', () => {
    expect(parseEntry('2027-03-01 16:45')).toBe('2027-03-01T16:45:00Z');
  });

  it.each(['2027-02-30 10:00', '2027-03-01 24:00', '2027-13-01 10:00', '01-03-2027 10:00', '2027-03-01'])(
    'is refused as "%s"',
    (entry) => {
      expect(parseEntry(entry)).toBeNull();
    },
  );
});
