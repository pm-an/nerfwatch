import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatTime, parseTime } from '../shared/time';
import type { PlanModel, SaveProblem } from './usePlanBehavior';

function ProblemView({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  if (problem.kind !== 'rules') {
    return <Notice tone="problem">{t(`plan.${problem.kind}`)}</Notice>;
  }
  return (
    <Notice tone="problem">
      <ul className="list-inside list-disc">
        {problem.codes.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}

function FactsView({ call, planned }: Pick<PlanModel, 'call' | 'planned'>) {
  const { t } = useTranslation();
  const slot = planned === undefined ? undefined : { berth: call.plannedBerth, arrival: formatTime(planned) };
  return (
    <div className="text-note">
      <p>{t('plan.vessel', { length: call.length, draught: call.draught })}</p>
      {call.needsShorePower ? <p>{t('plan.needsPower')}</p> : null}
      <p>{t('calls.priority', { priority: call.priority })}</p>
      <p>{t('calls.requested', { time: formatTime(parseTime(call.requestedArrival) ?? 0) })}</p>
      <p>{t('calls.stayLength', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</p>
      <p className="font-semibold">
        {slot ? t(call.status === 'Planned' ? 'plan.planned' : 'plan.outdated', slot) : t('plan.unplanned')}
      </p>
    </div>
  );
}

function WaterView({ windows }: Pick<PlanModel, 'windows'>) {
  const { t } = useTranslation();
  return (
    <div className="border-l-4 border-water-deep pl-3">
      <h3 className="font-chart font-bold">{t('plan.water')}</h3>
      <ul className="text-note">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatTime(window.from), to: formatTime(window.to) })}</li>
        ))}
        {windows.length === 0 ? <li>{t('plan.noWater')}</li> : null}
      </ul>
    </div>
  );
}

function SuggestionView({ suggestion, saving, accept }: Pick<PlanModel, 'suggestion' | 'saving' | 'accept'>) {
  const { t } = useTranslation();
  const { slot, failed, retry } = suggestion;
  if (failed) {
    return (
      <Notice tone="problem">
        <p>{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={retry}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }
  if (slot === undefined) {
    return <Notice tone="progress">{t('plan.suggesting')}</Notice>;
  }
  if (slot === null) {
    return <p className="font-semibold">{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-2 border-l-4 border-ship-preview pl-3">
      <h3 className="font-chart font-bold">{t('plan.slotTitle')}</h3>
      <p className="text-lead">{t('plan.suggestion', { berth: slot.berth, arrival: formatTime(parseTime(slot.arrival) ?? 0) })}</p>
      <Button onClick={accept} disabled={saving}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function FormView({ form, berths, saving }: Pick<PlanModel, 'form' | 'berths' | 'saving'>) {
  const { t } = useTranslation();
  return (
    <form className="grid gap-2" onSubmit={form.submit} noValidate>
      <h3 className="font-chart font-bold">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={form.berth}
            onChange={(event) => {
              form.setBerth(event.target.value);
            }}
          >
            {berths.map((berth) => (
              <option key={berth.code} value={berth.code}>
                {berth.code}
              </option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={form.badTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={form.arrival}
            onChange={(event) => {
              form.setArrival(event.target.value);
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

export function PlanView(model: PlanModel) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section aria-labelledby={titleId} className="grid gap-3 rounded-chart border-2 border-ink bg-paper-raised p-3 wrap-anywhere">
      <div className="flex items-start justify-between gap-2">
        <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="min-w-0 font-chart text-lead font-bold">
          {t('plan.title', { vessel: model.call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={model.onClose}>
          {t('plan.close')}
        </Button>
      </div>
      {model.problem ? <ProblemView problem={model.problem} /> : null}
      {model.pending ? <Notice tone="progress">{t('plan.saving')}</Notice> : null}
      {model.gone ? (
        <p>{t('plan.gone')}</p>
      ) : (
        <>
          <FactsView {...model} />
          <WaterView {...model} />
          <SuggestionView {...model} />
          <FormView {...model} />
        </>
      )}
    </section>
  );
}
