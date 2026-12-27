import type { Chart } from './useChartBehavior';

/** Who uses the channel when, and below it when the chosen ship can. */
export function ChannelView({ chart }: { chart: Chart }) {
  return (
    <div className="relative border-t border-ink" style={{ width: chart.width }}>
      {chart.transits.map((transit) => (
        <div key={transit.key} className={`absolute top-2 h-5 ${transit.isProposal ? 'ship-preview' : ''}`} style={{ left: transit.left, width: transit.width }}>
          <div className="ship-transit h-full" />
        </div>
      ))}
      {chart.windows?.map((window) => (
        <div key={window.from} className="absolute bottom-1 h-2 bg-water-deep" style={{ left: window.left, width: window.width }} />
      ))}
    </div>
  );
}
