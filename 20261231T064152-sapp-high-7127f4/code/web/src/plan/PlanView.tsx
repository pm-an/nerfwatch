import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import { Notice } from '../shared/Notice';
import { PanelView } from '../shared/PanelView';
import { formatMoment } from '../shared/time';
import type { usePlanBehavior } from './usePlanBehavior';

type PlanViewProps = ReturnType<typeof usePlanBehavior>;

export function PlanView(props: PlanViewProps) {
  const { t } = useTranslation();
  const { call, windows } = props;
  return (
    <PanelView title={t('plan.title', { vessel: call.vesselName })} titleRef={props.title}>
      <ProblemView problem={props.problem} />
      {props.isSaved ? <Notice tone="progress">{t('plan.saved', { vessel: call.vesselName })}</Notice> : null}
      <div className="grid gap-6 md:grid-cols-3">
        <div className="grid content-start gap-3">
          <h3 className="font-medium">{t('plan.suggested')}</h3>
          <SuggestionView {...props} />
        </div>
        <EntriesView {...props} />
        <div className="grid content-start gap-3">
          <h3 className="font-medium">{t('plan.moves')}</h3>
          {windows.length === 0 ? <p>{t('plan.movesNever')}</p> : null}
          <ul className="grid gap-1">
            {windows.map((window) => (
              <li key={window.from.getTime()} className="border-l-4 border-ship-preview pl-3">
                {t('plan.moveWindow', { from: formatMoment(window.from), to: formatMoment(window.to) })}
              </li>
            ))}
          </ul>
        </div>
      </div>
      <div>
        <Button tone="quiet" onClick={props.close}>
          {t('plan.close')}
        </Button>
      </div>
    </PanelView>
  );
}

function ProblemView({ problem }: Pick<PlanViewProps, 'problem'>) {
  const { t } = useTranslation();
  if (!problem) {
    return null;
  }
  if (problem.kind !== 'broken') {
    return <Notice tone="problem">{t(`plan.${problem.kind}`)}</Notice>;
  }
  return (
    <Notice tone="problem">
      <p className="font-medium">{t('plan.broken')}</p>
      <ul className="list-disc pl-5">
        {problem.codes.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}

function SuggestionView({ slot, isSearching, isSuggestionFailed, isSaving, searchAgain, acceptSuggestion }: PlanViewProps) {
  const { t } = useTranslation();
  if (isSearching) {
    return <Notice tone="progress">{t('plan.searching')}</Notice>;
  }
  if (isSuggestionFailed) {
    return (
      <Notice tone="problem">
        <p className="pb-2">{t('plan.suggestionFailed')}</p>
        <Button tone="quiet" onClick={searchAgain}>
          {t('plan.retry')}
        </Button>
      </Notice>
    );
  }
  if (!slot) {
    return <p>{t('plan.noSlot')}</p>;
  }
  return (
    <>
      <p className="font-chart text-lead text-ship-preview">
        {t('plan.suggestion', { berth: slot.berth, arrival: formatMoment(new Date(slot.arrival)) })}
      </p>
      <div>
        <Button onClick={acceptSuggestion} disabled={isSaving}>
          {t('plan.accept')}
        </Button>
      </div>
    </>
  );
}

function EntriesView({ berths, entries, isBadTime, isSaving, arrivalField, enterBerth, enterArrival, saveEntries }: PlanViewProps) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid content-start gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        saveEntries();
      }}
    >
      <h3 className="font-medium">{t('plan.own')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={entries.berth}
            onChange={(event) => {
              enterBerth(event.target.value);
            }}
          >
            {berths.map(({ code }) => (
              <option key={code}>{code}</option>
            ))}
          </select>
        )}
      </Field>
      <Field label={t('plan.arrival')} error={isBadTime ? t('plan.badTime') : undefined}>
        {(control) => (
          <input
            {...control}
            ref={arrivalField}
            autoComplete="off"
            value={entries.arrival}
            onChange={(event) => {
              enterArrival(event.target.value);
            }}
          />
        )}
      </Field>
      <div>
        <Button type="submit" tone="quiet" disabled={isSaving}>
          {t('plan.save')}
        </Button>
      </div>
    </form>
  );
}
