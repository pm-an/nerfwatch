import { useTranslation } from 'react-i18next';
import { formatMoment, type Period } from '../time';
import { fraction, percent } from './layout';
import { stretches, type Sample } from './water';

interface TideProps {
  period: Period;
  curve: readonly Sample[];
  highs: readonly Sample[];
  /** The tide the chosen ship needs in the channel. */
  needed: number | undefined;
  summaryId: string;
}

const width = 1000;
const height = 100;

function HighWatersView({ period, highs }: Pick<TideProps, 'period' | 'highs'>) {
  const { t } = useTranslation();
  return (
    <div className="relative h-5 text-note text-water-deep">
      {highs
        .filter((high) => high.at >= period.from && high.at < period.to)
        .map((high) => {
          const at = percent(fraction(high.at, period));
          // Shifting by its own share of the width keeps each label inside the chart.
          return (
            <span key={high.at} className="absolute top-0 whitespace-nowrap" style={{ left: at, transform: `translateX(-${at})` }}>
              {t('board.high', { height: high.height, time: formatMoment(high.at) })}
            </span>
          );
        })}
    </div>
  );
}

export function TideView({ period, curve, highs, needed, summaryId }: TideProps) {
  const { t } = useTranslation();
  const ceiling = Math.max(5, ...curve.map((sample) => sample.height)) * 1.05;
  const x = (at: number) => (fraction(at, period) * width).toFixed(1);
  const y = (level: number) => (height - (level / ceiling) * height).toFixed(1);
  const line = (samples: readonly Sample[]) =>
    samples.map((sample, index) => `${index === 0 ? 'M' : 'L'}${x(sample.at)} ${y(sample.height)}`).join(' ');
  const water = (samples: readonly Sample[]) =>
    `${line(samples)} L${x(samples.at(-1)?.at ?? 0)} ${String(height)} L${x(samples[0]?.at ?? 0)} ${String(height)} Z`;
  return (
    <div className="border-b border-ink-soft">
      <HighWatersView period={period} highs={highs} />
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox={`0 0 ${String(width)} ${String(height)}`}
        preserveAspectRatio="none"
        className="block h-24 w-full"
      >
        {stretches(curve).map((samples) => (
          <g key={samples[0]?.at}>
            <path className="fill-water-shallow" d={water(samples)} />
            <path className="fill-none stroke-water-deep stroke-2" vectorEffect="non-scaling-stroke" d={line(samples)} />
          </g>
        ))}
        {needed === undefined ? null : (
          <line
            className="stroke-ship-preview stroke-2"
            strokeDasharray="6 4"
            vectorEffect="non-scaling-stroke"
            x1={0}
            x2={width}
            y1={y(needed)}
            y2={y(needed)}
          />
        )}
      </svg>
    </div>
  );
}
