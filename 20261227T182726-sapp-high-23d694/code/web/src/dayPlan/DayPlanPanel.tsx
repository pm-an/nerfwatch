import { useFocusWhileOpen } from '../shared/useFocusWhileOpen';
import { DayPlanView, type DayPlanViewProps } from './DayPlanView';

export function DayPlanPanel(props: Omit<DayPlanViewProps, 'region'>) {
  const region = useFocusWhileOpen<HTMLElement>();
  return <DayPlanView {...props} region={region} />;
}
