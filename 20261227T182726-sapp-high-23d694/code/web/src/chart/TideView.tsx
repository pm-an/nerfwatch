import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatClock, formatMoment } from '../time/time';
import { ChartHeadingView } from './ChartHeadingView';
import type { TideModel } from './chartModel';

interface TideViewProps {
  tide: TideModel;
  neededBottom: number | undefined;
}

function drawWater(curve: TideModel['curve']): string {
  const [first, last] = [curve[0], curve.at(-1)];
  if (first === undefined || last === undefined) {
    return '';
  }
  return `M${first.left} 101 ${curve.map(({ left, bottom }) => `L${left.toFixed(2)} ${(100 - bottom).toFixed(2)}`).join(' ')} L${last.left} 101 Z`;
}

export function TideView({ tide, neededBottom }: TideViewProps) {
  const { t } = useTranslation();
  const [summaryId, waterId] = [useId(), useId()];
  const { nextHigh } = tide;
  return (
    <div>
      <ChartHeadingView title={t('board.tide')}>
        <p id={summaryId} className="text-note">
          {nextHigh ? t('board.tideSummary', { height: nextHigh.height, time: formatMoment(nextHigh.at) }) : t('board.tideUnknown')}
        </p>
      </ChartHeadingView>
      <div className="relative h-6 text-note">
        {tide.marks.map((mark) => (
          <span key={mark.at} className="absolute w-28 text-center whitespace-nowrap" style={{ left: `${mark.left}%` }}>
            {t('board.tideMark', { height: mark.height, time: formatClock(mark.at) })}
          </span>
        ))}
      </div>
      <div className="relative h-32 lg:h-44">
        <svg
          role="img"
          aria-label={t('board.tide')}
          aria-describedby={summaryId}
          viewBox="0 0 100 100"
          preserveAspectRatio="none"
          className="block size-full"
        >
          <defs>
            <linearGradient id={waterId} x1="0" y1="0" x2="0" y2="1">
              <stop offset="0" className="chart-water-surface" />
              <stop offset="1" className="chart-water-bottom" />
            </linearGradient>
          </defs>
          <path className="chart-water" fill={`url(#${waterId})`} vectorEffect="non-scaling-stroke" d={drawWater(tide.curve)} />
        </svg>
        {neededBottom === undefined ? null : <div className="chart-needed" style={{ bottom: `${neededBottom}%` }} aria-hidden="true" />}
      </div>
    </div>
  );
}
