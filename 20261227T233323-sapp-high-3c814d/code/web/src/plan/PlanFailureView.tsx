import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import type { PlanFailure } from './usePlanBehavior';

export function PlanFailureView({ failure }: { failure: PlanFailure }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {failure.kind === 'rules' ? (
        <ul className="grid gap-1">
          {failure.violations.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(failure.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')
      )}
    </Notice>
  );
}
