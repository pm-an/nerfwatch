import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import { CHART_HOURS } from './lanes';
import { LanesView, NameView } from './LanesView';
import type { Chart } from './model';

const HEIGHT = 100;
const HIGHEST = 8;
const LOWEST = 88;
const levelToY = (level: number) => LOWEST - level * (LOWEST - HIGHEST);

type TideProps = Pick<Chart, 'tide' | 'highWaters'> & { passable: { from: number; to: number }[] };

export function TideView({ tide, highWaters, passable }: TideProps) {
  const { t } = useTranslation();
  const id = useId();
  const line = tide.line.map(({ hour, level }) => `${hour},${levelToY(level).toFixed(2)}`).join(' ');
  const first = tide.line[0]?.hour ?? 0;
  const last = tide.line.at(-1)?.hour ?? 0;
  const summary = tide.next
    ? t('board.tideSummary', { height: tide.next.height, time: formatMoment(tide.next.at) })
    : t('board.noHighWater');
  return (
    <div className="chart-tide">
      <LanesView lanes={highWaters} render={(placed) => <NameView {...placed} />} />
      <svg role="img" aria-labelledby={`${id}-title`} aria-describedby={`${id}-summary`} viewBox={`0 0 ${CHART_HOURS} ${HEIGHT}`} preserveAspectRatio="none">
        <title id={`${id}-title`}>{t('board.tide')}</title>
        <desc id={`${id}-summary`}>{summary}</desc>
        {tide.line.length > 1 ? (
          <>
            <polygon points={`${first},${HEIGHT} ${line} ${last},${HEIGHT}`} className="tide-water" />
            {passable.map(({ from, to }) => (
              <rect key={from} x={from} y={0} width={to - from} height={HEIGHT} className="tide-passable" />
            ))}
            <polyline points={line} className="tide-line" />
          </>
        ) : null}
        {tide.needed === null ? null : (
          <line x1={0} x2={CHART_HOURS} y1={levelToY(tide.needed)} y2={levelToY(tide.needed)} className="tide-needed" />
        )}
      </svg>
      <p className="chart-tide-summary">{summary}</p>
    </div>
  );
}
