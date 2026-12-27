import { useQuery } from '@tanstack/react-query';
import { useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import { useElementWidth } from '../shared/useElementWidth';
import { clockText, momentText, type Period } from '../shared/time';
import { Scale, drawTide, layOutClosures, layOutLanes, layOutTicks, spansBetween, type Ship } from './layout';
import { useTextMeasure } from './useTextMeasure';
import { nextHighWater, passableWindows, toWater } from './water';

/** Narrower than this, 48 hours are too tight to read, so the chart scrolls inside its frame. */
const NARROWEST = 960;

export interface ChartInput {
  board: BoardResponse;
  period: Period;
  chosen: CallResponse | null;
  /** The stays of a proposed day plan, or null when there is none on the screen. */
  proposed: readonly Ship[] | null;
  onChoose: (call: CallResponse) => void;
}

function plannedShips(calls: readonly CallResponse[]): Ship[] {
  return calls.flatMap((call): Ship[] =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [
          {
            callId: call.id,
            vessel: call.vesselName,
            berth: call.plannedBerth,
            arrival: Date.parse(call.plannedArrival),
            stayMinutes: call.stayMinutes,
            kind: 'planned',
          },
        ]
      : [],
  );
}

/** The suggested slot of the chosen call, unless its plan is already there. */
function useSuggestedShips(chosen: CallResponse | null): Ship[] {
  const { data: slot } = useQuery({ ...suggestionQuery(chosen?.id ?? ''), enabled: chosen !== null });
  if (!chosen || !slot) {
    return [];
  }
  const arrival = Date.parse(slot.arrival);
  const isPlannedThere =
    chosen.status === 'Planned' && chosen.plannedBerth === slot.berth && Date.parse(chosen.plannedArrival ?? '') === arrival;
  return isPlannedThere
    ? []
    : [
        {
          callId: chosen.id,
          vessel: chosen.vesselName,
          berth: slot.berth,
          arrival,
          stayMinutes: chosen.stayMinutes,
          kind: 'proposed',
        },
      ];
}

export function useChartBehavior({ board, period, chosen, proposed, onChoose }: ChartInput) {
  const { t } = useTranslation();
  const frame = useRef<HTMLDivElement>(null);
  const frameWidth = useElementWidth(frame);
  const measure = useTextMeasure();
  const suggested = useSuggestedShips(chosen);

  const scale = new Scale(period, Math.max(NARROWEST, frameWidth));
  const tide = toWater(board.tides);
  const high = nextHighWater(tide, period.from);
  const passable = chosen ? passableWindows(tide, board.rules, chosen.draught, period) : [];
  const spans = passable.map((window) => scale.span(window)).filter((span) => span !== null);
  const ships = [...plannedShips(board.calls), ...(proposed ?? suggested)];

  return {
    frame,
    frameWidth: frameWidth || NARROWEST,
    width: scale.width,
    ticks: layOutTicks(scale),
    closures: layOutClosures(board.closures, scale),
    lanes: layOutLanes(board.berths, ships, board.rules, tide, scale, measure),
    tide: drawTide(tide, scale, (point) => t('chart.height', { height: point.height, time: clockText(point.at) }), measure),
    tideSummary: high
      ? t('board.tideSummary', { height: high.height, time: momentText(high.at) })
      : t('board.tideUnknown'),
    passable: spans,
    veils: chosen ? spansBetween(spans, scale.width) : [],
    passingVessel: chosen?.vesselName ?? null,
    choose: (callId: string) => {
      const call = board.calls.find((candidate) => candidate.id === callId);
      if (call) {
        onChoose(call);
      }
    },
  };
}

export type ChartBehavior = ReturnType<typeof useChartBehavior>;
