const letterSize = 13;
const gap = 8;

/** A generous width in pixels, because the font of the planner is not known. */
export function textWidth(text: string): number {
  const ems = Array.from(text).reduce((sum, letter) => {
    if (/[ilj.,:;'| ]/.test(letter)) {
      return sum + 0.42;
    }

    if (/[a-ln-vx-z0-9-]/.test(letter)) {
      return sum + 0.68;
    }

    return sum + (/[A-LN-VX-Z]/.test(letter) ? 0.82 : 1.08);
  }, 0);
  return Math.ceil(ems * letterSize);
}

export interface Extent {
  left: number;
  right: number;
}

/** Puts every extent on the first line where it touches no other. Returns the line of each. */
export function packLines(extents: Extent[]): number[] {
  const lines: Extent[][] = [];
  return extents.map((extent) => {
    const free = lines.findIndex((line) => line.every((other) => extent.right + gap <= other.left || other.right + gap <= extent.left));
    if (free >= 0) {
      lines[free]?.push(extent);
      return free;
    }

    lines.push([extent]);
    return lines.length - 1;
  });
}
