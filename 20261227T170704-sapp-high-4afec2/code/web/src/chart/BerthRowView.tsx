import type { Berth } from '../api/schema';
import type { TideSample } from '../harbour/tide';
import type { PlacedStay } from './layout';
import { rowHeight } from './sizes';
import { StayBarView } from './StayBarView';
import type { ChartBehavior } from './useChartBehavior';
import { waterTone } from './waterTone';

interface BerthRowViewProps extends Pick<ChartBehavior, 'shallow' | 'closures' | 'chosenId'> {
  berth: Berth;
  stays: readonly PlacedStay[];
  lanes: number;
  samples: readonly TideSample[];
  onChoose: (callId: string) => void;
}

export function BerthRowView({ berth, stays, lanes, samples, shallow, closures, chosenId, onChoose }: BerthRowViewProps) {
  return (
    <div className="relative border-t border-ink" style={{ height: rowHeight(lanes), background: waterTone(samples, berth.depth) }}>
      {shallow.map(({ key, left, width }) => <div key={key} className="shallow absolute inset-y-0" style={{ left, width }} />)}
      {closures.map(({ id, strip }) => (
        <div key={id} className="absolute inset-y-0 border-x border-problem bg-problem-soft" style={{ left: strip.left, width: strip.width }} />
      ))}
      {stays.map((placed) => (
        <StayBarView key={`${placed.stay.kind}-${placed.stay.callId}`} placed={placed} isChosen={placed.stay.callId === chosenId} onChoose={onChoose} />
      ))}
    </div>
  );
}
