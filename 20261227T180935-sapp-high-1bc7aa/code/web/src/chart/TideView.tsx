import { useTranslation } from 'react-i18next';
import { formatMetres } from '../shared/formatNumber';
import { formatMoment } from '../shared/time';
import { turnWidth, type Chart } from './useChartBehavior';

const height = 196;
/** Room above high water and below low water for its height and time, so that no text touches the curve. */
const turnHeight = 44;

interface TideViewProps {
  chart: Chart;
  summaryId: string;
}

/** The tide on the time axis of the chart. For a chosen ship, darker water is deep enough to pass the channel. */
export function TideView({ chart, summaryId }: TideViewProps) {
  const { t } = useTranslation();
  const { samples, windows, width } = chart;
  const highest = Math.max(...samples.map((sample) => sample.height));
  const lowest = Math.min(...samples.map((sample) => sample.height));
  const y = (level: number) => height - turnHeight - ((level - lowest) / Math.max(1, highest - lowest)) * (height - 2 * turnHeight);
  const line = samples.map((sample) => `${sample.left},${y(sample.height)}`).join(' ');
  const [first, last] = [samples[0], samples.at(-1)];
  const area = first && last ? `${first.left},${height} ${line} ${last.left},${height}` : '';
  const needed = chart.needed.map((point) => `${point.left},${y(Math.min(highest, Math.max(lowest, point.height)))}`).join(' ');
  return (
    <div className="relative border-t border-ink" style={{ width, height }}>
      <svg role="img" aria-label={t('board.tide')} aria-describedby={summaryId} width={width} height={height} className="absolute inset-0">
        <clipPath id="passable">
          {windows?.map((window) => <rect key={window.from} x={window.left} y={0} width={window.width} height={height} />)}
        </clipPath>
        <polygon points={area} className="fill-water" />
        <polygon points={area} clipPath="url(#passable)" className="fill-water-deep" />
        <polyline points={needed} className="fill-none stroke-ship-preview" strokeWidth={1.5} strokeDasharray="6 4" />
        <polyline points={line} className="fill-none stroke-ink" strokeWidth={2} />
      </svg>
      {chart.turns.map((turn) => (
        <p
          key={turn.at}
          className="absolute grid content-center text-center text-note leading-tight text-ink"
          style={{ left: turn.centre - turnWidth / 2, width: turnWidth, top: turn.isHigh ? y(turn.height) - turnHeight : y(turn.height), height: turnHeight }}
        >
          <span className={turn.isHigh ? '' : 'mx-1 bg-paper-raised'}>
            <span className="block font-semibold">{t('board.height', { value: formatMetres(turn.height) })}</span>
            {formatMoment(turn.at).slice(-5)}
          </span>
        </p>
      ))}
    </div>
  );
}
