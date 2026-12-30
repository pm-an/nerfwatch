import { PERIOD_HOURS } from '../api/queries';
import { HOUR } from '../shared/time';

/** The narrowest the time axis gets, in CSS pixels. Positions are worked out for it and drawn as shares of it. */
export const TRACK_WIDTH = 960;

const PERIOD = PERIOD_HOURS * HOUR;
const GAP = 8;

export interface Ship {
  key: string;
  kind: 'planned' | 'proposed' | 'suggested';
  berth: string;
  vessel: string;
  callId: string;
  arrival: number;
  departure: number;
  transit: number;
}

export interface Span {
  left: number;
  width: number;
}

export interface Placed {
  ship: Ship;
  item: Span;
  labelLeft: number;
  inbound: Span;
  stay: Span;
  outbound: Span;
}

/** Every six hours of the clock. */
export function marksIn(from: number): number[] {
  const step = 6 * HOUR;
  const marks: number[] = [];
  for (let at = Math.ceil(from / step) * step; at < from + PERIOD; at += step) {
    marks.push(at);
  }

  return marks;
}

export function position(at: number, from: number): number {
  return Math.min(Math.max((at - from) / PERIOD, 0), 1) * TRACK_WIDTH;
}

export function spanBetween(start: number, end: number, from: number): Span {
  const left = position(start, from);
  return { left, width: position(end, from) - left };
}

export function inView(ship: Ship, from: number): boolean {
  return ship.arrival - ship.transit < from + PERIOD && ship.departure + ship.transit > from;
}

/** Errs on the wide side, so that a name never reaches into its neighbour. */
export function labelWidth(text: string): number {
  return Array.from(text).reduce((width, letter) => {
    if (/[MW@%mw]/.test(letter) || letter.charCodeAt(0) > 0x2e7f) {
      return width + 14;
    }

    return width + (/[A-Z]/.test(letter) ? 11 : 8.5);
  }, GAP);
}

function place(ship: Ship, from: number): Placed {
  const inbound = spanBetween(ship.arrival - ship.transit, ship.arrival, from);
  const stay = spanBetween(ship.arrival, ship.departure, from);
  const outbound = spanBetween(ship.departure, ship.departure + ship.transit, from);
  const width = Math.min(labelWidth(ship.vessel), TRACK_WIDTH);
  const labelLeft = Math.min(stay.left, TRACK_WIDTH - width);
  const left = Math.min(inbound.left, labelLeft);
  const right = Math.max(outbound.left + outbound.width, labelLeft + width);
  return { ship, item: { left, width: right - left }, labelLeft, inbound, stay, outbound };
}

/** Spreads the ships over as few lanes as keep every name and bar clear of the others. */
export function lanes(ships: Ship[], from: number): Placed[][] {
  const result: { end: number; items: Placed[] }[] = [];
  const placed = ships.filter((ship) => inView(ship, from)).map((ship) => place(ship, from));
  for (const next of placed.sort((a, b) => a.item.left - b.item.left)) {
    const end = next.item.left + next.item.width;
    const free = result.find((lane) => lane.end + GAP <= next.item.left);
    if (free) {
      free.items.push(next);
      free.end = end;
    } else {
      result.push({ end, items: [next] });
    }
  }

  return result.map((lane) => lane.items);
}

export function percent(pixels: number, of = TRACK_WIDTH): string {
  return `${String(of === 0 ? 0 : (pixels / of) * 100)}%`;
}
