import type { Span } from '../shared/time';

/** Something with a name that takes up time: a visit with its transits, or a closure without them. */
export interface TimedItem {
  key: string;
  name: string;
  whole: Span;
  stay: Span;
}

interface Box {
  left: number;
  width: number;
}

export interface PlacedItem<T extends TimedItem> {
  item: T;
  /** The item together with its name. The other boxes count from its left side. */
  outer: Box;
  whole: Box;
  stay: Box;
  label: Box & { isInside: boolean };
}

export interface Lane<T extends TimedItem> {
  height: number;
  items: PlacedItem<T>[];
}

export interface Scale {
  period: Span;
  width: number;
}

const fontSize = 13;
const lineHeight = 18;
const labelPadding = 8;
const widestLabel = 288;
const laneHeight = 32;
const lanePadding = 10;
const laneGap = 8;
const narrowestStay = 4;

// Generous widths per em for the system fonts, so that a name never needs more room than it gets.
const letterWidths: [RegExp, number][] = [
  [/[ijl.,:;'’|! ]/, 0.34],
  [/[mwMW@%]/, 0.98],
  [/[A-Z]/, 0.74],
  [/[\u0020-\u024f]/, 0.62],
];
const widestLetter = 1.2;

export const textWidth = (text: string) =>
  Array.from(text).reduce((sum, letter) => sum + fontSize * (letterWidths.find(([letters]) => letters.test(letter))?.[1] ?? widestLetter), 0);

export const positionOf = (at: number, { period, width }: Scale) =>
  ((Math.min(Math.max(at, period.from), period.to) - period.from) / (period.to - period.from)) * width;

const boxOf = (span: Span, scale: Scale): Box => {
  const left = positionOf(span.from, scale);
  return { left, width: positionOf(span.to, scale) - left };
};

function placeLabel(name: string, whole: Box, stay: Box, width: number): Box & { isInside: boolean; lines: number } {
  const needed = textWidth(name);
  const room = widestLabel - 2 * labelPadding;
  const size = {
    width: Math.min(needed, room) + 2 * labelPadding,
    // Words break unevenly, so a wrapped name needs more lines than its width alone says.
    lines: needed <= room ? 1 : Math.ceil(needed / (room * 0.7)),
  };
  if (stay.width >= size.width) {
    return { ...size, left: stay.left, isInside: true };
  }

  const right = whole.left + whole.width;
  return { ...size, left: right + size.width <= width ? right : Math.max(whole.left - size.width, 0), isInside: false };
}

function place<T extends TimedItem>(item: T, scale: Scale): { placed: PlacedItem<T>; height: number } {
  const whole = boxOf(item.whole, scale);
  const stay = boxOf(item.stay, scale);
  const { lines, ...label } = placeLabel(item.name, whole, stay, scale.width);
  const left = Math.min(whole.left, label.left);
  const right = Math.max(whole.left + whole.width, label.left + label.width);
  const inside = <B extends Box>(box: B): B => ({ ...box, left: box.left - left });
  const isStayInView = item.stay.to > scale.period.from && item.stay.from < scale.period.to;
  return {
    placed: {
      item,
      outer: { left, width: right - left },
      whole: inside(whole),
      stay: inside({ ...stay, width: isStayInView ? Math.max(stay.width, narrowestStay) : 0 }),
      label: inside(label),
    },
    height: Math.max(laneHeight, lines * lineHeight + lanePadding),
  };
}

/** Puts items with their names into as few lanes as needed, so that nothing lies on top of anything else. */
export function placeInLanes<T extends TimedItem>(items: T[], scale: Scale): Lane<T>[] {
  const lanes: Lane<T>[] = [];
  const inOrder = items.map((item) => place(item, scale)).sort((left, right) => left.placed.outer.left - right.placed.outer.left);
  for (const { placed, height } of inOrder) {
    const free = lanes.find((lane) => {
      const last = lane.items.at(-1);
      return !last || last.outer.left + last.outer.width + laneGap <= placed.outer.left;
    });
    if (free) {
      free.items.push(placed);
      free.height = Math.max(free.height, height);
    } else {
      lanes.push({ height, items: [placed] });
    }
  }

  return lanes;
}
