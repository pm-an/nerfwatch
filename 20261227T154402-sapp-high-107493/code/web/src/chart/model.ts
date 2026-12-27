import type { TFunction } from 'i18next';
import type { Berth, Board, Call, Slot } from '../api/client';
import type { ProposedStay } from '../dayplan/proposal';
import { formatClock, formatDay, formatMoment, HOUR, MINUTE, PERIOD } from '../time';
import { clip, packLanes, placeText, type Span, type TextPlace } from './lanes';
import { channelTideNeeded, highWaters, passableWindows, rulesAt, tideHeight, tideMoments, type TideMoment } from './water';

export interface Labelled extends TextPlace {
  key: string;
  text: string;
  mark: Span;
  extent: Span;
}

export interface Bar extends Labelled {
  kind: 'planned' | 'proposed' | 'suggested';
  berth: string;
  transits: Span[];
  callId: string;
  name: string;
  selected: boolean;
}

export interface ChartInput {
  board: Board;
  from: number;
  selected: Call | undefined;
  suggestion: Slot | null;
  proposed: ProposedStay[];
}

interface Visit {
  kind: Bar['kind'];
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
}

const MINIMUM_BAR = 0.008;
const TIDE_SAMPLE = 15 * MINUTE;
const AXIS_STEP = 6 * HOUR;
export const TIDE_BOX = { width: 1000, height: 100 };

const position = (from: number, moment: number): number => (moment - from) / PERIOD;

const spanOf = (from: number, start: number, end: number): Span => ({
  start: clip(position(from, start)),
  end: clip(position(from, end)),
});

function labelled(key: string, text: string, mark: Span, around: Span = mark): Labelled {
  const place = placeText(mark, text);
  const extent = { start: Math.min(place.span.start, around.start), end: Math.max(place.span.end, around.end) };
  return { key, text, mark, extent, ...place };
}

function plannedVisits(calls: Call[]): Visit[] {
  return calls.flatMap((call): Visit[] => {
    if (call.status !== 'Planned' || call.plannedBerth === null || call.plannedArrival === null) {
      return [];
    }

    const arrival = Date.parse(call.plannedArrival);
    return [{ kind: 'planned', callId: call.id, vessel: call.vesselName, berth: call.plannedBerth, arrival, stayMinutes: call.stayMinutes }];
  });
}

/** The suggested slot of the chosen call, unless a proposal is shown or the call already sits there. */
function previewOf({ selected, suggestion, proposed }: ChartInput, planned: Visit[]): Visit[] {
  if (!selected || !suggestion || proposed.length > 0) {
    return [];
  }

  const arrival = Date.parse(suggestion.arrival);
  const current = planned.some((plan) => plan.callId === selected.id && plan.berth === suggestion.berth && plan.arrival === arrival);
  return current
    ? []
    : [{ kind: 'suggested', callId: selected.id, vessel: selected.vesselName, berth: suggestion.berth, arrival, stayMinutes: selected.stayMinutes }];
}

function barOf(input: ChartInput, visit: Visit, t: TFunction): Bar | null {
  const transit = (rulesAt(input.board.rules, visit.arrival)?.transitMinutes ?? 0) * MINUTE;
  const departure = visit.arrival + visit.stayMinutes * MINUTE;
  if (departure + transit <= input.from || visit.arrival - transit >= input.from + PERIOD) {
    return null;
  }

  const stay = spanOf(input.from, visit.arrival, departure);
  // A stay of which only a transit is in view still needs a mark to hold on to.
  const start = Math.min(stay.start, 1 - MINIMUM_BAR);
  const mark = { start, end: Math.max(stay.end, start + MINIMUM_BAR) };
  const transits = [spanOf(input.from, visit.arrival - transit, visit.arrival), spanOf(input.from, departure, departure + transit)]
    .filter((span) => span.end > span.start);
  const around = {
    start: Math.min(mark.start, ...transits.map((span) => span.start)),
    end: Math.max(mark.end, ...transits.map((span) => span.end)),
  };
  return {
    ...labelled(`${visit.kind}-${visit.callId}`, visit.vessel, mark, around),
    kind: visit.kind,
    berth: visit.berth,
    transits,
    callId: visit.callId,
    name: t('board.stay', { vessel: visit.vessel, berth: visit.berth, arrival: formatMoment(visit.arrival) }),
    selected: input.selected?.id === visit.callId,
  };
}

function rowsOf(input: ChartInput, t: TFunction): { berth: Berth; lanes: Bar[][] }[] {
  const planned = plannedVisits(input.board.calls);
  const proposals = input.proposed.map((stay): Visit => ({ ...stay, kind: 'proposed', arrival: Date.parse(stay.arrival) }));
  const bars = [...planned, ...proposals, ...previewOf(input, planned)]
    .map((visit) => barOf(input, visit, t))
    .filter((bar) => bar !== null);
  return input.board.berths.map((berth) => ({ berth, lanes: packLanes(bars.filter((bar) => bar.berth === berth.code)) }));
}

function closureLanes({ board, from }: ChartInput): Labelled[][] {
  return packLanes(board.closures
    .map((closure) => ({ closure, start: Date.parse(closure.from), end: Date.parse(closure.to) }))
    .filter(({ start, end }) => end > from && start < from + PERIOD)
    .map(({ closure, start, end }) => labelled(closure.id, closure.reason, spanOf(from, start, end))));
}

function highWaterLanes(points: TideMoment[], from: number, t: TFunction): Labelled[][] {
  return packLanes(highWaters(points)
    .filter((point) => point.at >= from && point.at <= from + PERIOD)
    .map((point) => {
      const text = t('board.highWater', { time: formatClock(point.at), height: point.height.toFixed(1) });
      return labelled(String(point.at), text, spanOf(from, point.at, point.at));
    }));
}

function tideDrawing({ board, from, selected }: ChartInput, points: TideMoment[]) {
  const top = 1.1 * Math.max(1, ...points.map((point) => point.height));
  const x = (moment: number) => (position(from, moment) * TIDE_BOX.width).toFixed(1);
  const y = (height: number) => (TIDE_BOX.height - clip(height / top) * TIDE_BOX.height).toFixed(1);

  const samples: { x: string; y: string }[] = [];
  for (let at = from; at <= from + PERIOD; at += TIDE_SAMPLE) {
    const height = tideHeight(points, at);
    if (height !== null) {
      samples.push({ x: x(at), y: y(height) });
    }
  }

  const floor = String(TIDE_BOX.height);
  const line = samples.map((sample) => `${sample.x},${sample.y}`).join(' L');
  const water = samples.length > 0 ? `M${samples[0]?.x ?? ''},${floor} L${line} L${samples.at(-1)?.x ?? ''},${floor} Z` : '';
  const rules = rulesAt(board.rules, from);
  return {
    water,
    neededLine: selected && rules ? y(channelTideNeeded(rules, selected.draught)) : null,
    windows: selected
      ? passableWindows(board, selected.draught, { from, to: from + PERIOD }).map((window) => spanOf(from, window.from, window.to))
      : [],
  };
}

/** The next high water from now when now is in view, and otherwise the first one of the period. */
function nextHighWater(points: TideMoment[], from: number, now: number, t: TFunction): string {
  const reference = now >= from && now < from + PERIOD ? now : from;
  const next = highWaters(points).find((point) => point.at >= reference);
  return next ? t('board.tideSummary', { height: next.height.toFixed(1), time: formatMoment(next.at) }) : t('board.noHighWater');
}

function axisOf(from: number) {
  return Array.from({ length: PERIOD / AXIS_STEP }, (_, index) => {
    const moment = from + index * AXIS_STEP;
    const clock = formatClock(moment);
    return { at: position(from, moment), clock, day: index === 0 || clock === '00:00' ? formatDay(moment) : '' };
  });
}

export function buildChart(input: ChartInput, now: number, t: TFunction) {
  const points = tideMoments(input.board.tides);
  return {
    axis: axisOf(input.from),
    rows: rowsOf(input, t),
    closures: closureLanes(input),
    highWaters: highWaterLanes(points, input.from, t),
    tide: { ...tideDrawing(input, points), summary: nextHighWater(points, input.from, now, t) },
  };
}

export type ChartModel = ReturnType<typeof buildChart>;
