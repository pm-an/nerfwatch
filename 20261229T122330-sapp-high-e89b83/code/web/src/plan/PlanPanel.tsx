import { useEffect, useRef, useState } from 'react';
import type { BoardResponse, CallResponse } from '../api/schema';
import type { Period } from '../time/period';
import { MissingCallView } from './MissingCallView';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: CallResponse | undefined;
  board: BoardResponse;
  period: Period;
  onClose: () => void;
}

/** Keeps the last state of a call that leaves the board, so that the planner still reads what happened to it. */
export function PlanPanel({ call, ...rest }: PlanPanelProps) {
  const [lastKnown, setLastKnown] = useState(call);
  if (call && call !== lastKnown) {
    setLastKnown(call);
  }
  return lastKnown ? <KnownCallPanel call={lastKnown} isGone={!call} {...rest} /> : <MissingCallView onClose={rest.onClose} />;
}

function KnownCallPanel({ call, isGone, board, period, onClose }: PlanPanelProps & { call: CallResponse; isGone: boolean }) {
  const title = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    // Follow the planner who chose the call, but leave the focus alone when a link opened the page.
    if (document.activeElement !== document.body) {
      title.current?.focus();
    }
  }, []);
  return <PlanView behavior={usePlanBehavior(call, board, period)} call={call} isGone={isGone} berths={board.berths} titleRef={title} onClose={onClose} />;
}
