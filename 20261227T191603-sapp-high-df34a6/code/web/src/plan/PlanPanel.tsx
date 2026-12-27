import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanInput } from './usePlanBehavior';

export function PlanPanel(input: PlanInput) {
  return <PlanView {...usePlanBehavior(input)} />;
}
