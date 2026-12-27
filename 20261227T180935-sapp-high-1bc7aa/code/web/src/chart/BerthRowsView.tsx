import { laneHeight, ShipView } from './ShipView';
import type { Chart } from './useChartBehavior';

interface BerthRowsViewProps {
  chart: Chart;
  chosenCall: string | undefined;
  onChoose: (callId: string) => void;
}

export function BerthRowsView({ chart, chosenCall, onChoose }: BerthRowsViewProps) {
  return (
    <>
      {chart.berths.map(({ berth, stays, lanes }) => (
        <div
          key={berth.code}
          className="relative border-t border-ink"
          style={{ width: chart.width, minHeight: lanes * laneHeight + 8 }}
        >
          {stays.map((placed) => (
            <ShipView
              key={`${placed.stay.id}-${String(placed.stay.isProposal)}`}
              placed={placed}
              width={chart.width}
              isChosen={placed.stay.id === chosenCall}
              onChoose={onChoose}
            />
          ))}
        </div>
      ))}
    </>
  );
}
