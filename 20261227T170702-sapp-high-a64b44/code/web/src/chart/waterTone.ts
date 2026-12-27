import type { TideModel } from './chartModel';

/** The tide as a tone behind the berths, so that high water can be seen where the ships lie. */
export function waterTone(tones: TideModel['tones']) {
  if (tones.length < 2) {
    return {};
  }
  const stops = tones.map(
    ({ x, depth }) => `color-mix(in oklab, var(--color-water) calc(${String(depth)} * var(--tone-deepest)), var(--color-paper-raised)) ${String(x)}%`,
  );
  return { backgroundImage: `linear-gradient(90deg, ${stops.join(', ')})` };
}
