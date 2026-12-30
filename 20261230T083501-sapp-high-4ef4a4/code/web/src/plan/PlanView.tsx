import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { PanelView } from '../shared/PanelView';
import { formatTime } from '../shared/time';
import { SaveFailureView } from './SaveFailureView';
import type { PlanProps } from './usePlanBehavior';

export function PlanView(props: PlanProps) {
  const { t } = useTranslation();
  const { call, failure } = props;
  return (
    <PanelView title={call ? t('plan.title', { vessel: call.vesselName }) : t('plan.goneTitle')}>
      {failure ? <SaveFailureView failure={failure} /> : null}
      {call ? (
        <>
          {call.plannedBerth !== null && call.plannedArrival !== null ? (
            <p className="text-note">
              {t(call.status === 'Planned' ? 'plan.now' : 'plan.before', {
                berth: call.plannedBerth,
                arrival: formatTime(Date.parse(call.plannedArrival)),
              })}
            </p>
          ) : null}
          <WindowsView windows={props.windows} />
          <SuggestionView {...props} />
          <PlanFormView {...props} />
        </>
      ) : (
        <p>{t('plan.gone')}</p>
      )}
    </PanelView>
  );
}

function WindowsView({ windows }: Pick<PlanProps, 'windows'>) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="grid gap-1">
      <h3 id={titleId} className="font-medium">
        {t('plan.windows')}
      </h3>
      {windows.length > 0 ? (
        <ul aria-labelledby={titleId} className="grid gap-1 border-l-4 border-water-deep pl-3">
          {windows.map(({ from, to }) => (
            <li key={from}>{t('plan.window', { from: formatTime(from), to: formatTime(to) })}</li>
          ))}
        </ul>
      ) : (
        <p>{t('plan.noWindow')}</p>
      )}
    </div>
  );
}

function SuggestionView({ slot, hasNoSuggestion, isSaving, onAccept, onSuggestAgain }: PlanProps) {
  const { t } = useTranslation();
  if (hasNoSuggestion) {
    return (
      <div className="grid gap-2">
        <p>{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={onSuggestAgain}>
          {t('plan.suggestAgain')}
        </Button>
      </div>
    );
  }
  return (
    <div className="grid gap-2">
      <h3 className="font-medium">{t('plan.suggested')}</h3>
      {slot === undefined ? <p className="text-ink-soft">{t('plan.looking')}</p> : null}
      {slot === null ? <p>{t('plan.noSlot')}</p> : null}
      {slot ? (
        <>
          <p className="font-chart text-lead text-ship-preview">
            {t('plan.suggestion', { berth: slot.berth, arrival: formatTime(Date.parse(slot.arrival)) })}
          </p>
          <Button
            disabled={isSaving}
            onClick={() => {
              onAccept(slot);
            }}
          >
            {t('plan.accept')}
          </Button>
        </>
      ) : null}
    </div>
  );
}

function PlanFormView({ berths, entered, isBadTime, isSaving, onBerth, onArrival, onSubmit }: PlanProps) {
  const { t } = useTranslation();
  return (
    <form noValidate className="grid gap-3 border-t border-paper-edge pt-3" onSubmit={onSubmit}>
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={entered.berth}
            onChange={(event) => {
              onBerth(event.target.value);
            }}
          >
            {berths.map((berth) => (
              <option key={berth.code}>{berth.code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={isBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            type="text"
            autoComplete="off"
            placeholder={t('plan.example')}
            value={entered.arrival}
            onChange={(event) => {
              onArrival(event.target.value);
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
