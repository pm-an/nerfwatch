import { useId, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatMoment } from '../time/time';
import type { ProposedStay } from './useDayPlanBehavior';

export interface DayPlanViewProps {
  region: RefObject<HTMLElement | null>;
  stays: readonly ProposedStay[];
  leftOut: readonly { callId: string; vessel: string | undefined }[];
  isSaving: boolean;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ region, stays, leftOut, isSaving, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const [titleId, proposedId, leftOutId] = [useId(), useId(), useId()];
  const nameOf = (vessel: string | undefined) => vessel ?? t('dayPlan.unknownShip');
  return (
    <section ref={region} tabIndex={-1} aria-labelledby={titleId} className="grid gap-4 border-2 border-dashed border-ship-preview bg-paper-raised p-4">
      <h2 id={titleId} className="font-chart text-lead">
        {t('dayPlan.title')}
      </h2>
      <div>
        <h3 id={proposedId} className="font-medium">
          {t('dayPlan.proposed')}
        </h3>
        {stays.length === 0 ? <p>{t('dayPlan.noneFits')}</p> : null}
        <ol aria-labelledby={proposedId} className="grid gap-1">
          {stays.map(({ callId, vessel, berth, arrival }) => (
            <li key={callId} className="border-l-4 border-ship-preview pl-2 wrap-anywhere">
              {t('board.stay', { vessel: nameOf(vessel), berth, arrival: formatMoment(arrival) })}
            </li>
          ))}
        </ol>
      </div>
      {leftOut.length > 0 ? (
        <div>
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1">
            {leftOut.map(({ callId, vessel }) => (
              <li key={callId} className="border-l-4 border-problem pl-2 wrap-anywhere">
                {nameOf(vessel)}
              </li>
            ))}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-3">
        <Button onClick={onAccept} disabled={isSaving || stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={onDiscard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
