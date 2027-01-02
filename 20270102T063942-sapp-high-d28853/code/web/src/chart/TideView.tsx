import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { ChartModel } from './model';

export function TideView({ tide }: { tide: ChartModel['tide'] }) {
  const { t } = useTranslation();
  const titleId = useId();
  const summaryId = useId();
  return (
    <figure>
      <svg
        role="img"
        aria-labelledby={titleId}
        aria-describedby={summaryId}
        viewBox="0 0 1000 100"
        preserveAspectRatio="none"
        className="block h-20 w-full bg-paper-raised"
      >
        <title id={titleId}>{t('board.tide')}</title>
        <path d={tide.area} className="fill-water" />
        <path d={tide.line} className="fill-none stroke-water-deep" strokeWidth="2" vectorEffect="non-scaling-stroke" />
        {tide.highs.map((left) => (
          <line key={left} x1={left * 10} x2={left * 10} y1="0" y2="100" className="stroke-water-deep" strokeDasharray="4 4" vectorEffect="non-scaling-stroke" />
        ))}
      </svg>
      <figcaption id={summaryId} className="sticky left-0 w-fit py-1 text-note">
        {tide.nextHigh
          ? t('board.tideSummary', { height: tide.nextHigh.height.toFixed(1), time: formatMoment(tide.nextHigh.at) })
          : t('board.noHighWater')}
      </figcaption>
    </figure>
  );
}
