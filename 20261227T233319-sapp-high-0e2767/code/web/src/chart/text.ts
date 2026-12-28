/** Everything here is in rem. The widths are on the large side, so that text never needs more room than it gets. */
const noteSize = 0.8125;
const wide = 1.05;
const capital = 0.78;
const small = 0.62;
const narrow = 0.36;

export const lineHeight = 1.25;
export const longestLine = 27;

function widthOf(character: string) {
  if (/[ijl.,'|!:;I]/.test(character)) {
    return narrow;
  }
  if (/[a-z0-9\- ]/.test(character)) {
    return 'mw'.includes(character) ? 0.95 : small;
  }
  return /[A-LN-VX-Z]/.test(character) ? capital : wide;
}

/** The room that a name needs in the smallest text size. A name longer than one line gets more lines. */
export function measureName(name: string) {
  const width = Array.from(name).reduce((sum, character) => sum + widthOf(character) * noteSize, 0);
  return width <= longestLine
    ? { width, lines: 1 }
    : { width: longestLine, lines: Math.ceil(width / (longestLine * 0.8)) };
}
