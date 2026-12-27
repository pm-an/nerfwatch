import type { CSSProperties } from 'react';
import type { Span } from './lanes';

export const percent = (fraction: number): string => `${(fraction * 100).toFixed(3)}%`;

/** For an element placed over the chart. */
export const over = (span: Span): CSSProperties => ({ left: percent(span.start), width: percent(span.end - span.start) });

/** For a text that shares one grid row with others, so that the row grows with the tallest. */
export const inRow = (span: Span): CSSProperties => ({ marginLeft: percent(span.start), width: percent(span.end - span.start) });
