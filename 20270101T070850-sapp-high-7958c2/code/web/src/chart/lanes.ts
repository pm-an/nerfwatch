import { HOUR, overlaps, type Period } from '../shared/time';

/**
 * The chart is at least this wide. Labels are placed for this width in rem; positions are fractions of it,
 * so on a wider screen everything only moves further apart.
 */
export const CHART_WIDTH = 60;

const FONT_SIZE = 0.8125;
const LINE_HEIGHT = 1.125;
const LABEL_WIDTH = 16;
const LABEL_PADDING = 0.625;
const LABEL_GAP = 0.25;
const LANE_GAP = 0.5;
const BAR_HEIGHT = 2.75;

export interface Box {
  left: number;
  width: number;
}

export interface Label {
  place: 'inside' | 'right' | 'left';
  /** Distance to the left edge of the chart, or to its right edge for a label on the left of its bar. */
  offset: number;
  width: number;
}

export interface Shape {
  /** The stay or closure itself; null when only a transit is in view. */
  body: Box | null;
  entry: Box | null;
  exit: Box | null;
}

export interface Lane {
  top: number;
  height: number;
}

export interface Placed<T> {
  item: T;
  shape: Shape;
  label: Label;
  lane: Lane;
}

export interface LaneItem {
  text: string;
  body: Period;
  /** Length of the transit on each side. */
  transit: number;
}

/** An upper limit for the width of a text in rem, so that labels keep clear of each other in any system font. */
export function textWidth(text: string): number {
  const ems = Array.from(text, (character) => {
    if (character > '\u2e7f') {
      return 1.4;
    }
    if (/[mwMW@%]/.test(character)) {
      return 1;
    }
    return /[\p{Lu}\d]/u.test(character) ? 0.78 : 0.64;
  });
  return ems.reduce((sum, em) => sum + em, 0) * FONT_SIZE;
}

const scale = (period: Period) => CHART_WIDTH / (period.to - period.from);

export function toBox(part: Period, period: Period): Box | null {
  if (!overlaps(part, period)) {
    return null;
  }
  const from = Math.max(part.from, period.from);
  const to = Math.min(part.to, period.to);
  return { left: (from - period.from) * scale(period), width: (to - from) * scale(period) };
}

function placeLabel(text: string, body: Box | null, left: number, right: number): Label {
  const width = Math.min(textWidth(text) + LABEL_PADDING, LABEL_WIDTH);
  if (body && width <= body.width) {
    return { place: 'inside', offset: body.left, width: body.width };
  }
  return right + LABEL_GAP + width <= CHART_WIDTH
    ? { place: 'right', offset: right + LABEL_GAP, width }
    : { place: 'left', offset: CHART_WIDTH - left + LABEL_GAP, width };
}

function heightFor(text: string): number {
  const width = textWidth(text) + LABEL_PADDING;
  // A broken line is rarely full, so a text of several lines gets one to spare.
  const lines = width <= LABEL_WIDTH ? 1 : Math.ceil(width / LABEL_WIDTH) + 1;
  return Math.max(BAR_HEIGHT, lines * LINE_HEIGHT);
}

/** Gives every item in view a lane in which neither its bar nor its label touches another. */
export function placeInLanes<T extends LaneItem>(items: readonly T[], period: Period, minimumHeight = 0): { placed: Placed<T>[]; height: number } {
  const lanes: { end: number; height: number; items: Omit<Placed<T>, 'lane'>[] }[] = [];
  for (const item of items.toSorted((a, b) => a.body.from - b.body.from)) {
    const { body, transit } = item;
    const shape = {
      body: toBox(body, period),
      entry: toBox({ from: body.from - transit, to: body.from }, period),
      exit: toBox({ from: body.to, to: body.to + transit }, period),
    };
    const whole = toBox({ from: body.from - transit, to: body.to + transit }, period);
    if (!whole) {
      continue;
    }
    const right = whole.left + whole.width;
    const label = placeLabel(item.text, shape.body, whole.left, right);
    const start = label.place === 'left' ? CHART_WIDTH - label.offset - label.width : whole.left;
    const end = label.place === 'right' ? label.offset + label.width : right;
    let lane = lanes.find((candidate) => candidate.end + LANE_GAP <= start);
    if (!lane) {
      lane = { end: 0, height: 0, items: [] };
      lanes.push(lane);
    }
    lane.end = end;
    lane.height = Math.max(lane.height, heightFor(item.text));
    lane.items.push({ item, shape, label });
  }

  let top = LANE_GAP;
  const placed = lanes.flatMap((lane) => {
    const position = { top, height: lane.height };
    top += lane.height + LANE_GAP;
    return lane.items.map((entry) => ({ ...entry, lane: position }));
  });
  return { placed, height: Math.max(top, minimumHeight) };
}

/** The moments at which the time axis has a line: every 6 hours on the clock. */
export function axisTimes(period: Period): number[] {
  const step = 6 * HOUR;
  const first = Math.ceil(period.from / step) * step;
  return Array.from({ length: Math.ceil((period.to - first) / step) }, (_, index) => first + index * step);
}

export const percent = (rem: number) => `${((rem / CHART_WIDTH) * 100).toString()}%`;

/** CSS for a box in a lane. */
export const toPosition = (box: Box, lane: Lane) => ({
  left: percent(box.left),
  width: percent(box.width),
  top: `${lane.top.toString()}rem`,
  height: `${lane.height.toString()}rem`,
});
