import type { Berth, Call } from '../api/harbour';
import type { Span } from '../chart/tide';
import { CallPlanView } from './CallPlanView';
import { useCallPlanBehavior } from './useCallPlanBehavior';

interface CallPlanProps {
  call: Call;
  gone: boolean;
  berths: readonly Berth[];
  windows: readonly Span[];
  onClose: () => void;
}

export function CallPlan(props: CallPlanProps) {
  const { focusHeading, ...plan } = useCallPlanBehavior(props.call, props.berths[0]?.code ?? '');
  return <CallPlanView {...props} plan={plan} focusHeading={focusHeading} />;
}
