import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import type { PlanProblem, PlanViewProps } from './usePlanBehavior';

function ProblemView({ problem }: { problem: PlanProblem }) {
  const { t } = useTranslation();
  if (problem.kind !== 'rules') {
    return <Notice tone="problem">{t(problem.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')}</Notice>;
  }
  return (
    <Notice tone="problem">
      <ul className="grid gap-1">
        {problem.violations.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}

function SuggestionView({ suggestion, isSaving, acceptSuggestion, retrySuggestion }: PlanViewProps) {
  const { t } = useTranslation();
  const { slot, isLoading, isFailed } = suggestion;
  return (
    <div className="grid content-start justify-items-start gap-2">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {isLoading ? <Notice tone="progress">{t('plan.looking')}</Notice> : null}
      {isFailed ? (
        <>
          <Notice tone="problem">{t('plan.suggestionFailed')}</Notice>
          <Button tone="quiet" onClick={retrySuggestion}>
            {t('plan.retry')}
          </Button>
        </>
      ) : null}
      {slot === null ? <p>{t('plan.noSlot')}</p> : null}
      {slot ? (
        <>
          <p className="font-chart text-lead text-ship-preview">
            {t('plan.suggestion', { berth: slot.berth, arrival: formatTime(Date.parse(slot.arrival)) })}
          </p>
          <Button disabled={isSaving} onClick={acceptSuggestion}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}

function WaterView({ windows }: Pick<PlanViewProps, 'windows'>) {
  const { t } = useTranslation();
  return (
    <div className="grid content-start gap-2">
      <h3 className="font-medium">{t('plan.water')}</h3>
      {windows.length === 0 ? <p>{t('plan.never')}</p> : null}
      <ul className="grid gap-1 border-l-4 border-water-deep pl-3">
        {windows.map(({ from, to }) => (
          <li key={from}>{t('plan.window', { from: formatTime(from), to: formatTime(to) })}</li>
        ))}
      </ul>
    </div>
  );
}

function EntryView(plan: PlanViewProps) {
  const { t } = useTranslation();
  const { berths, berth, arrival, isBadTime, isSaving, enterBerth, enterArrival, saveEntry } = plan;
  return (
    <form
      noValidate
      className="grid content-start gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        saveEntry();
      }}
    >
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={berth}
            onChange={(event) => {
              enterBerth(event.target.value);
            }}
          >
            {berths.map(({ code }) => (
              <option key={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={isBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={arrival}
            onChange={(event) => {
              enterArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

function MissingView({ problem, close }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid justify-items-start gap-3">
      {problem ? <ProblemView problem={problem} /> : null}
      <p>{t('plan.missing')}</p>
      <Button tone="quiet" onClick={close}>
        {t('plan.close')}
      </Button>
    </div>
  );
}

export function PlanView(plan: PlanViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  const { call, heading, problem, close } = plan;
  if (!call) {
    return <MissingView {...plan} />;
  }
  const isPlanned = call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null;
  return (
    <section aria-labelledby={headingId} className="surfacing grid gap-4 rounded-chart border border-ink bg-paper-raised p-4">
      <header className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h2 id={headingId} ref={heading} tabIndex={-1} className="font-chart text-title wrap-anywhere">
            {t('plan.title', { vessel: call.vesselName })}
          </h2>
          {isPlanned ? (
            <p className="text-ink-soft">
              {t('plan.planned', { berth: call.plannedBerth, arrival: formatTime(Date.parse(call.plannedArrival ?? '')) })}
            </p>
          ) : null}
        </div>
        <Button tone="quiet" onClick={close}>
          {t('plan.close')}
        </Button>
      </header>
      {problem ? <ProblemView problem={problem} /> : null}
      <div className="grid gap-6 md:grid-cols-3">
        <SuggestionView {...plan} />
        <WaterView windows={plan.windows} />
        <EntryView {...plan} />
      </div>
    </section>
  );
}
