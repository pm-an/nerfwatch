import { PlanPanelView } from './PlanPanelView';
import { usePlanPanelBehavior, type PlanPanelProps } from './usePlanPanelBehavior';

export function PlanPanel(props: PlanPanelProps) {
  return <PlanPanelView {...usePlanPanelBehavior(props)} />;
}
