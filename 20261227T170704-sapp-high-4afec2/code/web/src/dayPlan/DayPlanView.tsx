import { useId, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { PanelView } from '../shared/PanelView';
import { formatMoment } from '../time/time';
import type { DayPlanBehavior } from './useDayPlanBehavior';

interface DayPlanViewProps extends Pick<DayPlanBehavior, 'canAccept' | 'canDiscard' | 'accept' | 'discard'> {
  proposal: NonNullable<DayPlanBehavior['proposal']>;
  heading: RefObject<HTMLHeadingElement | null>;
}

export function DayPlanView({ proposal, heading, canAccept, canDiscard, accept, discard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const ids = { stays: useId(), leftOut: useId() };
  const nameOf = (vessel: string | undefined) => vessel ?? t('dayPlan.unknownShip');
  return (
    <PanelView title={t('dayPlan.title')} heading={heading}>
      <div className="grid gap-1 border-l-4 border-ship-preview pl-3">
        <h3 id={ids.stays} className="text-note text-ink-soft">{t('dayPlan.proposed')}</h3>
        {proposal.stays.length === 0 ? <p>{t('dayPlan.nothing')}</p> : null}
        <ul aria-labelledby={ids.stays} className="grid gap-1">
          {proposal.stays.map(({ callId, vessel, berth, arrival }) => (
            <li key={callId} className="wrap-anywhere">{t('board.stay', { vessel: nameOf(vessel), berth, arrival: formatMoment(arrival) })}</li>
          ))}
        </ul>
      </div>
      {proposal.leftOut.length > 0 ? (
        <div className="grid gap-1 border-l-4 border-problem pl-3">
          <h3 id={ids.leftOut} className="text-note text-ink-soft">{t('dayPlan.leftOut')}</h3>
          <ul aria-labelledby={ids.leftOut} className="grid gap-1">
            {proposal.leftOut.map(({ callId, vessel }) => <li key={callId} className="wrap-anywhere">{nameOf(vessel)}</li>)}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button disabled={!canAccept} onClick={accept}>{t('dayPlan.accept')}</Button>
        <Button tone="quiet" disabled={!canDiscard} onClick={discard}>{t('dayPlan.discard')}</Button>
      </div>
    </PanelView>
  );
}
