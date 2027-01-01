import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import { PlanProblemView } from './PlanProblemView';
import type { PlanBehavior } from './usePlanBehavior';

type PlanViewProps = PlanBehavior & { call: CallResponse; entry: NonNullable<PlanBehavior['entry']>; onClose: () => void };

const stateTexts = { Waiting: 'plan.unplanned', Planned: 'plan.current', NeedsReplan: 'plan.lost', Cancelled: 'plan.unplanned' } as const;

export function PlanView(props: PlanViewProps) {
  const { call, entry, slot, berths, windows, problem, isSaving, regionRef, onClose } = props;
  const { t } = useTranslation();
  const planned = call.plannedArrival === null ? {} : { berth: call.plannedBerth, arrival: formatMoment(Date.parse(call.plannedArrival)) };
  return (
    <section
      ref={regionRef}
      tabIndex={-1}
      aria-label={t('plan.title', { vessel: call.vesselName })}
      className="grid gap-4 border border-ink bg-paper-raised p-4"
    >
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h2 className="font-chart text-title leading-tight [overflow-wrap:anywhere]">{t('plan.title', { vessel: call.vesselName })}</h2>
          <p>{t(stateTexts[call.status], planned)}</p>
          <p className="text-note text-ink-soft">{t('plan.stay', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</p>
        </div>
        <Button tone="quiet" onClick={onClose}>
          {t('plan.close')}
        </Button>
      </div>
      {problem ? <PlanProblemView problem={problem} /> : null}
      <div className="grid gap-6 md:grid-cols-3">
        <div className="grid content-start gap-2">
          <h3 className="font-chart text-lead">{t('plan.suggestionTitle')}</h3>
          {props.isSearching ? <Notice tone="progress">{t('plan.searching')}</Notice> : null}
          {props.isSuggestionFailed ? <Notice tone="problem">{t('plan.suggestionFailed')}</Notice> : null}
          {slot ? (
            <>
              <p>{t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(Date.parse(slot.arrival)) })}</p>
              <Button disabled={isSaving} onClick={props.acceptSuggestion}>
                {t('plan.accept')}
              </Button>
            </>
          ) : null}
          {!slot && !props.isSearching && !props.isSuggestionFailed ? <p>{t('plan.noSlot')}</p> : null}
        </div>
        <form
          noValidate
          className="grid content-start gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            props.saveEntry();
          }}
        >
          <h3 className="font-chart text-lead">{t('plan.ownTitle')}</h3>
          <Field label={t('plan.berth')}>
            {(control) => (
              <select
                {...control}
                value={entry.berth}
                onChange={(event) => {
                  props.change({ berth: event.target.value });
                }}
              >
                {berths.map((berth) => (
                  <option key={berth.code}>{berth.code}</option>
                ))}
              </select>
            )}
          </Field>
          <Field label={t('plan.arrival')} error={entry.isBadTime ? t('plan.badTime') : undefined}>
            {(control) => (
              <input
                {...control}
                className={`${control.className} placeholder:text-ink-soft`}
                type="text"
                autoComplete="off"
                placeholder={t('plan.entryHint')}
                value={entry.arrival}
                onChange={(event) => {
                  props.change({ arrival: event.target.value });
                }}
              />
            )}
          </Field>
          <Button type="submit" disabled={isSaving}>
            {t('plan.save')}
          </Button>
        </form>
        <div className="grid content-start gap-2">
          <h3 className="font-chart text-lead">{t('plan.waterTitle')}</h3>
          {windows.length === 0 ? <p>{t('plan.noWindow')}</p> : null}
          <ul className="grid gap-1">
            {windows.map((window) => (
              <li key={window.from} className="border-l-4 border-water-deep pl-2">
                {t('plan.window', { from: formatMoment(window.from), to: formatMoment(window.to) })}
              </li>
            ))}
          </ul>
        </div>
      </div>
    </section>
  );
}
