import type { TFunction } from 'i18next';
import type { BoardResponse, CallResponse } from '../api/schema';
import { formatClock, formatDay, formatTime, HOUR, MINUTE, PERIOD } from '../time';
import { inLanes, type Extent, type Placed } from './lanes';
import { heightAt, movableWindows, nextHighWater, rulesAt, SAMPLE, toPoints, turnOf, type Point } from './tide';

export interface Ghost {
  callId: string;
  berth: string;
  arrival: string;
  kind: 'proposed' | 'suggested';
}

export interface Bar extends Extent {
  key: string;
  callId: string;
  kind: 'planned' | Ghost['kind'];
  name: string;
  selected: boolean;
  /** Parts of the bar, in percent of its length, that are transits. */
  inbound: number;
  outbound: number;
}

export interface Note extends Extent {
  key: string;
}

export interface BerthRow {
  code: string;
  facts: string;
  shallow: boolean;
  bars: Placed<Bar>[];
}

export interface TideModel {
  /** Outlines in a box 1000 wide and 100 high. */
  curve: string;
  windows: { x: number; width: number }[];
  summary: string;
  marks: Placed<Note>[];
}

export interface ChartModel {
  ticks: Placed<Note>[];
  closures: Placed<Note>[];
  berths: BerthRow[];
  tide: TideModel;
}

/** Berths less deep than this get the darker tone that a chart gives shallow water. */
const SHALLOW_DEPTH = 6;
const TICK = 6 * HOUR;
const BOX = 1000;

const metres = new Intl.NumberFormat('en-US', { minimumFractionDigits: 1, maximumFractionDigits: 3 });

const part = (time: number, from: number) => (time - from) / PERIOD;

const clip = (value: number) => Math.min(Math.max(value, 0), 1);

interface Stay {
  call: CallResponse;
  berth: string;
  arrival: number;
  kind: Bar['kind'];
}

function barOf(board: BoardResponse, from: number, stay: Stay, selectedId: string | undefined, t: TFunction): Bar[] {
  const transit = (rulesAt(board.rules, stay.arrival)?.transitMinutes ?? 0) * MINUTE;
  const enters = stay.arrival - transit;
  const leaves = stay.arrival + stay.call.stayMinutes * MINUTE + transit;
  if (leaves <= from || enters >= from + PERIOD) {
    return [];
  }
  const start = clip(part(enters, from));
  const end = clip(part(leaves, from));
  const shareOfBar = (low: number, high: number) =>
    (Math.max(0, clip(part(high, from)) - clip(part(low, from))) / (end - start)) * 100;
  return [
    {
      key: `${stay.kind}-${stay.call.id}`,
      callId: stay.call.id,
      kind: stay.kind,
      label: stay.call.vesselName,
      name: t('board.stay', { vessel: stay.call.vesselName, berth: stay.berth, arrival: formatTime(stay.arrival) }),
      selected: stay.call.id === selectedId,
      start,
      end,
      inbound: shareOfBar(enters, stay.arrival),
      outbound: shareOfBar(leaves - transit, leaves),
    },
  ];
}

function staysOf(board: BoardResponse, ghosts: readonly Ghost[]): Stay[] {
  const planned = board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ call, berth: call.plannedBerth, arrival: Date.parse(call.plannedArrival), kind: 'planned' as const }]
      : [],
  );
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  const previews = ghosts.flatMap((ghost) => {
    const call = calls.get(ghost.callId);
    return call ? [{ call, berth: ghost.berth, arrival: Date.parse(ghost.arrival), kind: ghost.kind }] : [];
  });
  return [...planned, ...previews];
}

function ticksOf(from: number): Note[] {
  const notes: Note[] = [];
  for (let time = Math.ceil(from / TICK) * TICK; time < from + PERIOD; time += TICK) {
    const clock = formatClock(time);
    const start = part(time, from);
    notes.push({ key: String(time), start, end: start, label: clock === '00:00' ? formatDay(time) : clock });
  }
  return notes;
}

function closuresOf(board: BoardResponse, from: number): Note[] {
  return board.closures
    .map((closure) => ({ closure, start: part(Date.parse(closure.from), from), end: part(Date.parse(closure.to), from) }))
    .filter(({ start, end }) => end > 0 && start < 1)
    .map(({ closure, start, end }) => ({ key: closure.id, start: clip(start), end: clip(end), label: closure.reason }));
}

function marksOf(points: readonly Point[], from: number, t: TFunction): Note[] {
  return points.flatMap((point, index) => {
    const turn = turnOf(points, index);
    const start = part(point.at, from);
    if (!turn || start < 0 || start >= 1) {
      return [];
    }
    const label = t(`board.${turn}`, { height: metres.format(point.height), time: formatClock(point.at) });
    return [{ key: String(point.at), start, end: start, label }];
  });
}

function curveOf(points: readonly Point[], from: number): string {
  const heights = points.map((point) => point.height);
  const floor = Math.min(0, ...heights);
  const ceiling = Math.max(1, ...heights) * 1.1;
  const corners: string[] = [];
  let [first, last] = [0, 0];
  for (let time = from; time <= from + PERIOD; time += SAMPLE) {
    const height = heightAt(points, time);
    if (height === undefined) {
      continue;
    }
    last = part(time, from) * BOX;
    first = corners.length === 0 ? last : first;
    corners.push(`L${last.toFixed(1)} ${(100 - ((height - floor) / (ceiling - floor)) * 100).toFixed(1)}`);
  }
  return corners.length === 0 ? '' : `M${first.toFixed(1)} 100 ${corners.join(' ')} L${last.toFixed(1)} 100 Z`;
}

function tideOf(board: BoardResponse, from: number, selected: CallResponse | undefined, t: TFunction): TideModel {
  const points = toPoints(board.tides);
  const now = Date.now();
  const next = nextHighWater(points, now > from && now < from + PERIOD ? now : from);
  const windows = selected ? movableWindows(points, board.rules, selected.draught, { from, to: from + PERIOD }) : [];
  return {
    curve: curveOf(points, from),
    windows: windows.map((window) => ({ x: part(window.from, from) * BOX, width: ((window.to - window.from) / PERIOD) * BOX })),
    summary: next
      ? t('board.tideSummary', { height: metres.format(next.height), time: formatTime(next.at) })
      : t('board.tideUnknown'),
    marks: inLanes(marksOf(points, from, t)),
  };
}

export function chartOf(
  board: BoardResponse,
  from: number,
  ghosts: readonly Ghost[],
  selected: CallResponse | undefined,
  t: TFunction,
): ChartModel {
  const stays = staysOf(board, ghosts);
  return {
    ticks: inLanes(ticksOf(from)),
    closures: inLanes(closuresOf(board, from)),
    berths: board.berths.map((berth) => ({
      code: berth.code,
      facts: t(berth.hasShorePower ? 'board.berthWithPower' : 'board.berthFacts', {
        length: berth.length,
        depth: metres.format(berth.depth),
      }),
      shallow: berth.depth < SHALLOW_DEPTH,
      bars: inLanes(
        stays.filter((stay) => stay.berth === berth.code).flatMap((stay) => barOf(board, from, stay, selected?.id, t)),
      ),
    })),
    tide: tideOf(board, from, selected, t),
  };
}
