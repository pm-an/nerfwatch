import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { TideSample } from '../harbour/tide';

interface TideViewProps {
  samples: readonly TideSample[];
  width: number;
  summary: string;
  isKnown: boolean;
}

const HEIGHT = 100;
const MARGIN = 12;

/** One path per stretch of known tide, as points in the drawing. */
function curves(samples: readonly TideSample[], width: number): { x: number; y: number }[][] {
  const heights = samples.flatMap(({ height }) => (height === null ? [] : [height]));
  const [lowest, highest] = [Math.min(...heights), Math.max(...heights)];
  const scale = (HEIGHT - 2 * MARGIN) / Math.max(highest - lowest, 1);
  return samples.reduce<{ x: number; y: number }[][]>(
    (stretches, { height }, index) => {
      if (height === null) {
        return stretches.at(-1)?.length === 0 ? stretches : [...stretches, []];
      }
      stretches.at(-1)?.push({ x: (index / (samples.length - 1)) * width, y: HEIGHT - MARGIN - (height - lowest) * scale });
      return stretches;
    },
    [[]],
  );
}

export function TideView({ samples, width, summary, isKnown }: TideViewProps) {
  const { t } = useTranslation();
  const ids = { title: useId(), text: useId() };
  const stretches = isKnown ? curves(samples, width).filter((points) => points.length > 1) : [];
  return (
    <svg
      role="img"
      aria-labelledby={ids.title}
      aria-describedby={ids.text}
      viewBox={`0 0 ${width} ${HEIGHT}`}
      preserveAspectRatio="none"
      className="tide block border-t border-ink"
      style={{ width }}
    >
      <title id={ids.title}>{t('board.tide')}</title>
      <desc id={ids.text}>{summary}</desc>
      {stretches.map((points) => {
        const line = points.map(({ x, y }) => `${x.toFixed(1)},${y.toFixed(1)}`).join(' ');
        const [first, last] = [points[0]?.x ?? 0, points.at(-1)?.x ?? 0];
        return (
          <g key={first}>
            <polygon points={`${first},${HEIGHT} ${line} ${last},${HEIGHT}`} className="fill-water" />
            <polyline points={line} className="fill-none stroke-water-deep stroke-2" />
          </g>
        );
      })}
    </svg>
  );
}
