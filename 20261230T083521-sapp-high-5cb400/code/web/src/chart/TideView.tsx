import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { TidePoint } from '../api/client';
import { PERIOD_HOURS } from '../api/queries';
import { formatTime, HOUR, MINUTE } from '../shared/time';
import { percent, position, spanBetween, TRACK_WIDTH } from './layout';
import { heightAt, highWaters, type Window } from './tide';

export interface Water {
  vessel: string;
  windows: Window[];
}

interface TideProps {
  tides: TidePoint[];
  from: number;
  now: number;
  water: Water | null;
}

/** The outline of the water over the period, in a box 100 high. */
function curve(tides: TidePoint[], from: number, scale: number): { line: string; area: string } {
  const points: { x: number; y: number }[] = [];
  for (let at = from; at <= from + PERIOD_HOURS * HOUR; at += 15 * MINUTE) {
    const height = heightAt(tides, at);
    if (height !== null) {
      points.push({ x: position(at, from), y: 100 - (height / scale) * 100 });
    }
  }

  const first = points[0];
  const last = points.at(-1);
  if (!first || !last) {
    return { line: '', area: '' };
  }

  const line = points.map(({ x, y }) => `${x.toFixed(1)},${y.toFixed(1)}`).join(' L');
  return { line: `M${line}`, area: `M${first.x.toFixed(1)},100 L${line} L${last.x.toFixed(1)},100 Z` };
}

export function TideView({ tides, from, now, water }: TideProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  const end = from + PERIOD_HOURS * HOUR;
  const reference = now > from && now < end ? now : from;
  const highs = highWaters(tides);
  const next = highs.find((tide) => Date.parse(tide.at) >= reference);
  const { line, area } = curve(tides, from, Math.max(1, ...tides.map((tide) => tide.height)) * 1.1);
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] gap-1 py-1">
      <div className="relative h-5 font-chart text-note text-water-deep">
        {highs
          .filter((tide) => Date.parse(tide.at) >= from && Date.parse(tide.at) <= end)
          .map((tide) => (
            <span
              key={tide.at}
              className="absolute -translate-x-1/2 whitespace-nowrap"
              style={{ left: percent(Math.min(Math.max(position(Date.parse(tide.at), from), 30), TRACK_WIDTH - 30)) }}
            >
              {t('board.height', { height: tide.height })}
            </span>
          ))}
      </div>
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox={`0 0 ${String(TRACK_WIDTH)} 100`}
        preserveAspectRatio="none"
        className="block h-24 w-full border-b border-water-deep"
      >
        <path d={area} className="fill-water-shallow" />
        <path d={line} fill="none" vectorEffect="non-scaling-stroke" className="stroke-water-deep stroke-2" />
      </svg>
      {water ? <WaterView from={from} water={water} /> : null}
      <p id={summaryId} className="sticky left-0 w-fit text-note text-ink-soft">
        {next ? t('board.tideSummary', { height: next.height, time: formatTime(next.at) }) : null}
        {line === '' ? t('board.noTide') : null}
      </p>
    </div>
  );
}

function WaterView({ from, water }: { from: number; water: Water }) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-1">
      <p className="sticky left-0 w-fit max-w-[75vw] text-note [overflow-wrap:anywhere]">{t('board.water', { vessel: water.vessel })}</p>
      <div aria-hidden className="relative h-2 bg-paper-edge">
        {water.windows.map((window) => {
          const span = spanBetween(window.from, window.to, from);
          return (
            <span
              key={window.from}
              className="absolute inset-y-0 min-w-px bg-water-deep"
              style={{ left: percent(span.left), width: percent(span.width) }}
            />
          );
        })}
      </div>
    </div>
  );
}
