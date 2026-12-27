import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatTime } from '../time';
import { SaveFailureView } from './SaveFailureView';
import type { PlanModel } from './usePlanBehavior';

/** Declared here so that it stays the same function, and takes the focus only when the panel opens. */
const focusOnOpen = (heading: HTMLHeadingElement | null) => {
  heading?.focus();
};

function SuggestionView({ model }: { model: PlanModel }) {
  const { t } = useTranslation();
  const { data, isError, refetch } = model.suggestion;
  if (isError) {
    return (
      <Notice tone="problem">
        <p>{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={() => void refetch()}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }
  if (!data) {
    return <Notice tone="progress">{t('plan.looking')}</Notice>;
  }
  if (!data.slot) {
    return <p>{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-2 border-2 border-dotted border-ship-preview p-2">
      <p className="font-chart text-lead">
        {t('plan.suggestion', { berth: data.slot.berth, arrival: formatTime(Date.parse(data.slot.arrival)) })}
      </p>
      <Button disabled={model.saving} onClick={model.acceptSuggestion}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function WindowsView({ windows }: { windows: PlanModel['windows'] }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-medium">{t('plan.water')}</h3>
      {windows.length === 0 ? <p className="text-note">{t('plan.noWindow')}</p> : null}
      <ul className="text-note">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatTime(window.from), to: formatTime(window.to) })}</li>
        ))}
      </ul>
    </div>
  );
}

function PlanFormView({ model }: { model: PlanModel }) {
  const { t } = useTranslation();
  return (
    <form noValidate className="grid gap-2" onSubmit={model.submitForm}>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={model.berth}
            onChange={(event) => {
              model.setBerth(event.target.value);
            }}
          >
            {model.berths.map((code) => (
              <option key={code} value={code}>
                {code}
              </option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={model.badTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={model.arrival}
            onChange={(event) => {
              model.setArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={model.saving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView({ model, onClose }: { model: PlanModel; onClose: () => void }) {
  const { t } = useTranslation();
  const title = t('plan.title', { vessel: model.call.vesselName });
  const { plannedBerth, plannedArrival, status } = model.call;
  return (
    <section aria-label={title} className="grid gap-3 rounded-chart border-2 border-ship bg-paper-raised p-3">
      <h2 ref={focusOnOpen} tabIndex={-1} className="font-chart text-title leading-tight wrap-anywhere">
        {title}
      </h2>
      {plannedBerth !== null && plannedArrival !== null && status !== 'Cancelled' ? (
        <p>
          {t(status === 'Planned' ? 'plan.current' : 'plan.previous', {
            berth: plannedBerth,
            arrival: formatTime(Date.parse(plannedArrival)),
          })}
        </p>
      ) : null}
      {model.failure ? <SaveFailureView failure={model.failure} /> : null}
      {model.saved ? <Notice tone="progress">{t('plan.saved')}</Notice> : null}
      <SuggestionView model={model} />
      <WindowsView windows={model.windows} />
      <PlanFormView model={model} />
      <Button tone="quiet" onClick={onClose}>
        {t('plan.close')}
      </Button>
    </section>
  );
}
