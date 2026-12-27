import { useTranslation } from 'react-i18next';
import { useSuggestion } from '../api/queries';
import type { DayPlanStay } from '../api/schema';
import { chartOf, type ChartModel, type Ghost } from './chartModel';
import type { BoardModel } from './useBoardBehavior';

/** The chart of the period, with the slots that are only proposed or suggested drawn into it. */
export function useChartBehavior(
  { board, from, selected }: BoardModel,
  proposed: readonly DayPlanStay[],
): ChartModel | undefined {
  const { t } = useTranslation();
  const slot = useSuggestion(selected).data?.slot;
  if (!board || from === undefined) {
    return undefined;
  }
  const ghosts: Ghost[] = [
    ...proposed.map((stay) => ({ ...stay, kind: 'proposed' as const })),
    ...(slot && selected ? [{ ...slot, callId: selected.id, kind: 'suggested' as const }] : []),
  ];
  return chartOf(board, from, ghosts, selected, t);
}
