import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanInput } from './usePlanBehavior';

export function PlanPanel(input: PlanInput) {
  const plan = usePlanBehavior(input);
  return <PlanView {...plan} />;
}
