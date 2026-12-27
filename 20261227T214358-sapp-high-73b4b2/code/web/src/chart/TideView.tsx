import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatShort } from '../shared/time';
import type { ChartModel } from './chartModel';

interface TideViewProps {
  path: string;
  highWater: ChartModel['highWater'];
}

export function TideView({ path, highWater }: TideViewProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  return (
    <div className="border-t border-paper-edge">
      <p id={summaryId} className="sticky left-0 w-fit max-w-[75vw] px-1 pt-1 text-note">
        {highWater === undefined
          ? t('board.noHighWater')
          : t('board.tideSummary', { height: highWater.height.toFixed(1), time: formatShort(highWater.at) })}
      </p>
      {path === '' ? <p className="sticky left-0 w-fit px-1 text-note text-ink-soft">{t('chart.noTide')}</p> : null}
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox="0 0 1000 100"
        preserveAspectRatio="none"
        className="block h-20 w-full"
      >
        <path d={path} vectorEffect="non-scaling-stroke" className="fill-water/70 stroke-water-deep stroke-2" />
      </svg>
    </div>
  );
}
