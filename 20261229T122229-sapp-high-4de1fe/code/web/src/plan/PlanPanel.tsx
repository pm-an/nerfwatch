import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanProps } from './usePlanBehavior';

export function PlanPanel(props: PlanProps) {
  return <PlanView {...usePlanBehavior(props)} />;
}
