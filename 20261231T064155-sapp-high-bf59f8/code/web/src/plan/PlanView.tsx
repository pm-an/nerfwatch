import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { focusOnMount } from '../shared/focusOnMount';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { PlanModel, SaveProblem } from './usePlanBehavior';

interface PlanViewProps {
  call: Call;
  gone: boolean;
  berths: readonly Berth[];
  model: PlanModel;
  onClose: () => void;
}

function Facts({ call }: { call: Call }) {
  const { t } = useTranslation();
  const facts: [label: string, value: string][] = [
    ['plan.status', t(`status.${call.status}`)],
    ['plan.priority', String(call.priority)],
    ['plan.requested', formatMoment(Date.parse(call.requestedArrival))],
    ['plan.stay', t('plan.duration', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })],
    ['plan.length', t('plan.metres', { value: call.length })],
    ['plan.draught', t('plan.metres', { value: call.draught })],
    ...(call.plannedBerth !== null && call.plannedArrival !== null
      ? [['plan.planned', t('plan.plannedAt', { berth: call.plannedBerth, arrival: formatMoment(Date.parse(call.plannedArrival)) })] as [string, string]]
      : []),
  ];

  return (
    <div className="grid gap-1">
      <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-4">
        {facts.map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="text-ink-soft">{t(label)}</dt>
            <dd>{value}</dd>
          </div>
        ))}
      </dl>
      {call.needsShorePower ? <p>{t('plan.shorePower')}</p> : null}
    </div>
  );
}

function Suggestion({ model, gone }: { model: PlanModel; gone: boolean }) {
  const { t } = useTranslation();
  const { loading, failed, slot, retry } = model.suggestion;
  return (
    <div className="grid gap-2">
      <h3 className="font-chart font-semibold">{t('plan.suggestionTitle')}</h3>
      {loading ? <Notice tone="progress">{t('plan.searching')}</Notice> : null}
      {failed ? (
        <Notice tone="problem">
          <p>{t('plan.suggestionFailed')}</p>
          <Button tone="quiet" onClick={retry}>
            {t('board.retry')}
          </Button>
        </Notice>
      ) : null}
      {!loading && !failed && !slot ? <p>{t('plan.noSlot')}</p> : null}
      {slot ? (
        <div className="grid gap-2 border-2 border-dashed border-ship-preview p-3">
          <p className="text-lead text-ship-preview">{t('plan.suggestion', slot)}</p>
          <Button disabled={model.saving || gone} onClick={model.accept}>
            {t('plan.accept')}
          </Button>
        </div>
      ) : null}
    </div>
  );
}

function Problem({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'violations' ? (
        <ul className="list-disc pl-4">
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

export function PlanView({ call, gone, berths, model, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  const { windows } = model;
  return (
    <section aria-labelledby={headingId} className="grid gap-3 border border-ink bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 id={headingId} ref={focusOnMount} tabIndex={-1} className="min-w-0 font-chart text-lead font-semibold">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      {gone ? <Notice tone="progress">{t('plan.gone')}</Notice> : null}
      <Facts call={call} />
      <div className="grid gap-1">
        <h3 className="font-chart font-semibold">{t('plan.windows')}</h3>
        {windows.length === 0 ? <p>{t('plan.noWindow')}</p> : null}
        <ul>
          {windows.map((window) => (
            <li key={window.from}>{t('plan.window', { from: formatMoment(window.from), to: formatMoment(window.to) })}</li>
          ))}
        </ul>
      </div>
      <Suggestion model={model} gone={gone} />
      <form noValidate onSubmit={model.submit} className="grid gap-3">
        <Field label={t('plan.berth')}>
          {(control) => (
            <select {...control} value={model.berth} onChange={(event) => { model.setBerth(event.target.value); }}>
              {berths.map((berth) => (
                <option key={berth.code} value={berth.code}>
                  {berth.code}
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
              onChange={(event) => { model.setArrival(event.target.value); }}
            />
          )}
        </Field>
        <Button type="submit" tone="quiet" disabled={model.saving || gone}>
          {t('plan.save')}
        </Button>
      </form>
      {model.problem ? <Problem problem={model.problem} /> : null}
    </section>
  );
}
