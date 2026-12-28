import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { formatDuration } from '../shared/duration';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatMoment, type Span } from '../shared/time';
import type { PlanProblem, usePlanBehavior } from './usePlanBehavior';

type PlanViewProps = ReturnType<typeof usePlanBehavior> & {
  call: CallResponse | undefined;
  berths: readonly Berth[];
  openWater: readonly Span[];
  onClose: () => void;
};

export function PlanView(props: PlanViewProps) {
  const { call, berths, openWater, onClose, titleRef, problem, suggestion, form, isSaving, acceptSuggestion, saveOwn } = props;
  const { t } = useTranslation();
  const titleId = useId();
  if (!call) {
    return (
      <div className="surface grid gap-3">
        {problem ? <ProblemView problem={problem} /> : <p>{t('calls.notShown')}</p>}
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
    );
  }
  return (
    <section aria-labelledby={titleId} className="surface grid gap-4 border border-ink bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 id={titleId} ref={titleRef} tabIndex={-1} className="min-w-0 font-chart text-lead wrap-anywhere">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      <ShipFactsView call={call} openWater={openWater} />
      <SuggestionView suggestion={suggestion} isSaving={isSaving} acceptSuggestion={acceptSuggestion} />
      {problem ? <ProblemView problem={problem} /> : null}
      <OwnPlanView form={form} isSaving={isSaving} saveOwn={saveOwn} call={call} berths={berths} />
    </section>
  );
}

function ProblemView({ problem }: { problem: PlanProblem }) {
  const { t } = useTranslation();
  if (problem.kind !== 'broken') {
    return <Notice tone="problem">{t(`plan.${problem.kind}`)}</Notice>;
  }
  return (
    <Notice tone="problem">
      <p>{t('plan.broken')}</p>
      <ul className="list-disc pl-5">
        {problem.violations.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}

function ShipFactsView({ call, openWater }: { call: CallResponse; openWater: readonly Span[] }) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-3">
      <div className="text-note text-ink-soft">
        <p>{t('calls.size', { length: call.length, draught: call.draught })}</p>
        <p>{t('calls.wish', { arrival: formatMoment(call.requestedArrival), stay: formatDuration(t, call.stayMinutes) })}</p>
        {call.needsShorePower ? <p>{t('calls.power')}</p> : null}
      </div>
      <div>
        <h3 className="flex items-center gap-2 font-medium">
          <span aria-hidden="true" className="inline-block h-4 w-6 border-t-2 border-water-deep bg-water" />
          {t('plan.water')}
        </h3>
        {openWater.length === 0 ? <p>{t('plan.noWater')}</p> : null}
        <ul>
          {openWater.map((window) => (
            <li key={window.from}>{t('calls.range', { from: formatMoment(window.from), to: formatMoment(window.to) })}</li>
          ))}
        </ul>
      </div>
    </div>
  );
}

function SuggestionView({ suggestion, isSaving, acceptSuggestion }: Pick<PlanViewProps, 'suggestion' | 'isSaving' | 'acceptSuggestion'>) {
  const { t } = useTranslation();
  if (suggestion.isLoading) {
    return <Notice tone="progress">{t('plan.searching')}</Notice>;
  }
  if (suggestion.hasFailed) {
    return (
      <Notice tone="problem">
        <p>{t('plan.searchFailed')}</p>
        <Button tone="quiet" className="mt-2" onClick={suggestion.retry}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }
  if (!suggestion.slot) {
    return <p className="border-l-4 border-problem pl-3">{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-2 border-l-4 border-dashed border-ship-preview pl-3">
      <h3 className="text-note text-ink-soft">{t('plan.suggested')}</h3>
      <p className="font-chart text-lead text-ship-preview">
        {t('plan.suggestion', { berth: suggestion.slot.berth, arrival: formatMoment(suggestion.slot.arrival) })}
      </p>
      <Button aria-disabled={isSaving} onClick={acceptSuggestion}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

type OwnPlanViewProps = Pick<PlanViewProps, 'form' | 'isSaving' | 'saveOwn' | 'berths'> & { call: CallResponse };

function OwnPlanView({ form, isSaving, saveOwn, berths, call }: OwnPlanViewProps) {
  const { t } = useTranslation();
  const berth = form.berth ?? call.plannedBerth ?? berths[0]?.code ?? '';
  return (
    <form
      noValidate
      className="grid gap-3 border-t border-paper-edge pt-4"
      onSubmit={(event) => {
        event.preventDefault();
        saveOwn(berth);
      }}
    >
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={berth}
            onChange={(event) => {
              form.setBerth(event.target.value);
            }}
          >
            {berths.map(({ code }) => (
              <option key={code} value={code}>
                {code}
              </option>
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
              form.setArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" aria-disabled={isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}
