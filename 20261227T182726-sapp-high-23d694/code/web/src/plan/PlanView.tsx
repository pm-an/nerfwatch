import type { RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import type { Period } from '../board/period';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time/time';
import { PlanFormView } from './PlanFormView';
import { PlanProblemView } from './PlanProblemView';
import { SuggestionView } from './SuggestionView';
import type { usePlanBehavior } from './usePlanBehavior';

type PlanViewProps = ReturnType<typeof usePlanBehavior> & {
  region: RefObject<HTMLElement | null>;
  onClose: () => void;
};

export function PlanView({ region, onClose, call, isSearching, problem, windows, ...plan }: PlanViewProps) {
  const { t } = useTranslation();
  const title = call ? t('plan.title', { vessel: call.vesselName }) : undefined;
  return (
    <section ref={region} tabIndex={-1} aria-label={title} className="grid gap-4 border border-ink bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 className="min-w-0 font-chart text-lead wrap-anywhere">{title ?? t(isSearching ? 'plan.searching' : 'plan.gone')}</h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      {problem ? (
        <Notice tone="problem">
          <PlanProblemView problem={problem} />
        </Notice>
      ) : null}
      {call ? (
        <>
          <CurrentPlanView call={call} />
          <SuggestionView
            state={plan.suggestionState}
            slot={plan.slot}
            isSaving={plan.isSaving}
            onAccept={plan.acceptSuggestion}
            onRetry={plan.retrySuggestion}
          />
          <WindowsView windows={windows} />
          <PlanFormView
            berths={plan.berths}
            entry={plan.entry}
            isBadTime={plan.isBadTime}
            isSaving={plan.isSaving}
            onChange={plan.changeEntry}
            onSave={plan.saveEntry}
          />
        </>
      ) : null}
    </section>
  );
}

function CurrentPlanView({ call }: { call: CallResponse }) {
  const { t } = useTranslation();
  const { status, plannedBerth, plannedArrival } = call;
  return status === 'Planned' && plannedBerth !== null && plannedArrival !== null ? (
    <p>{t('plan.current', { berth: plannedBerth, arrival: formatMoment(Date.parse(plannedArrival)) })}</p>
  ) : null;
}

function WindowsView({ windows }: { windows: readonly Period[] }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-medium">{t('plan.passage')}</h3>
      {windows.length === 0 ? <p>{t('plan.noPassage')}</p> : null}
      <ul className="text-note">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatMoment(window.from), to: formatMoment(window.to) })}</li>
        ))}
      </ul>
    </div>
  );
}
