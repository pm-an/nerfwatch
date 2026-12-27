import type { ComponentProps } from 'react';
import { ChartView } from './ChartView';
import { useChartBehavior } from './useChartBehavior';

type HarbourChartProps = Parameters<typeof useChartBehavior>[0] & Pick<ComponentProps<typeof ChartView>, 'onChoose'>;

export function HarbourChart({ onChoose, ...input }: HarbourChartProps) {
  return <ChartView {...useChartBehavior(input)} onChoose={onChoose} />;
}
