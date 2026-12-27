import { ChartView } from './ChartView';
import { useChartBehavior, type ChartInput } from './useChartBehavior';

export function HarbourChart(input: ChartInput) {
  return <ChartView {...useChartBehavior(input)} />;
}
