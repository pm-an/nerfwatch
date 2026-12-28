import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { TideDrawing } from './buildChart';
import type { Extent } from './layout';

interface TideViewProps {
  tide: TideDrawing;
  open: readonly Extent[];
  /** The id of the text that says what the drawing shows. */
  describedBy: string;
}

/** The tide over the period. For a chosen ship it shows the height it needs and paints the water it can use. */
export function TideView({ tide, open, describedBy }: TideViewProps) {
  const { t } = useTranslation();
  const id = useId();
  return (
    <svg
      role="img"
      aria-label={t('board.tide')}
      aria-describedby={describedBy}
      viewBox="0 0 100 100"
      preserveAspectRatio="none"
      className="block h-28 w-full border-t border-paper-edge"
    >
      {tide.curves.map((curve, index) => (
        <TideCurveView key={curve} curve={curve} open={open} clipId={`${id}-${index}`} />
      ))}
      {tide.needed ? (
        <polyline points={tide.needed} vectorEffect="non-scaling-stroke" className="surface fill-none stroke-ship-preview stroke-2 [stroke-dasharray:6_4]" />
      ) : null}
    </svg>
  );
}

function TideCurveView({ curve, open, clipId }: { curve: string; open: readonly Extent[]; clipId: string }) {
  const points = curve.split(' ');
  const area = `${xOf(points[0])},100 ${curve} ${xOf(points.at(-1))},100`;
  return (
    <>
      <clipPath id={clipId}>
        <polygon points={area} />
      </clipPath>
      <polygon points={area} className="fill-water-shallow" />
      {open.map((window) => (
        <rect key={window.left} x={window.left} y="0" width={window.width} height="100" clipPath={`url(#${clipId})`} className="surface fill-water" />
      ))}
      <polyline points={curve} vectorEffect="non-scaling-stroke" className="fill-none stroke-water-deep stroke-2" />
    </>
  );
}

function xOf(point: string | undefined) {
  return point?.split(',')[0] ?? '0';
}
