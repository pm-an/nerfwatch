import { formatDay, formatMoment } from '../shared/time';
import type { Chart } from './useChartBehavior';

const tickWidth = 52;

export function AxisView({ chart }: { chart: Chart }) {
  return (
    <div style={{ width: chart.width }}>
      <div className="relative h-11 text-note">
        {chart.ticks
          .filter((tick) => tick.left + tickWidth <= chart.width)
          .map((tick) => (
            <p key={tick.time} className="absolute bottom-0 grid pl-1 leading-tight whitespace-nowrap" style={{ left: tick.left }}>
              {tick.startsDay ? <span className="font-chart font-semibold">{formatDay(tick.time)}</span> : null}
              <span className="text-ink-soft">{formatMoment(tick.time).slice(-5)}</span>
            </p>
          ))}
      </div>
      <div className="chart-scale" style={{ backgroundSize: `${chart.width / 24}px 100%` }} />
    </div>
  );
}
