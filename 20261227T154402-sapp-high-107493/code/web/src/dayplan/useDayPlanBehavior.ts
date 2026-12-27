import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, ApiError, type Stay } from '../api/client';
import { reloadHarbour, saveKey } from '../api/queries';
import { chartId, focusFirst, planDayId } from '../shared/focus';
import { requestProposal, type Proposal } from './proposal';

type Alert = 'changed' | 'failed';

// After a render, so that the button that opened the proposal is enabled again if it can be.
const focusOpener = () => {
  requestAnimationFrame(() => { focusFirst(planDayId, chartId); });
};

const isOutdated = (error: Error) => error instanceof ApiError && (error.status === 409 || error.status === 422);

function useSaveDayPlan(close: () => void, setAlert: (alert: Alert) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (stays: Stay[]) => api.saveDayPlan(stays),
    onSuccess: async () => {
      await reloadHarbour(client);
      close();
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        await reloadHarbour(client);
        close();
      }

      setAlert(isOutdated(error) ? 'changed' : 'failed');
    },
  });
}

export function useDayPlanBehavior(from: number | null) {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [alert, setAlert] = useState<Alert | null>(null);
  const saving = useIsMutating({ mutationKey: saveKey }) > 0;
  const close = () => {
    setProposal(null);
    focusOpener();
  };
  const request = useMutation({
    mutationFn: (start: number) => requestProposal(client, start),
    onSuccess: setProposal,
    onError: () => { setAlert('failed'); },
  });
  const save = useSaveDayPlan(close, setAlert);

  return {
    proposal,
    alert,
    saving,
    planning: request.isPending,
    open: () => {
      if (from !== null) {
        setAlert(null);
        request.mutate(from);
      }
    },
    accept: () => {
      if (proposal && !saving) {
        setAlert(null);
        save.mutate(proposal.stays.map(({ callId, berth, arrival, expectedRevision }) => ({ callId, berth, arrival, expectedRevision })));
      }
    },
    discard: () => {
      setAlert(null);
      close();
    },
  };
}

export type DayPlanModel = ReturnType<typeof useDayPlanBehavior>;
