import { useQuery, type UseQueryResult } from '@tanstack/react-query';
import type { Call, Suggestion } from '../api/client';
import { suggestionQuery } from '../api/queries';
import { chartModel, type Stay } from '../chart/model';
import { useDayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

/** The suggested slot as a bar to preview, unless the call is already planned right there. */
function previewOf(call: Call | undefined, suggestion: UseQueryResult<Suggestion>): Stay[] {
  const slot = suggestion.data?.slot;
  if (!call || !slot) {
    return [];
  }
  const arrival = Date.parse(slot.arrival);
  const planned = call.status === 'Planned' && call.plannedBerth === slot.berth && Date.parse(call.plannedArrival ?? '') === arrival;
  return planned ? [] : [{ callId: call.id, vessel: call.vesselName, berth: slot.berth, arrival, stayMinutes: call.stayMinutes, kind: 'preview' }];
}

export function BoardPage() {
  const board = useBoardBehavior();
  const dayPlan = useDayPlanBehavior(board.reload);
  const { selected, start } = board;
  const suggestion = useQuery(suggestionQuery(selected?.id));
  const extra = [...previewOf(selected, suggestion), ...(dayPlan.proposal?.drawn ?? [])];
  const harbour = board.board !== undefined && start !== undefined ? { board: board.board, from: start } : null;
  const chart = harbour ? chartModel(harbour.board, harbour.from, extra, selected, board.readAt) : null;

  const planPanel = selected && harbour ? (
    <PlanPanel
      key={`${selected.id}:${String(dayPlan.accepted)}`}
      call={selected}
      board={harbour.board}
      from={harbour.from}
      suggestion={suggestion}
      latestRevision={() => board.latestRevision(selected.id)}
      onSaved={board.remember}
      onClose={board.close}
    />
  ) : null;

  return <BoardView board={board} dayPlan={dayPlan} chart={chart} planPanel={planPanel} />;
}
