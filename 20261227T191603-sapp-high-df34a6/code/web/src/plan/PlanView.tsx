import type { SyntheticEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { momentText } from '../shared/time';
import type { PlanBehavior } from './usePlanBehavior';

type PlanState = Omit<PlanBehavior, 'region' | 'arrivalField'>;

function PlanProblem({ problem }: Pick<PlanState, 'problem'>) {
  const { t } = useTranslation();
  if (!problem) {
    return null;
  }
  return (
    <Notice tone="problem">
      {problem.kind === 'rejected' ? (
        <>
          <p>{t('plan.rejected')}</p>
          <ul className="list-disc pl-5">
            {problem.violations.map((code) => (
              <li key={code}>{t(`violations.${code}`, code)}</li>
            ))}
          </ul>
        </>
      ) : (
        t(`plan.${problem.kind}`)
      )}
    </Notice>
  );
}

function Suggestion({ slot, isSearching, hasNoSuggestion, isSaving, accept, searchAgain }: PlanState) {
  const { t } = useTranslation();
  if (isSearching) {
    return <p role="status">{t('plan.searching')}</p>;
  }
  if (hasNoSuggestion) {
    return (
      <Notice tone="problem">
        <p>{t('plan.noSuggestion')}</p>
        <Button tone="quiet" className="mt-2" onClick={searchAgain}>
          {t('plan.retry')}
        </Button>
      </Notice>
    );
  }
  if (!slot) {
    return <p>{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-3 border-l-4 border-ship-preview pl-3">
      <div>
        <h3 className="text-note text-ink-soft">{t('plan.suggested')}</h3>
        <p className="font-chart text-lead">
          {t('plan.suggestion', { berth: slot.berth, arrival: momentText(slot.arrival) })}
        </p>
      </div>
      <Button className="aria-disabled:opacity-60" aria-disabled={isSaving} onClick={accept}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function PassableWater({ windows }: Pick<PlanState, 'windows'>) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="text-note text-ink-soft">{t('plan.water')}</h3>
      {windows.length === 0 ? <p>{t('plan.noWater')}</p> : null}
      <ul>
        {windows.map((window) => (
          <li key={window.from}>
            {t('plan.window', { from: momentText(window.from), to: momentText(window.to) })}
          </li>
        ))}
      </ul>
    </div>
  );
}

function PlanForm({ berths, form, isArrivalWrong, isSaving, arrivalField, setBerth, setArrival, submit }: Omit<PlanBehavior, 'region'>) {
  const { t } = useTranslation();
  const send = (event: SyntheticEvent) => {
    event.preventDefault();
    submit();
  };
  return (
    <form className="grid gap-3" noValidate onSubmit={send}>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={form.berth}
            onChange={(event) => {
              setBerth(event.target.value);
            }}
          >
            {berths.map((berth) => (
              <option key={berth.code}>{berth.code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={isArrivalWrong ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            ref={arrivalField}
            type="text"
            autoComplete="off"
            value={form.arrival}
            onChange={(event) => {
              setArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" className="aria-disabled:opacity-60" aria-disabled={isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView({ region, arrivalField, ...plan }: PlanBehavior) {
  const { t } = useTranslation();
  const title = t('plan.title', { vessel: plan.call.vesselName });
  return (
    <section
      ref={region}
      tabIndex={-1}
      aria-label={title}
      className="appear grid gap-4 border border-ink-soft bg-paper-raised p-4"
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 className="min-w-0 font-chart text-lead wrap-anywhere">{title}</h2>
        <Button tone="quiet" onClick={plan.close}>
          {t('plan.close')}
        </Button>
      </div>
      <PlanProblem problem={plan.problem} />
      <Suggestion {...plan} />
      <PassableWater windows={plan.windows} />
      <PlanForm {...plan} arrivalField={arrivalField} />
    </section>
  );
}
