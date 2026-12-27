import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { momentText } from '../shared/time';
import type { DayPlanBehavior, Proposal } from './useDayPlanBehavior';

type DayPlanViewProps = Pick<DayPlanBehavior, 'isSaving' | 'accept' | 'discard'> & { proposal: Proposal };

export function DayPlanView({ proposal, isSaving, accept, discard }: DayPlanViewProps) {
  const { t } = useTranslation();
  return (
    <section
      aria-label={t('dayPlan.title')}
      className="appear grid gap-4 border border-ship-preview bg-paper-raised p-4"
    >
      <h2 className="font-chart text-lead">{t('dayPlan.title')}</h2>
      <div className="grid gap-1">
        <h3 className="text-note text-ink-soft">{t('dayPlan.proposed')}</h3>
        <ul aria-label={t('dayPlan.proposed')} className="grid gap-1">
          {proposal.ships.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
          {proposal.ships.map(({ callId, vessel, berth, arrival }) => (
            <li key={callId} className="border-l-4 border-ship-preview pl-3 wrap-anywhere">
              {t('board.stay', { vessel, berth, arrival: momentText(arrival) })}
            </li>
          ))}
        </ul>
      </div>
      {proposal.leftOut.length > 0 ? (
        <div className="grid gap-1">
          <h3 className="text-note text-ink-soft">{t('dayPlan.leftOut')}</h3>
          <ul aria-label={t('dayPlan.leftOut')} className="grid gap-1">
            {proposal.leftOut.map(({ callId, vessel }) => (
              <li key={callId} className="border-l-4 border-problem pl-3 wrap-anywhere">
                {vessel}
              </li>
            ))}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button
          className="aria-disabled:opacity-60"
          disabled={proposal.plan.stays.length === 0}
          aria-disabled={isSaving}
          onClick={accept}
        >
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
