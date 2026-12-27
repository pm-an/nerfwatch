import type { Call, Rules } from '../api/harbour';
import { MINUTE } from '../shared/time';
import { rulesAt, type Span } from './tide';

/** A stay as the chart draws it: already planned, or only proposed. */
export interface Stay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  minutes: number;
  proposed: boolean;
}

export interface Bar extends Stay {
  /** Percentages of the period, clipped to it; transits included. */
  left: number;
  width: number;
  /** The stay between the transits, as percentages of the bar. */
  stayLeft: number;
  stayWidth: number;
  /** Which end of the bar the name hangs from. */
  nameAt: 'start' | 'end';
  nameLines: number;
}

export interface Lane {
  nameLines: number;
  bars: Bar[];
}

/** The width in pixels below which the chart scrolls instead of shrinking. Names are placed for this width. */
export const PLOT_WIDTH = 960;

// Generous for one character of the note size, so that names placed by this estimate can never meet.
const CHARACTER_WIDTH = 13;
export const LONGEST_LINE = 30;
export const NAME_WIDTH = LONGEST_LINE * CHARACTER_WIDTH;
const GAP = 12;

export const plannedStays = (calls: readonly Call[]): Stay[] =>
  calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{
          callId: call.id,
          vessel: call.vesselName,
          berth: call.plannedBerth,
          arrival: Date.parse(call.plannedArrival),
          minutes: call.stayMinutes,
          proposed: false,
        }]
      : [],
  );

export const percentOf = (period: Span, at: number) =>
  (100 * (Math.min(Math.max(at, period.start), period.end) - period.start)) / (period.end - period.start);

function toBar(stay: Stay, rules: readonly Rules[], period: Span): Bar | undefined {
  const transit = (rulesAt(rules, stay.arrival)?.transitMinutes ?? 0) * MINUTE;
  const departure = stay.arrival + stay.minutes * MINUTE;
  if (stay.arrival - transit >= period.end || departure + transit <= period.start) {
    return undefined;
  }

  const left = percentOf(period, stay.arrival - transit);
  const width = percentOf(period, departure + transit) - left;
  const inside = (at: number) => (100 * (percentOf(period, at) - left)) / width;
  const nameWidth = Math.min(stay.vessel.length, LONGEST_LINE) * CHARACTER_WIDTH;
  return {
    ...stay,
    left,
    width,
    stayLeft: inside(stay.arrival),
    stayWidth: inside(departure) - inside(stay.arrival),
    nameAt: (left / 100) * PLOT_WIDTH + nameWidth <= PLOT_WIDTH ? 'start' : 'end',
    nameLines: Math.max(1, Math.ceil(stay.vessel.length / LONGEST_LINE)),
  };
}

/** The pixels a bar and its name take up together on the narrowest chart. */
function extent(bar: Bar): Span {
  const start = (bar.left / 100) * PLOT_WIDTH;
  const end = start + (bar.width / 100) * PLOT_WIDTH;
  const name = Math.min(bar.vessel.length, LONGEST_LINE) * CHARACTER_WIDTH;
  return bar.nameAt === 'start'
    ? { start, end: Math.max(end, start + name) }
    : { start: Math.min(start, end - name), end };
}

/** Stacks the stays of one berth so that neither bars nor names run into each other. */
export function toLanes(stays: readonly Stay[], rules: readonly Rules[], period: Span): Lane[] {
  const bars = stays
    .flatMap((stay) => toBar(stay, rules, period) ?? [])
    .sort((one, other) => extent(one).start - extent(other).start);
  const lanes: (Lane & { end: number })[] = [];
  for (const bar of bars) {
    const { start, end } = extent(bar);
    const lane = lanes.find((candidate) => candidate.end + GAP <= start);
    if (lane === undefined) {
      lanes.push({ nameLines: bar.nameLines, bars: [bar], end });
    } else {
      lane.bars.push(bar);
      lane.nameLines = Math.max(lane.nameLines, bar.nameLines);
      lane.end = end;
    }
  }

  return lanes;
}
