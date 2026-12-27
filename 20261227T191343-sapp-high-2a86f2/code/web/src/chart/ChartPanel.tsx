import { ChartView } from './ChartView';
import { useChartBehavior, type ChartInput } from './useChartBehavior';

export function ChartPanel(input: ChartInput) {
  const chart = useChartBehavior(input);
  return <ChartView {...chart} />;
}
