import { useCallback, useId, useMemo, useState } from 'react';
import type { Berth, BoardResponse, CallResponse } from '../api/schema';
import { formatClock, formatDate, formatMoment, hour, minute, overlaps, type Span } from '../shared/time';
import { placeInLanes, positionOf, type Lane, type Scale } from './layout';
import { heightAt, nextHighWater, passableSpans, toMarks, type TideMark } from './tide';
import { closuresInView, plannedStays, visitsInView, type ClosureItem, type Stay, type VisitItem } from './visits';

const narrowestChart = 960;
const tideHeight = 132;
const tideHeadroom = 30;
const tideStep = 10 * minute;
const toneStep = 30 * minute;
const tickStep = 6 * hour;
const tickLabelWidth = 48;
const soundingWidth = 84;

// Water this deep over a berth gets the lightest and the darkest tone.
const shallowest = 5;
const deepest = 13.5;

export interface ChartInput {
  board: BoardResponse;
  period: Span;
  chosen: CallResponse | undefined;
  previews: Stay[];
  onChoose: (callId: string) => void;
}

export interface BerthRow {
  berth: Berth;
  tone: string;
  lanes: Lane<VisitItem>[];
}

interface Band {
  key: string;
  left: number;
  width: number;
}

export type ChartBehavior = ReturnType<typeof useChartBehavior>;

function useChartWidth() {
  const [width, setWidth] = useState(narrowestChart);
  const measure = useCallback((element: HTMLElement | null) => {
    if (!element || !('ResizeObserver' in window)) {
      return undefined;
    }

    const observer = new ResizeObserver(([entry]) => {
      if (entry) {
        setWidth(Math.max(narrowestChart, Math.floor(entry.contentRect.width)));
      }
    });
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, []);
  return { width, measure };
}

const toBands = (spans: Span[], scale: Scale): Band[] =>
  spans.map((span) => {
    const left = positionOf(span.from, scale);
    return { key: span.from.toString(), left, width: positionOf(span.to, scale) - left };
  });

function ticks(scale: Scale) {
  const result = [];
  for (let at = Math.ceil(scale.period.from / tickStep) * tickStep; at < scale.period.to; at += tickStep) {
    const left = positionOf(at, scale);
    const isMidnight = at % (4 * tickStep) === 0;
    result.push({ at, left, isMidnight, label: left + tickLabelWidth > scale.width ? '' : isMidnight ? formatDate(at) : formatClock(at) });
  }

  return result;
}

/** The tone of the water over a berth as it changes with the tide. Without a known tide there is no water to show. */
function waterTone(berth: Berth, marks: TideMark[], { period }: Scale): string {
  const stops = [];
  for (let at = period.from; at <= period.to; at += toneStep) {
    const height = heightAt(marks, at);
    const share = Math.round(((at - period.from) / (period.to - period.from)) * 1000) / 10;
    const depth = height === undefined ? 0 : (berth.depth + height - shallowest) / (deepest - shallowest);
    const mix = Math.round(Math.min(Math.max(depth, 0), 1) * 100);
    const tone = height === undefined ? 'transparent' : `color-mix(in srgb, var(--color-water) ${mix.toString()}%, var(--color-water-shallow))`;
    stops.push(`${tone} ${share.toString()}%`);
  }

  return `linear-gradient(to right, ${stops.join(', ')})`;
}

function drawTide(marks: TideMark[], scale: Scale) {
  const { period } = scale;
  const highest = Math.max(1, ...marks.map((mark) => mark.height));
  const lowest = Math.min(0, ...marks.map((mark) => mark.height));
  const toY = (height: number) => tideHeight - ((height - lowest) / (highest - lowest)) * (tideHeight - tideHeadroom);
  const from = Math.max(period.from, marks[0]?.at ?? period.to);
  const to = Math.min(period.to, marks.at(-1)?.at ?? period.from);
  const points: string[] = [];
  for (let at = from; at <= to; at = at < to ? Math.min(at + tideStep, to) : to + 1) {
    points.push(`${positionOf(at, scale).toFixed(1)},${toY(heightAt(marks, at) ?? lowest).toFixed(1)}`);
  }

  const line = points.length > 1 ? `M${points.join('L')}` : '';
  const floor = tideHeight.toString();
  return {
    height: tideHeight,
    line,
    area: line && `${line}L${positionOf(to, scale).toFixed(1)},${floor}L${positionOf(from, scale).toFixed(1)},${floor}Z`,
    soundings: marks
      .filter((mark) => mark.at >= period.from && mark.at < period.to)
      .map((mark) => ({
        at: mark.at,
        text: `${mark.height.toFixed(1)} m ${formatClock(mark.at)}`,
        x: Math.min(Math.max(positionOf(mark.at, scale), soundingWidth / 2), scale.width - soundingWidth / 2),
        y: toY(mark.height) - 10,
      })),
  };
}

/** The high water after now when the planner looks at today, and after the start of the period otherwise. */
function describeHighWater(marks: TideMark[], period: Span, now: number) {
  const high = nextHighWater(marks, now >= period.from && now < period.to ? now : period.from);
  return high ? { height: high.height.toFixed(1), time: formatMoment(high.at) } : undefined;
}

export function useChartBehavior({ board, period, chosen, previews, onChoose }: ChartInput) {
  const descriptionId = useId();
  const [openedAt] = useState(() => Date.now());
  const { width, measure } = useChartWidth();
  const chart = useMemo(() => {
    const scale = { period, width };
    const marks = toMarks(board.tides);
    const visits = visitsInView([...plannedStays(board.calls), ...previews], board.rules, period);
    const closures = closuresInView(board.closures, period);
    return {
      ticks: ticks(scale),
      tide: drawTide(marks, scale),
      highWater: describeHighWater(marks, period, openedAt),
      closureLanes: placeInLanes<ClosureItem>(closures, scale),
      closureBands: toBands(closures.map((closure) => closure.whole), scale),
      waterBands: chosen ? toBands(passableSpans(marks, board.rules, chosen.draught, period).filter((span) => overlaps(span, period)), scale) : [],
      rows: board.berths.map((berth): BerthRow => ({
        berth,
        tone: waterTone(berth, marks, scale),
        lanes: placeInLanes(visits.filter((visit) => visit.berth === berth.code), scale),
      })),
    };
  }, [board, period, previews, chosen, width, openedAt]);
  return { ...chart, width, measure, descriptionId, chosen, onChoose };
}
