import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, Call } from '../api/client';
import { RequestLine } from '../calls/RequestLine';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import type { PlanModel, SaveProblem } from './usePlanBehavior';

function CallFacts({ call }: { call: Call }) {
  const { t } = useTranslation();
  const planned =
    call.plannedBerth !== null && call.plannedArrival !== null
      ? { berth: call.plannedBerth, arrival: formatTime(Date.parse(call.plannedArrival)) }
      : undefined;
  return (
    <div className="grid gap-0.5 text-note text-ink-soft">
      <p>{t('calls.priority', { priority: call.priority })}</p>
      <p>
        <RequestLine call={call} />
      </p>
      <p>{t('plan.ship', { length: call.length, draught: call.draught })}</p>
      {call.needsShorePower ? <p>{t('plan.power')}</p> : null}
      {planned ? <p>{t(call.status === 'Planned' ? 'plan.planned' : 'plan.wasPlanned', planned)}</p> : null}
    </div>
  );
}

function WaterWindows({ windows }: { windows: PlanModel['windows'] }) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <div className="grid gap-1">
      <h3 id={headingId} className="font-medium">
        {t('plan.water')}
      </h3>
      <ul aria-labelledby={headingId} className="text-note">
        {windows.map((window) => (
          <li key={window.from}>{t('plan.window', { from: formatTime(window.from), to: formatTime(window.to) })}</li>
        ))}
        {windows.length === 0 ? <li>{t('plan.noWindow')}</li> : null}
      </ul>
    </div>
  );
}

function Suggestion({ plan }: { plan: PlanModel }) {
  const { t } = useTranslation();
  const { slot, isLoading, isFailed, retry } = plan.suggestion;
  if (isLoading) {
    return <Notice tone="progress">{t('plan.finding')}</Notice>;
  }
  if (isFailed) {
    return (
      <div className="grid justify-items-start gap-2">
        <Notice tone="problem">{t('plan.suggestionFailed')}</Notice>
        <Button tone="quiet" onClick={retry}>
          {t('board.retry')}
        </Button>
      </div>
    );
  }
  if (!slot) {
    return <p className="font-medium">{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid justify-items-start gap-2 border-2 border-dashed border-ship-preview p-3">
      <p className="font-chart text-lead font-semibold">
        {t('plan.suggestion', { berth: slot.berth, arrival: formatTime(Date.parse(slot.arrival)) })}
      </p>
      <Button onClick={plan.acceptSuggestion} disabled={plan.isSaving}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function Problem({ problem }: { problem: SaveProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'rules' ? (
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

function PlanForm({ plan, berths }: { plan: PlanModel; berths: readonly Berth[] }) {
  const { t } = useTranslation();
  const { form } = plan;
  return (
    <form noValidate className="grid gap-3" onSubmit={form.submit}>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={form.berth}
            onChange={(event) => {
              form.setBerth(event.target.value);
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
      <Field label={t('plan.arrival')} error={form.badTime ? t('plan.badTime') : undefined}>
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
      <Button type="submit" tone="quiet" disabled={plan.isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}

interface PlanViewProps {
  call: Call;
  berths: readonly Berth[];
  plan: PlanModel;
  onClose: () => void;
}

export function PlanView({ call, berths, plan, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section aria-labelledby={headingId} className="grid gap-3 border border-ink-soft bg-paper-raised p-4">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h2 id={headingId} ref={focusOnMount} tabIndex={-1} className="min-w-0 font-chart text-lead font-semibold">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      <CallFacts call={call} />
      <WaterWindows windows={plan.windows} />
      <Suggestion plan={plan} />
      {plan.problem ? <Problem problem={plan.problem} /> : null}
      {plan.isSaved ? <Notice tone="progress">{t('plan.saved')}</Notice> : null}
      <PlanForm plan={plan} berths={berths} />
    </section>
  );
}
