import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { PanelView } from '../shared/PanelView';
import { formatTime } from '../shared/time';
import type { DayPlanProps } from './useDayPlanBehavior';

export function DayPlanView({ stays, leftOut, canAccept, isSaving, onAccept, onDiscard }: DayPlanProps) {
  const { t } = useTranslation();
  const staysId = useId();
  const leftOutId = useId();
  return (
    <PanelView title={t('dayPlan.title')}>
      <div className="grid gap-1">
        <h3 id={staysId} className="font-medium">
          {t('dayPlan.proposed')}
        </h3>
        <ul aria-labelledby={staysId} className="grid gap-1 border-l-4 border-ship-preview pl-3 wrap-anywhere">
          {stays.map(({ callId, vessel, berth, arrival }) => (
            <li key={callId}>{t('board.stay', { vessel, berth, arrival: formatTime(arrival) })}</li>
          ))}
        </ul>
        {stays.length === 0 ? <p>{t('dayPlan.nothingFits')}</p> : null}
      </div>
      {leftOut.length > 0 ? (
        <div className="grid gap-1">
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1 border-l-4 border-problem pl-3 wrap-anywhere">
            {leftOut.map((call) => (
              <li key={call.id}>{call.vesselName}</li>
            ))}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button disabled={!canAccept} onClick={onAccept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" disabled={isSaving} onClick={onDiscard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </PanelView>
  );
}
