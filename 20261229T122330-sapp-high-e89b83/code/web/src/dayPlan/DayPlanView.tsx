import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse, DayPlanResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time/time';
import type { DayPlanBehavior } from './useDayPlanBehavior';

interface DayPlanViewProps {
  behavior: DayPlanBehavior;
  calls: CallResponse[];
}

export function DayPlanView({ behavior, calls }: DayPlanViewProps) {
  const { t } = useTranslation();
  return (
    <>
      {behavior.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {behavior.harbourChanged ? <Notice tone="problem">{t('dayPlan.changed')}</Notice> : null}
      {behavior.hasFailed ? <Notice tone="problem">{t('dayPlan.failed')}</Notice> : null}
      {behavior.proposal ? <ProposalView proposal={behavior.proposal} behavior={behavior} calls={calls} /> : null}
    </>
  );
}

function ProposalView({ proposal, behavior, calls }: DayPlanViewProps & { proposal: DayPlanResponse }) {
  const { t } = useTranslation();
  const titleId = useId();
  const nameOf = (callId: string) => calls.find((call) => call.id === callId)?.vesselName ?? t('dayPlan.unknownShip');
  const stays = proposal.stays.toSorted((one, other) => Date.parse(one.arrival) - Date.parse(other.arrival));
  return (
    <section aria-labelledby={titleId} className="grid gap-3 rounded-chart border-2 border-dashed border-ship-preview bg-paper-raised p-4 wrap-anywhere">
      <h2 id={titleId} className="font-chart text-lead">
        {t('dayPlan.title')}
      </h2>
      <h3 className="font-medium">{t('dayPlan.proposed')}</h3>
      <ul aria-label={t('dayPlan.proposed')} className="grid gap-1">
        {stays.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {stays.map((stay) => (
          <li key={stay.callId} className="border-l-4 border-ship-preview pl-2">
            {t('board.stay', { vessel: nameOf(stay.callId), berth: stay.berth, arrival: formatMoment(Date.parse(stay.arrival)) })}
          </li>
        ))}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 className="font-medium">{t('dayPlan.leftOut')}</h3>
          <ul aria-label={t('dayPlan.leftOut')} className="grid gap-1">
            {proposal.leftOut.map((callId) => (
              <li key={callId} className="border-l-4 border-problem pl-2">
                {nameOf(callId)}
              </li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button disabled={stays.length === 0 || behavior.isSaving} onClick={behavior.accept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={behavior.discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
