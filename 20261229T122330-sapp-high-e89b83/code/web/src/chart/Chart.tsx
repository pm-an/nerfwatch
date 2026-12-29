import { ChartView } from './ChartView';
import { useChartBehavior, type ChartInput } from './useChartBehavior';

interface ChartProps extends ChartInput {
  onChoose: (callId: string) => void;
}

export function Chart({ onChoose, ...input }: ChartProps) {
  return <ChartView behavior={useChartBehavior(input)} chosenId={input.chosenCall?.id} onChoose={onChoose} />;
}
