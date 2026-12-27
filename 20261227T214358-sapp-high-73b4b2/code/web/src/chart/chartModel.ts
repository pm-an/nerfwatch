import type { Berth, Board, Closure } from '../api/harbour';
import { PERIOD } from '../board/period';
import { HOUR } from '../shared/time';
import { percentOf, toLanes, type Lane, type Stay } from './lanes';
import { curve, nextHighWater, toPoints, type Span } from './tide';

const TICK = 6 * HOUR;
// A time label this close to the right edge would stick out of the chart.
const LAST_LABEL = 93;

export interface Band {
  key: string;
  left: number;
  width: number;
}

export interface Row {
  berth: Berth;
  /** From 0 for the shallowest berth to 1 for the deepest. */
  depthTone: number;
  lanes: Lane[];
}

export interface ChartModel {
  ticks: { at: number; left: number }[];
  /** An SVG area under the tide curve in a box of 1000 by 100. */
  tidePath: string;
  highWater: { at: number; height: number } | undefined;
  closures: (Closure & Band)[];
  windows: Band[];
  rows: Row[];
}

const band = (period: Span, key: string, span: Span): Band => ({
  key,
  left: percentOf(period, span.start),
  width: percentOf(period, span.end) - percentOf(period, span.start),
});

function ticksOf(period: Span) {
  const ticks = [];
  for (let at = Math.ceil(period.start / TICK) * TICK; at < period.end; at += TICK) {
    const left = percentOf(period, at);
    if (left <= LAST_LABEL) {
      ticks.push({ at, left });
    }
  }

  return ticks;
}

function tidePath(board: Board, period: Span): string {
  const points = toPoints(board.tides);
  const samples = curve(points, period.start, period.end);
  const first = samples[0];
  const last = samples.at(-1);
  if (first === undefined || last === undefined) {
    return '';
  }

  const floor = Math.min(0, ...points.map((point) => point.height));
  const ceiling = Math.max(...points.map((point) => point.height)) + 0.3;
  const x = (at: number) => (percentOf(period, at) * 10).toFixed(1);
  const y = (height: number) => (100 - (100 * (height - floor)) / (ceiling - floor)).toFixed(1);
  const line = samples.map((point) => `L${x(point.at)},${y(point.height)}`).join('');
  return `M${x(first.at)},100${line}L${x(last.at)},100Z`;
}

function rowsOf(board: Board, stays: readonly Stay[], period: Span): Row[] {
  const depths = board.berths.map((berth) => berth.depth);
  const shallowest = Math.min(...depths);
  const range = Math.max(...depths) - shallowest || 1;
  return board.berths.map((berth) => ({
    berth,
    depthTone: (berth.depth - shallowest) / range,
    lanes: toLanes(stays.filter((stay) => stay.berth === berth.code), board.rules, period),
  }));
}

export function chartModel(
  board: Board,
  from: number,
  stays: readonly Stay[],
  windows: readonly Span[],
  now: number,
): ChartModel {
  const period = { start: from, end: from + PERIOD };
  // The next high water counts from now while now is in view, and otherwise from the start of the view.
  const reference = now > period.start && now < period.end ? now : period.start;
  return {
    ticks: ticksOf(period),
    tidePath: tidePath(board, period),
    highWater: nextHighWater(board.tides, reference),
    closures: board.closures.map((closure) => ({
      ...closure,
      ...band(period, closure.id, { start: Date.parse(closure.from), end: Date.parse(closure.to) }),
    })),
    windows: windows.map((window) => band(period, String(window.start), window)),
    rows: rowsOf(board, stays, period),
  };
}
