import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatHour, formatTime } from '../shared/time';
import type { TideModel } from './chartModel';

/** The upper borders of the tones of the water, in metres, as contour lines on a chart. The last tone goes on to the surface. */
const CONTOURS = [
  { below: Infinity, tone: 'fill-water-shallow' },
  { below: 3, tone: 'fill-water' },
  { below: 1.5, tone: 'fill-water-deep' },
];

export function TideView({ tide }: { tide: TideModel }) {
  const { t } = useTranslation();
  const id = useId();
  const summary = tide.next
    ? t('board.tideSummary', { height: tide.next.height.toFixed(1), time: formatTime(tide.next.at) })
    : t('board.noHighWater');
  if (tide.curve.length === 0) {
    return <p className="px-2 py-6">{t('board.tideUnknown')}</p>;
  }
  const depth = tide.top - tide.bottom;
  const line = tide.curve.map(({ x, height }) => `${x},${tide.top - height}`).join(' ');
  const [first, last] = [tide.curve[0]?.x ?? 0, tide.curve.at(-1)?.x ?? 0];
  return (
    <div>
      <p id={`${id}-summary`} className="sticky left-0 w-fit px-2 pt-2 font-medium">
        {summary}
      </p>
      <div className="relative h-40">
        <svg
          role="img"
          aria-label={t('board.tide')}
          aria-describedby={`${id}-summary`}
          viewBox={`0 0 100 ${depth}`}
          preserveAspectRatio="none"
          className="absolute inset-0 size-full"
        >
          <clipPath id={`${id}-water`}>
            <polygon points={`${first},${depth} ${line} ${last},${depth}`} />
          </clipPath>
          <g clipPath={`url(#${id}-water)`}>
            {CONTOURS.map(({ below, tone }) => (
              <rect key={tone} x="0" y={Math.max(0, tide.top - below)} width="100" height={depth} className={tone} />
            ))}
          </g>
          <polyline points={line} fill="none" strokeWidth="2" vectorEffect="non-scaling-stroke" className="stroke-ink" />
        </svg>
        {tide.marks.map((mark) => (
          <TideMarkView key={mark.at} mark={mark} level={(100 * (mark.height - tide.bottom)) / depth} />
        ))}
      </div>
    </div>
  );
}

function TideMarkView({ mark, level }: { mark: TideModel['marks'][number]; level: number }) {
  const { t } = useTranslation();
  const shift = mark.x < 4 ? '0%' : mark.x > 96 ? '-100%' : '-50%';
  return (
    <p
      className="absolute bg-paper-raised px-0.5 text-center text-note leading-tight whitespace-nowrap"
      style={{ left: `${mark.x}%`, bottom: `calc(${level}% + 0.25rem)`, transform: `translateX(${shift})` }}
    >
      <span className="block font-medium">{t('board.height', { height: mark.height.toFixed(1) })}</span>
      <span className="block">{formatHour(mark.at)}</span>
    </p>
  );
}
