import { DayPlanView } from './DayPlanView';
import { useDayPlanPanelBehavior, type DayPlanBehavior } from './useDayPlanBehavior';

export function DayPlanPanel({ dayPlan }: { dayPlan: DayPlanBehavior }) {
  const { heading } = useDayPlanPanelBehavior();
  return dayPlan.proposal ? <DayPlanView {...dayPlan} proposal={dayPlan.proposal} heading={heading} /> : null;
}
