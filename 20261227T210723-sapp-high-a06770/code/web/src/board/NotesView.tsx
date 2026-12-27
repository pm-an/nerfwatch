import type { Note } from './chartModel';
import type { Placed } from './lanes';

/** A row of short texts along the time axis: hours, high and low water, reasons for closures. */
export function NotesView({ notes, className }: { notes: readonly Placed<Note>[]; className: string }) {
  return (
    <div className="chart-grid">
      {notes.map((note) => (
        <span
          key={note.item.key}
          className={`px-0.5 text-note leading-tight wrap-anywhere ${note.alignEnd ? 'text-right' : 'text-left'} ${className}`}
          style={{
            gridColumn: `${String(note.column.from + 1)} / ${String(note.column.to + 1)}`,
            gridRow: note.lane + 1,
            paddingLeft: `${String(note.labelOffset)}%`,
          }}
        >
          {note.item.label}
        </span>
      ))}
    </div>
  );
}
