import { ChartView } from './ChartView';
import { useChartBehavior, type ChartInput } from './useChartBehavior';

export function HarbourChart({ onChoose, ...input }: ChartInput & { onChoose: (callId: string) => void }) {
  return <ChartView chart={useChartBehavior(input)} onChoose={onChoose} />;
}
