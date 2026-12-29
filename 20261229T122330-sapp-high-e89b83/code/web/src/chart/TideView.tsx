import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Water } from '../tide/tide';
import { formatClock, formatMoment } from '../time/time';
import { percent } from './percent';
import { DRAWING_HEIGHT, DRAWING_WIDTH, type TideDrawing } from './tideDrawing';

interface TideViewProps {
  tide: TideDrawing;
  nextHighWater: Water | undefined;
  passages: { left: number; width: number }[];
}

const metres = new Intl.NumberFormat('en-GB', { minimumFractionDigits: 1, maximumFractionDigits: 2 });

export function TideView({ tide, nextHighWater, passages }: TideViewProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  const summary = nextHighWater ? t('board.tideSummary', { height: metres.format(nextHighWater.height), time: formatMoment(nextHighWater.at) }) : t('board.noTide');
  return (
    <div className="chart-tide relative">
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox={`0 0 ${DRAWING_WIDTH} ${DRAWING_HEIGHT}`}
        preserveAspectRatio="none"
        className="absolute inset-0 size-full"
      >
        <desc id={summaryId}>{summary}</desc>
        <path d={tide.area} className="fill-water-shallow" />
        <path d={tide.line} className="fill-none stroke-water-deep stroke-2" vectorEffect="non-scaling-stroke" />
      </svg>
      {tide.turns.map(({ at, height, left, top, isHigh }) => (
        <span key={at} className={`chart-sounding absolute text-center text-note ${isHigh ? '-mt-6 font-medium' : 'mt-0.5'}`} style={{ left: `clamp(0rem, ${percent(left)} - 4rem, 100% - 8rem)`, top: percent(top) }}>
          {t('board.water', { height: metres.format(height), time: formatClock(at) })}
        </span>
      ))}
      {passages.map(({ left, width }) => (
        <span key={left} aria-hidden="true" className="chart-passage absolute bottom-0 bg-water-deep" style={{ left: percent(left), width: percent(width) }} />
      ))}
    </div>
  );
}
