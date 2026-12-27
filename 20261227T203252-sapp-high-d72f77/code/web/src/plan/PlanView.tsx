import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { CallFactsView } from '../calls/CallFactsView';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatClock, formatMoment } from '../time';
import type { PlanBehavior } from './usePlanBehavior';

function CurrentPlanView({ call }: Pick<PlanBehavior, 'call'>) {
  const { t } = useTranslation();
  const slot = { berth: call.plannedBerth, arrival: call.plannedArrival ? formatMoment(call.plannedArrival) : '' };
  return (
    <p className="font-medium">
      {call.status === 'Planned' ? t('plan.planned', slot) : null}
      {call.status === 'Waiting' ? t('plan.waiting') : null}
      {call.status === 'NeedsReplan' ? t('plan.replan', slot) : null}
      {call.status === 'Cancelled' ? t('plan.cancelled') : null}
    </p>
  );
}

function WindowsView({ windows }: Pick<PlanBehavior, 'windows'>) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-chart text-lead">{t('plan.windows')}</h3>
      {windows.length === 0 ? <p>{t('plan.noWindows')}</p> : null}
      <ul className="text-note">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatMoment(window.from), to: formatClock(window.to) })}</li>
        ))}
      </ul>
    </div>
  );
}

type PartProps = Omit<PlanBehavior, 'focusHeading'>;

function SuggestionView({ slot, suggestionState, retrySuggestion, acceptSuggestion, saving }: PartProps) {
  const { t } = useTranslation();
  return (
    <div className="grid justify-items-start gap-2 border-l-4 border-dashed border-ship-preview pl-3">
      <h3 className="font-chart text-lead">{t('plan.suggested')}</h3>
      {suggestionState === 'loading' ? <Notice tone="progress">{t('plan.looking')}</Notice> : null}
      {suggestionState === 'failed' ? (
        <>
          <Notice tone="problem">{t('plan.suggestionFailed')}</Notice>
          <Button tone="quiet" onClick={retrySuggestion}>
            {t('board.retry')}
          </Button>
        </>
      ) : null}
      {suggestionState === 'ready' && !slot ? <p>{t('plan.noSlot')}</p> : null}
      {slot ? (
        <>
          <p className="text-lead">{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(slot.arrival) })}</p>
          <Button onClick={acceptSuggestion} disabled={saving}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}

function FailureView({ failure }: Pick<PlanBehavior, 'failure'>) {
  const { t } = useTranslation();
  if (!failure) {
    return null;
  }
  return (
    <Notice tone="problem">
      {failure.kind === 'rules' ? (
        <ul className="list-inside list-disc">
          {failure.violations.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(failure.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')
      )}
    </Notice>
  );
}

function PlanFormView({ berths, berth, setBerth, arrival, setArrival, badTime, submit, saving }: PartProps) {
  const { t } = useTranslation();
  return (
    <form className="grid gap-3" onSubmit={submit} noValidate>
      <h3 className="font-chart text-lead">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={berth}
            onChange={(event) => {
              setBerth(event.target.value);
            }}
          >
            {berths.map((option) => (
              <option key={option.code} value={option.code}>
                {option.code}
              </option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={badTime ? t('plan.badTime') : undefined}>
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
      <Button type="submit" disabled={saving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView({ focusHeading, ...props }: PlanBehavior) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section aria-labelledby={headingId} className="panel grid gap-4 border border-ink-soft bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 id={headingId} ref={focusHeading} tabIndex={-1} className="min-w-0 font-chart text-title [overflow-wrap:anywhere]">
          {t('plan.title', { vessel: props.call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={props.close}>
          {t('plan.close')}
        </Button>
      </div>
      <CallFactsView call={props.call} />
      <CurrentPlanView call={props.call} />
      <WindowsView windows={props.windows} />
      <SuggestionView {...props} />
      <FailureView failure={props.failure} />
      <PlanFormView {...props} />
    </section>
  );
}
