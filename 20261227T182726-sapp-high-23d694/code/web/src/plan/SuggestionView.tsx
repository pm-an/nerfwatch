import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatMoment } from '../time/time';
import type { Slot } from './usePlanBehavior';

interface SuggestionViewProps {
  state: 'loading' | 'failed' | 'ready';
  slot: Slot | undefined;
  isSaving: boolean;
  onAccept: () => void;
  onRetry: () => void;
}

export function SuggestionView({ state, slot, isSaving, onAccept, onRetry }: SuggestionViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-2 border-l-4 border-ship-preview pl-3">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {state === 'loading' ? <p>{t('plan.suggesting')}</p> : null}
      {state === 'failed' ? (
        <>
          <p className="text-problem">{t('plan.suggestionFailed')}</p>
          <Button tone="quiet" onClick={onRetry}>
            {t('board.retry')}
          </Button>
        </>
      ) : null}
      {state === 'ready' && slot === undefined ? <p>{t('plan.noSlot')}</p> : null}
      {state === 'ready' && slot ? (
        <>
          <p className="font-chart text-lead">{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(slot.arrival) })}</p>
          <Button onClick={onAccept} disabled={isSaving}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}
