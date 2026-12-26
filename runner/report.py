"""Turns graded runs into results/runs.csv, results/chart.svg and the table in README.md."""
import argparse, csv, datetime, json, math, pathlib, statistics
from collections import defaultdict
from html import escape

from verdict import BASELINE_DAYS, day_values, verdict

ROOT = pathlib.Path(__file__).resolve().parent.parent
NAMES = {"1": "Planning rules", "2": "API and database", "3": "Board", "4": "Infrastructure", "5": "Day plan"}
COLUMNS = ["run", "day", "series", "stage", "model", "effort", "cli", "spec", "correctness", "hiddenPassed", "hiddenTotal", "findings", "score", "lines", "erosion", "clonedShare",
           "ownTests", "outputTokens", "turns", "seconds", "timedOut", "void"]
WORDS = {"baseline": "Baseline is being collected", "collecting": "Baseline complete, first comparison window is being collected", "no change": "No drop from the baseline",
         "watch": "One window is worse than the baseline, not confirmed", "control needed": "Two windows are worse, the control model has too few days",
         "both": "Both models are worse: suspect the service, the tool or the machine", "drift": "Worse than the baseline in two windows, control model unchanged"}
STYLE = """
.surface{fill:#ffffff}.ink{fill:#191919}.soft{fill:#666666}.grid{stroke:#e4e4e4;stroke-width:1}
.mean{fill:none;stroke:#257de0;stroke-width:2;stroke-linejoin:round;stroke-linecap:round}.dot{fill:#257de0;stroke:#ffffff;stroke-width:2}.run{fill:#257de0;opacity:.3}
.base{stroke:#666666;stroke-width:1.5;stroke-dasharray:6 4}
text{font:13px system-ui,-apple-system,'Segoe UI',sans-serif}.title{font-size:17px;font-weight:600}.head{font-weight:600}
@media (prefers-color-scheme:dark){.surface{fill:#191919}.ink{fill:#efefef}.soft{fill:#9c9c9c}.grid{stroke:#383838}.mean{stroke:#338ced}.dot{fill:#338ced;stroke:#191919}.run{fill:#338ced}.base{stroke:#9c9c9c}}
"""

def fault(run: dict) -> str:
    """Why a run says nothing about the model. A run stopped by the time limit still counts."""
    if not run["finished"] and not run["timedOut"]:
        return "the service or a usage limit stopped the run"
    others = [name for name in run["served"] if name != run["model"]]
    return f"answered by {', '.join(others)}" if others else ""

def load(folders: pathlib.Path) -> list[dict]:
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

def calendar(rows: list[dict]) -> list[str]:
    """Every date from the first run to the last, so a day without a run stays visible as a gap."""
    found = sorted({datetime.date.fromisoformat(row["day"]) for row in rows})
    return [str(found[0] + datetime.timedelta(step)) for step in range((found[-1] - found[0]).days + 1)] if found else [""]

def panel(rows: list[dict], days: list[str], metric: str, x: float, y: float, width: float, height: float, top: float, bottom: float = 0) -> list[str]:
    percent = metric == "correctness"
    scale = 100 if percent else 1
    across = lambda day: x + width * (days.index(day) + 0.5) / len(days)
    down = lambda value: y + height - height * (min(max(value * scale, bottom), top) - bottom) / (top - bottom)
    out = []
    for tick in (bottom, (bottom + top) / 2, top):
        level = down(tick / scale)
        out.append(f'<line class="grid" x1="{x}" x2="{x + width}" y1="{level:.1f}" y2="{level:.1f}"/><text class="soft" x="{x - 8}" y="{level + 4:.1f}" text-anchor="end">{tick:g}{"%" if percent else ""}</text>')
    if not rows:
        return out + [f'<text class="soft" x="{x + width / 2}" y="{y + height / 2 + 4}" text-anchor="middle">No graded runs yet</text>']
    daily = {day: [row[metric] for row in rows if row["day"] == day] for day in days}
    means = {day: statistics.mean(values) for day, values in daily.items() if values}
    if len(means) >= BASELINE_DAYS:
        base = statistics.mean(list(means.values())[:BASELINE_DAYS])
        out.append(f'<line class="base" x1="{x}" x2="{x + width}" y1="{down(base):.1f}" y2="{down(base):.1f}"/>')
        out.append(f'<text class="soft" x="{x + width}" y="{y - 10}" text-anchor="end">Baseline {base * scale:.{0 if percent and not bottom else 1}f}{"%" if percent else ""}</text>')
    pieces, last = [], None
    for index, day in enumerate(days):
        if day in means:
            pieces.append(f'{"L" if last == index - 1 and last is not None else "M"}{across(day):.1f} {down(means[day]):.1f}')
            last = index
    out.append(f'<path class="mean" d="{"".join(pieces)}"/>')
    for day, values in daily.items():
        out += [f'<circle class="run" cx="{across(day):.1f}" cy="{down(value):.1f}" r="4"><title>{escape(day)}: {value * scale:.1f}</title></circle>' for value in values if len(values) > 1]
    out += [f'<circle class="dot" cx="{across(day):.1f}" cy="{down(value):.1f}" r="{5 if len(days) < 40 else 4}"><title>{escape(day)}, mean: {value * scale:.1f}</title></circle>' for day, value in means.items()]
    day, value = list(means.items())[-1]
    label = f'{value * scale:.{1 if bottom else 0}f}%' if percent else f'{value:.1f}'
    out.append(f'<text class="ink head" x="{x + width + 8}" y="{down(value) + 4:.1f}">{label}</text>')
    return out

def result_name(stages: list[str]) -> str:
    return "Score, 100% is the best plan known" if stages == ["5"] else "Hidden tests passed"

def chart(rows: list[dict], said: str, subject: str, note: str) -> str:
    days = calendar(rows)
    left, wide, tall, gap = 64, 344, 120, 62
    stages = [stage for stage in NAMES if any(row["stage"] == stage for row in rows)] or list(NAMES)
    height = 104 + len(stages) * (tall + gap) + 14
    most = max((row["findings"] for row in rows), default=0)
    top = next(step for step in (2, 4, 6, 10, 20, 40, 100, 1000) if step >= most)
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 960 {height}" role="img" aria-label="{escape(subject + ". " + said)}"><style>{STYLE}</style>',
           f'<rect class="surface" width="960" height="{height}"/><text class="ink title" x="20" y="30">{escape(said)}</text><text class="soft" x="20" y="52">{escape(subject + note)}</text>',
           f'<text class="ink head" x="{left}" y="82">{escape(result_name(stages))}</text><text class="ink head" x="{left + wide + 116}" y="82">Quality findings per 100 lines, lower is better</text>']
    for index, stage in enumerate(stages):
        y = 116 + index * (tall + gap)
        mine = [row for row in rows if row["stage"] == stage]
        out.append(f'<text class="soft" x="{left}" y="{y - 10}">{NAMES[stage]}</text><text class="soft" x="{left + wide + 116}" y="{y - 10}">{NAMES[stage]}</text>')
        lowest = min((row["correctness"] * 100 for row in mine), default=100)
        out += panel(mine, days, "correctness", left, y, wide, tall, *((110, min(90, 10 * math.floor(lowest / 10))) if stage == "5" else (100, 0))) + panel(mine, days, "findings", left + wide + 116, y, wide, tall, top)
    for start in (left, left + wide + 116):
        for day in sorted({days[0], days[-1]}):
            out.append(f'<text class="soft" x="{start + wide * (days.index(day) + 0.5) / len(days):.1f}" y="{height - 26}" text-anchor="middle">{day}</text>')
    out.append('<text class="soft" x="940" y="30" text-anchor="end">nerfwatch by Angry Nerds</text>')
    return "\n".join(out + ["</svg>"])

def table(rows: list[dict], control: list[dict], said: str) -> str:
    count = len(day_values(rows)) if rows else 0
    progress = f"{count} of {BASELINE_DAYS} baseline days" if count <= BASELINE_DAYS else f"{count} days"
    out = [f"**{said}.** {progress}.", "", "| Model | Runs | Score | Findings per 100 lines | Output tokens | Minutes |", "|---|---|---|---|---|---|"]
    for mine, role in ((rows, ""), (control, " (control)")):
        for stage in sorted({row["stage"] for row in mine}):
            part = [row for row in mine if row["stage"] == stage]
            mean = lambda column: statistics.mean(row[column] for row in part)
            out.append(f"| {part[0]['model']}, {part[0]['effort']}{role} | {len(part)} | {mean('correctness'):.1%} | {mean('findings'):.2f} | {mean('outputTokens'):,.0f} | {mean('seconds') / 60:.0f} |")
    return "\n".join(out)

def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--series", required=True)
    parser.add_argument("--control", default="")
    parser.add_argument("--runs", type=pathlib.Path, default=ROOT / ".runs")
    parser.add_argument("--out", type=pathlib.Path, default=ROOT / "results")
    parser.add_argument("--note", default="", help="shown on the chart, for example for simulated data")
    options = parser.parse_args()
    everything = load(options.runs)
    options.out.mkdir(exist_ok=True)
    with (options.out / "runs.csv").open("w", newline="") as file:
        writer = csv.DictWriter(file, COLUMNS)
        writer.writeheader()
        writer.writerows(everything)
    valid = [row for row in everything if not row["void"]]
    rows, control = ([row for row in valid if row["series"] == name] for name in (options.series, options.control))
    said = WORDS[verdict(rows, control)]
    models = sorted({f"{row['model']}, {row['effort']} effort" for row in rows})
    (options.out / "chart.svg").write_text(chart(rows, said, ", ".join(models) or options.series, options.note))
    summary = {"series": options.series, "verdict": said, "days": day_values(rows) if rows else {}, "void": [{"run": row["run"], "reason": row["void"]} for row in everything if row["void"]]}
    (options.out / "summary.json").write_text(json.dumps(summary, indent=2))
    readme = ROOT / "README.md"
    start, end = "<!-- results -->", "<!-- /results -->"
    text = readme.read_text()
    if options.out == ROOT / "results" and start in text:
        readme.write_text(text[:text.index(start) + len(start)] + "\n" + table(rows, control, said) + "\n" + text[text.index(end):])
    print(table(rows, control, said))

if __name__ == "__main__":
    main()
