import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { TIDE_HEIGHT, type Span, type TideDrawing } from './layout';

interface TideViewProps {
  width: number;
  drawing: TideDrawing;
  summary: string;
  /** When the channel is deep enough for the chosen ship. */
  passable: readonly Span[];
}

const PASSABLE_STRIP = 8;

export function TideView({ width, drawing, summary, passable }: TideViewProps) {
  const { t } = useTranslation();
  const id = useId();
  return (
    <>
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={id}
        width={width}
        height={TIDE_HEIGHT}
        className="absolute inset-0"
      >
        <desc id={id}>{summary}</desc>
        <path d={drawing.area} className="fill-water" />
        <path d={drawing.line} className="fill-none stroke-water-deep stroke-2" />
        {passable.map(({ left, width: wide }) => (
          <rect
            key={left}
            x={left}
            y={TIDE_HEIGHT - PASSABLE_STRIP}
            width={wide}
            height={PASSABLE_STRIP}
            className="fill-water-deep"
          />
        ))}
      </svg>
      {drawing.labels.map((label) => (
        <span
          key={label.left}
          aria-hidden="true"
          className="absolute text-center text-note whitespace-nowrap"
          style={{ left: label.left, top: label.top, width: label.width }}
        >
          {label.text}
        </span>
      ))}
    </>
  );
}
