import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanInput } from './usePlanBehavior';

type PlanPanelProps = PlanInput & { onClose: () => void };

export function PlanPanel({ onClose, ...input }: PlanPanelProps) {
  const { focusOnOpen, ...plan } = usePlanBehavior(input);
  return <PlanView plan={plan} titleRef={focusOnOpen} onClose={onClose} />;
}
