import { ChartView } from './ChartView';
import { useChartBehavior, type ChartInput } from './useChartBehavior';

type ChartProps = ChartInput & { onChoose: (callId: string) => void };

export function Chart({ onChoose, ...input }: ChartProps) {
  const { chartRef, ...chart } = useChartBehavior(input);
  return <ChartView chart={chart} chartRef={chartRef} chosenId={input.chosen?.id} onChoose={onChoose} />;
}
