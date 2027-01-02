import { ChartView } from './ChartView';
import { useChartBehavior, type ChartInput } from './useChartBehavior';

export function Chart(input: ChartInput) {
  return <ChartView {...useChartBehavior(input)} />;
}
