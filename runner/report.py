"""Turns graded runs into results/runs.csv, the two charts, the latest screenshot and the texts in README.md.

chart.svg answers the question at a glance. details.svg shows the three measures behind the answer.
"""
import argparse, csv, datetime, json, pathlib, shutil, statistics
from html import escape

from verdict import BASELINE_RUNS, CONTROL_RUNS, FINDINGS, PLAN, TESTS, WINDOW_DAYS, dropped, split, verdict

ROOT = pathlib.Path(__file__).resolve().parent.parent
LAYERS = {"1": "Rules", "2": "API", "3": "Board", "4": "Infrastructure", "5": "Day plan"}
SCREENSHOT = "board-1440.png"
COLUMNS = ["run", "day", "series", "stage", "model", "effort", "cli", "spec", "correctness", "hiddenPassed", "hiddenTotal", "findings", "score", "lines", "erosion", "clonedShare",
           "ownTests", "outputTokens", "turns", "seconds", "timedOut", "void"]
MEASURES = {TESTS: "the hidden tests", PLAN: "the day plan", FINDINGS: "code quality"}
SPREAD = 2.5  # sample standard deviations around the mean of 8 runs in which 19 of 20 further runs land
WIDTH, LEFT, RIGHT = 800, 78, 690  # the drawing, and the plot inside it
SHORTEST = 14  # days, so that a young series does not look like a finished one
STYLE = """
.surface{fill:#ffffff}.ink{fill:#191919}.soft{fill:#666666}.grid{stroke:#e4e4e4;stroke-width:1}
.first{fill:none;stroke:#257de0;stroke-width:3;stroke-linejoin:round;stroke-linecap:round}.firstDot{fill:#257de0;stroke:#ffffff;stroke-width:2}
.second{fill:none;stroke:#8c8c8c;stroke-width:3;stroke-linejoin:round;stroke-linecap:round}.secondDot{fill:#8c8c8c;stroke:#ffffff;stroke-width:2}
.faint{opacity:.45}.range{fill:#257de0;opacity:.14}.base{stroke:#666666;stroke-width:1.5;stroke-dasharray:6 4}.mark{fill:none;stroke:#ffffff;stroke-width:3.5;stroke-linecap:round;stroke-linejoin:round}
.good{fill:#0a8a1e}.wait{fill:#666666}.warn{fill:#b86200}.bad{fill:#dc3c3d}
text{font:17px system-ui,-apple-system,'Segoe UI',sans-serif}.answer{font-size:42px;font-weight:650;letter-spacing:-.01em}.why{font-size:19px}.head{font-weight:600}.now{font-size:24px;font-weight:650}
@media (prefers-color-scheme:dark){.surface{fill:#191919}.ink{fill:#efefef}.soft{fill:#9c9c9c}.grid{stroke:#383838}.first{stroke:#338ced}.firstDot{fill:#338ced;stroke:#191919}.secondDot{stroke:#191919}
.range{fill:#338ced;opacity:.22}.base{stroke:#9c9c9c}}
"""
MARKS = {"good": "M-8 1L-2.5 6.5L8-6", "wait": "M0-8V0L5.5 4", "warn": "M0-8V1.5M0 8V8", "bad": "M0-8V7M-6 1.5L0 7.5L6 1.5"}

def fault(run: dict) -> str:
    """Why a run says nothing about the model. A run stopped by the time limit still counts."""
    if not run["finished"] and not run["timedOut"]:
        return "the service or a usage limit stopped the run"
    others = [name for name in run["served"] if name != run["model"]]
    return f"answered by {', '.join(others)}" if others else ""

def load(folders: pathlib.Path) -> list[dict]:
    """One row per run and layer, as published in runs.csv."""
    rows = []
    for folder in sorted(folders.iterdir()):
        if not (folder / "run.json").exists() or folder.name.startswith(("REF-", "VOID-")):
            continue
        void = json.loads((folder / "void.json").read_text())["reason"] if (folder / "void.json").exists() else ""
        graded = (folder / "grade.json").exists()
        if not void and not graded:
            continue
        run = json.loads((folder / ("grade.json" if graded else "run.json")).read_text())
        void = void or fault(run)
        for part, result in run.get("parts", {run["stage"]: {}}).items():
            quality = result.get("quality", {})
            lines = quality.get("lines", 0)
            rows.append({**{name: result.get(name, run.get(name, "")) for name in COLUMNS}, **{name: quality.get(name, "") for name in ("score", "lines", "erosion", "clonedShare")},
                         "stage": part, "day": run["started"][:10], "findings": round(quality.get("score", 0) * 100 / lines, 3) if lines else 0.0, "void": void})
    return rows

def per_run(rows: list[dict]) -> list[dict]:
    """One record per run: the layers, their mean, and the three measures of the verdict."""
    made = []
    for name in dict.fromkeys(row["run"] for row in rows):
        parts = [row for row in rows if row["run"] == name]
        layers = {row["stage"]: row["correctness"] for row in parts}
        total = sum(row["hiddenTotal"] or 0 for row in parts)
        lines = sum(row["lines"] or 0 for row in parts)
        made.append({**{key: parts[0][key] for key in ("run", "day", "model", "effort", "outputTokens", "seconds")}, "layers": layers, "overall": statistics.mean(layers.values()),
                     "tests": sum(row["hiddenPassed"] for row in parts) / total if total else None, "plan": layers.get("5"),
                     "findings": sum(row["score"] or 0 for row in parts) * 100 / lines if lines else 0.0})
    return made

def family(run: dict) -> str:
    return run["model"].removeprefix("claude-").split("-")[0].capitalize()

def full_name(run: dict) -> str:
    return f"Claude {family(run)} {'.'.join(run['model'].removeprefix('claude-').split('-')[1:])}"

def worse_in(runs: list[dict]) -> str:
    """The measures in which the last window is below the baseline, in words."""
    before, days = split(runs)
    window = list(days.values())[-WINDOW_DAYS:]
    return " and ".join(MEASURES[name] for name in before[0] if dropped([{name: run[name]} for run in before], [{name: day[name]} for day in window]))

def answer(runs: list[dict], control: list[dict]) -> tuple[str, str, str]:
    """The verdict for a reader with five seconds: its tone, the answer and one sentence."""
    said, name = verdict(runs, control), family(runs[0])
    beside = family(control[0]) if control else ""
    if said == "baseline":
        return "wait", "Learning what is normal", f"{len(runs)} of {BASELINE_RUNS} first runs are done. The comparison starts after them."
    if said == "collecting":
        done = len(split(runs)[1])
        return "wait", "Too early to tell", f"{done} of {WINDOW_DAYS} days measured. The first answer needs {WINDOW_DAYS - done} more."
    return {"no change": ("good", "Yes, no drop so far", f"The last {WINDOW_DAYS} days are not clearly worse than the first day."),
            "watch": ("warn", "A dip, not confirmed", f"The last {WINDOW_DAYS} days are worse in {worse_in(runs)}. An alarm needs {2 * WINDOW_DAYS} days."),
            "control needed": ("warn", f"{name} dipped", f"It is worse in {worse_in(runs)}. The control model has too few days to compare."),
            "both": ("warn", "Both models dipped", f"{name} and {beside} fell together, so suspect the service or the tool."),
            "drift": ("bad", f"No, {name} got worse", f"{2 * WINDOW_DAYS} days in a row are worse in {worse_in(runs)}, while {beside} held.")}[said]

def later_days(*series: list[dict]) -> list[str]:
    """Every date after the baselines, so a day without a run stays visible as a gap."""
    found = sorted({datetime.date.fromisoformat(run["day"]) for runs in series for run in runs})
    return [str(found[0] + datetime.timedelta(step)) for step in range((found[-1] - found[0]).days + 1)] if found else []

def daily(runs: list[dict], value) -> dict[str, float]:
    days: dict[str, list[float]] = {}
    for run in runs:
        if (found := value(run)) is not None:
            days.setdefault(run["day"], []).append(found)
    return {day: statistics.mean(those) for day, those in days.items()}

def short(day: str) -> str:
    date = datetime.date.fromisoformat(day)
    return f"{date.day} {date:%b}"

def scale(values: list[float]) -> tuple[float, float]:
    """The bottom and the top of a percent axis, close enough for a drop of one point to show."""
    top = 110 if max(values) > 101 else 100
    return next(step for step in ((90, 70, 50, 10, -10) if top > 100 else (94, 90, 80, 60, 40, 20, 0)) if step <= max(min(values), 0) or step <= 0), top

class Plot:
    """One set of axes: the baseline runs in the first slot, then one slot a day."""

    def __init__(self, days: list[str], y: float, height: float, bottom: float, top: float, unit: str):
        self.days, self.y, self.height, self.bottom, self.top, self.unit = days, y, height, bottom, top, unit
        self.pitch = (RIGHT - LEFT) / (max(len(days), SHORTEST) + 1)
        self.out: list[str] = []
        for tick in (bottom, (bottom + top) / 2, top):
            self.out.append(f'<line class="grid" x1="{LEFT}" x2="{RIGHT}" y1="{self.down(tick):.1f}" y2="{self.down(tick):.1f}"/>'
                            f'<text class="soft" x="{LEFT - 10}" y="{self.down(tick) + 6:.1f}" text-anchor="end">{tick:g}{unit}</text>')

    def across(self, slot: float) -> float:
        return LEFT + self.pitch * (slot + 0.5)

    def down(self, value: float) -> float:
        return self.y + self.height * (self.top - min(max(value, self.bottom), self.top)) / (self.top - self.bottom)

    def first_runs(self, values: list[float], style: str, middle: float = 0.0, spread: float = 0.7) -> None:
        room = min(self.pitch, 40)
        for index, value in enumerate(values):
            beside = room * (middle + spread * ((index + 0.5) / len(values) - 0.5))
            self.out.append(f'<circle class="{style} faint" cx="{self.across(0) + beside:.1f}" cy="{self.down(value):.1f}" r="4.5"/>')

    def line(self, values: dict[str, float], style: str, name: str) -> None:
        pieces, last = [], None
        for step, day in enumerate(self.days):
            if day in values:
                pieces.append(f'{"L" if last == step - 1 and last is not None else "M"}{self.across(step + 1):.1f} {self.down(values[day]):.1f}')
                last = step
        self.out.append(f'<path class="{style}" d="{"".join(pieces)}"{' style="stroke-width:2"' if self.pitch < 8 else ""}/>')
        for day, value in values.items():
            if self.pitch >= 14 or day == max(values):
                self.out.append(f'<circle class="{style}Dot" cx="{self.across(self.days.index(day) + 1):.1f}" cy="{self.down(value):.1f}" r="{6.5 if day == max(values) else 5}"><title>{escape(name)}, {short(day)}: {value:.1f}{self.unit}</title></circle>')

    def dates(self) -> None:
        """The first day, the last one, and the months between them where there is room."""
        level, last = self.y + self.height + 28, len(self.days)
        self.out.append(f'<text class="soft" x="{LEFT - 10}" y="{level}">First day</text>')
        if self.across(last) - LEFT > 100:
            self.out.append(f'<text class="soft" x="{self.across(last):.1f}" y="{level}" text-anchor="middle">{short(self.days[-1])}</text>')
        for slot, day in enumerate(self.days, 1):
            if day.endswith("-01") and self.across(slot) - LEFT > 110 and self.across(last) - self.across(slot) > 70:
                self.out.append(f'<text class="soft" x="{self.across(slot):.1f}" y="{level}" text-anchor="middle">{short(day)}</text>')

def drawing(height: int, label: str, parts: list[str]) -> str:
    return "\n".join([f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {height}" role="img" aria-label="{escape(label)}"><style>{STYLE}</style>',
                      f'<rect class="surface" width="{WIDTH}" height="{height}" rx="12"/>', *parts, "</svg>"])

def glance(runs: list[dict], control: list[dict], note: str) -> str:
    """One question, one answer, one line."""
    tone, headline, why = answer(runs, control)
    start = datetime.date.fromisoformat(runs[0]["day"])
    question = f"Does {full_name(runs[0])} still build software as well as on {start.day} {start:%B %Y}?"
    first, later = runs[:BASELINE_RUNS], runs[BASELINE_RUNS:]
    normal, line = [run["overall"] * 100 for run in first], daily(later, lambda run: run["overall"] * 100)
    plot = Plot(later_days(later), 226, 170, *scale([*normal, *line.values()]), "%")
    if len(first) == BASELINE_RUNS:
        reach = SPREAD * statistics.stdev(normal)
        high, low = plot.down(statistics.mean(normal) + reach), plot.down(statistics.mean(normal) - reach)
        plot.out.append(f'<rect class="range" x="{LEFT}" y="{high:.1f}" width="{RIGHT - LEFT}" height="{low - high:.1f}" rx="3"/>')
    plot.first_runs(normal, "firstDot")
    if line:
        plot.line(line, "first", family(runs[0]))
        end = max(line)
        plot.out.append(f'<text class="ink now" x="{plot.across(plot.days.index(end) + 1) + 15:.1f}" y="{plot.down(line[end]) + 8:.1f}">{line[end]:.1f}%</text>')
        plot.dates()
    return drawing(476, f"{question} {headline}. {why}", [
        f'<text class="soft" x="32" y="44">{escape(question)}{f" ({escape(note)})" if note else ""}</text>',
        f'<circle class="{tone}" cx="50" cy="83" r="18"/><path class="mark" transform="translate(50 83)" d="{MARKS[tone]}"/><text class="ink answer" x="82" y="98">{escape(headline)}</text>',
        f'<text class="ink why" x="32" y="140">{escape(why)}</text>',
        f'<circle class="firstDot" cx="39" cy="184" r="7"/><text class="soft" x="54" y="190">Score of the day</text><rect class="range" x="206" y="175" width="26" height="18" rx="3"/><text class="soft" x="242" y="190">Normal range, set on the first day</text>',
        *plot.out, f'<text class="soft" x="{WIDTH - 32}" y="458" text-anchor="end">nerfwatch by Angry Nerds</text>'])

def details(runs: list[dict], control: list[dict], note: str) -> str:
    """The three measures of the verdict, for both models."""
    both = [(runs[:BASELINE_RUNS], runs[BASELINE_RUNS:], "first"), (control[:CONTROL_RUNS], control[CONTROL_RUNS:], "second")]
    days = later_days(*(later for _, later, _ in both))
    names = [family(those[0]) if those else "" for those in (runs, control)]
    parts = [f'<text class="ink head" x="32" y="42">What the answer is based on{f" ({escape(note)})" if note else ""}</text>', f'<circle class="firstDot" cx="39" cy="68" r="7"/><text class="soft" x="54" y="74">{names[0]}</text>']
    if control:
        parts.append(f'<circle class="secondDot" cx="129" cy="68" r="7"/><text class="soft" x="144" y="74">{names[1]}, the control</text>')
    parts.append(f'<line class="base" x1="{312 if control else 122}" x2="{344 if control else 154}" y1="68" y2="68"/><text class="soft" x="{354 if control else 164}" y="74">{names[0]} on the first day</text>')
    panels = ((TESTS, 100, "%", "Hidden tests passed"), (PLAN, 100, "%", "Day plan, against the best plan known"), (FINDINGS, 1, "", "Quality findings per 100 lines, lower is better"))
    for index, (measure, factor, unit, title) in enumerate(panels):
        value = lambda run: None if run[measure] is None else run[measure] * factor
        known = [found for those in (runs, control) for run in those if (found := value(run)) is not None]
        if not known:
            continue
        bottom, top = scale(known) if unit else (0, next(step for step in (2, 4, 6, 10, 20, 40, 100, 1000) if step >= max(known)))
        plot = Plot(days, 144 + index * 186, 106, bottom, top, unit)
        plot.out.append(f'<text class="ink head" x="32" y="{plot.y - 20}">{title}</text>')
        first = [found for run in both[0][0] if (found := value(run)) is not None]
        if len(first) == BASELINE_RUNS:
            level = plot.down(statistics.mean(first))
            plot.out.append(f'<line class="base" x1="{LEFT}" x2="{RIGHT}" y1="{level:.1f}" y2="{level:.1f}"/>')
        ends = []
        for (start, later, style), name, middle in reversed(list(zip(both, names, (-0.22, 0.22)))):
            plot.first_runs([found for run in start if (found := value(run)) is not None], f"{style}Dot", middle, 0.4)
            if line := daily(later, value):
                plot.line(line, style, name)
                ends.append([plot.down(line[max(line)]) + 6, f"{line[max(line)]:.1f}{unit}", style])
        ends.sort()
        if len(ends) == 2 and ends[1][0] - ends[0][0] < 24:
            middle = (ends[0][0] + ends[1][0]) / 2
            ends[0][0], ends[1][0] = middle - 12, middle + 12
        for level, text, style in ends:
            plot.out.append(f'<circle class="{style}Dot" cx="{RIGHT + 18}" cy="{level - 6:.1f}" r="5"/><text class="{"ink head" if style == "first" else "soft"}" x="{RIGHT + 30}" y="{level:.1f}">{text}</text>')
        if index == len(panels) - 1 and days:
            plot.dates()
        parts += plot.out
    return drawing(670, "Hidden tests, day plan and quality findings by day, for both models", parts)

def table(runs: list[dict], control: list[dict]) -> str:
    """The first day beside the last window, one row a layer."""
    columns = []
    for those, first in ((runs, BASELINE_RUNS), (control, CONTROL_RUNS)):
        if not those:
            continue
        window = sorted({run["day"] for run in those[first:]})[-WINDOW_DAYS:]
        columns.append((f"{family(those[0])}, first day", those[:first]))
        if window:
            columns.append((f"{family(those[0])}, last {'day' if len(window) == 1 else f'{len(window)} days'}", [run for run in those[first:] if run["day"] in window]))
    layers = [name for name in LAYERS if any(name in run["layers"] for run in runs)]
    rows = [("**Overall**", lambda run: run["overall"], "{:.1%}"), *((LAYERS[name], lambda run, name=name: run["layers"].get(name, 0), "{:.1%}") for name in layers),
            ("Findings per 100 lines", lambda run: run["findings"], "{:.1f}"), ("Minutes", lambda run: run["seconds"] / 60, "{:.0f}")]
    out = [f"| | {' | '.join(title for title, _ in columns)} |", "|---" * (len(columns) + 1) + "|"]
    return "\n".join(out + [f"| {title} | {' | '.join(form.format(statistics.mean(value(run) for run in those)) for _, those in columns)} |" for title, value, form in rows])

def screenshot(runs: list[dict], archive: pathlib.Path, out: pathlib.Path) -> str:
    """The board of the newest run that has one."""
    for run in sorted(runs, key=lambda run: run["run"], reverse=True):
        if (picture := archive / run["run"] / "screenshots" / SCREENSHOT).exists():
            shutil.copy(picture, out / "board.png")
            return f"\n\nThe board {family(run)} built on {run['day']}:\n\n![Board built on {run['day']}](results/board.png)"
    return ""

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--series", required=True)
    parser.add_argument("--control", default="")
    parser.add_argument("--runs", type=pathlib.Path, default=ROOT / ".runs")
    parser.add_argument("--out", type=pathlib.Path, default=ROOT / "results")
    parser.add_argument("--note", default="", help="shown on the charts, for example: simulated")
    options = parser.parse_args()
    everything = load(options.runs)
    options.out.mkdir(exist_ok=True)
    with (options.out / "runs.csv").open("w", newline="") as file:
        writer = csv.DictWriter(file, COLUMNS)
        writer.writeheader()
        writer.writerows(everything)
    valid = [row for row in everything if not row["void"]]
    runs, control = (per_run([row for row in valid if row["series"] == name]) for name in (options.series, options.control))
    if not runs:
        return print("No valid runs yet")
    _, headline, why = answer(runs, control)
    (options.out / "chart.svg").write_text(glance(runs, control, options.note))
    (options.out / "details.svg").write_text(details(runs, control, options.note))
    void = {row["run"]: row["void"] for row in everything if row["void"]}
    summary = {"series": options.series, "verdict": headline, "why": why, "days": split(runs)[1], "void": [{"run": run, "reason": reason} for run, reason in void.items()]}
    (options.out / "summary.json").write_text(json.dumps(summary, indent=2))
    texts = {"results": f"**{headline}.** {why}{screenshot(runs, options.runs, options.out)}", "details": table(runs, control)}
    if options.out == ROOT / "results":
        readme = (ROOT / "README.md").read_text()
        for name, text in texts.items():
            before, _, rest = readme.partition(f"<!-- {name} -->")
            readme = f"{before}<!-- {name} -->\n{text}\n<!-- /{name} -->{rest.partition(f'<!-- /{name} -->')[2]}" if rest else readme
        (ROOT / "README.md").write_text(readme)
    print("\n\n".join(texts.values()))

if __name__ == "__main__":
    main()
