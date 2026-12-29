import { useTranslation } from 'react-i18next';
import type { Berth } from '../api/client';
import { Button } from '../shared/Button';
import { Field } from '../shared/Field';
import type { PlanBehavior } from './usePlanBehavior';

export function PlanFormView({ plan, berths }: { plan: PlanBehavior; berths: readonly Berth[] }) {
  const { t } = useTranslation();
  return (
    <form className="grid gap-3" onSubmit={plan.submit} noValidate>
      <Field label={t('plan.berth')}>
        {(control) => (
          <select
            {...control}
            value={plan.berth}
            onChange={(event) => {
              plan.enterBerth(event.target.value);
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
      <Field label={t('plan.arrival')} error={plan.badTime ? t('plan.badTime') : undefined}>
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
      <Button type="submit" tone="quiet" disabled={plan.saving}>
        {t('plan.save')}
      </Button>
    </form>
  );
}
