import type { Berth, Call } from '../api/client';
import type { Window } from '../chart/tide';
import { PlanView } from './PlanView';
import { usePanelFocus, usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: Call;
  berths: Berth[];
  windows: Window[];
  onClose: () => void;
}

export function PlanPanel({ call, berths, windows, onClose }: PlanPanelProps) {
  const { heading, close } = usePanelFocus(onClose);
  const plan = usePlanBehavior(call, berths[0]?.code ?? '');
  return <PlanView headingRef={heading} call={call} berths={berths} windows={windows} plan={plan} onClose={close} />;
}
