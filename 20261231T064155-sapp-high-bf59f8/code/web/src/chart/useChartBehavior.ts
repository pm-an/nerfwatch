import { useState } from 'react';
import type { Berth, Board, Call, Closure, TidePoint } from '../api/client';
import { HOUR, MINUTE, PERIOD } from '../shared/time';
import { heightAt, isHighWater, nextHighWater, passableWindows, rulesAt, tideNeeded } from '../tide/tide';
import { extentOf, layoutRow, type Extent, type Row, type StayInput } from './layout';

const TICK = 6 * HOUR;
const CURVE_STEP = 15 * MINUTE;

export interface ProposedStay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: string;
  stayMinutes: number;
}

export interface TideModel {
  /** Runs of the curve as x in percent of the period and height in metres. */
  curve: { x: number; height: number }[][];
  highest: number;
  marks: { x: number; height: number; high: boolean }[];
  nextHigh: { height: number; at: number } | null;
  passable: Extent[];
  needed: number | null;
}

export interface ChartModel {
  ticks: { moment: number; x: number }[];
  closures: (Closure & { extent: Extent })[];
  berths: (Berth & Row & { depthRank: number })[];
  empty: boolean;
  tide: TideModel;
}

function transitAt(board: Board, moment: number) {
  return rulesAt(board.rules, moment)?.transitMinutes ?? 0;
}

function staysOf(board: Board, proposed: readonly ProposedStay[]): StayInput[] {
  const planned = board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ ...call, berth: call.plannedBerth, arrival: call.plannedArrival, callId: call.id, vessel: call.vesselName }]
      : [],
  );

  const stays = [
    ...planned.map((stay) => ({ ...stay, proposed: false })),
    ...proposed.map((stay) => ({ ...stay, proposed: true })),
  ].map(({ callId, vessel, berth, arrival, stayMinutes, proposed: isProposed }) => ({
    key: `${isProposed ? 'proposed' : 'planned'} ${callId} ${berth} ${arrival}`,
    callId,
    vessel,
    berth,
    arrival: Date.parse(arrival),
    stayMinutes,
    transitMinutes: transitAt(board, Date.parse(arrival)),
    proposed: isProposed,
  }));
  // The suggestion may be the very stay the day plan proposes; it is drawn once.
  return [...new Map(stays.map((stay) => [stay.key, stay])).values()];
}

function visitInView(stay: StayInput, from: number) {
  const transit = stay.transitMinutes * MINUTE;
  return stay.arrival - transit < from + PERIOD && stay.arrival + stay.stayMinutes * MINUTE + transit > from;
}

function curveOf(tides: readonly TidePoint[], from: number) {
  const runs: { x: number; height: number }[][] = [[]];
  for (let moment = from; moment <= from + PERIOD; moment += CURVE_STEP) {
    const height = heightAt(tides, moment);
    if (height === null) {
      runs.push([]);
    } else {
      runs.at(-1)?.push({ x: ((moment - from) / PERIOD) * 100, height });
    }
  }

  return runs.filter((run) => run.length > 1);
}

function tideOf(board: Board, from: number, now: number, selected: Call | undefined): TideModel {
  const period = { from, to: from + PERIOD };
  const marks = board.tides.flatMap((point, index) => {
    const moment = Date.parse(point.at);
    return moment >= period.from && moment <= period.to
      ? [{ x: ((moment - from) / PERIOD) * 100, height: point.height, high: isHighWater(board.tides, index) }]
      : [];
  });
  // Seen from now while now is in view, otherwise from the start of the view.
  const next = nextHighWater(board.tides, now >= period.from && now < period.to ? now : period.from);
  const rules = rulesAt(board.rules, from);

  return {
    curve: curveOf(board.tides, from),
    highest: Math.max(1, ...board.tides.map((point) => point.height)),
    marks,
    nextHigh: next ? { height: next.height, at: Date.parse(next.at) } : null,
    passable: selected
      ? passableWindows(board.tides, board.rules, selected.draught, period).map((window) =>
          extentOf(from, window.from, window.to),
        )
      : [],
    needed: selected && rules ? tideNeeded(selected.draught, rules) : null,
  };
}

export function useChartBehavior(
  board: Board,
  from: number,
  proposed: readonly ProposedStay[],
  selected: Call | undefined,
): ChartModel {
  const [now] = useState(() => Date.now());
  const stays = staysOf(board, proposed).filter((stay) => visitInView(stay, from));
  const depths = [...new Set(board.berths.map((berth) => berth.depth))].sort((one, other) => one - other);
  const firstTick = Math.ceil(from / TICK) * TICK;

  return {
    ticks: Array.from({ length: PERIOD / TICK + 1 }, (_, index) => firstTick + index * TICK)
      .filter((moment) => moment < from + PERIOD)
      .map((moment) => ({ moment, x: ((moment - from) / PERIOD) * 100 })),
    closures: board.closures
      .filter((closure) => Date.parse(closure.from) < from + PERIOD && Date.parse(closure.to) > from)
      .map((closure) => ({ ...closure, extent: extentOf(from, Date.parse(closure.from), Date.parse(closure.to)) })),
    berths: board.berths.map((berth) => ({
      ...berth,
      ...layoutRow(
        stays.filter((stay) => stay.berth === berth.code),
        from,
      ),
      depthRank: depths.indexOf(berth.depth),
    })),
    empty: stays.length === 0,
    tide: tideOf(board, from, now, selected),
  };
}
