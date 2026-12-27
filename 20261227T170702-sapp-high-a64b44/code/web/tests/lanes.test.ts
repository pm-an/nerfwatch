import { describe, expect, it } from 'vitest';
import { clip, packLanes, withLabel } from '../src/chart/lanes';
import { HOUR, type Period } from '../src/shared/time';

const view: Period = { from: 0, to: 48 * HOUR };
const hours = (from: number, to: number): Period => ({ from: from * HOUR, to: to * HOUR });

describe('lanes of the chart', () => {
  it('keeps only what is in view', () => {
    expect(clip(hours(-3, 2), view)).toEqual(hours(0, 2));
    expect(clip(hours(48, 50), view)).toBeUndefined();
  });

  it('gives short bars room for a text, inside the view', () => {
    expect(withLabel(hours(10, 11), view)).toEqual(hours(10, 18));
    expect(withLabel(hours(47, 48), view)).toEqual(hours(40, 48));
    expect(withLabel(hours(3, 30), view)).toEqual(hours(3, 30));
  });

  it('puts bars on another line only when they would touch', () => {
    const first = { span: hours(0, 8) };
    const touching = { span: hours(7, 15) };
    const after = { span: hours(8, 16) };

    expect(packLanes([after, touching, first])).toEqual([[first, after], [touching]]);
  });
});
