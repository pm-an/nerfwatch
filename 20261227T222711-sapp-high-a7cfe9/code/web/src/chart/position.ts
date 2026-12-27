import type { Span } from './layout';

/** Places an element of the flow on a stretch of the time axis. */
export function inFlow(span: Span) {
  return { marginLeft: `${String(span.left)}%`, width: `${String(span.right - span.left)}%` };
}

/** Places an absolutely positioned element on a stretch of the time axis. */
export function overlay(span: Span) {
  return { left: `${String(span.left)}%`, width: `${String(span.right - span.left)}%` };
}
