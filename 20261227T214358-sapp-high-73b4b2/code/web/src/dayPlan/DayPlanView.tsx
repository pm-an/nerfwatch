import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatShort } from '../shared/time';
import type { Proposal } from './proposal';
import type { useDayPlanBehavior } from './useDayPlanBehavior';

type Behavior = ReturnType<typeof useDayPlanBehavior>;

interface DayPlanViewProps {
  dayPlan: Behavior;
  /** No ship waits for a plan. */
  nothingToPlan: boolean;
}

function ProposalView({ proposal, dayPlan }: { proposal: Proposal; dayPlan: Behavior }) {
  const { t } = useTranslation();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <section
      aria-label={t('dayPlan.title')}
      className="grid gap-3 rounded-chart border-2 border-dashed border-ship-preview bg-paper-raised p-3 wrap-anywhere"
    >
      <h2 className="font-chart text-lead font-bold">{t('dayPlan.title')}</h2>
      <h3 id={proposedId} className="font-medium">
        {t('dayPlan.proposed')}
      </h3>
      <ul aria-labelledby={proposedId} className="grid gap-1">
        {proposal.stays.map(({ stay, vessel }) => (
          <li key={stay.callId} className="border-l-4 border-ship-preview pl-2">
            {t('board.stay', { vessel, berth: stay.berth, arrival: formatShort(Date.parse(stay.arrival)) })}
          </li>
        ))}
      </ul>
      {proposal.leftOut.length === 0 ? null : (
        <>
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1">
            {proposal.leftOut.map(({ callId, vessel }) => (
              <li key={callId} className="border-l-4 border-problem pl-2">
                {vessel}
              </li>
            ))}
          </ul>
        </>
      )}
      <div className="flex flex-wrap gap-2">
        <Button onClick={dayPlan.accept} disabled={dayPlan.saving || proposal.stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={dayPlan.discard} disabled={dayPlan.saving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}

export function DayPlanView({ dayPlan, nothingToPlan }: DayPlanViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid min-w-0 gap-3">
      <Button onClick={dayPlan.open} disabled={nothingToPlan || dayPlan.planning || dayPlan.saving}>
        {t('dayPlan.open')}
      </Button>
      {dayPlan.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? (
        <Notice tone="problem">{t(dayPlan.problem === 'changed' ? 'dayPlan.changed' : 'dayPlan.failed')}</Notice>
      ) : null}
      {dayPlan.proposal ? <ProposalView proposal={dayPlan.proposal} dayPlan={dayPlan} /> : null}
    </div>
  );
}
