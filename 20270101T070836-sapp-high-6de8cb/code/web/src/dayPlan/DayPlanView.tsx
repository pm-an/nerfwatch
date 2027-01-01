import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import type { DayPlanModel, Proposal } from './useDayPlanBehavior';

function ProposalLists({ proposal }: { proposal: Proposal }) {
  const { t } = useTranslation();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <>
      <div className="grid gap-1">
        <h3 id={proposedId} className="font-medium">
          {t('dayPlan.proposed')}
        </h3>
        <ul aria-labelledby={proposedId} className="grid gap-1">
          {proposal.visits.map((visit) => (
            <li key={visit.callId}>
              {t('board.stay', { vessel: visit.vessel, berth: visit.berth, arrival: formatTime(visit.arrival) })}
            </li>
          ))}
          {proposal.visits.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        </ul>
      </div>
      {proposal.leftOut.length > 0 ? (
        <div className="grid gap-1">
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1">
            {proposal.leftOut.map((call) => (
              <li key={call.id}>{call.vessel}</li>
            ))}
          </ul>
        </div>
      ) : null}
    </>
  );
}

/** What the planner hears about the day plan, and the proposal while there is one. */
export function DayPlanView({ dayPlan }: { dayPlan: DayPlanModel }) {
  const { t } = useTranslation();
  const headingId = useId();
  const { proposal, problem } = dayPlan;
  return (
    <>
      {dayPlan.isAsking ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {problem ? <Notice tone="problem">{t(`dayPlan.${problem}`)}</Notice> : null}
      {proposal ? (
        <section aria-labelledby={headingId} className="grid gap-3 border-2 border-dashed border-ship-preview bg-paper-raised p-4">
          <h2 id={headingId} ref={focusOnMount} tabIndex={-1} className="font-chart text-lead font-semibold">
            {t('dayPlan.title')}
          </h2>
          <ProposalLists proposal={proposal} />
          <div className="flex flex-wrap gap-2">
            <Button onClick={dayPlan.accept} disabled={dayPlan.isSaving || proposal.stays.length === 0}>
              {t('dayPlan.accept')}
            </Button>
            <Button tone="quiet" onClick={dayPlan.discard} disabled={dayPlan.isSaving}>
              {t('dayPlan.discard')}
            </Button>
          </div>
        </section>
      ) : null}
    </>
  );
}
