import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { heightAt, type Tide } from '../tide';
import { formatMoment, MINUTE, PERIOD } from '../time';

const WIDTH = 1000;
const HEIGHT = 100;
const STEP = 15 * MINUTE;

interface TideViewProps {
  from: number;
  tides: readonly Tide[];
  highs: readonly Tide[];
  nextHigh: Tide | undefined;
}

function waterPath(tides: readonly Tide[], from: number, ceiling: number) {
  const points: string[] = [];
  let first: number | undefined;
  let last = 0;
  for (let time = from; time <= from + PERIOD; time += STEP) {
    const height = heightAt(tides, time);
    if (height !== undefined) {
      const x = ((time - from) / PERIOD) * WIDTH;
      first ??= x;
      last = x;
      points.push(`L${x.toFixed(1)} ${(HEIGHT - (Math.max(height, 0) / ceiling) * HEIGHT).toFixed(1)}`);
    }
  }
  return first === undefined ? '' : `M${first.toFixed(1)} ${String(HEIGHT)}${points.join('')}L${last.toFixed(1)} ${String(HEIGHT)}Z`;
}

export function TideView({ from, tides, highs, nextHigh }: TideViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const summaryId = useId();
  const ceiling = Math.max(1, ...tides.map((tide) => tide.height)) * 1.1;

  return (
    <div className="relative pt-5">
      {highs.map((high) => (
        <span
          key={high.at}
          className="absolute top-0 -translate-x-1/2 whitespace-nowrap text-note text-ink"
          // Kept away from both edges so that the number is never cut off.
          style={{ left: `clamp(2rem, ${((high.at - from) / PERIOD) * 100}%, calc(100% - 2rem))` }}
        >
          {t('board.height', { height: high.height })}
        </span>
      ))}
      <svg
        role="img"
        aria-labelledby={titleId}
        aria-describedby={summaryId}
        viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
        preserveAspectRatio="none"
        className="block h-24 w-full border-b border-water-deep"
      >
        <title id={titleId}>{t('board.tide')}</title>
        <desc id={summaryId}>
          {nextHigh
            ? t('board.tideSummary', { height: nextHigh.height, time: formatMoment(nextHigh.at) })
            : t('board.noHighWater')}
        </desc>
        <path d={waterPath(tides, from, ceiling)} className="fill-water stroke-water-deep" vectorEffect="non-scaling-stroke" />
      </svg>
    </div>
  );
}
