import { ChartView } from './ChartView';
import { type ChartInput, useChartBehavior } from './useChartBehavior';

export function HarbourChart(input: ChartInput) {
  return <ChartView {...useChartBehavior(input)} />;
}
