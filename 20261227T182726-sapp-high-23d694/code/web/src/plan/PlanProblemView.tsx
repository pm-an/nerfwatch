import { useTranslation } from 'react-i18next';
import type { PlanProblem } from './usePlanBehavior';

export function PlanProblemView({ problem }: { problem: PlanProblem }) {
  const { t } = useTranslation();
  if (problem.kind !== 'rules') {
    return t(problem.kind === 'conflict' ? 'plan.conflict' : 'plan.failed');
  }
  return (
    <>
      <p>{t('plan.rulesBroken')}</p>
      <ul className="list-disc pl-5">
        {problem.codes.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </>
  );
}
