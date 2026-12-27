import { ChartView } from './ChartView';
import { useChartBehavior, type ChartProps } from './useChartBehavior';

export function Chart(props: ChartProps) {
  return <ChartView {...useChartBehavior(props)} />;
}
