import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import type { Window } from '../chart/tide';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { focusOnArrival } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import { SlotView } from './SlotView';
import type { SaveProblem, usePlanBehavior } from './usePlanBehavior';

type Plan = ReturnType<typeof usePlanBehavior>;

interface PlanViewProps {
  call: Call;
  berths: readonly Berth[];
  windows: readonly Window[];
  plan: Plan;
  onClose: () => void;
}

function ProblemView({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'rejected' ? (
        <ul className="list-disc pl-4">
          {problem.violations.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(problem.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')
      )}
    </Notice>
  );
}

function FactsView({ call }: { call: Call }) {
  const { t } = useTranslation();
  const planned = call.plannedBerth !== null && call.plannedArrival !== null
    ? { berth: call.plannedBerth, arrival: formatMoment(Date.parse(call.plannedArrival)) }
    : null;
  return (
    <div className="text-note">
      <p>{t('calls.size', { length: call.length, draught: call.draught })}</p>
      <p>{t('calls.stay', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</p>
      {call.needsShorePower ? <p>{t('calls.needsShorePower')}</p> : null}
      <p>{t('calls.requested', { time: formatMoment(Date.parse(call.requestedArrival)) })}</p>
      <p className="font-medium">{planned ? t(call.status === 'Planned' ? 'plan.current' : 'plan.previous', planned) : t('plan.unplanned')}</p>
    </div>
  );
}

function WindowListView({ windows }: { windows: readonly Window[] }) {
  const { t } = useTranslation();
  return (
    <div className="text-note">
      <h3 className="font-medium">{t('plan.windows')}</h3>
      <ul>
        {windows.map((span) => (
          <li key={span.from}>{t('plan.window', { from: formatMoment(span.from), to: formatMoment(span.to) })}</li>
        ))}
        {windows.length === 0 ? <li>{t('plan.noWindow')}</li> : null}
      </ul>
    </div>
  );
}

function FormView({ berths, plan }: { berths: readonly Berth[]; plan: Plan }) {
  const { t } = useTranslation();
  return (
    <form className="grid gap-3" onSubmit={plan.submit} noValidate>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select {...control} value={plan.berth} onChange={(event) => { plan.setBerth(event.target.value); }}>
            {berths.map((berth) => (
              <option key={berth.code} value={berth.code}>{berth.code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={plan.badTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input {...control} type="text" autoComplete="off" value={plan.arrival} onChange={(event) => { plan.setArrival(event.target.value); }} />
        )}
      </Field>
      <Button type="submit" disabled={plan.saving}>{t('plan.save')}</Button>
    </form>
  );
}

export function PlanView({ call, berths, windows, plan, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const title = t('plan.title', { vessel: call.vesselName });
  return (
    <section aria-label={title} className="grid grid-cols-[minmax(0,1fr)] gap-3 rounded-chart border border-ink bg-paper-raised p-4 [overflow-wrap:anywhere]">
      <h2 ref={focusOnArrival} tabIndex={-1} className="font-chart text-title">{title}</h2>
      <FactsView call={call} />
      <SlotView plan={plan} />
      <WindowListView windows={windows} />
      <FormView berths={berths} plan={plan} />
      {plan.problem ? <ProblemView problem={plan.problem} /> : null}
      <Button tone="quiet" onClick={onClose}>{t('plan.close')}</Button>
    </section>
  );
}
