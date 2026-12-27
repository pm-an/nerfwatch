import { formatClock, formatDay } from '../time/time';
import type { ChartModel } from './chartModel';

interface TimeAxisViewProps {
  hours: ChartModel['hours'];
  ticks: ChartModel['ticks'];
}

/** The scale at the edge of a nautical chart, with one block for every hour. */
export function TimeAxisView({ hours, ticks }: TimeAxisViewProps) {
  return (
    <div>
      <div className="relative h-6 text-note">
        {ticks
          .filter((tick) => tick.hasLabel)
          .map((tick) => (
            <span key={tick.at} className={`absolute bottom-0 pl-1 whitespace-nowrap ${tick.isMidnight ? 'font-bold' : ''}`} style={{ left: `${tick.left}%` }}>
              {tick.isMidnight ? formatDay(tick.at) : formatClock(tick.at)}
            </span>
          ))}
      </div>
      <div className="relative h-2 border border-ink" aria-hidden="true">
        {hours.map((hour) => (
          <span
            key={hour.left}
            className={`absolute inset-y-0 ${hour.isDark ? 'bg-ink' : 'bg-paper-raised'}`}
            style={{ left: `${hour.left}%`, width: `${hour.width}%` }}
          />
        ))}
      </div>
    </div>
  );
}
