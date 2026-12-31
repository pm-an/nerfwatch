import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { TideModel } from './useChartBehavior';

/** The drawing is 1000 wide and 100 high and stretched to the chart; the curve keeps clear of the labels. */
const BASE = 100;
const DATUM = 78;
const SWELL = 56;

const labelShift = (x: number) => {
  if (x < 4) {
    return 'none';
  }

  return x > 96 ? 'translateX(-100%)' : 'translateX(-50%)';
};

export function TideView({ tide }: { tide: TideModel }) {
  const { t } = useTranslation();
  const titleId = useId();
  const summaryId = useId();
  const y = (height: number) => DATUM - (height / tide.highest) * SWELL;
  const summary = tide.nextHigh
    ? t('board.tideSummary', { height: tide.nextHigh.height, time: formatMoment(tide.nextHigh.at) })
    : '';

  return (
    <div className="relative h-36 border-t border-ink">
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
        {tide.passable.map((window) => (
          <rect key={window.left} x={window.left * 10} y={0} width={window.width * 10} height={BASE} className="fill-water-shallow" />
        ))}
        {tide.curve.map((run) => {
          const line = run.map((point) => `${String(point.x * 10)},${String(y(point.height))}`).join(' L ');
          const [first, last] = [run[0]?.x ?? 0, run.at(-1)?.x ?? 0];
          return (
            <g key={first}>
              <path d={`M ${String(first * 10)},${String(BASE)} L ${line} L ${String(last * 10)},${String(BASE)} Z`} className="fill-water/70" />
              <path d={`M ${line}`} fill="none" vectorEffect="non-scaling-stroke" className="stroke-water-deep stroke-2" />
            </g>
          );
        })}
        {tide.needed === null || tide.needed > tide.highest ? null : (
          <line x1={0} x2={1000} y1={y(tide.needed)} y2={y(tide.needed)} vectorEffect="non-scaling-stroke" strokeDasharray="6 4" className="stroke-ink" />
        )}
      </svg>
      {tide.marks.map((mark) => (
        <span
          key={mark.x}
          aria-hidden="true"
          className={`absolute whitespace-nowrap px-1 font-chart text-note ${mark.high ? 'top-1' : 'bottom-1'}`}
          style={{ left: `${String(mark.x)}%`, transform: labelShift(mark.x) }}
        >
          {t('board.height', { height: mark.height })}
        </span>
      ))}
    </div>
  );
}
