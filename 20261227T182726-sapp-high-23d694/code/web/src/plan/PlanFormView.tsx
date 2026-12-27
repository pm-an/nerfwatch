import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';

interface PlanFormViewProps {
  berths: readonly string[];
  entry: { berth: string; arrival: string };
  isBadTime: boolean;
  isSaving: boolean;
  onChange: (change: { berth?: string; arrival?: string }) => void;
  onSave: () => void;
}

export function PlanFormView({ berths, entry, isBadTime, isSaving, onChange, onSave }: PlanFormViewProps) {
  const { t } = useTranslation();
  return (
    <form
      noValidate
      className="grid gap-3 border-t border-paper-edge pt-4"
      onSubmit={(event) => {
        event.preventDefault();
        onSave();
      }}
    >
      <h3 className="font-medium">{t('plan.other')}</h3>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={entry.berth}
            onChange={(event) => {
              onChange({ berth: event.target.value });
            }}
          >
            {berths.map((berth) => (
              <option key={berth}>{berth}</option>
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
            value={entry.arrival}
            onChange={(event) => {
              onChange({ arrival: event.target.value });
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
