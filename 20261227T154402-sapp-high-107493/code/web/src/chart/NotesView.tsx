import type { Labelled } from './model';
import { inRow } from './position';

interface NotesViewProps {
  lanes: Labelled[][];
  className: string;
}

/** Texts tied to a moment or a period, such as closure reasons and high waters. */
export function NotesView({ lanes, className }: NotesViewProps) {
  return lanes.map((notes, lane) => (
    <div key={lane} className="grid items-start py-0.5">
      {notes.map((note) => (
        <span
          key={note.key}
          className={`col-start-1 row-start-1 min-w-0 text-note leading-tight wrap-anywhere ${note.alignRight ? 'text-right' : ''} ${className}`}
          style={inRow(note.span)}
        >
          {note.text}
        </span>
      ))}
    </div>
  ));
}
