import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatClock, formatTime } from '../shared/time';
import { spanStyle } from './layout';
import type { TideDrawing } from './useChartBehavior';

export function TideView({ tide }: { tide: TideDrawing }) {
  const { t } = useTranslation();
  const titleId = useId();
  const summaryId = useId();
  const summary = tide.nextHighWater
    ? t('board.tideSummary', { height: tide.nextHighWater.height, time: formatTime(tide.nextHighWater.at) })
    : t('board.noHighWater');
  return (
    <div>
      <div aria-hidden="true" className="relative h-6 text-note text-ink-soft">
        {tide.labels.map((label) => (
          <span key={label.at} className="absolute -translate-x-1/2 whitespace-nowrap" style={{ left: `${String(label.left)}%` }}>
            {t('board.highWater', { time: formatClock(label.at), height: label.height })}
          </span>
        ))}
      </div>
      <div className="relative h-20">
        {tide.line === '' ? <p className="px-2 text-note text-ink-soft">{t('board.noTide')}</p> : null}
        <svg
          role="img"
          aria-labelledby={titleId}
          aria-describedby={summaryId}
          viewBox="0 0 1000 100"
          preserveAspectRatio="none"
          className="absolute inset-0 size-full"
        >
          <title id={titleId}>{t('board.tide')}</title>
          <desc id={summaryId}>{summary}</desc>
          <path d={tide.area} className="fill-water" />
          <path d={tide.line} className="fill-none stroke-water-deep stroke-2" vectorEffect="non-scaling-stroke" />
        </svg>
        {tide.windows.map((window) => (
          <span
            key={window.left}
            aria-hidden="true"
            className="absolute bottom-0 h-2 bg-ship-preview"
            style={spanStyle(window)}
          />
        ))}
      </div>
    </div>
  );
}
