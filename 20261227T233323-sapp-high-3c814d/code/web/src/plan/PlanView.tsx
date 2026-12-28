import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatStamp } from '../harbour/time';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { PlanFailureView } from './PlanFailureView';
import type { usePlanBehavior } from './usePlanBehavior';

type PlanViewProps = Omit<ReturnType<typeof usePlanBehavior>, 'headingRef'> & { headingRef: Ref<HTMLHeadingElement>; call: CallResponse };

function SuggestionView({ suggestion, saving, accept }: Pick<PlanViewProps, 'suggestion' | 'saving' | 'accept'>) {
  const { t } = useTranslation();
  if (suggestion.loading) {
    return <Notice tone="progress">{t('plan.searching')}</Notice>;
  }

  if (suggestion.failed) {
    return (
      <Notice tone="problem">
        <p>{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={suggestion.retry}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }

  return suggestion.slot ? (
    <div className="grid gap-2 border-l-4 border-ship-preview pl-3">
      <p className="font-chart text-lead">
        {t('plan.suggestion', { berth: suggestion.slot.berth, arrival: formatStamp(t, suggestion.slot.arrival) })}
      </p>
      <Button onClick={accept} disabled={saving}>
        {t('plan.accept')}
      </Button>
    </div>
  ) : (
    <p className="border-l-4 border-problem pl-3">{t('plan.noSlot')}</p>
  );
}

function WindowsView({ windows }: Pick<PlanViewProps, 'windows'>) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="text-note">
      <h3 id={titleId} className="font-medium">
        {t('plan.windows')}
      </h3>
      <ul aria-labelledby={titleId}>
        {windows.length === 0 ? <li>{t('plan.noWindow')}</li> : null}
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatStamp(t, window.from), to: formatStamp(t, window.to) })}</li>
        ))}
      </ul>
    </div>
  );
}

type PlanFormProps = Pick<
  PlanViewProps,
  'berths' | 'berth' | 'setBerth' | 'arrival' | 'setArrival' | 'badFormat' | 'saving' | 'submit'
>;

function PlanFormView({ berths, berth, setBerth, arrival, setArrival, badFormat, saving, submit }: PlanFormProps) {
  const { t } = useTranslation();
  return (
    <form onSubmit={submit} className="grid gap-3" noValidate>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={berth}
            onChange={(event) => {
              setBerth(event.target.value);
            }}
          >
            {berths.map((code) => (
              <option key={code} value={code}>
                {code}
              </option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={badFormat ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={arrival}
            onChange={(event) => {
              setArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={saving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView({ headingRef, ...props }: PlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const { call, failure } = props;
  return (
    <section aria-labelledby={titleId} className="grid gap-3 rounded-chart border border-ink bg-paper-raised p-3">
      <div>
        <h2 id={titleId} ref={headingRef} tabIndex={-1} className="font-chart text-title wrap-anywhere">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <p className="text-note text-ink-soft">
          {t('plan.facts', { length: call.length, draught: call.draught, hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}
        </p>
      </div>
      <WindowsView windows={props.windows} />
      <SuggestionView suggestion={props.suggestion} saving={props.saving} accept={props.accept} />
      <PlanFormView {...props} />
      {failure ? <PlanFailureView failure={failure} /> : null}
    </section>
  );
}
