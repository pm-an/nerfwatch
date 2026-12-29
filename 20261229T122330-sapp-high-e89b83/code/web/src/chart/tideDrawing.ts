import { isHighWater, type Water } from '../tide/tide';
import { percent } from './percent';

/** The drawing is 1000 wide and 100 high and is stretched over the chart. */
export const DRAWING_WIDTH = 1000;
export const DRAWING_HEIGHT = 100;
const CREST = 26;
const TROUGH = 70;
const TONES = 24;

export interface TurningWater extends Water {
  left: number;
  top: number;
  isHigh: boolean;
}

export interface TideDrawing {
  line: string;
  area: string;
  /** The depth of the water as a tone, from left to right. */
  tones: string;
  turns: TurningWater[];
}

/** Between the two lighter waters, on which ink and ships stay readable. */
function toneOf(level: number): string {
  return `color-mix(in oklab, var(--color-water) ${percent(level)}, var(--color-water-shallow))`;
}

export function drawTide(waters: Water[], samples: Water[], share: (at: number) => number): TideDrawing {
  const heights = waters.map((water) => water.height);
  const lowest = Math.min(0, ...heights);
  const range = Math.max(...heights, lowest + 1) - lowest;
  const level = (height: number) => (height - lowest) / range;
  const top = (height: number) => TROUGH - level(height) * (TROUGH - CREST);
  const point = (at: number, y: number) => [share(at) * DRAWING_WIDTH, y].map((value) => value.toFixed(1)).join(',');
  const points = samples.map(({ at, height }) => point(at, top(height)));
  const [first, last] = [samples[0], samples.at(-1)];
  const every = Math.max(1, Math.floor(samples.length / TONES));
  return {
    line: points.length > 0 ? `M${points.join('L')}` : '',
    area: first && last ? `M${[...points, point(last.at, DRAWING_HEIGHT), point(first.at, DRAWING_HEIGHT)].join('L')}Z` : '',
    tones: samples
      .filter((_, index) => index % every === 0)
      .map(({ at, height }) => `${toneOf(level(height))} ${percent(share(at))}`)
      .join(', '),
    turns: waters.flatMap((water, index) =>
      first && last && water.at >= first.at && water.at <= last.at
        ? [{ ...water, left: share(water.at), top: top(water.height) / DRAWING_HEIGHT, isHigh: isHighWater(waters, index) }]
        : [],
    ),
  };
}
