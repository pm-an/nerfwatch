import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatTime } from '../shared/time';
import type { DayPlanBehavior, Proposal } from './useDayPlanBehavior';

interface DayPlanProps {
  proposal: Proposal;
  day: DayPlanBehavior;
}

export function DayPlanView({ proposal, day }: DayPlanProps) {
  const { t } = useTranslation();
  const headingId = useId();
  const name = (callId: string) => proposal.calls.find((call) => call.id === callId)?.vesselName ?? '';
  return (
    <section
      aria-labelledby={headingId}
      className="grid grid-cols-[minmax(0,1fr)] gap-3 border-2 border-dashed border-ship-preview bg-paper-raised p-4 [overflow-wrap:anywhere]"
    >
      <h2 id={headingId} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <h3 className="font-medium">{t('dayPlan.proposed')}</h3>
      <ul aria-label={t('dayPlan.proposed')} className="grid gap-1">
        {proposal.stays.map((stay) => (
          <li key={stay.callId}>{t('board.stay', { vessel: name(stay.callId), berth: stay.berth, arrival: formatTime(stay.arrival) })}</li>
        ))}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 className="font-medium text-problem">{t('dayPlan.leftOut')}</h3>
          <ul aria-label={t('dayPlan.leftOut')} className="grid gap-1">
            {proposal.leftOut.map((callId) => (
              <li key={callId}>{name(callId)}</li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button disabled={day.busy || proposal.stays.length === 0} onClick={day.accept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" disabled={day.busy} onClick={day.discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
