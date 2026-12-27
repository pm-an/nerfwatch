import type { SyntheticEvent } from 'react';
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import { callFacts } from '../calls/CallListView';
import type { Span } from '../chart/tide';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import { PlanProblemView } from './PlanProblemView';
import type { PlanBehavior } from './usePlanBehavior';

interface PlanProps extends PlanBehavior {
  call: Call;
  berths: readonly Berth[];
  passable: readonly Span[];
  close: () => void;
}

/** Moves the focus along with a planner who chose a call. A page that just opened keeps its focus at the start. */
function focusAfterChoice(heading: HTMLHeadingElement | null) {
  if (heading && document.activeElement !== document.body) {
    heading.focus();
  }
}

export function PlanView({ call, berths, passable, close, ...plan }: PlanProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section aria-labelledby={titleId} className="panel">
      <div className="flex items-start justify-between gap-3">
        <h2 id={titleId} ref={focusAfterChoice} tabIndex={-1} className="font-chart text-title">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={close}>
          {t('plan.close')}
        </Button>
      </div>
      <p className="text-ink-soft">{callFacts(t, call)}</p>
      <CurrentPlanView call={call} />
      <WaterView passable={passable} />
      <SuggestionView {...plan} />
      <PlanFormView berths={berths} {...plan} />
      <PlanProblemView problem={plan.problem} />
    </section>
  );
}

function CurrentPlanView({ call }: { call: Call }) {
  const { t } = useTranslation();
  if (call.plannedBerth === null || call.plannedArrival === null) {
    return null;
  }
  const plan = { berth: call.plannedBerth, arrival: formatMoment(Date.parse(call.plannedArrival)) };
  return <p className="font-medium">{t(call.status === 'Planned' ? 'plan.current' : 'plan.former', plan)}</p>;
}

function WaterView({ passable }: { passable: readonly Span[] }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-medium">{t('plan.water')}</h3>
      <ul>
        {passable.length === 0 ? <li>{t('plan.noWater')}</li> : null}
        {passable.map(({ from, to }) => (
          <li key={from}>{t('plan.waterSpan', { from: formatMoment(from), to: formatMoment(to) })}</li>
        ))}
      </ul>
    </div>
  );
}

function SuggestionView({ suggestion, isSaving, acceptSuggestion }: PlanBehavior) {
  const { t } = useTranslation();
  if (suggestion.isLoading) {
    return <Notice tone="progress">{t('plan.searching')}</Notice>;
  }
  if (suggestion.hasFailed) {
    return (
      <Notice tone="problem">
        <p className="mb-3">{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={suggestion.retry}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }
  if (suggestion.slot === null) {
    return <p className="font-medium">{t('plan.noSlot')}</p>;
  }
  const { berth, arrival } = suggestion.slot;
  return (
    <div className="grid gap-2">
      <h3 className="font-medium">{t('plan.suggestionTitle')}</h3>
      <p className="font-chart text-lead">{t('plan.suggestion', { berth, arrival: formatMoment(Date.parse(arrival)) })}</p>
      <Button onClick={acceptSuggestion} disabled={isSaving}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function PlanFormView({ berths, ...plan }: PlanBehavior & { berths: readonly Berth[] }) {
  const { t } = useTranslation();
  const submit = (event: SyntheticEvent) => {
    event.preventDefault();
    plan.saveEntered();
  };
  return (
    <form noValidate onSubmit={submit} className="grid gap-3 border-t border-paper-edge pt-3">
      <h3 className="font-medium">{t('plan.manual')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select {...control} value={plan.berth} onChange={(event) => { plan.chooseBerth(event.target.value); }}>
            {berths.map(({ code }) => (
              <option key={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={plan.badTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input {...control} type="text" autoComplete="off" value={plan.arrival} onChange={(event) => { plan.enterArrival(event.target.value); }} />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={plan.isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}
