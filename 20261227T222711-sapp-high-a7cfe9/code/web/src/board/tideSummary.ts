import type { TFunction } from 'i18next';
import type { TidePoint } from '../api/client';
import { PERIOD } from '../api/queries';
import { highWaters } from '../chart/water';
import { formatMoment } from '../shared/time';

/** The next high water from now when now is in view, and from the start of the period otherwise. */
export function tideSummary(t: TFunction, tides: readonly TidePoint[], from: number, now: number): string {
  const after = now >= from && now < from + PERIOD ? now : from;
  const next = highWaters(tides).find((point) => Date.parse(point.at) >= after);
  return next ? t('board.tideSummary', { height: next.height, time: formatMoment(next.at) }) : t('board.tideUnknown');
}
