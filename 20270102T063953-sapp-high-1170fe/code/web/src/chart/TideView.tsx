import { useTranslation } from 'react-i18next';
import type { ChartBehavior } from './useChartBehavior';

type TideViewProps = Pick<ChartBehavior, 'tide' | 'highWater' | 'width' | 'descriptionId'>;

export function TideView({ tide, highWater, width, descriptionId }: TideViewProps) {
  const { t } = useTranslation();
  return (
    <div>
      <p id={descriptionId} className="chart-caption px-2 pt-2 font-chart text-lead italic">
        {highWater ? t('board.tideSummary', highWater) : t('board.tideUnknown')}
      </p>
      <svg role="img" aria-label={t('board.tide')} aria-describedby={descriptionId} width={width} height={tide.height} className="block">
        <path d={tide.area} className="fill-water" />
        <path d={tide.line} className="fill-none stroke-water-deep stroke-2" />
        {tide.soundings.map((sounding) => (
          <text key={sounding.at} x={sounding.x} y={sounding.y} textAnchor="middle" className="chart-sounding fill-ink font-chart text-note italic">
            {sounding.text}
          </text>
        ))}
      </svg>
    </div>
  );
}
