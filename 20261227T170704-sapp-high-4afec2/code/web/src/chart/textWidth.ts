/** Wider than most letters are, for a page that cannot measure text. */
const FALLBACK_LETTER = 0.75;
const NOTE_SIZE = 0.8125;
const LABEL_WEIGHT = '600';

/** The width in pixels of a label in the chart, set in the note size of the design tokens. */
export function textWidth(text: string): number {
  const size = NOTE_SIZE * parseFloat(getComputedStyle(document.documentElement).fontSize || '16');
  const context = document.createElement('canvas').getContext('2d');
  if (!context) {
    return text.length * size * FALLBACK_LETTER;
  }
  context.font = `${LABEL_WEIGHT} ${String(size)}px ${getComputedStyle(document.body).fontFamily}`;
  return context.measureText(text).width;
}
