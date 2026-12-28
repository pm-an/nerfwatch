import type { Berth, CallResponse } from '../api/schema';
import type { Span } from '../shared/time';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  callId: string;
  call: CallResponse | undefined;
  berths: readonly Berth[];
  openWater: readonly Span[];
  onClose: () => void;
}

export function PlanPanel({ callId, call, berths, openWater, onClose }: PlanPanelProps) {
  const behavior = usePlanBehavior({ callId, call, onSaved: onClose });
  return <PlanView {...behavior} call={call} berths={berths} openWater={openWater} onClose={onClose} />;
}
