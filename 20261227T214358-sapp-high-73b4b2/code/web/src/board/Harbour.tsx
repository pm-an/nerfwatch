import type { Board } from '../api/harbour';
import { chartModel } from '../chart/chartModel';
import { HarbourChartView } from '../chart/HarbourChartView';
import { passingWindows } from '../chart/tide';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { CallPlan } from '../plan/CallPlan';
import { useSuggestion } from '../plan/useSuggestion';
import { CallLists } from './CallLists';
import { harbourStays } from './harbourStays';
import { PERIOD } from './period';
import { useSelectedCall } from './useSelectedCall';

interface HarbourProps {
  view: { from: number; board: Board };
  /** When the board was read: the "now" that the next high water counts from. */
  loadedAt: number;
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
  onClose: () => void;
}

export function Harbour({ view: { from, board }, loadedAt, selectedId, onSelect, onClose }: HarbourProps) {
  const { call, gone } = useSelectedCall(selectedId, from, board);
  const movable = gone ? undefined : call;
  const slot = useSuggestion(movable).data?.slot;
  const dayPlan = useDayPlanBehavior(from);

  const windows = movable
    ? passingWindows(board.tides, board.rules, movable.draught, { start: from, end: from + PERIOD })
    : [];
  const stays = harbourStays(board.calls, dayPlan.proposal, movable && slot ? { call: movable, slot } : undefined);

  return (
    <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 lg:grid-cols-[minmax(0,1fr)_21rem]">
      <HarbourChartView
        model={chartModel(board, from, stays, windows, loadedAt)}
        selectedId={selectedId}
        windowsFor={movable?.vesselName}
        onSelect={onSelect}
      />
      <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-4">
        {call ? (
          <CallPlan key={call.id} call={call} gone={gone} berths={board.berths} windows={windows} onClose={onClose} />
        ) : null}
        <DayPlanView dayPlan={dayPlan} nothingToPlan={board.calls.every((each) => !needsPlan(each.status))} />
        <CallLists calls={board.calls} selectedId={selectedId} onSelect={onSelect} />
      </div>
    </div>
  );
}

const needsPlan = (status: Board['calls'][number]['status']) => status === 'Waiting' || status === 'NeedsReplan';
