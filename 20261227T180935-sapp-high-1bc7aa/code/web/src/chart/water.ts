import type { Chart } from './useChartBehavior';

const samplesPerTone = 12;

function tone(depth: number, deepest: number): string {
  const share = Math.min(1, Math.max(0, depth / deepest)) * 100;
  return `color-mix(in srgb, var(--color-water) ${share.toFixed()}%, var(--color-water-shallow))`;
}

function px(value: number): string {
  return `${value.toFixed(1)}px`;
}

/** Depth shown by tone: the water at a place gets darker as the tide rises. Without a known tide there is no water. */
export function waterTone(chartDepth: number, { samples, deepest }: Chart): string | undefined {
  const [first, last] = [samples[0], samples.at(-1)];
  if (!first || !last) {
    return undefined;
  }
  const stops = samples
    .filter((_, index) => index % samplesPerTone === 0)
    .map(({ height, left }) => `${tone(chartDepth + height, deepest)} ${px(left)}`);
  return `linear-gradient(90deg, transparent ${px(first.left)}, ${stops.join(', ')}, ${tone(chartDepth + last.height, deepest)} ${px(last.left)}, transparent ${px(last.left)})`;
}
