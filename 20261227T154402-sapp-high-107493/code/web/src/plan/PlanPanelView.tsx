import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time';
import { CallFactsView } from './CallFactsView';
import { PlanProblemView } from './PlanProblemView';
import type { PlanPanelModel } from './usePlanPanelBehavior';

const panel = 'grid grid-cols-[minmax(0,1fr)] gap-3 rounded-chart border border-ink bg-paper-raised p-4';

function SuggestionView({ suggestion, saving, accept }: Pick<PlanPanelModel, 'suggestion' | 'saving' | 'accept'>) {
  const { t } = useTranslation();
  if (suggestion.loading) {
    return <p className="text-ink-soft">{t('plan.searching')}</p>;
  }

  if (suggestion.failed) {
    return (
      <Notice tone="problem">
        <p className="mb-2">{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={suggestion.retry}>{t('board.retry')}</Button>
      </Notice>
    );
  }

  return suggestion.slot ? (
    <div className="grid gap-2 border-2 border-dashed border-ship-preview p-3">
      <p className="font-chart text-lead font-semibold">
        {t('plan.suggestion', { berth: suggestion.slot.berth, arrival: formatMoment(Date.parse(suggestion.slot.arrival)) })}
      </p>
      <Button onClick={accept} disabled={saving || suggestion.stale}>{t('plan.accept')}</Button>
    </div>
  ) : (
    <p className="font-semibold">{t('plan.noSlot')}</p>
  );
}

function PlanFormView({ form, berths, saving }: Pick<PlanPanelModel, 'form' | 'berths' | 'saving'>) {
  const { t } = useTranslation();
  return (
    <form noValidate onSubmit={form.submit} className="grid grid-cols-[minmax(0,1fr)] gap-2 border-t border-paper-edge pt-3">
      <Field label={t('plan.berth')}>
        {(control) => (
          <select {...control} value={form.berth} onChange={(event) => { form.setBerth(event.target.value); }}>
            {berths.map((code) => (
              <option key={code} value={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={form.badTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input {...control} type="text" autoComplete="off" value={form.arrival} onChange={(event) => { form.setArrival(event.target.value); }} />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={saving}>{t('plan.save')}</Button>
    </form>
  );
}

export function PlanPanelView(model: PlanPanelModel) {
  const { t } = useTranslation();
  const titleId = useId();
  const { call } = model;
  const close = <Button tone="quiet" onClick={model.onClose}>{t('plan.close')}</Button>;
  if (!call) {
    return (
      <div className={panel}>
        <PlanProblemView problem={model.problem} />
        <p>{t('plan.gone')}</p>
        {close}
      </div>
    );
  }

  return (
    <section aria-labelledby={titleId} className={panel}>
      <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="font-chart text-title leading-tight wrap-anywhere">
        {t('plan.title', { vessel: call.vesselName })}
      </h2>
      <PlanProblemView problem={model.problem} />
      <CallFactsView call={call} windows={model.windows} />
      <SuggestionView suggestion={model.suggestion} saving={model.saving} accept={model.accept} />
      <PlanFormView form={model.form} berths={model.berths} saving={model.saving} />
      {close}
    </section>
  );
}
