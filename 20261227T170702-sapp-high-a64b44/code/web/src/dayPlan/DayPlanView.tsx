import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { PanelView } from '../shared/PanelView';
import { formatTime } from '../shared/time';
import type { Proposal } from './useDayPlanBehavior';

interface DayPlanViewProps {
  proposal: Proposal;
  isSaving: boolean;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ proposal, isSaving, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const id = useId();
  const { stays, leftOut } = proposal;
  return (
    <PanelView title={t('dayPlan.title')}>
      <div className="grid gap-1">
        <h3 id={`${id}-proposed`} className="text-note text-ink-soft">
          {t('dayPlan.proposed')}
        </h3>
        {stays.length === 0 ? <p>{t('dayPlan.none')}</p> : null}
        <ul aria-labelledby={`${id}-proposed`} className="grid gap-1">
          {stays.map(({ callId, vessel, berth, arrival }) => (
            <li key={callId} className="border-l-4 border-ship-preview pl-3 wrap-anywhere">
              {t('board.stay', { vessel, berth, arrival: formatTime(arrival) })}
            </li>
          ))}
        </ul>
      </div>
      {leftOut.length > 0 ? (
        <div className="grid gap-1">
          <h3 id={`${id}-leftOut`} className="text-note text-ink-soft">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={`${id}-leftOut`} className="grid gap-1">
            {leftOut.map((vessel, index) => (
              <li key={`${vessel}-${index}`} className="border-l-4 border-problem pl-3 wrap-anywhere">
                {vessel}
              </li>
            ))}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button onClick={onAccept} disabled={isSaving || stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={onDiscard} disabled={isSaving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </PanelView>
  );
}
