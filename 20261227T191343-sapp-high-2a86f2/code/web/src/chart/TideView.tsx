import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatClock, formatTime } from '../shared/time';
import { tideHeight, type TideDrawing } from './tideDrawing';

interface TideViewProps {
  drawing: TideDrawing;
  width: number;
  passable: readonly { left: number; width: number }[];
}

export function TideView({ drawing, width, passable }: TideViewProps) {
  const { t } = useTranslation();
  const id = useId();
  const { surface, water, marks, neededY, nextHigh } = drawing;
  const summary = nextHigh ? t('board.tideSummary', { height: nextHigh.height, time: formatTime(nextHigh.at) }) : t('board.noTide');
  return (
    <svg role="img" aria-label={t('board.tide')} aria-describedby={`${id}-summary`} width={width} height={tideHeight} className="block text-note">
      <desc id={`${id}-summary`}>{summary}</desc>
      <defs>
        <linearGradient id={`${id}-water`} x1="0" x2="0" y1="0" y2="1">
          <stop offset="0" stopColor="var(--color-water)" />
          <stop offset="1" stopColor="var(--color-water-shallow)" />
        </linearGradient>
      </defs>
      <path d={water} fill={`url(#${id}-water)`} />
      <path d={surface} className="fill-none stroke-water-deep" strokeWidth={2} />
      {neededY === undefined ? null : (
        <line x1={0} x2={width} y1={neededY} y2={neededY} className="stroke-ink" strokeWidth={1} strokeDasharray="2 5" />
      )}
      {passable.map((span) => (
        <rect key={span.left} x={span.left} y={tideHeight - 7} width={span.width} height={7} className="fill-water-deep" />
      ))}
      {marks.map(({ at, height, x, y }) => (
        <text key={at} x={x} y={y + 17} textAnchor="middle" className="fill-ink">
          <tspan className="font-semibold">{t('board.tidePoint', { height: height.toFixed(1) })}</tspan>
          <tspan x={x} dy={15}>
            {formatClock(at)}
          </tspan>
        </text>
      ))}
      {surface ? null : (
        <text x={8} y={tideHeight / 2} className="fill-ink-soft">
          {t('board.noTide')}
        </text>
      )}
    </svg>
  );
}
