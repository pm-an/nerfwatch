import type { RulesResponse, TidePoint } from '../api/schema';
import { minutes, type Span } from '../shared/time';

const sampleEvery = minutes(5);

/** The height of the tide between two known points, or null when the points do not cover the moment. */
export function heightAt(points: readonly TidePoint[], time: number) {
  const next = points.findIndex((point) => Date.parse(point.at) >= time);
  const after = points[next];
  if (!after) {
    return null;
  }
  const end = Date.parse(after.at);
  if (end === time) {
    return after.height;
  }
  const before = points[next - 1];
  if (!before) {
    return null;
  }
  const start = Date.parse(before.at);
  const phase = (Math.PI * (time - start)) / (end - start);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(phase);
}

/** The first high water in the period that is still to come, or the first one when the period is not now. */
export function nextHighWater(points: readonly TidePoint[], period: Span, now: number) {
  const from = now >= period.from && now < period.to ? now : period.from;
  return points.find((point, index) => {
    const time = Date.parse(point.at);
    const neighbours = [points[index - 1], points[index + 1]].filter((neighbour) => neighbour !== undefined);
    return time >= from && time < period.to && neighbours.length > 0 && neighbours.every((neighbour) => neighbour.height < point.height);
  });
}

/** The height of the tide that a ship needs to pass the channel. */
export function neededHeight(rules: readonly RulesResponse[], draught: number, time: number) {
  const version = rulesAt(rules, time);
  return version ? draught + version.underKeelClearance - version.channelDepth : null;
}

/** The version of the rules in force. Before the first version starts, the first one applies. */
export function rulesAt(rules: readonly RulesResponse[], time: number) {
  return rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];
}

/** The parts of the period in which the channel is deep enough for a ship. */
export function openWater(points: readonly TidePoint[], rules: readonly RulesResponse[], draught: number, period: Span) {
  const windows: Span[] = [];
  let open: Span | undefined;
  for (let time = period.from; time < period.to; time += sampleEvery) {
    const height = heightAt(points, time);
    const needed = neededHeight(rules, draught, time);
    if (height === null || needed === null || height < needed) {
      open = undefined;
    } else if (open) {
      open.to = time + sampleEvery;
    } else {
      open = { from: time, to: time + sampleEvery };
      windows.push(open);
    }
  }
  return windows;
}
