import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { PanelView } from '../shared/PanelView';
import type { DayPlanBehavior } from './useDayPlanBehavior';

interface DayPlanViewProps {
  proposal: NonNullable<DayPlanBehavior['proposal']>;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ proposal, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const proposedId = useId();
  const leftOutId = useId();
  const { stays, leftOut, canAccept } = proposal;
  return (
    <PanelView title={t('dayPlan.title')}>
      <div className="grid gap-6 sm:grid-cols-2">
        <div className="grid content-start gap-1">
          <h3 id={proposedId} className="font-medium">
            {t('dayPlan.proposed')}
          </h3>
          <ol aria-labelledby={proposedId} className="divide-y divide-paper-edge">
            {stays.map((stay) => (
              <li key={stay.id} className="py-1 wrap-anywhere">
                {t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: stay.arrival })}
              </li>
            ))}
          </ol>
          {stays.length === 0 ? <p>{t('dayPlan.nothing')}</p> : null}
        </div>
        {leftOut.length > 0 ? (
          <div className="grid content-start gap-1">
            <h3 id={leftOutId} className="font-medium">
              {t('dayPlan.leftOut')}
            </h3>
            <ul aria-labelledby={leftOutId} className="divide-y divide-paper-edge">
              {leftOut.map((vessel, index) => (
                <li key={index} className="py-1 wrap-anywhere">
                  {vessel}
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button onClick={onAccept} disabled={!canAccept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={onDiscard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </PanelView>
  );
}
