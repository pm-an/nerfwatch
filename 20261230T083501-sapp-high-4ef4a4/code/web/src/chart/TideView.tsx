import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { TidePoint } from '../api/client';
import { formatClock, formatTime } from '../shared/time';
import { chart } from './layout';
import type { TideDrawing } from './useChartBehavior';

interface TideViewProps {
  tide: TideDrawing;
  width: number;
  highWater: TidePoint | undefined;
}

type Curve = TideDrawing['curve'];

const toPoints = (curve: Curve) => curve.map(({ x, y }) => `${x},${y}`).join(' ');

/** The water under a stretch of the curve, down to the bottom of the drawing. */
function toBody(curve: Curve): string {
  const start = curve[0];
  const end = curve.at(-1);
  return start && end ? `${start.x},${chart.tideHeight} ${toPoints(curve)} ${end.x},${chart.tideHeight}` : '';
}

export function TideView({ tide, width, highWater }: TideViewProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  const summary = highWater
    ? t('board.tideSummary', { height: highWater.height, time: formatTime(Date.parse(highWater.at)) })
    : t('chart.noHighWater');
  return (
    <div className="chart-tide" style={{ height: `${chart.tideHeight}rem` }}>
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox={`0 0 ${width} ${chart.tideHeight}`}
        className="block h-full w-full"
      >
        <desc id={summaryId}>{summary}</desc>
        <polygon className="chart-tide-body" points={toBody(tide.curve)} />
        {tide.openWater.map(({ from, curve }) => (
          <polygon key={from} className="chart-open-water" points={toBody(curve)} />
        ))}
        <polyline className="chart-tide-line" points={toPoints(tide.curve)} />
      </svg>
      {tide.soundings.map(({ time, height, left, bottom }) => (
        <span key={time} aria-hidden="true" className="chart-sounding" style={{ left: `${left}rem`, bottom: `${bottom}rem` }}>
          {t('chart.sounding', { height: height.toFixed(1), time: formatClock(time) })}
        </span>
      ))}
    </div>
  );
}
