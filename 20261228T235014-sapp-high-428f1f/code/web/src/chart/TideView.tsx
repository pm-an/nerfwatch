import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatTime } from '../time/time';
import { TIDE_HEIGHT, type ChartModel } from './useChartBehavior';

export function TideView({ chart }: { chart: ChartModel }) {
  const { t } = useTranslation();
  const summaryId = useId();
  const line = chart.curve.map(({ x, y }) => `${x},${y}`).join(' ');
  const first = chart.curve[0]?.x ?? 0;
  const last = chart.curve.at(-1)?.x ?? 0;
  const next = chart.nextHigh;
  return (
    <div className="border-b border-ink-soft bg-paper-raised">
      <div className="relative" style={{ height: TIDE_HEIGHT }}>
        <svg role="img" aria-label={t('board.tide')} aria-describedby={summaryId} width="100%" height={TIDE_HEIGHT} className="absolute inset-0">
          <polygon points={`${first},${TIDE_HEIGHT} ${line} ${last},${TIDE_HEIGHT}`} className="fill-water" />
          <polyline points={line} className="fill-none stroke-water-deep stroke-2" />
          {chart.windows.map((window) => (
            <rect key={window.key} x={window.left} y={TIDE_HEIGHT - 5} width={window.width} height={5} className="fill-water-deep" />
          ))}
          {chart.neededY === null ? null : (
            <line x1={first} x2={last} y1={chart.neededY} y2={chart.neededY} strokeDasharray="6 4" className="stroke-ink" />
          )}
        </svg>
        {chart.highs.map((high) => (
          <span key={high.key} className="absolute top-0.5 whitespace-nowrap" style={{ left: high.left }}>
            {high.text}
          </span>
        ))}
        {chart.lows.map((low) => (
          <span key={low.key} className="absolute bottom-1.5 whitespace-nowrap" style={{ left: low.left }}>
            {low.text}
          </span>
        ))}
      </div>
      <p id={summaryId} className="sticky left-0 w-fit px-3 py-1">
        {next ? t('board.tideSummary', { height: next.height.toFixed(1), time: formatTime(next.at) }) : t('board.noHighWater')}
      </p>
    </div>
  );
}
