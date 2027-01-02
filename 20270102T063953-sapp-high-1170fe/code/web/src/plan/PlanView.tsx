import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { PanelView } from '../shared/PanelView';
import type { PlanBehavior, SaveProblem } from './usePlanBehavior';

function ProblemView({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'rules' ? (
        <ul className="grid gap-1">
          {problem.violations.map((code) => (
            <li key={code}>{t(`violations.${code}`, { defaultValue: code })}</li>
          ))}
        </ul>
      ) : (
        t(`plan.${problem.kind}`)
      )}
    </Notice>
  );
}

function StateView({ call, plannedArrival }: Pick<PlanBehavior, 'call' | 'plannedArrival'>) {
  const { t } = useTranslation();
  return call && plannedArrival !== undefined ? (
    <p>{t(call.status === 'Planned' ? 'plan.planned' : 'plan.lost', { berth: call.plannedBerth, arrival: plannedArrival })}</p>
  ) : null;
}

function WaterView({ waterSpans }: Pick<PlanBehavior, 'waterSpans'>) {
  const { t } = useTranslation();
  return (
    <div className="grid content-start gap-1">
      <h3 className="font-medium">{t('plan.water')}</h3>
      {waterSpans.length === 0 ? <p>{t('plan.noWater')}</p> : null}
      <ul>
        {waterSpans.map((span) => (
          <li key={span.key}>{t('plan.waterSpan', { from: span.from, to: span.to })}</li>
        ))}
      </ul>
    </div>
  );
}

function SuggestionView({ suggestion, isSaving, onAccept, onRetrySuggestion }: Pick<PlanBehavior, 'suggestion' | 'isSaving' | 'onAccept' | 'onRetrySuggestion'>) {
  const { t } = useTranslation();
  const { slot, isLoading, hasFailed } = suggestion;
  return (
    <div className="grid content-start justify-items-start gap-2">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {isLoading ? <p>{t('plan.searching')}</p> : null}
      {hasFailed ? (
        <>
          <p>{t('plan.searchFailed')}</p>
          <Button tone="quiet" onClick={onRetrySuggestion}>
            {t('board.retry')}
          </Button>
        </>
      ) : null}
      {slot ? (
        <>
          <p className="font-chart text-lead font-bold text-ship-preview">{t('plan.suggestion', { berth: slot.berth, arrival: slot.arrival })}</p>
          <Button onClick={onAccept} disabled={isSaving}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
      {slot === null ? <p>{t('plan.noSlot')}</p> : null}
    </div>
  );
}

function FormView({ berths, berth, arrival, isArrivalRefused, isSaving, onBerthChange, onArrivalChange, onSave }: PlanBehavior) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid content-start gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        onSave();
      }}
    >
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={berth}
            onChange={(event) => {
              onBerthChange(event.target.value);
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
      <Field label={t('plan.arrival')} error={isArrivalRefused ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={arrival}
            onChange={(event) => {
              onArrivalChange(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

export function PlanView(behavior: PlanBehavior) {
  const { t } = useTranslation();
  const { call, problem } = behavior;
  const notice = problem ? <ProblemView problem={problem} /> : null;
  if (!call) {
    return (
      <PanelView title={t('plan.absent')}>
        {notice}
        <p>{t('plan.absentDetails')}</p>
      </PanelView>
    );
  }

  return (
    <PanelView title={t('plan.title', { vessel: call.vesselName })}>
      {notice}
      <StateView call={call} plannedArrival={behavior.plannedArrival} />
      <div className="grid gap-6 sm:grid-cols-2 xl:grid-cols-3">
        <WaterView waterSpans={behavior.waterSpans} />
        <SuggestionView {...behavior} />
        <FormView {...behavior} />
      </div>
    </PanelView>
  );
}
