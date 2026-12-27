// The widest letters are about as wide as the font is high.
const widestLetter = 1;

let context: OffscreenCanvasRenderingContext2D | null | undefined;

/** The width of a text in pixels in the note size of the theme, so that labels can be placed without touching. */
export function textWidth(text: string): number {
  const root = getComputedStyle(document.documentElement);
  const fontSize = parseFloat(root.getPropertyValue('--text-note')) * parseFloat(root.fontSize) || 13;
  if (context === undefined) {
    context = typeof OffscreenCanvas === 'undefined' ? null : new OffscreenCanvas(1, 1).getContext('2d');
  }
  if (!context) {
    return text.length * fontSize * widestLetter;
  }
  context.font = `600 ${String(fontSize)}px ${root.getPropertyValue('--font-body')}`;
  return Math.ceil(context.measureText(text).width);
}
