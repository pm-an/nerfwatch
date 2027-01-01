import { useId, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';
import type { Proposal } from './proposal';

interface DayPlanViewProps {
  proposal: Proposal;
  isSaving: boolean;
  regionRef: RefObject<HTMLElement | null>;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ proposal, isSaving, regionRef, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const id = useId();
  const { stays, leftOut } = proposal;
  return (
    <section ref={regionRef} tabIndex={-1} aria-label={t('dayPlan.title')} className="grid gap-4 border border-ship-preview bg-paper-raised p-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="font-chart text-title leading-tight">{t('dayPlan.title')}</h2>
        <div className="flex flex-wrap gap-2">
          <Button disabled={isSaving || stays.length === 0} onClick={onAccept}>
            {t('dayPlan.accept')}
          </Button>
          <Button tone="quiet" onClick={onDiscard}>
            {t('dayPlan.discard')}
          </Button>
        </div>
      </div>
      <div>
        <h3 id={`${id}-stays`} className="font-chart text-lead">
          {t('dayPlan.proposed')}
        </h3>
        {stays.length === 0 ? <p>{t('dayPlan.empty')}</p> : null}
        <ul aria-labelledby={`${id}-stays`} className="mt-1 gap-x-8 sm:columns-2 xl:columns-3">
          {stays.map((stay) => (
            <li key={stay.callId} className="mb-1 break-inside-avoid border-l-4 border-ship-preview pl-2 [overflow-wrap:anywhere]">
              {t('board.stay', { vessel: stay.vesselName, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
            </li>
          ))}
        </ul>
      </div>
      {leftOut.length > 0 ? (
        <div>
          <h3 id={`${id}-left-out`} className="font-chart text-lead">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={`${id}-left-out`} className="mt-1 gap-x-8 sm:columns-2 xl:columns-3">
            {leftOut.map((call) => (
              <li key={call.id} className="mb-1 break-inside-avoid border-l-4 border-problem pl-2 [overflow-wrap:anywhere]">
                {call.vesselName}
              </li>
            ))}
          </ul>
        </div>
      ) : null}
    </section>
  );
}
