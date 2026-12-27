import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { Board, Call } from '../api/client';
import { PERIOD } from '../api/queries';
import { CallListView } from '../calls/CallListView';
import { buildChart } from '../chart/chartModel';
import { HarbourChartView } from '../chart/HarbourChartView';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { useDayPlanBehavior, type DayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { focusTop } from '../shared/focus';
import { formatMoment } from '../shared/time';
import { BoardView } from './BoardView';
import { tideSummary } from './tideSummary';
import { useBoardBehavior } from './useBoardBehavior';

interface PartsProps {
  board: Board;
  from: number;
  selected: Call | undefined;
  dayPlan: DayPlanBehavior;
  onSelect: (callId: string | undefined) => void;
  onClosePanel: () => void;
}

function ChartPart({ board, from, selected, dayPlan, onSelect }: PartsProps) {
  const { t } = useTranslation();
  // Read once: the summary does not need to move while the page is open.
  const [openedAt] = useState(Date.now);
  return (
    <HarbourChartView
      chart={buildChart(board, from, selected, dayPlan.proposal?.stays ?? [])}
      tideSummary={tideSummary(t, board.tides, from, openedAt)}
      ship={selected?.vesselName}
      selectedId={selected?.id}
      onSelect={onSelect}
    />
  );
}

function SidePart({ board, from, selected, dayPlan, onSelect, onClosePanel }: PartsProps) {
  const { t } = useTranslation();
  const lists = [
    { title: t('calls.waiting'), status: 'Waiting' },
    { title: t('calls.replan'), status: 'NeedsReplan' },
  ];
  return (
    <>
      {dayPlan.proposal ? (
        <DayPlanView proposal={dayPlan.proposal} saving={dayPlan.saving} onAccept={dayPlan.accept} onDiscard={dayPlan.discard} />
      ) : null}
      {selected ? (
        <PlanPanel
          key={selected.id}
          call={selected}
          board={board}
          from={from}
          onClose={onClosePanel}
        />
      ) : null}
      {lists.map((list) => (
        <CallListView
          key={list.status}
          title={list.title}
          calls={board.calls.filter((call) => call.status === list.status)}
          selectedId={selected?.id}
          onSelect={onSelect}
        />
      ))}
    </>
  );
}

export function BoardPage() {
  const { t } = useTranslation();
  const behavior = useBoardBehavior();
  const { board, from } = behavior;
  const dayPlan = useDayPlanBehavior(from);
  const parts =
    board && from !== undefined
      ? {
          board,
          from,
          selected: behavior.selected,
          dayPlan,
          onSelect: behavior.select,
          onClosePanel: () => {
            behavior.select(undefined);
            focusTop();
          },
        }
      : undefined;
  return (
    <BoardView
      period={from === undefined ? undefined : t('board.period', { from: formatMoment(from), to: formatMoment(from + PERIOD) })}
      loading={!board && !behavior.failed}
      failed={behavior.failed}
      planning={dayPlan.planning}
      canPlan={board?.calls.some((call) => call.status === 'Waiting' || call.status === 'NeedsReplan') ?? false}
      dayPlanProblem={dayPlan.problem}
      chart={parts ? <ChartPart {...parts} /> : null}
      side={parts ? <SidePart {...parts} /> : null}
      onMove={behavior.move}
      onPlanDay={dayPlan.open}
      onRetry={behavior.retry}
    />
  );
}
