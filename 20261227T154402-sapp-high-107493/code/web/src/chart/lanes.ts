/** A stretch of the chart width, both ends from 0 to 1. */
export interface Span {
  start: number;
  end: number;
}

export interface TextPlace {
  span: Span;
  alignRight: boolean;
}

// Text is placed for the narrowest chart; on a wider one it only gets more room.
const NARROWEST_CHART = 720;
const CHARACTER_WIDTH = 8.5;
const WIDEST_TEXT = 0.45;
const GAP = 0.008;

export const clip = (value: number): number => Math.min(1, Math.max(0, value));

/** Room for a text beside its mark: to the right of its start, or else to the left of its end. */
export function placeText(mark: Span, text: string): TextPlace {
  const width = Math.min(WIDEST_TEXT, (text.length * CHARACTER_WIDTH + 8) / NARROWEST_CHART);
  return mark.start + width <= 1
    ? { span: { start: mark.start, end: clip(Math.max(mark.end, mark.start + width)) }, alignRight: false }
    : { span: { start: clip(Math.min(mark.start, mark.end - width)), end: mark.end }, alignRight: true };
}

/** Spreads items over as few lanes as possible without two extents in a lane meeting. */
export function packLanes<T extends { extent: Span }>(items: T[]): T[][] {
  const lanes: { end: number; items: T[] }[] = [];
  for (const item of [...items].sort((a, b) => a.extent.start - b.extent.start)) {
    const lane = lanes.find((candidate) => candidate.end + GAP <= item.extent.start);
    if (lane) {
      lane.items.push(item);
      lane.end = item.extent.end;
    } else {
      lanes.push({ end: item.extent.end, items: [item] });
    }
  }

  return lanes.map((lane) => lane.items);
}
