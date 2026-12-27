const nameSize = 0.8125;
const nameWeight = '600';
/** Wider than the average letter, for browsers without a canvas. */
const letterWidth = 0.75;

let context: CanvasRenderingContext2D | null | undefined;

/** The width in pixels of a ship's name in the chart. */
export function measureName(text: string): number {
  const size = nameSize * (Number.parseFloat(getComputedStyle(document.documentElement).fontSize) || 16);
  context ??= document.createElement('canvas').getContext('2d');
  if (!context) {
    return text.length * size * letterWidth;
  }
  context.font = `${nameWeight} ${size.toFixed(2)}px ${getComputedStyle(document.body).fontFamily}`;
  return context.measureText(text).width;
}
