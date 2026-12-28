import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Stay } from '../chart/layout';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';

interface DayPlanViewProps {
  stays: readonly Stay[];
  leftOut: readonly { id: string; vesselName: string }[];
  isSaving: boolean;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ stays, leftOut, isSaving, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const id = useId();
  return (
    <section aria-labelledby={id} className="surface grid gap-4 border-2 border-dashed border-ship-preview bg-paper-raised p-4">
      <h2 id={id} className="font-chart text-lead">
        {t('dayPlan.title')}
      </h2>
      <div>
        <h3 id={`${id}-proposed`} className="font-medium">
          {t('dayPlan.proposed')}
        </h3>
        <ul aria-labelledby={`${id}-proposed`} className="divide-y divide-paper-edge">
          {stays.length === 0 ? <li>{t('calls.empty')}</li> : null}
          {stays.map((stay) => (
            <li key={stay.callId} className="py-1 wrap-anywhere">
              {t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
            </li>
          ))}
        </ul>
      </div>
      {leftOut.length > 0 ? (
        <div>
          <h3 id={`${id}-left-out`} className="font-medium text-problem">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={`${id}-left-out`}>
            {leftOut.map((call) => (
              <li key={call.id} className="wrap-anywhere">
                {call.vesselName}
              </li>
            ))}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button disabled={stays.length === 0} aria-disabled={isSaving} onClick={onAccept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" aria-disabled={isSaving} onClick={onDiscard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
