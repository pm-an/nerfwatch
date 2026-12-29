import { useId, type RefCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatTime } from '../time/time';
import type { PlanModel } from './usePlanBehavior';

interface PlanViewProps {
  plan: PlanModel;
  titleRef: RefCallback<HTMLHeadingElement>;
  onClose: () => void;
}

export function PlanView({ plan, titleRef, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const { call, current, windows } = plan;
  return (
    <section aria-labelledby={titleId} className="grid gap-4 border-t-4 border-ship-preview bg-paper-raised p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 id={titleId} ref={titleRef} tabIndex={-1} className="font-chart text-lead font-semibold wrap-anywhere">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      {current ? (
        <p>{t(call.status === 'Planned' ? 'plan.planned' : 'plan.lost', { berth: current.berth, arrival: formatTime(current.arrival) })}</p>
      ) : null}
      <FailureView failure={plan.failure} />
      <div className="grid gap-1">
        <h3 className="font-medium">{t('plan.water')}</h3>
        {windows.length === 0 ? <p>{t('plan.noWater')}</p> : null}
        <ul className="flex flex-wrap gap-x-4">
          {windows.map((window) => (
            <li key={window.from} className="border-l-4 border-water-deep pl-2">
              {t('plan.window', { from: formatTime(window.from), to: formatTime(window.to) })}
            </li>
          ))}
        </ul>
      </div>
      <SuggestionView plan={plan} />
      <EntryView plan={plan} />
    </section>
  );
}

function FailureView({ failure }: { failure: PlanModel['failure'] }) {
  const { t } = useTranslation();
  if (!failure) {
    return null;
  }
  return (
    <Notice tone="problem">
      {failure.violations.length === 0 ? (
        t(failure.key)
      ) : (
        <>
          <p className="font-medium">{t('plan.rejected')}</p>
          <ul className="list-disc pl-5">
            {failure.violations.map((code) => (
              <li key={code}>{t(`violations.${code}`)}</li>
            ))}
          </ul>
        </>
      )}
    </Notice>
  );
}

function SuggestionView({ plan }: { plan: PlanModel }) {
  const { t } = useTranslation();
  if (plan.isSearching) {
    return <Notice tone="progress">{t('plan.searching')}</Notice>;
  }
  if (plan.hasNoSuggestion) {
    return <Notice tone="problem">{t('plan.noSuggestion')}</Notice>;
  }
  if (!plan.suggested) {
    return <p className="border-l-4 border-ink-soft pl-3">{t('plan.noSlot')}</p>;
  }
  return (
    <div className="grid gap-2">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      <p className="font-chart text-lead text-ship-preview">
        {t('plan.suggestion', { berth: plan.suggested.berth, arrival: formatTime(plan.suggested.arrival) })}
      </p>
      <Button disabled={plan.isSaving} onClick={plan.acceptSuggestion}>
        {t('plan.accept')}
      </Button>
    </div>
  );
}

function EntryView({ plan }: { plan: PlanModel }) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid gap-3 border-t border-paper-edge pt-4"
      onSubmit={(event) => {
        event.preventDefault();
        plan.saveEntry();
      }}
    >
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={plan.berth}
            onChange={(event) => {
              plan.enterBerth(event.target.value);
            }}
          >
            {plan.berthCodes.map((code) => (
              <option key={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={plan.isBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={plan.arrival}
            onChange={(event) => {
              plan.enterArrival(event.target.value);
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
