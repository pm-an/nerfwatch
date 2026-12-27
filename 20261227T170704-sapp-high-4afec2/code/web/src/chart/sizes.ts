/** Heights in the chart, in rem so that they grow with the text. */
const LANE = 2.25;
const ROW_PADDING = 0.375;
const LOWEST_ROW = 7;

export function rowHeight(lanes: number): string {
  return `${String(Math.max(LOWEST_ROW, lanes * LANE + 2 * ROW_PADDING))}rem`;
}

export function laneTop(lane: number): string {
  return `${String(ROW_PADDING + lane * LANE)}rem`;
}
