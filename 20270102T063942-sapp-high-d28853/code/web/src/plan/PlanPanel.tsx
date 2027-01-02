import type { UseQueryResult } from '@tanstack/react-query';
import type { Board, Call, Suggestion } from '../api/client';
import { channelWindows, toMoments } from '../chart/tide';
import { PERIOD_MS } from '../shared/time';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: Call;
  board: Board;
  from: number;
  suggestion: UseQueryResult<Suggestion>;
  latestRevision: () => number | undefined;
  onSaved: (call: Call) => void;
  onClose: () => void;
}

export function PlanPanel({ call, board, from, suggestion, latestRevision, onSaved, onClose }: PlanPanelProps) {
  const plan = usePlanBehavior({ call, firstBerth: board.berths[0]?.code ?? '', suggestion, latestRevision, onSaved });
  const windows = channelWindows(toMoments(board.tides), board.rules, call, from, from + PERIOD_MS);
  return <PlanView call={call} berths={board.berths} windows={windows} plan={plan} onClose={onClose} />;
}
