import { PlanView } from './PlanView';
import { type PlanInput, usePlanBehavior } from './usePlanBehavior';

export function PlanPanel(input: PlanInput) {
  return <PlanView {...usePlanBehavior(input)} />;
}
