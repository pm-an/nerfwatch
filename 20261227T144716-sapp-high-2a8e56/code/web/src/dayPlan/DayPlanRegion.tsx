import { DayPlanView } from './DayPlanView';
import { useDayPlanRegionBehavior, type DayPlanRegionProps } from './useDayPlanRegionBehavior';

export function DayPlanRegion(props: DayPlanRegionProps) {
  return <DayPlanView {...useDayPlanRegionBehavior(props)} />;
}
