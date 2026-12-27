import { useState, type SyntheticEvent } from 'react';
import { parseField } from '../time';

export interface Plan {
  berth: string;
  arrival: string;
}

interface Draft {
  berth?: string;
  arrival?: string;
}

interface PlanFormOptions {
  /** Shown until the planner chooses another berth. */
  initialBerth: string;
  onPlan: (plan: Plan) => void;
  onWrongFormat: () => void;
}

/** What the planner entered; it stays until a plan is saved. */
export function usePlanForm({ initialBerth, onPlan, onWrongFormat }: PlanFormOptions) {
  const [draft, setDraft] = useState<Draft>({});
  const [badTime, setBadTime] = useState(false);
  const berth = draft.berth ?? initialBerth;
  const arrival = draft.arrival ?? '';

  return {
    berth,
    arrival,
    badTime,
    setBerth: (value: string) => { setDraft((current) => ({ ...current, berth: value })); },
    setArrival: (value: string) => { setDraft((current) => ({ ...current, arrival: value })); },
    clear: () => { setDraft({}); },
    dismissError: () => { setBadTime(false); },
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const moment = parseField(arrival);
      setBadTime(moment === null);
      if (moment === null) {
        onWrongFormat();
      } else {
        setDraft({ berth, arrival });
        onPlan({ berth, arrival: moment });
      }
    },
  };
}
