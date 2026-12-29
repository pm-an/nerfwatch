import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatTime } from '../time/time';
import type { DayPlanModel } from './useDayPlanBehavior';

interface DayPlanViewProps {
  proposal: NonNullable<DayPlanModel['proposal']>;
  isSaving: boolean;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ proposal, isSaving, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <section aria-labelledby={titleId} className="grid gap-3 border-t-4 border-ship-preview bg-paper-raised p-4">
      <h2 id={titleId} className="font-chart text-lead font-semibold">
        {t('dayPlan.title')}
      </h2>
      <h3 id={proposedId} className="font-medium">
        {t('dayPlan.proposed')}
      </h3>
      <ul aria-labelledby={proposedId} className="grid gap-1">
        {proposal.stays.map((stay) => (
          <li key={stay.callId} className="border-l-4 border-ship-preview pl-3 wrap-anywhere">
            {t('board.stay', { vessel: stay.vesselName, berth: stay.berth, arrival: formatTime(stay.arrival) })}
          </li>
        ))}
        {proposal.stays.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1">
            {proposal.leftOut.map((call) => (
              <li key={call.callId} className="border-l-4 border-problem pl-3 wrap-anywhere">
                {call.vesselName}
              </li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-3">
        <Button disabled={isSaving || proposal.stays.length === 0} onClick={onAccept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={onDiscard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
