import type { Berth, Board, Call, DayPlanStay } from '../api/client';
import { HOUR, PERIOD } from '../api/queries';
import { formatMoment } from '../shared/time';
import { intoLanes, percent, placeLabel, spanOf, within, type Placed, type Span } from './layout';
import { channelWindows, highWaters, neededHeight, rulesAt, tideHeight, type Interval } from './water';

export interface Bar extends Placed {
  key: string;
  callId: string;
  vessel: string;
  berth: string;
  arrival: string;
  proposed: boolean;
  /** The way in, the stay and the way out, in percent of the extent; only those in view. */
  parts: { kind: 'transit' | 'stay'; span: Span }[];
}

export interface ClosureMark extends Placed {
  id: string;
  reason: string;
  span: Span;
}

export interface ChartModel {
  rows: { berth: Berth; lanes: Bar[][] }[];
  closures: ClosureMark[];
  windows: Span[];
  water: string;
  tide: { line: string; area: string; needed: number | undefined; highs: { at: string; height: number; left: number }[] };
  ticks: { left: number; time: string; date: string | undefined }[];
}

export interface ProposedStay extends DayPlanStay {
  call: Call;
}

interface Stay {
  call: Call;
  berth: string;
  arrival: string;
  proposed: boolean;
}

interface Sample {
  left: number;
  level: number;
}

function barOf(board: Board, stay: Stay, period: Interval): Bar | undefined {
  const arrival = Date.parse(stay.arrival);
  const departure = arrival + stay.call.stayMinutes * 60_000;
  const transit = (rulesAt(board.rules, arrival)?.transitMinutes ?? 0) * 60_000;
  const visit = { from: arrival - transit, to: departure + transit };
  if (visit.to <= period.from || visit.from >= period.to) {
    return undefined;
  }
  const placed = placeLabel(spanOf(visit, period), stay.call.vesselName);
  const stretches = [
    { kind: 'transit' as const, from: visit.from, to: arrival },
    { kind: 'stay' as const, from: arrival, to: departure },
    { kind: 'transit' as const, from: departure, to: visit.to },
  ];
  return {
    ...placed,
    key: `${stay.proposed ? 'proposed' : 'planned'}-${stay.call.id}`,
    callId: stay.call.id,
    vessel: stay.call.vesselName,
    berth: stay.berth,
    arrival: formatMoment(arrival),
    proposed: stay.proposed,
    parts: stretches
      .filter((stretch) => stretch.to > period.from && stretch.from < period.to)
      .map((stretch) => ({ kind: stretch.kind, span: within(spanOf(stretch, period), placed.extent) })),
  };
}

function staysOf(board: Board, proposed: readonly ProposedStay[]): Stay[] {
  const planned = board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ call, berth: call.plannedBerth, arrival: call.plannedArrival, proposed: false }]
      : [],
  );
  return [...planned, ...proposed.map(({ call, berth, arrival }) => ({ call, berth, arrival, proposed: true }))];
}

function closuresOf(board: Board, period: Interval): ClosureMark[] {
  return board.closures
    .map((closure) => ({ ...closure, stretch: { from: Date.parse(closure.from), to: Date.parse(closure.to) } }))
    .filter(({ stretch }) => stretch.to > period.from && stretch.from < period.to)
    .map(({ id, reason, stretch }) => {
      const span = spanOf(stretch, period);
      return { ...placeLabel(span, reason), id, reason, span };
    });
}

/** The tide across the period, as shares of the highest water the board knows. */
function tideSamples(board: Board, period: Interval, highest: number): Sample[] {
  return Array.from({ length: PERIOD / (HOUR / 2) + 1 }, (_, step) => period.from + (step * HOUR) / 2).flatMap((at) => {
    const height = tideHeight(board.tides, at);
    return height === undefined ? [] : [{ left: percent(at, period), level: Math.max(0, height / highest) }];
  });
}

/** The height of a level in the tide drawing, which is 1000 wide and 100 high. */
function toY(level: number): number {
  return 100 - level * 90;
}

function tideOf(board: Board, period: Interval, ship: Call | undefined, samples: Sample[], highest: number): ChartModel['tide'] {
  const rules = rulesAt(board.rules, period.from);
  const needed = ship && rules ? neededHeight(rules, ship.draught) / highest : undefined;
  const points = samples.map(({ left, level }) => `${(left * 10).toFixed(1)},${toY(level).toFixed(1)}`);
  const first = (samples[0]?.left ?? 0) * 10;
  const last = (samples.at(-1)?.left ?? 0) * 10;
  return {
    line: points.join(' '),
    area: [`${String(first)},100`, ...points, `${String(last)},100`].join(' '),
    needed: needed !== undefined && needed >= 0 && needed <= 1 ? toY(needed) : undefined,
    highs: highWaters(board.tides)
      .filter((point) => Date.parse(point.at) >= period.from && Date.parse(point.at) < period.to)
      .map((point) => ({ at: point.at, height: point.height, left: percent(Date.parse(point.at), period) })),
  };
}

/** A tone behind the berths that is deeper where the water is higher. */
function waterTone(samples: Sample[]): string {
  const stops = samples.map(
    ({ left, level }) => `color-mix(in srgb, var(--color-water) ${(level * level * 45).toFixed(0)}%, transparent) ${left.toFixed(2)}%`,
  );
  return stops.length > 1 ? `linear-gradient(to right, ${stops.join(', ')})` : 'none';
}

function ticksOf(period: Interval): ChartModel['ticks'] {
  const step = 6 * HOUR;
  const first = Math.ceil(period.from / step) * step;
  return Array.from({ length: Math.ceil((period.to - first) / step) }, (_, index) => first + index * step).map((at) => {
    const [day = '', month = '', time = ''] = formatMoment(at).split(' ');
    return { left: percent(at, period), time, date: time === '00:00' ? `${day} ${month}` : undefined };
  });
}

export function buildChart(board: Board, from: number, ship: Call | undefined, proposed: readonly ProposedStay[]): ChartModel {
  const period = { from, to: from + PERIOD };
  const highest = Math.max(...board.tides.map((point) => point.height), 1);
  const samples = tideSamples(board, period, highest);
  const bars = staysOf(board, proposed).flatMap((stay) => barOf(board, stay, period) ?? []);
  return {
    rows: board.berths.map((berth) => ({ berth, lanes: intoLanes(bars.filter((bar) => bar.berth === berth.code)) })),
    closures: closuresOf(board, period),
    windows: ship ? channelWindows(board, ship.draught, period).map((window) => spanOf(window, period)) : [],
    water: waterTone(samples),
    tide: tideOf(board, period, ship, samples, highest),
    ticks: ticksOf(period),
  };
}
