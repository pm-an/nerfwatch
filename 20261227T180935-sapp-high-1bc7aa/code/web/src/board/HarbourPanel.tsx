import { useRef } from 'react';
import { useTranslation } from 'react-i18next';
import type { BoardResponse } from '../api/schema';
import { CallListView } from '../calls/CallListView';
import { HarbourChartView } from '../chart/HarbourChartView';
import { useChartBehavior } from '../chart/useChartBehavior';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanView } from '../plan/PlanView';
import { usePlanBehavior } from '../plan/usePlanBehavior';
import { useFocusOnChange } from '../shared/useFocusOnChange';
import type { Period } from './period';

interface HarbourPanelProps {
  period: Period;
  board: BoardResponse;
  callId: string | undefined;
  dayPlan: ReturnType<typeof useDayPlanBehavior>;
  onChoose: (callId: string | undefined) => void;
}

/** The harbour once it is loaded: the chart, the lists beside it and the plan being made. */
export function HarbourPanel({ period, board, callId, dayPlan, onChoose }: HarbourPanelProps) {
  const { t } = useTranslation();
  const plan = usePlanBehavior(callId, board);
  const { chart, observe } = useChartBehavior({ period, board, call: plan.call, slot: plan.slot, proposedStays: dayPlan.proposal?.stays });
  const chartHeading = useRef<HTMLHeadingElement>(null);
  const planHeading = useFocusOnChange(callId);
  const dayPlanHeading = useFocusOnChange(dayPlan.proposal ? 'open' : undefined, chartHeading);

  const choose = (call: string | undefined) => {
    plan.forget();
    onChoose(call);
  };
  const close = () => {
    document.getElementById(`call-${callId ?? ''}`)?.focus();
    choose(undefined);
  };

  return (
    <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1fr)_19rem]">
      <HarbourChartView chart={chart} timelineRef={observe} chosenCall={callId} headingRef={chartHeading} onChoose={choose} />
      <div className="grid min-w-0 gap-6">
        <DayPlanView dayPlan={dayPlan} headingRef={dayPlanHeading} />
        <PlanView plan={plan} windows={chart.windows ?? []} headingRef={planHeading} onClose={close} />
        <CallListView title={t('calls.replan')} calls={board.calls.filter((call) => call.status === 'NeedsReplan')} chosenCall={callId} onChoose={choose} />
        <CallListView title={t('calls.waiting')} calls={board.calls.filter((call) => call.status === 'Waiting')} chosenCall={callId} onChoose={choose} />
      </div>
    </div>
  );
}
