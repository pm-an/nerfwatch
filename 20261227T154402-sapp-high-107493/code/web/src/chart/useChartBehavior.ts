import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { Board } from '../api/client';
import { suggestionQuery } from '../api/queries';
import type { ProposedStay } from '../dayplan/proposal';
import { buildChart } from './model';

export interface ChartProps {
  board: Board;
  from: number;
  selectedId: string | undefined;
  proposed: ProposedStay[];
  onSelect: (callId: string) => void;
}

export function useChartBehavior({ board, from, selectedId, proposed, onSelect }: ChartProps) {
  const { t } = useTranslation();
  const [now] = useState(() => Date.now());
  const selected = board.calls.find((call) => call.id === selectedId);
  const suggestion = useQuery({ ...suggestionQuery(selectedId ?? ''), enabled: selected !== undefined });
  const slot = selected ? (suggestion.data?.slot ?? null) : null;
  return { model: buildChart({ board, from, selected, suggestion: slot, proposed }, now, t), onSelect };
}
