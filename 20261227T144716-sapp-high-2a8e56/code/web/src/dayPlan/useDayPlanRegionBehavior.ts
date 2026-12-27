import { chartId, planDayId } from '../shared/elementIds';
import { useRegionFocus } from '../shared/useRegionFocus';
import { useSavingFocus } from '../shared/useSavingFocus';
import type { useDayPlanBehavior } from './useDayPlanBehavior';

export type DayPlanRegionProps = NonNullable<ReturnType<typeof useDayPlanBehavior>['region']>;

export function useDayPlanRegionBehavior(props: DayPlanRegionProps) {
  const heading = useRegionFocus(planDayId, chartId);
  useSavingFocus(props.isSaving);
  return { ...props, heading };
}
