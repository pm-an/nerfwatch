import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/harbour';
import type { Span } from '../chart/tide';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatShort } from '../shared/time';
import type { SaveProblem, useCallPlanBehavior } from './useCallPlanBehavior';

type Behavior = Omit<ReturnType<typeof useCallPlanBehavior>, 'focusHeading'>;

interface CallPlanViewProps {
  call: Call;
  /** The call has left the board, so there is nothing left to plan. */
  gone: boolean;
  berths: readonly Berth[];
  windows: readonly Span[];
  plan: Behavior;
  focusHeading: (heading: HTMLHeadingElement | null) => void;
  onClose: () => void;
}

function SaveProblemView({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'rules' ? (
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

function WindowsView({ windows }: { windows: readonly Span[] }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-medium">{t('plan.windows')}</h3>
      {windows.length === 0 ? (
        <p className="text-note text-problem">{t('plan.noWindows')}</p>
      ) : (
        <ul className="text-note">
          {windows.map((window) => (
            <li key={window.start}>{t('plan.window', { from: formatShort(window.start), to: formatShort(window.end) })}</li>
          ))}
        </ul>
      )}
    </div>
  );
}

function SuggestionView({ plan }: { plan: Behavior }) {
  const { t } = useTranslation();
  const { slot, loading, failed } = plan.suggestion;
  if (loading) {
    return <Notice tone="progress">{t('plan.loading')}</Notice>;
  }

  if (failed) {
    return (
      <Notice tone="problem">
        <p>{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={plan.retrySuggestion}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }

  return slot ? (
    <div className="grid gap-2 border-l-4 border-dashed border-ship-preview pl-3">
      <p className="font-chart text-lead text-ship-preview">
        {t('plan.suggestion', { berth: slot.berth, arrival: formatShort(Date.parse(slot.arrival)) })}
      </p>
      <Button onClick={plan.accept} disabled={plan.saving}>
        {t('plan.accept')}
      </Button>
    </div>
  ) : (
    <p>{t('plan.noSlot')}</p>
  );
}

function PlanFormView({ berths, plan }: { berths: readonly Berth[]; plan: Behavior }) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        plan.submit();
      }}
    >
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
      <Field label={t('plan.arrival')} error={plan.badArrival ? t('plan.badTime') : undefined}>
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
      <Button type="submit" tone="quiet" disabled={plan.saving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function CallPlanView({ call, gone, berths, windows, plan, focusHeading, onClose }: CallPlanViewProps) {
  const { t } = useTranslation();
  const title = t('plan.title', { vessel: call.vesselName });
  return (
    <section aria-label={title} className="grid min-w-0 gap-3 rounded-chart border-2 border-ink bg-paper-raised p-3">
      <h2 ref={focusHeading} tabIndex={-1} className="font-chart text-lead font-bold wrap-anywhere">
        {title}
      </h2>
      {call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null ? (
        <p>{t('plan.current', { berth: call.plannedBerth, arrival: formatShort(Date.parse(call.plannedArrival)) })}</p>
      ) : null}
      {plan.problem ? <SaveProblemView problem={plan.problem} /> : null}
      {gone ? (
        <p>{t('plan.gone')}</p>
      ) : (
        <>
          <WindowsView windows={windows} />
          <SuggestionView plan={plan} />
          <PlanFormView berths={berths} plan={plan} />
        </>
      )}
      <Button tone="quiet" onClick={onClose}>
        {t('plan.close')}
      </Button>
    </section>
  );
}
