import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import type { Period } from '../board/period';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { formatMetres } from '../shared/formatNumber';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { usePlanBehavior } from './usePlanBehavior';

type Plan = ReturnType<typeof usePlanBehavior>;

interface PlanViewProps {
  plan: Plan;
  windows: Period[];
  headingRef: Ref<HTMLHeadingElement>;
  onClose: () => void;
}

export function PlanView({ plan, windows, headingRef, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  const { call } = plan;
  if (!call) {
    return (
      <>
        <ProblemView problem={plan.problem} />
        {plan.isMissing ? (
          <div className="grid justify-items-start gap-3 border border-ink-soft p-4">
            <p>{t('plan.missing')}</p>
            <Button tone="quiet" onClick={onClose}>
              {t('plan.close')}
            </Button>
          </div>
        ) : null}
      </>
    );
  }
  return (
    <section aria-labelledby={headingId} className="grid gap-4 border border-ink bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 id={headingId} ref={headingRef} tabIndex={-1} className="font-chart text-lead wrap-anywhere">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      <ShipFactsView call={call} windows={windows} />
      <SuggestionView plan={plan} />
      <PlanFormView plan={plan} />
      <ProblemView problem={plan.problem} />
    </section>
  );
}

function ShipFactsView({ call, windows }: { call: CallResponse; windows: Period[] }) {
  const { t } = useTranslation();
  const size = { length: formatMetres(call.length), draught: formatMetres(call.draught) };
  return (
    <div className="grid gap-3">
      <p className="text-ink-soft">{t(call.needsShorePower ? 'plan.shipWithPower' : 'plan.ship', size)}</p>
      {call.plannedBerth !== null && call.plannedArrival !== null ? (
        <p>{t(call.status === 'Planned' ? 'plan.current' : 'plan.former', { berth: call.plannedBerth, arrival: formatMoment(call.plannedArrival) })}</p>
      ) : null}
      <div>
        <h3 className="font-medium">{t('plan.water')}</h3>
        {windows.length === 0 ? <p>{t('plan.noWater')}</p> : null}
        <ul>
          {windows.map((window) => (
            <li key={window.from}>{t('plan.window', { from: formatMoment(window.from), to: formatMoment(window.to) })}</li>
          ))}
        </ul>
      </div>
    </div>
  );
}

function SuggestionView({ plan }: { plan: Plan }) {
  const { t } = useTranslation();
  const { slot, suggestionState } = plan;
  return (
    <div className="grid justify-items-start gap-2 border-t border-paper-edge pt-4">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {suggestionState === 'loading' ? <p className="text-ink-soft">{t('plan.suggesting')}</p> : null}
      {suggestionState === 'failed' ? (
        <>
          <Notice tone="problem">{t('plan.suggestionFailed')}</Notice>
          <Button tone="quiet" onClick={plan.lookAgain}>
            {t('plan.retry')}
          </Button>
        </>
      ) : null}
      {suggestionState === 'ready' && !slot ? <p>{t('plan.noSlot')}</p> : null}
      {suggestionState === 'ready' && slot ? (
        <>
          <p className="font-chart text-lead text-ship-preview">{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(slot.arrival) })}</p>
          <Button disabled={plan.isSaving} onClick={plan.acceptSuggestion}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}

function PlanFormView({ plan }: { plan: Plan }) {
  const { t } = useTranslation();
  const { form } = plan;
  return (
    <form noValidate className="grid gap-3 border-t border-paper-edge pt-4" onSubmit={plan.submit}>
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={form.berth}
            onChange={(event) => {
              plan.edit({ berth: event.target.value });
            }}
          >
            {plan.berths.map((berth) => (
              <option key={berth}>{berth}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={form.hasBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={form.arrival}
            onChange={(event) => {
              plan.edit({ arrival: event.target.value });
            }}
          />
        )}
      </Field>
      <Button type="submit" disabled={plan.isSaving} className="justify-self-start">
        {t('plan.save')}
      </Button>
    </form>
  );
}

function ProblemView({ problem }: { problem: Plan['problem'] }) {
  const { t } = useTranslation();
  if (!problem) {
    return null;
  }
  return (
    <Notice tone="problem">
      {problem.kind === 'rules' ? (
        <ul className="grid gap-1">
          {problem.violations.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(`plan.${problem.kind}`)
      )}
    </Notice>
  );
}
