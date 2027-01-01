import type { Berth, BoardResponse, CallResponse, ClosureResponse } from '../api/schema';
import { HOUR, MINUTE, overlaps, type Period } from '../shared/time';
import { CHART_WIDTH, placeInLanes, toBox, type Box, type LaneItem, type Placed } from './lanes';
import { neededTide, nextHighWater, passableWindows, rulesAt, tideHeight } from './tide';

const CURVE_STEP = 15 * MINUTE;
const TONE_STEP = HOUR;

/** The tide drawing is 100 units high and leaves the upper quarter for the heights at high water. */
const CURVE_BOTTOM = 94;
const CURVE_HEIGHT = 66;

/** Room in rem for what the chart says about a berth. */
const BERTH_HEIGHT = 6.5;

export interface ChartStay {
  callId: string;
  vesselName: string;
  berth: string;
  arrival: number;
  minutes: number;
  isProposed: boolean;
}

interface StayItem extends LaneItem {
  stay: ChartStay;
}

interface ClosureItem extends LaneItem {
  closure: ClosureResponse;
}

interface BerthRow {
  berth: Berth;
  /** How deep the water is over time, from 0 for the shallowest to 1 for the deepest in view; null while the tide is not known. */
  depths: (number | null)[];
  stays: Placed<StayItem>[];
  height: number;
}

interface TideModel {
  curve: { x: number; y: number }[];
  turns: { x: number; y: number; height: number; isHigh: boolean }[];
  nextHigh: { at: number; height: number } | null;
  passage: { needed: number; windows: Box[] } | null;
}

export interface ChartModel {
  period: Period;
  tide: TideModel;
  closures: { placed: Placed<ClosureItem>[]; bands: { id: string; box: Box }[]; height: number };
  rows: BerthRow[];
}

const times = (period: Period, step: number) =>
  Array.from({ length: Math.floor((period.to - period.from) / step) + 1 }, (_, index) => period.from + index * step);

const isInside = (time: number, period: Period) => time >= period.from && time <= period.to;

export function toPlannedStays(calls: readonly CallResponse[]): ChartStay[] {
  return calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [
          {
            callId: call.id,
            vesselName: call.vesselName,
            berth: call.plannedBerth,
            arrival: Date.parse(call.plannedArrival),
            minutes: call.stayMinutes,
            isProposed: false,
          },
        ]
      : [],
  );
}

function buildTide(board: BoardResponse, period: Period, ship: CallResponse | null): TideModel {
  const heights = board.tides.map((tide) => tide.height);
  const [lowest, highest] = [Math.min(...heights), Math.max(...heights)];
  const toX = (time: number) => ((time - period.from) / (period.to - period.from)) * CHART_WIDTH;
  const toY = (height: number) => CURVE_BOTTOM - ((height - lowest) / Math.max(highest - lowest, 1)) * CURVE_HEIGHT;
  const now = Date.now();
  return {
    curve: times(period, CURVE_STEP).flatMap((time) => {
      const height = tideHeight(board.tides, time);
      return height === null ? [] : [{ x: toX(time), y: toY(height) }];
    }),
    turns: board.tides.flatMap((tide, index) => {
      const time = Date.parse(tide.at);
      const neighbour = board.tides[index - 1] ?? board.tides[index + 1];
      return isInside(time, period)
        ? [{ x: toX(time), y: toY(tide.height), height: tide.height, isHigh: neighbour !== undefined && tide.height > neighbour.height }]
        : [];
    }),
    nextHigh: nextHighWater(board.tides, isInside(now, period) ? now : period.from),
    passage: ship && {
      needed: toY(neededTide(board.rules, ship.draught, period.from)),
      windows: passableWindows(board.tides, board.rules, ship.draught, period).flatMap((window) => toBox(window, period) ?? []),
    },
  };
}

function buildRows(board: BoardResponse, period: Period, stays: readonly ChartStay[]): BerthRow[] {
  const heights = times(period, TONE_STEP).map((time) => tideHeight(board.tides, time));
  const known = heights.filter((height) => height !== null);
  const berthDepths = board.berths.map((berth) => berth.depth);
  const shallowest = Math.min(...berthDepths) + Math.min(...known);
  const range = Math.max(Math.max(...berthDepths) + Math.max(...known) - shallowest, 1);
  return board.berths.map((berth) => {
    const items = stays
      .filter((stay) => stay.berth === berth.code)
      .map((stay) => ({
        stay,
        text: stay.vesselName,
        body: { from: stay.arrival, to: stay.arrival + stay.minutes * MINUTE },
        transit: (rulesAt(board.rules, stay.arrival)?.transitMinutes ?? 0) * MINUTE,
      }));
    const { placed, height } = placeInLanes(items, period, BERTH_HEIGHT);
    return { berth, depths: heights.map((tide) => (tide === null ? null : (berth.depth + tide - shallowest) / range)), stays: placed, height };
  });
}

/** Everything the chart draws, with positions, for the board in the period. The ship is the one to find passable water for. */
export function buildChart(board: BoardResponse, period: Period, proposed: readonly ChartStay[], ship: CallResponse | null): ChartModel {
  const closures = board.closures
    .map((closure) => ({ closure, text: closure.reason, body: { from: Date.parse(closure.from), to: Date.parse(closure.to) }, transit: 0 }))
    .filter((item) => overlaps(item.body, period));
  return {
    period,
    tide: buildTide(board, period, ship),
    closures: {
      ...placeInLanes(closures, period),
      bands: closures.flatMap(({ closure, body }) => {
        const box = toBox(body, period);
        return box ? [{ id: closure.id, box }] : [];
      }),
    },
    rows: buildRows(board, period, [...toPlannedStays(board.calls), ...proposed]),
  };
}
