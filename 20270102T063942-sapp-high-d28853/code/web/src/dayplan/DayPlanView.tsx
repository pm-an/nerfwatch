import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { focusOnArrival } from '../shared/focus';
import { formatMoment } from '../shared/time';
import type { Proposal, useDayPlanBehavior } from './useDayPlanBehavior';

interface DayPlanViewProps {
  proposal: Proposal;
  dayPlan: ReturnType<typeof useDayPlanBehavior>;
}

export function DayPlanView({ proposal, dayPlan }: DayPlanViewProps) {
  const { t } = useTranslation();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <section aria-label={t('dayPlan.title')} className="grid grid-cols-[minmax(0,1fr)] gap-3 rounded-chart border-2 border-dashed border-ship-preview bg-paper-raised p-4 [overflow-wrap:anywhere]">
      <h2 ref={focusOnArrival} tabIndex={-1} className="font-chart text-title">{t('dayPlan.title')}</h2>
      <h3 id={proposedId} className="font-medium">{t('dayPlan.proposed')}</h3>
      <ul aria-labelledby={proposedId}>
        {proposal.drawn.map((stay) => (
          <li key={stay.callId}>{t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(stay.arrival) })}</li>
        ))}
        {proposal.drawn.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftOutId} className="font-medium">{t('dayPlan.leftOut')}</h3>
          <ul aria-labelledby={leftOutId}>
            {proposal.leftOut.map((call) => (
              <li key={call.id}>{call.vessel}</li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button onClick={dayPlan.accept} disabled={dayPlan.saving || proposal.stays.length === 0}>{t('dayPlan.accept')}</Button>
        <Button tone="quiet" onClick={dayPlan.discard} disabled={dayPlan.saving}>{t('dayPlan.discard')}</Button>
      </div>
    </section>
  );
}
