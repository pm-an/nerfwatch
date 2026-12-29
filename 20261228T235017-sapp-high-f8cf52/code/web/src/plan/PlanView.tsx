import type { Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import type { Span } from '../tide';
import { formatEnd, formatMoment } from '../time';
import { PlanFormView } from './PlanFormView';
import type { PlanBehavior } from './usePlanBehavior';

interface PlanViewProps {
  plan: PlanBehavior;
  headingRef: Ref<HTMLHeadingElement>;
  berths: readonly Berth[];
  windows: readonly Span[];
  onClose: () => void;
}

function FactsView({ call }: { call: Call }) {
  const { t } = useTranslation();
  return (
    <ul className="flex flex-wrap gap-x-3 text-note text-ink-soft">
      <li>{t('plan.length', { length: call.length })}</li>
      <li>{t('plan.draught', { draught: call.draught })}</li>
      <li>{t('plan.stay', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</li>
      {call.needsShorePower ? <li>{t('plan.power')}</li> : null}
      <li>{t('calls.requested', { time: formatMoment(Date.parse(call.requestedArrival)) })}</li>
      {call.plannedArrival !== null && call.plannedBerth !== null ? (
        <li>
          {t(call.status === 'Planned' ? 'plan.current' : 'plan.former', {
            berth: call.plannedBerth,
            arrival: formatMoment(Date.parse(call.plannedArrival)),
          })}
        </li>
      ) : null}
    </ul>
  );
}

function WindowsView({ windows }: { windows: readonly Span[] }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-medium">{t(windows.length === 0 ? 'plan.neverMoves' : 'plan.moves')}</h3>
      <ul className="flex flex-wrap gap-x-4 text-note">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatMoment(window.from), to: formatEnd(window.from, window.to) })}</li>
        ))}
      </ul>
    </div>
  );
}

function SuggestionView({ plan }: { plan: PlanBehavior }) {
  const { t } = useTranslation();
  if (plan.suggestionFailed) {
    return (
      <Notice tone="problem">
        <p className="mb-2">{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={plan.retrySuggestion}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }
  if (plan.slot === undefined) {
    return <Notice tone="progress">{t('plan.searching')}</Notice>;
  }
  if (plan.slot === null) {
    return <p className="font-medium">{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-2 border-2 border-dashed border-ship-preview p-3">
      <p className="font-chart text-lead">
        {t('plan.suggestion', { berth: plan.slot.berth, arrival: formatMoment(Date.parse(plan.slot.arrival)) })}
      </p>
      <Button onClick={plan.acceptSuggestion} disabled={plan.saving}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function ProblemView({ problem }: { problem: NonNullable<PlanBehavior['problem']> }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'violations' ? (
        <ul>
          {problem.codes.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(problem.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')
      )}
    </Notice>
  );
}

export function PlanView({ plan, headingRef, berths, windows, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const title = t('plan.title', { vessel: plan.call.vesselName });
  return (
    <section aria-label={title} className="grid min-w-0 gap-3 border-2 border-ink bg-paper-raised p-3">
      <div className="flex items-start justify-between gap-2">
        <h2 ref={headingRef} tabIndex={-1} className="min-w-0 wrap-anywhere font-chart text-title">
          {title}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      <FactsView call={plan.call} />
      <WindowsView windows={windows} />
      <SuggestionView plan={plan} />
      <PlanFormView plan={plan} berths={berths} />
      {plan.problem ? <ProblemView problem={plan.problem} /> : null}
    </section>
  );
}
