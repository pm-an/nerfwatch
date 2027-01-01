import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanInput } from './usePlanBehavior';

export function PlanPanel({ onClose, ...input }: PlanInput & { onClose: () => void }) {
  const plan = usePlanBehavior(input);
  return <PlanView call={input.call} berths={input.berths} plan={plan} onClose={onClose} />;
}
