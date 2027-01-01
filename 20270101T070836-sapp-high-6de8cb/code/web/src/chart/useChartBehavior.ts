import type { Board, Call, Closure } from '../api/client';
import { HOUR, type Period } from '../shared/time';
import { barsIn, percentOf, spanOf, type Bar, type Span, type Visit } from './layout';
import { highWaters, tideCurve, waterWindows } from './tide';

const TICK = 6 * HOUR;

export interface ChartInput {
  board: Board;
  period: Period;
  previews: readonly Visit[];
  chosen: Call | undefined;
}

export interface TideDrawing {
  /** The curve in a box of 1000 by 100, water below it. */
  area: string;
  line: string;
  windows: Span[];
  labels: { at: number; height: number; left: number }[];
  nextHighWater: { at: number; height: number } | undefined;
}

const savedVisits = (calls: readonly Call[]): Visit[] =>
  calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [
          {
            callId: call.id,
            vessel: call.vesselName,
            berth: call.plannedBerth,
            arrival: Date.parse(call.plannedArrival),
            stayMinutes: call.stayMinutes,
            kind: 'planned' as const,
          },
        ]
      : [],
  );

function drawTide({ board, period, chosen }: ChartInput): TideDrawing {
  const curve = tideCurve(board.tides, period);
  const highest = Math.max(1, ...board.tides.map((tide) => tide.height));
  const lowest = Math.min(0, ...board.tides.map((tide) => tide.height));
  const x = (at: number) => percentOf(at, period) * 10;
  const y = (height: number) => 95 - ((height - lowest) / (highest - lowest)) * 90;
  const line = curve.map(({ at, height }, index) => `${index === 0 ? 'M' : 'L'}${String(x(at))} ${String(y(height))}`).join('');
  const first = curve[0];
  const last = curve.at(-1);
  const highs = highWaters(board.tides);
  const now = Date.now();
  const reference = now >= period.from && now < period.to ? now : period.from;
  return {
    line,
    area: first && last ? `${line}L${String(x(last.at))} 100L${String(x(first.at))} 100Z` : '',
    windows: chosen
      ? waterWindows(board.tides, board.rules, chosen.draught, period).flatMap((window) => spanOf(window, period) ?? [])
      : [],
    // Labels are centred on their time, so those near an edge are left out rather than cut off.
    labels: highs
      .map((high) => ({ ...high, left: percentOf(high.at, period) }))
      .filter((label) => label.left >= 10 && label.left <= 90),
    nextHighWater: highs.find((high) => high.at >= reference),
  };
}

const closuresIn = (closures: readonly Closure[], period: Period) =>
  closures.flatMap((closure) => {
    const span = spanOf({ from: Date.parse(closure.from), to: Date.parse(closure.to) }, period);
    return span ? [{ id: closure.id, reason: closure.reason, span }] : [];
  });

export function useChartBehavior(input: ChartInput) {
  const { board, period, previews, chosen } = input;
  const bars: Bar[] = barsIn([...savedVisits(board.calls), ...previews], board.rules, period);
  const count = (period.to - period.from) / TICK;
  return {
    berths: board.berths.map((berth) => ({ ...berth, bars: bars.filter((bar) => bar.berth === berth.code) })),
    closures: closuresIn(board.closures, period),
    ticks: Array.from({ length: count }, (_, index) => ({ at: period.from + index * TICK, left: (index * 100) / count })),
    tide: drawTide(input),
    chosenId: chosen?.id,
  };
}

export type ChartModel = ReturnType<typeof useChartBehavior>;
