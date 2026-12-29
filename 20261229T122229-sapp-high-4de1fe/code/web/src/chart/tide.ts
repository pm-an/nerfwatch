import type { Call, Rules } from '../api/client';
import { PERIOD } from '../shared/time';
import { heightBetween, movingWindows, type Interval, type Tide } from '../shared/water';
import { positionOf, type Span } from './layout';

const STEPS_BETWEEN_POINTS = 24;
export const WIDTH = 1000;
export const HEIGHT = 100;

export interface HighWater {
  at: number;
  height: number;
  position: number;
}

export interface TideDrawing {
  /** The outline of the water, closed along the bottom; empty without two points. */
  water: string;
  highs: HighWater[];
  next: Tide | undefined;
  moving: Span[];
}

const isHigh = (tides: readonly Tide[], index: number) => {
  const height = tides[index]?.height ?? 0;
  return height > (tides[index - 1]?.height ?? -Infinity) && height > (tides[index + 1]?.height ?? -Infinity);
};

function outline(tides: readonly Tide[], from: number): string {
  const lowest = Math.min(0, ...tides.map((tide) => tide.height));
  const highest = Math.max(1, ...tides.map((tide) => tide.height)) * 1.1;
  const points = tides.slice(1).flatMap((second, index) => {
    const first = tides[index] ?? second;
    return Array.from({ length: STEPS_BETWEEN_POINTS + 1 }, (_, step) => {
      const at = first.at + ((second.at - first.at) * step) / STEPS_BETWEEN_POINTS;
      const x = (positionOf(at, from) / 100) * WIDTH;
      const y = HEIGHT - ((heightBetween(first, second, at) - lowest) / (highest - lowest)) * HEIGHT;
      return { x, y };
    });
  });
  const [start, end] = [points[0], points.at(-1)];
  if (!start || !end) {
    return '';
  }
  const curve = points.map((point) => `L${point.x.toFixed(1)},${point.y.toFixed(1)}`).join('');
  return `M${start.x.toFixed(1)},${String(HEIGHT)}${curve}L${end.x.toFixed(1)},${String(HEIGHT)}Z`;
}

const toSpan = (window: Interval, from: number): Span => ({
  left: positionOf(window.from, from),
  width: positionOf(window.to, from) - positionOf(window.from, from),
});

export function drawTide(
  tides: readonly Tide[],
  rules: readonly Rules[],
  chosen: Call | undefined,
  from: number,
  now: number,
): TideDrawing {
  const period = { from, to: from + PERIOD };
  const highs = tides.filter((_, index) => isHigh(tides, index));
  // "Next" counts from now while now is on the screen, and otherwise from the start of the period.
  const reference = now > period.from && now < period.to ? now : period.from;
  return {
    water: outline(tides, from),
    highs: highs
      .filter((tide) => tide.at >= period.from && tide.at <= period.to)
      .map((tide) => ({ ...tide, position: positionOf(tide.at, from) })),
    next: highs.find((tide) => tide.at >= reference),
    moving: chosen ? movingWindows(tides, rules, chosen.draught, period).map((window) => toSpan(window, from)) : [],
  };
}
