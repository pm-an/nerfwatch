import { useTranslation } from 'react-i18next';
import type { ChartModel } from './chartModel';
import { overlay } from './position';

interface TideViewProps {
  tide: ChartModel['tide'];
  windows: ChartModel['windows'];
  summaryId: string;
}

/** Keeps a label near either end of the axis inside the chart. */
function shift(left: number): string {
  if (left > 90) {
    return '-translate-x-full';
  }
  return left < 5 ? '' : '-translate-x-1/2';
}

export function TideView({ tide, windows, summaryId }: TideViewProps) {
  const { t } = useTranslation();
  return (
    <div>
      <div className="relative h-5 text-note text-water-deep">
        {tide.highs.map((high) => (
          <span key={high.at} className={`absolute whitespace-nowrap font-chart ${shift(high.left)}`} style={{ left: `${String(high.left)}%` }}>
            {t('board.highWater', { height: high.height })}
          </span>
        ))}
      </div>
      <div className="relative h-24 border-b border-water-deep">
        {windows.map((span) => (
          <span key={span.left} aria-hidden="true" className="absolute inset-y-0 border-x-2 border-water-deep bg-water-shallow" style={overlay(span)} />
        ))}
        <svg
          role="img"
          aria-label={t('board.tide')}
          aria-describedby={summaryId}
          viewBox="0 0 1000 100"
          preserveAspectRatio="none"
          className="relative block h-full w-full"
        >
          <polygon points={tide.area} className="fill-water/70" />
          <polyline points={tide.line} fill="none" vectorEffect="non-scaling-stroke" className="stroke-water-deep stroke-2" />
          {tide.needed === undefined ? null : (
            <line x1="0" x2="1000" y1={tide.needed} y2={tide.needed} vectorEffect="non-scaling-stroke" strokeDasharray="6 4" className="stroke-ink" />
          )}
        </svg>
      </div>
    </div>
  );
}
