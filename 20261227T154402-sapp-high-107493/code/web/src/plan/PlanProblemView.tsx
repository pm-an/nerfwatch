import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import type { PlanPanelModel } from './usePlanPanelBehavior';

const messages = { conflict: 'plan.conflict', failed: 'plan.failed' } as const;

export function PlanProblemView({ problem }: Pick<PlanPanelModel, 'problem'>) {
  const { t } = useTranslation();
  if (!problem) {
    return null;
  }

  return (
    <Notice tone="problem">
      {problem.kind === 'rejected' ? (
        <ul className="grid gap-1">
          {problem.violations.map((code) => (
            <li key={code}>{t(`violations.${code}`)}</li>
          ))}
        </ul>
      ) : (
        t(messages[problem.kind])
      )}
    </Notice>
  );
}
