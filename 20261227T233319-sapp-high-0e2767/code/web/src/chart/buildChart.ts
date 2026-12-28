import type { BoardResponse, CallResponse, ClosureResponse } from '../api/schema';
import { formatClock, formatDay, minutes, overlaps, type Span } from '../shared/time';
import { chartWidth, extentOf, layOutBerths, plannedStay, type BerthRow, type Extent, type Stay } from './layout';
import { heightAt, neededHeight, nextHighWater, openWater } from './tide';

const curveEvery = minutes(15);
const toneEvery = minutes(60);
const tickEvery = minutes(6 * 60);
const labelWidth = 3.5;

/** The tide is drawn on a sheet of 100 by 100, with some paper left above high and below low water. */
const headroom = 0.15;

export interface AxisLabel {
  key: number;
  left: number;
  upper: string;
  lower: string;
}

export interface TideDrawing {
  curves: string[];
  needed: string | null;
  labels: AxisLabel[];
  nextHigh: { at: string; height: number } | undefined;
}

export interface Chart {
  ticks: AxisLabel[];
  tide: TideDrawing;
  open: (Extent & Span)[];
  closures: (Extent & ClosureResponse)[];
  rows: (BerthRow & { tones: Tone[] })[];
}

/** How deep the water at a berth is, from 0 for the shallowest on the chart to 1, or null where the tide is unknown. */
export interface Tone {
  at: number;
  depth: number | null;
}

export function buildChart(
  board: BoardResponse,
  period: Span,
  chosen: CallResponse | undefined,
  previews: readonly Stay[],
  now: number,
): Chart {
  const windows = chosen ? openWater(board.tides, board.rules, chosen.draught, period) : [];
  const stays = [...board.calls.flatMap(plannedStay), ...previews];
  const toneOf = toneScale(board);
  return {
    ticks: drawTicks(period),
    tide: drawTide(board, period, chosen, now),
    open: windows.map((window) => ({ ...window, ...extentOf(window, period) })),
    closures: board.closures
      .filter((closure) => overlaps(spanOfClosure(closure), period))
      .map((closure) => ({ ...closure, ...extentOf(spanOfClosure(closure), period) })),
    rows: layOutBerths(board, stays, period).map((row) => ({
      ...row,
      tones: moments(period, toneEvery).map((time) => ({ at: percentAt(time, period), depth: toneOf(row.berth.depth, time) })),
    })),
  };
}

function spanOfClosure(closure: ClosureResponse): Span {
  return { from: Date.parse(closure.from), to: Date.parse(closure.to) };
}

function drawTicks(period: Span): AxisLabel[] {
  const first = Math.ceil(period.from / tickEvery) * tickEvery;
  return withRoom(
    moments({ from: first, to: period.to }, tickEvery).map((time) => ({
      key: time,
      left: percentAt(time, period),
      upper: formatDay(time),
      lower: formatClock(time),
    })),
  );
}

function drawTide(board: BoardResponse, period: Span, chosen: CallResponse | undefined, now: number): TideDrawing {
  const heights = board.tides.map((point) => point.height);
  const range = Math.max(...heights) - Math.min(...heights);
  const top = Math.max(...heights) + range * headroom;
  const scale = range * (1 + 2 * headroom);
  const toY = (height: number) => Math.min(Math.max(((top - height) / scale) * 100, 0), 100);
  const line = (heightOf: (time: number) => number | null) =>
    lines(moments(period, curveEvery).map((time) => ({ time, height: heightOf(time) }))).map((part) =>
      part.map(({ time, height }) => `${percentAt(time, period).toFixed(2)},${toY(height).toFixed(2)}`).join(' '),
    );
  const isDrawn = heights.length > 1 && range > 0;
  return {
    curves: isDrawn ? line((time) => heightAt(board.tides, time)) : [],
    needed: chosen && isDrawn ? (line((time) => neededHeight(board.rules, chosen.draught, time))[0] ?? null) : null,
    labels: drawTideLabels(board, period),
    nextHigh: nextHighWater(board.tides, period, now),
  };
}

function drawTideLabels(board: BoardResponse, period: Span): AxisLabel[] {
  return withRoom(
    board.tides
      .map((point) => ({ time: Date.parse(point.at), height: point.height }))
      .filter(({ time }) => time >= period.from && time < period.to)
      .map(({ time, height }) => ({ key: time, left: percentAt(time, period), upper: formatClock(time), lower: height.toFixed(1) })),
  );
}

/** Splits a line where a height is missing. */
function lines(samples: { time: number; height: number | null }[]) {
  const parts: { time: number; height: number }[][] = [];
  let part: { time: number; height: number }[] | undefined;
  for (const { time, height } of samples) {
    if (height === null) {
      part = undefined;
    } else if (part) {
      part.push({ time, height });
    } else {
      part = [{ time, height }];
      parts.push(part);
    }
  }
  return parts;
}

function toneScale(board: BoardResponse) {
  const depths = board.berths.map((berth) => berth.depth);
  const heights = board.tides.map((point) => point.height);
  const lowest = Math.min(...depths) + Math.min(...heights);
  const range = Math.max(...depths) + Math.max(...heights) - lowest;
  return (depth: number, time: number) => {
    const height = heightAt(board.tides, time);
    return height === null || range <= 0 ? null : (depth + height - lowest) / range;
  };
}

/** Both ends of the span and the moments between them. */
function moments(span: Span, every: number) {
  return Array.from({ length: Math.floor((span.to - span.from) / every) + 1 }, (_, index) => span.from + index * every);
}

function percentAt(time: number, period: Span) {
  return extentOf({ from: time, to: time }, period).left;
}

/** Leaves out the labels that would touch the one before or the end of the axis. */
function withRoom(labels: readonly AxisLabel[]) {
  let free = 0;
  return labels.filter(({ left }) => {
    const start = (left / 100) * chartWidth;
    const hasRoom = start >= free && start + labelWidth <= chartWidth;
    free = hasRoom ? start + labelWidth : free;
    return hasRoom;
  });
}
