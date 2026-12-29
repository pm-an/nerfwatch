import { useId, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time/time';
import type { PlanBehavior } from './usePlanBehavior';

interface PlanViewProps {
  behavior: PlanBehavior;
  call: CallResponse;
  isGone: boolean;
  berths: Berth[];
  titleRef: RefObject<HTMLHeadingElement | null>;
  onClose: () => void;
}

export function PlanView({ behavior, call, isGone, berths, titleRef, onClose }: PlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const stay = t('plan.stay', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 });
  return (
    <section aria-labelledby={titleId} className="grid gap-4 rounded-chart border border-ink bg-paper-raised p-4 wrap-anywhere">
      <div className="grid gap-1">
        <h2 id={titleId} ref={titleRef} tabIndex={-1} className="font-chart text-lead">
          {t('plan.title', { vessel: call.vesselName })}
        </h2>
        <p className="text-ink-soft">{t('plan.ship', { length: call.length, draught: call.draught, stay })}</p>
        {call.needsShorePower ? <p className="text-ink-soft">{t('plan.needsPower')}</p> : null}
      </div>
      <OutcomeView behavior={behavior} />
      {isGone ? (
        <p>{t('plan.gone')}</p>
      ) : (
        <>
          <PassagesView behavior={behavior} />
          <SuggestionView behavior={behavior} />
          <EntryView behavior={behavior} berths={berths} />
        </>
      )}
      <Button tone="quiet" onClick={onClose}>
        {t('plan.close')}
      </Button>
    </section>
  );
}

function OutcomeView({ behavior }: { behavior: PlanBehavior }) {
  const { t } = useTranslation();
  if (behavior.hasConflict) {
    return <Notice tone="problem">{t('plan.conflict')}</Notice>;
  }
  if (behavior.hasFailed) {
    return <Notice tone="problem">{t('plan.failed')}</Notice>;
  }
  return behavior.violations.length > 0 ? (
    <Notice tone="problem">
      <ul className="grid gap-1">
        {behavior.violations.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  ) : null;
}

function PassagesView({ behavior }: { behavior: PlanBehavior }) {
  const { t } = useTranslation();
  return (
    <div>
      <h3 className="font-medium">{t('plan.passages')}</h3>
      <ul className="mt-1 grid gap-0.5">
        {behavior.passages.length === 0 ? <li>{t('plan.noPassage')}</li> : null}
        {behavior.passages.map(({ from, to }) => (
          <li key={from} className="border-l-4 border-water-deep pl-2">
            {t('plan.passage', { from: formatMoment(from), to: formatMoment(to) })}
          </li>
        ))}
      </ul>
    </div>
  );
}

function SuggestionView({ behavior }: { behavior: PlanBehavior }) {
  const { t } = useTranslation();
  const { slot } = behavior;
  return (
    <div className="grid justify-items-start gap-2 border-l-4 border-ship-preview pl-3">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {behavior.isSearching ? <p role="status">{t('plan.searching')}</p> : null}
      {behavior.hasNoSuggestion ? <p className="text-problem">{t('plan.noSuggestion')}</p> : null}
      {slot ? (
        <>
          <p className="font-chart text-lead">{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(Date.parse(slot.arrival)) })}</p>
          <Button disabled={behavior.isSaving} onClick={behavior.acceptSuggestion}>
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
      {!slot && !behavior.isSearching && !behavior.hasNoSuggestion ? <p>{t('plan.noSlot')}</p> : null}
    </div>
  );
}

function EntryView({ behavior, berths }: { behavior: PlanBehavior; berths: Berth[] }) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (!behavior.isSaving) {
          behavior.save();
        }
      }}
    >
      <h3 className="font-medium">{t('plan.manual')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={behavior.berth}
            onChange={(event) => {
              behavior.enterBerth(event.target.value);
            }}
          >
            {berths.map(({ code }) => (
              <option key={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={behavior.hasBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            value={behavior.arrival}
            onChange={(event) => {
              behavior.enterArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <Button type="submit" tone="quiet" disabled={behavior.isSaving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}
