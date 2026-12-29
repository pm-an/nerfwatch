import { useState, type SyntheticEvent } from 'react';
import type { Berth, Call, Slot } from '../api/client';
import { parseInputValue, toInputValue, toIso } from '../time';

interface Entry {
  berth?: string;
  arrival?: string;
}

/** The berth and time fields: what the planner entered, and before that the plan or the suggestion. */
export function usePlanForm(
  call: Call,
  slot: Slot | null | undefined,
  berths: readonly Berth[],
  send: (slot: Slot) => void,
) {
  const [entered, setEntered] = useState<Entry>({});
  const [badTime, setBadTime] = useState(false);
  const planned = call.status === 'Planned' ? call.plannedArrival : null;
  const offered = planned ?? slot?.arrival;
  const berth = entered.berth ?? (planned === null ? slot?.berth : call.plannedBerth) ?? berths[0]?.code ?? '';
  const arrival = entered.arrival ?? (offered === undefined ? '' : toInputValue(Date.parse(offered)));

  return {
    berth,
    arrival,
    badTime,
    enterBerth: (value: string) => {
      setEntered((entry) => ({ ...entry, berth: value }));
    },
    enterArrival: (value: string) => {
      setEntered((entry) => ({ ...entry, arrival: value }));
    },
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const time = parseInputValue(arrival.trim());
      setBadTime(time === undefined);
      if (time !== undefined) {
        // From here on a reload of the call must not replace what the planner saw when saving.
        setEntered({ berth, arrival });
        send({ berth, arrival: toIso(time) });
      }
    },
  };
}
