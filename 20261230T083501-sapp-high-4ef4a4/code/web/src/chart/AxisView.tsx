import { chart } from './layout';
import { DAY, formatClock, formatDay } from '../shared/time';

export function AxisView({ axis }: { axis: { time: number; left: number }[] }) {
  return (
    <div className="chart-axis" style={{ height: `${chart.axisHeight}rem` }}>
      {axis.map(({ time, left }) => (
        <span key={time} className="chart-hour" style={{ left: `${left}rem` }}>
          {time % DAY === 0 ? <strong className="chart-day">{formatDay(time)}</strong> : formatClock(time)}
        </span>
      ))}
      <span className="chart-scale" />
    </div>
  );
}
