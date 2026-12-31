import type { ClosureResponse, RulesResponse } from '../api/schema';
import { hoursAfter, hoursBetween, VISIBLE_HOURS } from '../shared/time';
import { rulesAt } from './tide';

/** The narrowest the time axis gets. Names that fit side by side at this width fit at every larger one. */
export const NARROWEST_REM = 60;

const REM_PER_HOUR = NARROWEST_REM / VISIBLE_HOURS;
const LABEL_FONT_REM = 0.8125;
const LABEL_PADDING_REM = 0.5;
const SMALLEST_BOX_HOURS = 1.5 / REM_PER_HOUR;
const GAP_HOURS = 0.5 / REM_PER_HOUR;

export interface Stay {
  callId: string;
  vesselName: string;
  berth: string;
  arrival: Date;
  stayMinutes: number;
  kind: 'planned' | 'preview';
}

/** Hours from the start of the period, cut off at its ends. */
export interface Span {
  start: number;
  end: number;
}

export interface PlacedStay {
  stay: Stay;
  lane: number;
  box: Span;
  hull: Span | undefined;
  inbound: Span | undefined;
  outbound: Span | undefined;
  /** The side of the box from which the name runs. */
  label: { side: 'left' | 'right'; at: number };
  leavesView: boolean;
}

export interface PlacedClosure {
  closure: ClosureResponse;
  span: Span;
}

export function percent(hours: number): string {
  return `${String((hours / VISIBLE_HOURS) * 100)}%`;
}

export function visibleSpan(from: Date, start: Date, end: Date): Span | undefined {
  const span = { start: Math.max(0, hoursBetween(from, start)), end: Math.min(VISIBLE_HOURS, hoursBetween(from, end)) };
  return span.end > span.start ? span : undefined;
}

export function placeClosures(closures: readonly ClosureResponse[], from: Date): PlacedClosure[] {
  return closures.flatMap((closure) => {
    const span = visibleSpan(from, new Date(closure.from), new Date(closure.to));
    return span ? [{ closure, span }] : [];
  });
}

/** Gives every stay at one berth a lane in which neither its bar nor its name meets another. */
export function placeStays(stays: readonly Stay[], rules: readonly RulesResponse[], from: Date): PlacedStay[] {
  const laneEnds: number[] = [];
  return stays
    .flatMap((stay) => outline(stay, rules, from) ?? [])
    .sort((one, other) => one.taken.start - other.taken.start)
    .map(({ taken, ...placed }) => {
      const free = laneEnds.findIndex((end) => end + GAP_HOURS <= taken.start);
      const lane = free === -1 ? laneEnds.length : free;
      laneEnds[lane] = taken.end;
      return { ...placed, lane };
    });
}

function outline(stay: Stay, rules: readonly RulesResponse[], from: Date) {
  const transitHours = (rulesAt(rules, stay.arrival)?.transitMinutes ?? 0) / 60;
  const departure = hoursAfter(stay.arrival, stay.stayMinutes / 60);
  const start = hoursAfter(stay.arrival, -transitHours);
  const end = hoursAfter(departure, transitHours);
  const visit = visibleSpan(from, start, end);
  if (!visit) {
    return undefined;
  }

  const box = {
    start: Math.min(visit.start, VISIBLE_HOURS - SMALLEST_BOX_HOURS),
    end: Math.max(visit.end, SMALLEST_BOX_HOURS),
  };
  const hull = visibleSpan(from, stay.arrival, departure);
  const name = placeName(stay.vesselName, hull ?? box);
  return {
    stay,
    box,
    hull,
    inbound: visibleSpan(from, start, stay.arrival),
    outbound: visibleSpan(from, departure, end),
    label: name.label,
    leavesView: hoursBetween(from, departure) > VISIBLE_HOURS,
    taken: { start: Math.min(box.start, name.span.start), end: Math.max(box.end, name.span.end) },
  };
}

function placeName(name: string, bar: Span): { label: PlacedStay['label']; span: Span } {
  const width = widthInRem(name) / REM_PER_HOUR;
  return bar.start + width <= VISIBLE_HOURS
    ? { label: { side: 'left', at: bar.start }, span: { start: bar.start, end: bar.start + width } }
    : { label: { side: 'right', at: bar.end }, span: { start: bar.end - width, end: bar.end } };
}

/** At least the width of the name in any common sans-serif font. Too much only costs a lane, too little lets names meet. */
function widthInRem(name: string): number {
  const ems = Array.from(name).reduce((sum, letter) => sum + widthInEm(letter), 0);
  return ems * LABEL_FONT_REM + LABEL_PADDING_REM;
}

function widthInEm(letter: string): number {
  if (/[ijltfr.,:;'| -]/.test(letter)) {
    return 0.45;
  }
  if (/[a-z0-9]/.test(letter) && !/[mw]/.test(letter)) {
    return 0.66;
  }
  return /[\u0020-\u024f]/.test(letter) && !/[MW@%]/.test(letter) ? 0.9 : 1.4;
}
