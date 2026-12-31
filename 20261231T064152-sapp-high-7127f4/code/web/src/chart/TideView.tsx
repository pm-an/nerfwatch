import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { TidePoint } from '../api/schema';
import { formatClock, formatMoment, hoursBetween, VISIBLE_HOURS } from '../shared/time';
import { percent, visibleSpan } from './layout';
import { heightAt, nextHighWater, samplePeriod, turningPoints, type MoveWindow, type TideMark } from './tide';

const LABEL_HOURS = 11;

interface TideViewProps {
  tides: readonly TidePoint[];
  from: Date;
  readAt: Date;
  windows: readonly MoveWindow[];
}

export function TideView({ tides, from, readAt, windows }: TideViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const summaryId = useId();
  const waterId = useId();
  const next = nextHighWater(tides, from, readAt);
  const summary = next ? t('board.tideSummary', { height: next.height, time: formatMoment(next.at) }) : t('board.tideUnknown');
  const top = Math.max(1, ...tides.map((point) => point.height)) * 1.05;
  const bottom = Math.min(0, ...tides.map((point) => point.height));
  const curves = drawCurves(tides, from);
  return (
    <div className="relative border-t border-ink-soft">
      <TideMarksView marks={turningPoints(tides, 'high')} from={from} text="board.high" />
      <svg
        role="img"
        aria-labelledby={titleId}
        aria-describedby={summaryId}
        viewBox={`0 0 ${VISIBLE_HOURS} ${top - bottom}`}
        preserveAspectRatio="none"
        className="block h-28 w-full"
      >
        <title id={titleId}>{t('board.tide')}</title>
        <desc id={summaryId}>{summary}</desc>
        <linearGradient id={waterId} x1="0" x2="0" y1="0" y2="1">
          <stop offset="0" stopColor="var(--color-water-deep)" stopOpacity="0.85" />
          <stop offset="1" stopColor="var(--color-water)" />
        </linearGradient>
        {curves.map((curve) => {
          const line = curve.map(({ hours, height }) => `${hours} ${top - height}`).join(' L ');
          const ends = `${curve.at(-1)?.hours ?? 0} ${top - bottom} L ${curve[0]?.hours ?? 0} ${top - bottom}`;
          return (
            <g key={curve[0]?.hours}>
              <path d={`M ${line} L ${ends} Z`} fill={`url(#${waterId})`} />
              <path d={`M ${line}`} fill="none" stroke="var(--color-ink)" strokeWidth="1.5" vectorEffect="non-scaling-stroke" />
            </g>
          );
        })}
      </svg>
      <MoveWindowsView windows={windows} from={from} />
      <TideMarksView marks={turningPoints(tides, 'low')} from={from} text="board.low" />
      {curves.length === 0 ? <p className="p-2">{t('board.tideUnknown')}</p> : null}
    </div>
  );
}

function MoveWindowsView({ windows, from }: Pick<TideViewProps, 'windows' | 'from'>) {
  return (
    <div aria-hidden className="relative h-2">
      {windows.map((window) => {
        const span = visibleSpan(from, window.from, window.to);
        return span ? (
          <span
            key={span.start}
            className="panel-in absolute inset-y-0 border-x-2 border-ink bg-ship-preview"
            style={{ left: percent(span.start), width: percent(span.end - span.start) }}
          />
        ) : null;
      })}
    </div>
  );
}

function TideMarksView({ marks, from, text }: { marks: readonly TideMark[]; from: Date; text: string }) {
  const { t } = useTranslation();
  const visible = marks
    .map((mark) => ({ ...mark, hours: hoursBetween(from, mark.at) }))
    .filter(({ hours }) => hours >= 0 && hours <= VISIBLE_HOURS)
    .filter(({ hours }, index, all) => index === 0 || hours - (all[index - 1]?.hours ?? 0) >= LABEL_HOURS);
  return (
    <div className="relative h-6">
      {visible.map(({ at, height, hours }) => (
        <span
          key={hours}
          className="absolute w-40 text-center text-note"
          style={{ left: `clamp(0rem, ${percent(hours)} - 5rem, 100% - 10rem)` }}
        >
          {t(text, { height, time: formatClock(at) })}
        </span>
      ))}
    </div>
  );
}

/** The stretches of the period in which the tide is known. */
function drawCurves(tides: readonly TidePoint[], from: Date) {
  const curves: { hours: number; height: number }[][] = [];
  let isKnown = false;
  for (const moment of samplePeriod(from)) {
    const height = heightAt(tides, moment);
    if (height !== undefined) {
      if (!isKnown) {
        curves.push([]);
      }
      curves.at(-1)?.push({ hours: hoursBetween(from, moment), height });
    }
    isKnown = height !== undefined;
  }
  return curves;
}
