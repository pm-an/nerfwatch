import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import type { PlanProblem, usePlanBehavior } from './usePlanBehavior';

type PlanViewProps = ReturnType<typeof usePlanBehavior>;

function Problem({ problem }: { problem: PlanProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'violations' ? (
        <ul className="grid gap-1">
          {problem.codes.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(`plan.${problem.kind}`)
      )}
    </Notice>
  );
}

function Ship({ call, requested, stayHours, present, isOnBoard, windows }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid content-start gap-1">
      <p>{t('plan.ship', { length: call.length, draught: call.draught })}</p>
      {call.needsShorePower ? <p>{t('plan.power')}</p> : null}
      <p>{t('plan.stay', { hours: stayHours, arrival: requested })}</p>
      <p>{t('calls.priority', { priority: call.priority })}</p>
      {present ? <p className="font-medium">{t(call.status === 'Planned' ? 'plan.planned' : 'plan.lost', present)}</p> : null}
      {isOnBoard ? null : <p className="text-problem">{t('plan.missing')}</p>}
      <h3 className="mt-3 font-medium">{t('plan.water')}</h3>
      {windows.length === 0 ? <p>{t('plan.noWater')}</p> : null}
      <ul className="grid gap-1">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', window)}</li>
        ))}
      </ul>
    </div>
  );
}

function Suggestion({ suggestion, isSaving, onAccept }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid content-start justify-items-start gap-3">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {suggestion.isLoading ? <p className="text-ink-soft">{t('plan.searching')}</p> : null}
      {suggestion.isFailed ? <p className="text-problem">{t('plan.noSuggestion')}</p> : null}
      {suggestion.slot === null ? <p>{t('plan.noSlot')}</p> : null}
      {suggestion.slot ? (
        <>
          <p className="font-chart text-lead">{t('plan.suggestion', suggestion.slot)}</p>
          <Button onClick={onAccept} disabled={isSaving}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}

function OwnChoice({ berthCodes, choice, isTimeWrong, isSaving, onBerthChange, onArrivalChange, onSave }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid content-start gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        onSave();
      }}
    >
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={choice.berth}
            onChange={(event) => {
              onBerthChange(event.target.value);
            }}
          >
            {berthCodes.map((code) => (
              <option key={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={isTimeWrong ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={choice.arrival}
            onChange={(event) => {
              onArrivalChange(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={isSaving} className="justify-self-start">
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView(props: PlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const { heading, call, problem, onClose } = props;
  return (
    <section aria-labelledby={titleId} className="grid gap-4 border-t-4 border-double border-ink bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-4">
        <h2 id={titleId} ref={heading} tabIndex={-1} className="min-w-0 font-chart text-lead wrap-anywhere">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      {problem ? <Problem problem={problem} /> : null}
      <div className="grid gap-6 md:grid-cols-3">
        <Ship {...props} />
        <Suggestion {...props} />
        <OwnChoice {...props} />
      </div>
    </section>
  );
}
