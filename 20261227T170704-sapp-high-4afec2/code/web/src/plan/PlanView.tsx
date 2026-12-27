import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { PanelView } from '../shared/PanelView';
import { formatMoment } from '../time/time';
import { ShipFactsView } from './ShipFactsView';
import type { PlanBehavior } from './usePlanBehavior';

type PlanViewProps = PlanBehavior & { onClose: () => void };

function FailureView({ failure }: Pick<PlanBehavior, 'failure'>) {
  const { t } = useTranslation();
  if (failure === null) {
    return null;
  }
  return (
    <Notice tone="problem">
      {failure.kind === 'broken' ? (
        <>
          <p>{t('plan.broken')}</p>
          <ul className="list-disc pl-5">
            {failure.violations.map((code) => <li key={code}>{t(`violations.${code}`, { defaultValue: code })}</li>)}
          </ul>
        </>
      ) : t(`plan.${failure.kind}`)}
    </Notice>
  );
}

function SuggestionView({ slot, hasSuggestionFailed, isSaving, acceptSuggestion, retrySuggestion }: PlanViewProps) {
  const { t } = useTranslation();
  if (hasSuggestionFailed) {
    return (
      <Notice tone="problem">
        <p className="mb-2">{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={retrySuggestion}>{t('board.retry')}</Button>
      </Notice>
    );
  }
  return (
    <div className="grid gap-2 border-l-4 border-ship-preview pl-3">
      <h3 className="text-note text-ink-soft">{t('plan.suggested')}</h3>
      {slot === undefined ? <p>{t('plan.searching')}</p> : null}
      {slot === null ? <p>{t('plan.noSlot')}</p> : null}
      {slot ? (
        <>
          <p className="font-semibold">{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(Date.parse(slot.arrival)) })}</p>
          <Button disabled={isSaving} onClick={acceptSuggestion}>{t('plan.accept')}</Button>
        </>
      ) : null}
    </div>
  );
}

function OwnPlanView({ berths, berth, arrival, hasBadTime, isSaving, changeBerth, changeArrival, submit }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid gap-3 border-t border-paper-edge pt-4"
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <h3 className="text-note text-ink-soft">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select {...control} value={berth} onChange={(event) => { changeBerth(event.target.value); }}>
            {berths.map((code) => <option key={code} value={code}>{code}</option>)}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={hasBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input {...control} type="text" autoComplete="off" value={arrival} onChange={(event) => { changeArrival(event.target.value); }} />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={isSaving}>{t('plan.save')}</Button>
    </form>
  );
}

export function PlanView(props: PlanViewProps) {
  const { heading, call, passable, failure, onClose } = props;
  const { t } = useTranslation();
  return (
    <PanelView title={t('plan.title', { vessel: call.vesselName })} heading={heading}>
      <FailureView failure={failure} />
      <SuggestionView {...props} />
      <ShipFactsView call={call} passable={passable} />
      <OwnPlanView {...props} />
      <Button tone="quiet" onClick={onClose}>{t('plan.close')}</Button>
    </PanelView>
  );
}
