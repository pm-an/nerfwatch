import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import { labelStyle, spanStyle, type Bar, type Span } from './layout';

const transitTone = { planned: 'bg-water-deep', suggested: 'bg-ship-preview', proposed: 'bg-ship-preview' };
const stayTone = {
  planned: 'bg-ship',
  suggested: 'border-2 border-dashed border-ship-preview bg-paper-raised',
  proposed: 'border-2 border-dashed border-ship-preview bg-paper-raised',
};

function Segment({ span, className }: { span: Span | undefined; className: string }) {
  return span ? (
    <span className={`absolute min-w-[3px] transition-[left,width] duration-300 ${className}`} style={spanStyle(span)} />
  ) : null;
}

function Shape({ bar, label }: { bar: Bar; label: string }) {
  return (
    <>
      <span className="block leading-tight" style={labelStyle(bar.whole)}>
        <span className="block px-1">{label}</span>
      </span>
      <span aria-hidden="true" className="relative block h-4">
        <Segment span={bar.inbound} className={`top-1 h-2 ${transitTone[bar.kind]}`} />
        <Segment span={bar.stay} className={`inset-y-0 rounded-chart ${stayTone[bar.kind]}`} />
        <Segment span={bar.outbound} className={`top-1 h-2 ${transitTone[bar.kind]}`} />
      </span>
    </>
  );
}

interface BarViewProps {
  bar: Bar;
  chosen: boolean;
  onChoose: (callId: string) => void;
}

export function BarView({ bar, chosen, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  if (bar.kind !== 'planned') {
    return (
      <div className="py-1 text-note font-medium text-ship-preview">
        <Shape bar={bar} label={t(`board.${bar.kind}`, { vessel: bar.vessel })} />
      </div>
    );
  }
  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: formatTime(bar.arrival) })}
      aria-current={chosen}
      className="block w-full cursor-pointer py-1 text-left text-note font-medium -outline-offset-2 hover:bg-water-shallow aria-[current=true]:bg-water-shallow"
      onClick={() => {
        onChoose(bar.callId);
      }}
    >
      <Shape bar={bar} label={bar.vessel} />
    </button>
  );
}
