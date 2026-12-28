import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { heightAt, nextHighWater, type Point, type Span } from '../harbour/tide';
import { MINUTE, formatStamp } from '../harbour/time';
import { clip } from './layout';

export interface TideViewProps {
  points: readonly Point[];
  period: Span;
  /** The moment after which the next high water is looked for. */
  after: number;
  closed: readonly Span[];
  /** When the water lets the chosen ship pass, and the height it needs for that. */
  windows: readonly Span[];
  needed: number | undefined;
}

const WIDTH = 1000;
const STEP = 15 * MINUTE;

function drawing(points: readonly Point[], period: Span) {
  const heights = points.map((point) => point.height);
  const low = Math.min(0, ...heights);
  const high = Math.max(1, ...heights);
  const y = (height: number) => 96 - ((height - low) / (high - low)) * 88;
  const x = (moment: number) => ((moment - period.from) / (period.to - period.from)) * WIDTH;

  // One closed outline for each stretch of the period that the tide is known for.
  const known: string[][] = [[]];
  for (let moment = period.from; moment <= period.to; moment += STEP) {
    const height = heightAt(points, moment);
    if (height === undefined) {
      known.push([]);
    } else {
      known.at(-1)?.push(`${x(moment).toFixed(1)} ${y(height).toFixed(1)}`);
    }
  }

  const water = known
    .filter((run) => run.length > 1)
    .map((run) => `M${run[0]?.split(' ')[0] ?? ''} 100 L${run.join(' L')} L${run.at(-1)?.split(' ')[0] ?? ''} 100 Z`)
    .join(' ');
  return { water, y };
}

export function TideView({ points, period, after, closed, windows, needed }: TideViewProps) {
  const { t } = useTranslation();
  const descriptionId = useId();
  const { water, y } = drawing(points, period);
  const next = nextHighWater(points, after);
  const bands = (spans: readonly Span[], className: string) =>
    spans.map((span) => {
      const part = clip(span, period);
      return part ? (
        <rect key={span.from} x={part.left * 10} width={part.width * 10} y="0" height="100" className={className} />
      ) : null;
    });

  return (
    <svg
      role="img"
      aria-label={t('board.tide')}
      aria-describedby={descriptionId}
      viewBox={`0 0 ${String(WIDTH)} 100`}
      preserveAspectRatio="none"
      className="block h-28 w-full border-y border-water-deep bg-paper-raised"
    >
      <desc id={descriptionId}>
        {next ? t('board.tideSummary', { height: next.height, time: formatStamp(t, next.at) }) : t('board.noHighWater')}
      </desc>
      <path d={water} className="fill-water stroke-water-deep stroke-2" vectorEffect="non-scaling-stroke" />
      {bands(windows, 'fill-ship-preview opacity-25')}
      {bands(closed, 'fill-problem opacity-30')}
      {needed !== undefined ? (
        <line x1="0" x2={WIDTH} y1={y(needed)} y2={y(needed)} className="stroke-ship-preview stroke-2" strokeDasharray="6 4" vectorEffect="non-scaling-stroke" />
      ) : null}
    </svg>
  );
}
