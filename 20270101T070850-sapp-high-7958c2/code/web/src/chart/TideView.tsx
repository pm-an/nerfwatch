import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { ChartModel } from './chartModel';
import { CHART_WIDTH, percent } from './lanes';

const HEIGHT = 100;

export function TideView({ tide }: { tide: ChartModel['tide'] }) {
  const { t } = useTranslation();
  const id = useId();
  const { curve, turns, nextHigh, passage } = tide;
  const [first, last] = [curve[0], curve.at(-1)];
  const line = curve.map((point) => `${point.x.toFixed(3)},${point.y.toFixed(2)}`).join(' L');
  const water = first && last ? `M${first.x},${HEIGHT} L${line} L${last.x},${HEIGHT} Z` : '';
  return (
    <div className="relative h-full">
      <svg
        role="img"
        aria-labelledby={`${id}-title`}
        aria-describedby={`${id}-summary`}
        viewBox={`0 0 ${CHART_WIDTH} ${HEIGHT}`}
        preserveAspectRatio="none"
        className="absolute inset-0 size-full"
      >
        <title id={`${id}-title`}>{t('board.tide')}</title>
        <desc id={`${id}-summary`}>
          {nextHigh ? t('board.tideSummary', { height: nextHigh.height, time: formatMoment(nextHigh.at) }) : t('board.noHighWater')}
        </desc>
        <clipPath id={`${id}-water`}>
          <path d={water} />
        </clipPath>
        <path d={water} className="fill-water" />
        {passage?.windows.map((box) => (
          <rect key={box.left} x={box.left} y={0} width={box.width} height={HEIGHT} clipPath={`url(#${id}-water)`} className="fill-water-deep" />
        ))}
        {line ? <path d={`M${line}`} vectorEffect="non-scaling-stroke" className="fill-none stroke-water-deep stroke-2" /> : null}
        {passage && first && last ? (
          <line
            x1={first.x}
            x2={last.x}
            y1={passage.needed}
            y2={passage.needed}
            vectorEffect="non-scaling-stroke"
            strokeDasharray="6 4"
            className="stroke-ship"
          />
        ) : null}
      </svg>
      {line ? null : <p className="absolute inset-x-3 top-3">{t('board.tideUnknown')}</p>}
      {turns
        .filter((turn) => turn.isHigh && turn.x > 2 && turn.x < CHART_WIDTH - 2)
        .map((turn) => (
          <span key={turn.x} aria-hidden className="absolute top-1 -translate-x-1/2 text-note" style={{ left: percent(turn.x) }}>
            {t('board.metres', { value: turn.height })}
          </span>
        ))}
    </div>
  );
}
