import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { usePlanBehavior } from './usePlanBehavior';

export function SlotView({ plan }: { plan: ReturnType<typeof usePlanBehavior> }) {
  const { t } = useTranslation();
  if (plan.slot === undefined) {
    return plan.suggestionFailed ? (
      <Notice tone="problem">
        <p>{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={plan.retrySuggestion}>{t('board.retry')}</Button>
      </Notice>
    ) : (
      <Notice tone="progress">{t('plan.finding')}</Notice>
    );
  }
  if (plan.slot === null) {
    return <p>{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-2 border-2 border-ship-preview p-3">
      <p className="font-chart text-lead font-bold">
        {t('plan.suggestion', { berth: plan.slot.berth, arrival: formatMoment(Date.parse(plan.slot.arrival)) })}
      </p>
      <Button onClick={plan.accept} disabled={plan.saving}>{t('plan.accept')}</Button>
    </div>
  );
}
