import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import type { Interval } from '../chart/water';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { PlanBehavior, SaveProblem } from './usePlanBehavior';

interface PlanViewProps {
  call: Call;
  berths: readonly Berth[];
  windows: readonly Interval[];
  plan: PlanBehavior;
  onClose: () => void;
}

function FactsView({ call }: { call: Call }) {
  const { t } = useTranslation();
  const place =
    call.plannedBerth === null || call.plannedArrival === null
      ? undefined
      : { berth: call.plannedBerth, arrival: formatMoment(call.plannedArrival) };
  return (
    <div className="grid gap-0.5 text-ink-soft">
      <p>{t('plan.facts', { length: call.length, draught: call.draught, hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</p>
      <p>{t('calls.requested', { time: formatMoment(call.requestedArrival) })}</p>
      <p>{t('calls.priority', { priority: call.priority })}</p>
      {call.needsShorePower ? <p>{t('plan.needsPower')}</p> : null}
      {place ? <p className="font-medium text-ink">{t(call.status === 'Planned' ? 'plan.current' : 'plan.previous', place)}</p> : null}
    </div>
  );
}

function WindowsView({ windows }: { windows: readonly Interval[] }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-chart font-semibold">{t('plan.water')}</h3>
      <ul className="text-water-deep">
        {windows.length === 0 ? <li>{t('plan.noWater')}</li> : null}
        {windows.map((window) => (
          <li key={window.from}>{t('board.range', { from: formatMoment(window.from), to: formatMoment(window.to) })}</li>
        ))}
      </ul>
    </div>
  );
}

function SuggestionView({ plan }: { plan: PlanBehavior }) {
  const { t } = useTranslation();
  const { loading, failed, slot, retry } = plan.suggestion;
  if (loading) {
    return <Notice tone="progress">{t('plan.suggesting')}</Notice>;
  }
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
  return slot ? (
    <div className="grid gap-2 border-2 border-dashed border-ship-preview p-3">
      <h3 className="font-chart font-semibold">{t('plan.slot')}</h3>
      <p className="text-lead">{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(slot.arrival) })}</p>
      <Button onClick={plan.accept} disabled={plan.saving}>
        {t('plan.accept')}
      </Button>
    </div>
  ) : (
    <p className="border-l-4 border-problem pl-3">{t('plan.noSlot')}</p>
  );
}

function ProblemView({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'rejected' ? (
        <ul>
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

function FormView({ berths, plan }: { berths: readonly Berth[]; plan: PlanBehavior }) {
  const { t } = useTranslation();
  return (
    <form onSubmit={plan.submit} noValidate className="grid grid-cols-[minmax(0,1fr)] gap-3">
      <h3 className="font-chart font-semibold">{t('plan.manual')}</h3>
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
            value={plan.arrival}
            onChange={(event) => {
              plan.setArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={plan.saving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView({ call, berths, windows, plan, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section aria-labelledby={titleId} className="grid grid-cols-[minmax(0,1fr)] content-start gap-4 border-2 border-ink bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-2">
        <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="min-w-0 font-chart text-title break-all">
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
