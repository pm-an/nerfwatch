import type { Board, Call, DayPlanStay, Slot } from '../api/client';
import { highWaters, movingWindows, rulesAt, toTides, type Span, type Tide } from '../tide';
import { MINUTE, PERIOD } from '../time';
import { layoutStays, type Stay } from './layout';

export interface ChartInput {
  board: Board;
  from: number;
  now: number;
  selected: Call | undefined;
  suggestion: Slot | null | undefined;
  proposed: readonly DayPlanStay[];
}

function toStay(board: Board, call: Call, berth: string, arrival: string, kind: Stay['kind'], key: string): Stay {
  const start = Date.parse(arrival);
  const transit = (rulesAt(board.rules, start)?.transitMinutes ?? 0) * MINUTE;
  return {
    key,
    callId: call.id,
    vessel: call.vesselName,
    berth,
    arrival: start,
    departure: start + call.stayMinutes * MINUTE,
    transit,
    kind,
  };
}

function staysOf({ board, selected, suggestion, proposed }: ChartInput): Stay[] {
  const planned = board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [toStay(board, call, call.plannedBerth, call.plannedArrival, 'planned', call.id)]
      : [],
  );
  const proposals = proposed.flatMap((stay) => {
    const call = board.calls.find((item) => item.id === stay.callId);
    return call ? [toStay(board, call, stay.berth, stay.arrival, 'preview', `proposed-${call.id}`)] : [];
  });
  const suggested =
    selected && suggestion
      ? [toStay(board, selected, suggestion.berth, suggestion.arrival, 'preview', `suggested-${selected.id}`)]
      : [];
  return [...planned, ...proposals, ...suggested];
}

/** A stretch of the period as percentages of the plot, or nothing when it lies outside. */
function band(span: Span, from: number) {
  const x = (time: number) => Math.min(Math.max(((time - from) / PERIOD) * 100, 0), 100);
  const left = x(span.from);
  const width = x(span.to) - left;
  return width > 0 ? [{ left, width }] : [];
}

function nextHighWater(tides: readonly Tide[], from: number, now: number): Tide | undefined {
  const reference = now >= from && now < from + PERIOD ? now : from;
  return highWaters(tides).find((tide) => tide.at >= reference);
}

export function chartModel(input: ChartInput) {
  const { board, from, now, selected } = input;
  const period = { from, to: from + PERIOD };
  const tides = toTides(board.tides);
  const stays = staysOf(input);
  return {
    from,
    tides,
    nextHigh: nextHighWater(tides, from, now),
    highs: highWaters(tides).filter((tide) => tide.at >= period.from && tide.at <= period.to),
    now: now >= period.from && now <= period.to ? ((now - from) / PERIOD) * 100 : undefined,
    closures: board.closures.flatMap((closure) =>
      band({ from: Date.parse(closure.from), to: Date.parse(closure.to) }, from).map((place) => ({
        ...place,
        id: closure.id,
        reason: closure.reason,
      })),
    ),
    windows: selected
      ? movingWindows(selected, board.rules, tides, period).flatMap((span) => band(span, from))
      : [],
    berths: board.berths.map((berth) => ({ ...berth, ...layoutStays(stays.filter((stay) => stay.berth === berth.code), from) })),
  };
}

export type ChartModel = ReturnType<typeof chartModel>;
