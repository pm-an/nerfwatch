import type { Chart } from './useChartBehavior';
import { waterTone } from './water';

/** Water, hours and closures behind the ships. */
export function BackdropView({ chart }: { chart: Chart }) {
  return (
    <>
      {chart.berths.map(({ berth }, index) => (
        <div
          key={berth.code}
          className="absolute inset-y-0 left-0"
          style={{ gridRow: index + 3, width: chart.width, backgroundImage: waterTone(berth.depth, chart) }}
        />
      ))}
      <div className="absolute inset-y-0 left-0" style={{ gridRow: chart.berths.length + 3, width: chart.width, backgroundImage: waterTone(chart.channelDepth, chart) }} />
      {chart.ticks.map((tick) => (
        <div
          key={tick.time}
          className={`absolute inset-y-0 w-px ${tick.startsDay ? 'bg-ink-soft' : 'bg-ink-soft/40'}`}
          style={{ left: tick.left, gridRow: `2 / ${chart.berths.length + 5}` }}
        />
      ))}
      {chart.closures.map(({ closure, left, width }) => (
        <div key={closure.id} className="chart-closed absolute inset-y-0" style={{ left, width, gridRow: `2 / ${chart.berths.length + 5}` }} />
      ))}
    </>
  );
}
