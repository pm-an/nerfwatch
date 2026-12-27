import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatStay } from '../calls/formatStay';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { PanelView } from '../shared/PanelView';
import { formatTime, type Period } from '../shared/time';
import type { SaveProblem, usePlanBehavior } from './usePlanBehavior';

type PlanBehavior = ReturnType<typeof usePlanBehavior>;

interface PlanViewProps extends PlanBehavior {
  passable: Period[];
  onClose: () => void;
}

export function PlanView({ passable, onClose, ...plan }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <PanelView title={t('plan.title', { vessel: plan.call.vesselName })}>
      <CallFacts call={plan.call} passable={passable} />
      {plan.problem ? <ProblemNotice problem={plan.problem} /> : null}
      <Suggestion {...plan} />
      <SlotForm {...plan} />
      <Button tone="quiet" onClick={onClose}>
        {t('plan.close')}
      </Button>
    </PanelView>
  );
}

function CallFacts({ call, passable }: { call: CallResponse; passable: Period[] }) {
  const { t } = useTranslation();
  const ship = [t('plan.ship', { length: call.length, draught: call.draught }), ...(call.needsShorePower ? [t('plan.power')] : [])];
  return (
    <dl className="grid gap-3">
      <Fact term={t('calls.asks', { arrival: formatTime(Date.parse(call.requestedArrival)), stay: formatStay(t, call.stayMinutes) })}>
        {ship.join(', ')}
      </Fact>
      {call.plannedBerth !== null && call.plannedArrival !== null ? (
        <Fact term={call.status === 'Planned' ? t('plan.now') : t('plan.before')}>
          {t('plan.suggestion', { berth: call.plannedBerth, arrival: formatTime(Date.parse(call.plannedArrival)) })}
        </Fact>
      ) : null}
      <Fact term={t('plan.water')}>
        {passable.length === 0
          ? t('plan.noWater')
          : passable.map(({ from, to }) => (
              <span key={from} className="block">
                {t('plan.window', { from: formatTime(from), to: formatTime(to) })}
              </span>
            ))}
      </Fact>
    </dl>
  );
}

function Fact({ term, children }: { term: string; children: ReactNode }) {
  return (
    <div>
      <dt className="text-note text-ink-soft">{term}</dt>
      <dd>{children}</dd>
    </div>
  );
}

function ProblemNotice({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  if (problem.kind !== 'broken') {
    return <Notice tone="problem">{t(`plan.${problem.kind}`)}</Notice>;
  }
  // The codes contain dots, which would send a normal look-up to a deeper level.
  const texts = t('violations', { returnObjects: true }) as Record<string, string>;
  return (
    <Notice tone="problem">
      <p className="font-medium">{t('plan.broken')}</p>
      <ul className="list-disc pl-5">
        {problem.violations.map((code) => (
          <li key={code}>{texts[code] ?? code}</li>
        ))}
      </ul>
    </Notice>
  );
}

function Suggestion({ suggestion, isSuggestionMissing, retrySuggestion, isSaving, acceptSuggestion }: PlanBehavior) {
  const { t } = useTranslation();
  if (isSuggestionMissing) {
    return (
      <div className="grid gap-2">
        <Notice tone="problem">{t('plan.suggestionFailed')}</Notice>
        <Button tone="quiet" onClick={retrySuggestion}>
          {t('board.retry')}
        </Button>
      </div>
    );
  }
  if (!suggestion) {
    return <Notice tone="progress">{t('plan.looking')}</Notice>;
  }
  if (!suggestion.slot) {
    return <p className="font-medium">{t('plan.noSlot')}</p>;
  }
  const { berth, arrival } = suggestion.slot;
  return (
    <div className="grid gap-2">
      <h3 className="text-note text-ink-soft">{t('plan.suggested')}</h3>
      <p className="border-l-4 border-ship-preview pl-3 text-lead font-medium">
        {t('plan.suggestion', { berth, arrival: formatTime(Date.parse(arrival)) })}
      </p>
      <Button onClick={acceptSuggestion} disabled={isSaving}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function SlotForm({ berths, form, changeBerth, changeArrival, saveForm, isSaving }: PlanBehavior) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid gap-3 border-t border-paper-edge pt-4"
      onSubmit={(event) => {
        event.preventDefault();
        saveForm();
      }}
    >
      <h3 className="text-note text-ink-soft">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={form.berth}
            onChange={(event) => {
              changeBerth(event.target.value);
            }}
          >
            {berths.map((code) => (
              <option key={code} value={code}>
                {code}
              </option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={form.isArrivalUnreadable ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={form.arrival}
            onChange={(event) => {
              changeArrival(event.target.value);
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
