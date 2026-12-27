import { useTranslation } from 'react-i18next';
import { formatShort } from '../shared/time';
import { NAME_WIDTH, type Bar } from './lanes';

interface BarViewProps {
  bar: Bar;
  selected: boolean;
  onSelect: (callId: string) => void;
}

function BarShape({ bar }: { bar: Bar }) {
  return (
    <>
      <span aria-hidden className={`absolute inset-0 ${bar.proposed ? 'hatch-proposed' : 'hatch-planned'}`} />
      <span
        aria-hidden
        className={`absolute inset-y-0 ${bar.proposed ? 'bg-ship-preview' : 'bg-ship'}`}
        style={{ left: `${String(bar.stayLeft)}%`, width: `${String(bar.stayWidth)}%` }}
      />
    </>
  );
}

function BarName({ bar, selected }: { bar: Bar; selected: boolean }) {
  const long = bar.nameLines > 1;
  return (
    <span
      className={`absolute bottom-full mb-1 text-left text-note leading-[18px] ${bar.nameAt === 'start' ? '-left-0.5' : '-right-0.5'} ${long ? 'break-all' : 'whitespace-nowrap'} ${selected ? 'underline decoration-2' : ''} ${bar.proposed ? 'italic' : ''}`}
      style={long ? { width: NAME_WIDTH } : undefined}
    >
      {bar.vessel}
    </span>
  );
}

export function BarView({ bar, selected, onSelect }: BarViewProps) {
  const { t } = useTranslation();
  const position = { left: `${String(bar.left)}%`, width: `${String(bar.width)}%` };
  const shape = 'absolute bottom-1 h-6 min-w-1.5 rounded-chart border-2 bg-paper-raised';

  // A proposal is a picture of what could be: nothing to choose until it is saved.
  if (bar.proposed) {
    return (
      <div className={`settle ${shape} border-dashed border-ship-preview`} style={position}>
        <BarShape bar={bar} />
        <BarName bar={bar} selected={selected} />
      </div>
    );
  }

  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: formatShort(bar.arrival) })}
      aria-current={selected ? 'true' : undefined}
      className={`cursor-pointer ${shape} border-ship`}
      style={position}
      onClick={() => {
        onSelect(bar.callId);
      }}
    >
      <BarShape bar={bar} />
      <BarName bar={bar} selected={selected} />
    </button>
  );
}
