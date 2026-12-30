import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import type { Window } from '../chart/tide';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatTime, hoursOf } from '../shared/time';
import type { PlanBehavior, SaveProblem } from './usePlanBehavior';

interface PlanViewProps {
  call: Call;
  berths: Berth[];
  windows: Window[];
  plan: PlanBehavior;
  headingRef: Ref<HTMLHeadingElement>;
  onClose: () => void;
}

export function PlanView({ call, berths, windows, plan, headingRef, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section aria-labelledby={headingId} className="grid grid-cols-[minmax(0,1fr)] gap-3 border border-ink bg-paper-raised p-4">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 id={headingId} ref={headingRef} tabIndex={-1} className="min-w-0 font-chart text-title [overflow-wrap:anywhere]">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      <FactsView call={call} />
      <WindowsView windows={windows} />
      <SuggestionView plan={plan} />
      <FormView berths={berths} plan={plan} />
      {plan.problem ? <ProblemView problem={plan.problem} /> : null}
    </section>
  );
}

function FactsView({ call }: { call: Call }) {
  const { t } = useTranslation();
  return (
    <ul className="flex flex-wrap gap-x-4 text-note text-ink-soft [overflow-wrap:anywhere]">
      <li>{t('calls.priority', { priority: call.priority })}</li>
      <li>{t('calls.requested', { time: formatTime(call.requestedArrival) })}</li>
      <li>{t('calls.hours', { hours: hoursOf(call.stayMinutes) })}</li>
      <li>{t('calls.size', { length: call.length, draught: call.draught })}</li>
      {call.needsShorePower ? <li>{t('calls.power')}</li> : null}
      {call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null ? (
        <li className="font-medium text-ink">{t('plan.planned', { berth: call.plannedBerth, arrival: formatTime(call.plannedArrival) })}</li>
      ) : null}
    </ul>
  );
}

function WindowsView({ windows }: { windows: Window[] }) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-1">
      <h3 className="font-medium">{t('plan.water')}</h3>
      {windows.length === 0 ? (
        <p className="text-note">{t('plan.noWater')}</p>
      ) : (
        <ul className="flex flex-wrap gap-x-4 text-note">
          {windows.map((window) => (
            <li key={window.from} className="border-b-2 border-water-deep">
              {t('plan.window', { from: formatTime(window.from), to: formatTime(window.to) })}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function SuggestionView({ plan }: { plan: PlanBehavior }) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-2 border-y border-paper-edge py-3">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {plan.suggestionState === 'loading' ? <p>{t('plan.searching')}</p> : null}
      {plan.suggestionState === 'failed' ? <p className="text-problem">{t('plan.noSuggestion')}</p> : null}
      {plan.suggestionState === 'ready' && plan.slot === null ? <p>{t('plan.noSlot')}</p> : null}
      {plan.slot ? (
        <>
          <p className="font-chart text-lead text-ship-preview">
            {t('plan.suggestion', { berth: plan.slot.berth, arrival: formatTime(plan.slot.arrival) })}
          </p>
          <Button disabled={plan.busy} onClick={plan.acceptSuggestion}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}

function FormView({ berths, plan }: { berths: Berth[]; plan: PlanBehavior }) {
  const { t } = useTranslation();
  return (
    <form className="grid grid-cols-[minmax(0,1fr)] gap-3" onSubmit={plan.submit} noValidate aria-label={t('plan.own')}>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={plan.berth}
            onChange={(event) => {
              plan.setBerth(event.target.value);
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
      <Field label={t('plan.arrival')} error={plan.badTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={plan.arrival}
            onChange={(event) => {
              plan.setArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={plan.busy}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

function ProblemView({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'rejected' ? (
        <ul className="grid gap-1">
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
