import type { CallResponse, RulesResponse } from '../api/schema';
import { hour } from '../shared/time';
import { positionOf, type Scale } from './layout';
import { heightAt, neededTide, nextHighWater, sampleTide, type Water } from './tide';

export const tideHeight = 152;
const headroom = 14;
// Room under the lowest water for its height and time.
const footroom = 46;
const markMargin = 26;
const markDistance = 60;

export interface TideMark extends Water {
  x: number;
  y: number;
}

export interface TideDrawing {
  /** The outline of the water, or an empty text when no tide is known. */
  surface: string;
  water: string;
  marks: TideMark[];
  /** Where the tide is just high enough for the chosen ship. */
  neededY: number | undefined;
  nextHigh: Water | undefined;
  /** The tone of the water behind the berths, as a CSS gradient. */
  tone: string;
}

interface TideInput {
  tide: readonly Water[];
  scale: Scale;
  now: number;
  chosen: CallResponse | undefined;
  rules: readonly RulesResponse[];
}

function placeMarks(tide: readonly Water[], scale: Scale, toY: (height: number) => number): TideMark[] {
  const marks: TideMark[] = [];
  for (const point of tide) {
    const isInPeriod = point.at >= scale.period.from && point.at < scale.period.to;
    const x = Math.min(Math.max(positionOf(scale, point.at), markMargin), scale.width - markMargin);
    if (isInPeriod && x - (marks.at(-1)?.x ?? -Infinity) >= markDistance) {
      marks.push({ ...point, x, y: toY(point.height) });
    }
  }
  return marks;
}

/** Deeper water has a deeper tone, as on a chart. */
function toneOf(tide: readonly Water[], { period }: Scale, lowest: number, highest: number): string {
  const stops: string[] = [];
  for (let at = period.from; at <= period.to; at += hour) {
    const height = heightAt(tide, at);
    const share = height === null ? 0 : Math.round(((height - lowest) / (highest - lowest || 1)) * 55);
    const place = ((at - period.from) / (period.to - period.from)) * 100;
    stops.push(`color-mix(in srgb, var(--color-water) ${String(share)}%, var(--color-paper-raised)) ${place.toFixed(2)}%`);
  }
  return `linear-gradient(to right, ${stops.join(', ')})`;
}

export function drawTide({ tide, scale, now, chosen, rules }: TideInput): TideDrawing {
  const heights = tide.map((point) => point.height);
  const [lowest, highest] = [Math.min(...heights), Math.max(...heights)];
  const toY = (height: number) =>
    headroom + ((highest - height) / (highest - lowest || 1)) * (tideHeight - headroom - footroom);
  const outline = sampleTide(tide, scale.period).map(({ at, height }) => ({ x: positionOf(scale, at).toFixed(1), y: toY(height).toFixed(1) }));
  const surface = outline.map(({ x, y }, index) => `${index === 0 ? 'M' : 'L'}${x} ${y}`).join(' ');
  const bottom = String(tideHeight);
  const [first, last] = [outline[0], outline.at(-1)];

  const isNowInPeriod = now >= scale.period.from && now < scale.period.to;
  const needed = chosen ? neededTide(chosen, rules, scale.period.from) : undefined;
  return {
    surface,
    water: first && last ? `${surface} L${last.x} ${bottom} L${first.x} ${bottom} Z` : '',
    marks: placeMarks(tide, scale, toY),
    neededY: needed !== undefined && needed >= lowest && needed <= highest ? toY(needed) : undefined,
    nextHigh: nextHighWater(tide, isNowInPeriod ? now : scale.period.from),
    tone: toneOf(tide, scale, lowest, highest),
  };
}
