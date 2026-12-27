import type { TideSample } from '../harbour/tide';

const SHALLOWEST = 4;
const DEEPEST = 14;
const SAMPLES_PER_STOP = 12;

/** Paints the water at a berth over time: the deeper, the darker. Paper shows where the tide is not known. */
export function waterTone(samples: readonly TideSample[], berthDepth: number): string {
  const last = samples.length - 1;
  const stops = samples
    .map(({ height }, index) => ({ height, share: (index / last) * 100 }))
    .filter((_, index) => index % SAMPLES_PER_STOP === 0 || index === last)
    .map(({ height, share }) => `${toneAt(height, berthDepth)} ${share.toFixed(2)}%`);
  return `linear-gradient(90deg, ${stops.join(', ')})`;
}

function toneAt(height: number | null, berthDepth: number): string {
  if (height === null) {
    return 'var(--color-paper-raised)';
  }
  const depth = Math.min(Math.max((berthDepth + height - SHALLOWEST) / (DEEPEST - SHALLOWEST), 0), 1);
  return `color-mix(in srgb, var(--color-water) ${(depth * 100).toFixed(0)}%, var(--color-water-shallow))`;
}
