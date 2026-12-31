import { PlanView } from './PlanView';
import { usePlanBehavior, type PlanPanelProps } from './usePlanBehavior';

export function PlanPanel(props: PlanPanelProps) {
  return <PlanView {...usePlanBehavior(props)} />;
}
