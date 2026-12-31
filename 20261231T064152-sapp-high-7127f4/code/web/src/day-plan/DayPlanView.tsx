import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { PanelView } from '../shared/PanelView';
import { formatMoment } from '../shared/time';
import type { Proposal } from './useDayPlanBehavior';

interface DayPlanViewProps {
  proposal: Proposal;
  isSaving: boolean;
  accept: () => void;
  discard: () => void;
}

export function DayPlanView({ proposal, isSaving, accept, discard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <PanelView title={t('dayPlan.title')} titleRef={focusOnce}>
      <div className="grid gap-6 md:grid-cols-[2fr_1fr]">
        <div className="grid content-start gap-2">
          <h3 id={proposedId} className="font-medium">
            {t('dayPlan.proposed')}
          </h3>
          {proposal.stays.length === 0 ? <p>{t('dayPlan.none')}</p> : null}
          <ol aria-labelledby={proposedId} className="grid gap-1">
            {proposal.stays.map((stay) => (
              <li key={stay.callId} className="border-l-4 border-ship-preview pl-3 wrap-anywhere">
                {t('board.stay', { vessel: stay.vesselName, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
              </li>
            ))}
          </ol>
        </div>
        {proposal.leftOut.length > 0 ? (
          <div className="grid content-start gap-2">
            <h3 id={leftOutId} className="font-medium">
              {t('dayPlan.leftOut')}
            </h3>
            <ul aria-labelledby={leftOutId} className="grid gap-1">
              {proposal.leftOut.map(({ id, vesselName }) => (
                <li key={id} className="border-l-4 border-problem pl-3 wrap-anywhere">
                  {vesselName}
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button onClick={accept} disabled={isSaving || proposal.stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={discard} disabled={isSaving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </PanelView>
  );
}

function focusOnce(title: HTMLHeadingElement | null) {
  title?.focus();
}
