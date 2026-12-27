import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanProps } from './usePlanBehavior';

export function PlanRegion(props: PlanProps) {
  return <PlanView {...usePlanBehavior(props)} />;
}
