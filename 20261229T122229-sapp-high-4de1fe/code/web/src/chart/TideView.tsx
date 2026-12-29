import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatClock, formatTime } from '../shared/time';
import { HEIGHT, WIDTH, type TideDrawing } from './tide';

// A label near an edge turns inwards, so that none is cut off.
function labelPlace(position: number) {
  if (position < 6) {
    return { left: `${String(position)}%` };
  }
  if (position > 94) {
    return { right: `${String(100 - position)}%` };
  }
  return { left: `${String(position)}%`, transform: 'translateX(-50%)' };
}

export function TideView({ water, highs, next, moving }: TideDrawing) {
  const { t } = useTranslation();
  const titleId = useId();
  const summaryId = useId();
  return (
    <div className="border-b border-water-deep">
      <div className="relative h-10 text-note" aria-hidden="true">
        {highs.map((high) => (
          <span key={high.at} className="absolute bottom-0 grid whitespace-nowrap font-chart leading-tight" style={labelPlace(high.position)}>
            <span className="font-semibold">{t('board.height', { height: high.height })}</span>
            <span className="text-ink-soft">{formatClock(high.at)}</span>
          </span>
        ))}
      </div>
      <svg
        role="img"
        aria-labelledby={titleId}
        aria-describedby={summaryId}
        viewBox={`0 0 ${String(WIDTH)} ${String(HEIGHT)}`}
        preserveAspectRatio="none"
        className="block h-24 w-full overflow-hidden"
      >
        <title id={titleId}>{t('board.tide')}</title>
        <desc id={summaryId}>
          {next ? t('board.tideSummary', { height: next.height, time: formatTime(next.at) }) : t('board.noTide')}
        </desc>
        <path d={water} className="fill-water stroke-water-deep" strokeWidth={2} vectorEffect="non-scaling-stroke" />
        {moving.map((span) => (
          <g key={span.left}>
            <rect x={(span.left * WIDTH) / 100} y={0} width={(span.width * WIDTH) / 100} height={HEIGHT} className="fill-water-deep opacity-20" />
            <rect x={(span.left * WIDTH) / 100} y={HEIGHT - 8} width={(span.width * WIDTH) / 100} height={8} className="fill-water-deep" />
          </g>
        ))}
      </svg>
    </div>
  );
}
