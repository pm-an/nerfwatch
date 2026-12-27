import type { Berth, ClosureResponse, RulesResponse } from '../api/schema';
import { DAY, HOUR, MINUTE, clockText, dayText, overlaps, type Period } from '../shared/time';
import { isHighWater, rulesAt, sampleWater, type Water } from './water';

export const ROW_HEIGHT = 36;
export const TIDE_HEIGHT = 112;

const GAP = 8;
const LABEL_PADDING = 16;
const MARK_WIDTH = 28;
const TIDE_LABEL_ROOM = 24;
const TICK_LABEL_WIDTH = 56;
const SHALLOW = 4;
const DEEP = 14;

export interface Ship {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  kind: 'planned' | 'proposed';
}

export interface Span {
  left: number;
  width: number;
}

export interface Bar {
  ship: Ship;
  /** Everything that belongs to the ship: both transits, the stay and its name. */
  box: Span;
  transits: Span[];
  stay: Span | null;
  label: Span & { place: 'inside' | 'beside' | 'below' };
  row: number;
  rows: number;
}

export interface Lane {
  berth: Berth;
  bars: Bar[];
  rows: number;
  water: string;
}

export type Measure = (text: string) => number;

/** Turns time into pixels. */
export class Scale {
  constructor(
    readonly period: Period,
    readonly width: number,
  ) {}

  x(at: number): number {
    return ((at - this.period.from) / (this.period.to - this.period.from)) * this.width;
  }

  /** The visible part of a stretch of time, or null when there is none. */
  span(time: Period): Span | null {
    if (!overlaps(time, this.period)) {
      return null;
    }
    const left = Math.max(0, this.x(time.from));
    return { left, width: Math.min(this.width, this.x(time.to)) - left };
  }
}

function right(span: Span): number {
  return span.left + span.width;
}

/** What the spans, in order and apart, leave open. */
export function spansBetween(spans: readonly Span[], width: number): Span[] {
  const starts = [0, ...spans.map(right)];
  const ends = [...spans.map((span) => span.left), width];
  return starts.map((left, index) => ({ left, width: (ends[index] ?? width) - left })).filter((span) => span.width > 0);
}

/** Gives every box the first row in which it touches no other, so nothing is ever drawn on top of something else. */
export function packRows<T extends { box: Span; rows: number }>(items: readonly T[]): (T & { row: number })[] {
  const placed: (T & { row: number })[] = [];
  for (const item of items) {
    const touching = placed.filter(
      (other) => other.box.left < right(item.box) + GAP && item.box.left < right(other.box) + GAP,
    );
    let row = 0;
    while (touching.some((other) => other.row < row + item.rows && row < other.row + other.rows)) {
      row += 1;
    }
    placed.push({ ...item, row });
  }
  return placed;
}

function rowCount(items: readonly { row: number; rows: number }[]): number {
  return Math.max(1, ...items.map((item) => item.row + item.rows));
}

/** The name goes inside the stay when it fits, else beside the bar, else on lines of its own. */
function placeLabel(bar: Span, stay: Span | null, wanted: number, chartWidth: number): Bar['label'] {
  if (stay && stay.width >= wanted) {
    return { left: stay.left, width: stay.width, place: 'inside' };
  }
  if (right(bar) + wanted <= chartWidth) {
    return { left: right(bar), width: wanted, place: 'beside' };
  }
  if (bar.left >= wanted) {
    return { left: bar.left - wanted, width: wanted, place: 'beside' };
  }
  const width = Math.min(wanted, chartWidth);
  return { left: Math.min(bar.left, chartWidth - width), width, place: 'below' };
}

function layOutShip(ship: Ship, rules: readonly RulesResponse[], scale: Scale, measure: Measure): Omit<Bar, 'row'> | null {
  const transit = (rulesAt(rules, ship.arrival)?.transitMinutes ?? 0) * MINUTE;
  const departure = ship.arrival + ship.stayMinutes * MINUTE;
  const whole = scale.span({ from: ship.arrival - transit, to: departure + transit });
  if (!whole) {
    return null;
  }
  const stay = scale.span({ from: ship.arrival, to: departure });
  const wanted = Math.ceil(measure(ship.vessel)) + LABEL_PADDING;
  const label = placeLabel(whole, stay, wanted, scale.width);
  const left = Math.min(whole.left, label.left);
  return {
    ship,
    box: { left, width: Math.max(right(whole), right(label)) - left },
    transits: [
      scale.span({ from: ship.arrival - transit, to: ship.arrival }),
      scale.span({ from: departure, to: departure + transit }),
    ].filter((span) => span !== null),
    stay,
    label,
    rows: label.place === 'below' ? 1 + Math.ceil(wanted / scale.width) : 1,
  };
}

/** The colour of the water at a berth through the period: the deeper, the darker. */
function waterTone(berth: Berth, tide: readonly Water[], scale: Scale): string {
  const stops = sampleWater(tide, scale.period, HOUR).map(({ at, height }) => {
    const depth = Math.min(1, Math.max(0, (berth.depth + height - SHALLOW) / (DEEP - SHALLOW)));
    const share = String(Math.round(depth * 100));
    return `color-mix(in srgb, var(--color-water) ${share}%, var(--color-water-shallow)) ${String(Math.round(scale.x(at)))}px`;
  });
  return stops.length > 1 ? `linear-gradient(to right, ${stops.join(', ')})` : 'none';
}

export function layOutLanes(
  berths: readonly Berth[],
  ships: readonly Ship[],
  rules: readonly RulesResponse[],
  tide: readonly Water[],
  scale: Scale,
  measure: Measure,
): Lane[] {
  return berths.map((berth) => {
    const bars = packRows(
      ships
        .filter((ship) => ship.berth === berth.code)
        .toSorted((one, other) => one.arrival - other.arrival)
        .map((ship) => layOutShip(ship, rules, scale, measure))
        .filter((bar) => bar !== null),
    );
    return { berth, bars, rows: rowCount(bars), water: waterTone(berth, tide, scale) };
  });
}

export interface ClosureMark {
  closure: ClosureResponse;
  number: number;
  band: Span;
  box: Span;
  row: number;
  rows: number;
}

export function layOutClosures(closures: readonly ClosureResponse[], scale: Scale): ClosureMark[] {
  const marks = closures.flatMap((closure) => {
    const band = scale.span({ from: Date.parse(closure.from), to: Date.parse(closure.to) });
    return band ? [{ closure, band }] : [];
  });
  return packRows(
    marks.map(({ closure, band }, index) => {
      const width = Math.max(band.width, MARK_WIDTH);
      return { closure, band, number: index + 1, rows: 1, box: { left: Math.min(band.left, scale.width - width), width } };
    }),
  );
}

export interface Tick {
  at: number;
  x: number;
  text: string;
  isDay: boolean;
  hasRoom: boolean;
}

export function layOutTicks(scale: Scale): Tick[] {
  const step = 6 * HOUR;
  const ticks: Tick[] = [];
  for (let at = Math.ceil(scale.period.from / step) * step; at < scale.period.to; at += step) {
    const isDay = at % DAY === 0;
    const x = scale.x(at);
    ticks.push({ at, x, isDay, text: isDay ? dayText(at) : clockText(at), hasRoom: x + TICK_LABEL_WIDTH <= scale.width });
  }
  return ticks;
}

export interface TideLabel {
  left: number;
  top: number;
  width: number;
  text: string;
}

export interface TideDrawing {
  area: string;
  line: string;
  labels: TideLabel[];
}

export function drawTide(tide: readonly Water[], scale: Scale, write: (point: Water) => string, measure: Measure): TideDrawing {
  const heights = tide.map((point) => point.height);
  const [lowest, highest] = [Math.min(...heights), Math.max(...heights)];
  const usable = TIDE_HEIGHT - 2 * TIDE_LABEL_ROOM;
  const y = (height: number) => TIDE_HEIGHT - TIDE_LABEL_ROOM - ((height - lowest) / (highest - lowest || 1)) * usable;

  const samples = sampleWater(tide, scale.period, HOUR / 4);
  const line = samples.map(({ at, height }) => `${scale.x(at).toFixed(1)},${y(height).toFixed(1)}`).join(' L');
  const [first, last] = [samples[0], samples.at(-1)];
  if (!first || !last) {
    return { area: '', line: '', labels: [] };
  }

  const labels: TideLabel[] = [];
  const inView = tide.filter((point) => point.at >= scale.period.from && point.at < scale.period.to);
  const highFirst = inView.toSorted((one, other) => Number(isHighWater(tide, tide.indexOf(other))) - Number(isHighWater(tide, tide.indexOf(one))));
  for (const point of highFirst) {
    const text = write(point);
    const width = Math.ceil(measure(text)) + GAP;
    const left = Math.min(Math.max(0, scale.x(point.at) - width / 2), scale.width - width);
    if (labels.every((label) => label.left + label.width < left || left + width < label.left)) {
      labels.push({ left, width, text, top: y(point.height) - TIDE_LABEL_ROOM });
    }
  }
  const bottom = String(TIDE_HEIGHT);
  return {
    line: `M${line}`,
    area: `M${scale.x(first.at).toFixed(1)},${bottom} L${line} L${scale.x(last.at).toFixed(1)},${bottom} Z`,
    labels,
  };
}
