"""Turns graded runs into results/runs.csv, results/chart.svg, the latest screenshot and the table in README.md."""
import argparse, csv, datetime, json, math, pathlib, shutil, statistics
from html import escape

from verdict import BASELINE_RUNS, split, verdict

ROOT = pathlib.Path(__file__).resolve().parent.parent
LAYERS = {"1": "Rules", "2": "API", "3": "Board", "4": "Infrastructure", "5": "Day plan"}
SCREENSHOT = "board-1440.png"
COLUMNS = ["run", "day", "series", "stage", "model", "effort", "cli", "spec", "correctness", "hiddenPassed", "hiddenTotal", "findings", "score", "lines", "erosion", "clonedShare",
           "ownTests", "outputTokens", "turns", "seconds", "timedOut", "void"]
WORDS = {"baseline": "Baseline is being collected", "collecting": "Baseline complete, the first five days are being collected", "no change": "No drop from the baseline",
         "watch": "One window is worse than the baseline, not confirmed", "control needed": "Two windows are worse, the control model has too few days",
         "both": "Both models are worse: suspect the service, the tool or the machine", "drift": "Worse than the baseline in two windows, control model unchanged"}
STYLE = """
.surface{fill:#ffffff}.ink{fill:#191919}.soft{fill:#666666}.grid{stroke:#e4e4e4;stroke-width:1}
.mean{fill:none;stroke:#257de0;stroke-width:2;stroke-linejoin:round;stroke-linecap:round}.dot{fill:#257de0;stroke:#ffffff;stroke-width:2}
.beside{fill:none;stroke:#8c8c8c;stroke-width:2;stroke-linejoin:round;stroke-linecap:round}.besideDot{fill:#8c8c8c;stroke:#ffffff;stroke-width:2}
.base{stroke:#666666;stroke-width:1.5;stroke-dasharray:6 4}
text{font:13px system-ui,-apple-system,'Segoe UI',sans-serif}.title{font-size:17px;font-weight:600}.head{font-weight:600}
@media (prefers-color-scheme:dark){.surface{fill:#191919}.ink{fill:#efefef}.soft{fill:#9c9c9c}.grid{stroke:#383838}.mean{stroke:#338ced}.dot{fill:#338ced;stroke:#191919}.beside{stroke:#8c8c8c}.besideDot{stroke:#191919}.base{stroke:#9c9c9c}}
"""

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

def calendar(runs: list[dict]) -> list[str]:
    """Every date from the first run to the last, so a day without a run stays visible as a gap."""
    found = sorted({datetime.date.fromisoformat(run["day"]) for run in runs})
    return [str(found[0] + datetime.timedelta(step)) for step in range((found[-1] - found[0]).days + 1)] if found else [""]

def daily(runs: list[dict], value) -> dict[str, float]:
    days: dict[str, list[float]] = {}
    for run in runs:
        if (found := value(run)) is not None:
            days.setdefault(run["day"], []).append(found)
    return {day: statistics.mean(those) for day, those in days.items()}

def baseline(runs: list[dict], value) -> float | None:
    found = [value(run) for run in runs[:BASELINE_RUNS]]
    return statistics.mean(found) if len(found) == BASELINE_RUNS and None not in found else None

def panel(lines: list[tuple[str, dict[str, float]]], base: float | None, days: list[str], box: tuple[float, float, float, float], title: str, percent: bool = True) -> list[str]:
    """One small chart. The first line is the tested model, a second one the control, the dashed one the baseline of the first."""
    x, y, width, height = box
    values = [value for _, line in lines for value in line.values()]
    bottom = min(90, 10 * math.floor(min(values, default=100) / 10)) if percent else 0
    top = (110 if max(values, default=0) > 100 else 100) if percent else next(step for step in (2, 4, 6, 10, 20, 40, 100, 1000) if step >= max(values, default=0))
    across = lambda day: x + width * (days.index(day) + 0.5) / len(days)
    down = lambda value: y + height * (top - value) / (top - bottom)
    out = [f'<text class="ink head" x="{x}" y="{y - 12}">{escape(title)}</text>']
    for tick in (bottom, (bottom + top) / 2, top):
        out.append(f'<line class="grid" x1="{x}" x2="{x + width}" y1="{down(tick):.1f}" y2="{down(tick):.1f}"/>'
                   f'<text class="soft" x="{x - 6}" y="{down(tick) + 4:.1f}" text-anchor="end">{tick:g}{"%" if percent else ""}</text>')
    if base is not None:
        out.append(f'<line class="base" x1="{x}" x2="{x + width}" y1="{down(base):.1f}" y2="{down(base):.1f}"/>')
    ends, roomy = [], width / len(days) >= 8
    for index, (name, line) in reversed(list(enumerate(lines))):
        if not line:
            continue
        pieces, last = [], None
        for step, day in enumerate(days):
            if day in line:
                pieces.append(f'{"M" if last is None or last != step - 1 else "L"}{across(day):.1f} {down(line[day]):.1f}')
                last = step
        out.append(f'<path class="{("mean", "beside")[index]}" d="{"".join(pieces)}"/>')
        out += [f'<circle class="{("dot", "besideDot")[index]}" cx="{across(day):.1f}" cy="{down(value):.1f}" r="{4 if len(days) < 40 else 3}"><title>{escape(name)} {day}: {value:.1f}</title></circle>' for day, value in line.items() if roomy or day == max(line)]
        value = list(line.values())[-1]
        if name or index == 0:
            ends.append([down(value) + 4, f'{value:.1f}{"%" if percent else ""}', name if len(lines) > 1 else "", ("ink head", "soft")[index]])
    ends.sort()
    if len(ends) == 2 and ends[1][0] - ends[0][0] < 16:
        middle = (ends[0][0] + ends[1][0]) / 2
        ends[0][0], ends[1][0] = middle - 8, middle + 8
    return out + [f'<text class="{style}" x="{x + width + 8}" y="{level:.1f}">{escape(f"{label} {name}".strip())}</text>' for level, label, name, style in ends]

def family(run: dict) -> str:
    return run["model"].removeprefix("claude-").split("-")[0].capitalize()

def chart(runs: list[dict], control: list[dict], said: str, subject: str, note: str) -> str:
    days = calendar(runs + control)
    both = [(family(those[0]) if those else "", those) for those in (runs, control)]
    percent = lambda value: lambda run: None if value(run) is None else value(run) * 100
    layers = [name for name in LAYERS if any(name in run["layers"] for run in runs)]
    height = 452 if len(layers) > 1 else 282
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 960 {height}" role="img" aria-label="{escape(subject + ". " + said)}"><style>{STYLE}</style>',
           f'<rect class="surface" width="960" height="{height}"/><text class="ink title" x="20" y="30">{escape(said)}</text><text class="soft" x="20" y="52">{escape(subject + note)}</text>',
           '<text class="soft" x="940" y="30" text-anchor="end">nerfwatch by Angry Nerds</text>']
    out += panel([(name, daily(those, percent(lambda run: run["overall"]))) for name, those in both], baseline(runs, percent(lambda run: run["overall"])), days, (60, 104, 420, 130), "Overall score, mean of the layers")
    out += panel([(name, daily(those, lambda run: run["findings"])) for name, those in both], baseline(runs, lambda run: run["findings"]), days, (640, 104, 210, 130), "Quality findings per 100 lines, lower is better", False)
    for start, width in ((60, 420), (640, 210)):
        for day in sorted({days[0], days[-1]}):
            out.append(f'<text class="soft" x="{start + width * (days.index(day) + 0.5) / len(days):.1f}" y="256" text-anchor="middle">{day[5:]}</text>')
    if len(layers) > 1:
        for index, name in enumerate(layers):
            out += panel([("", daily(those, percent(lambda run, name=name: run["layers"].get(name)))) for _, those in both], baseline(runs, percent(lambda run, name=name: run["layers"].get(name))), days, (60 + index * 182, 316, 74, 84), LAYERS[name])
        out.append(f'<text class="soft" x="20" y="434">By layer, in the same colours: hidden tests passed, and for the day plan the score against the best plan known.</text>')
    return "\n".join(out + ["</svg>"])

def table(runs: list[dict], control: list[dict], said: str) -> str:
    count = len(split(runs)[1]) if len(runs) >= BASELINE_RUNS else 0
    layers = [name for name in LAYERS if any(name in run["layers"] for run in runs)]
    names = ["Overall", *(LAYERS[name] for name in layers)] if len(layers) > 1 else ["Score"]
    out = [f"**{said}.** " + (f"{count} {'day' if count == 1 else 'days'} after the baseline." if len(runs) >= BASELINE_RUNS else f"{len(runs)} of {BASELINE_RUNS} baseline runs."), "",
           f"| Model | Runs | {' | '.join(names)} | Findings per 100 lines | Minutes |", "|---" * (len(names) + 4) + "|"]
    for those, role in ((runs, ""), (control, " (control)")):
        if those:
            scores = [lambda run: run["overall"], *((lambda run, name=name: run["layers"].get(name, 0)) for name in layers)][:len(names)]
            cells = [f"{statistics.mean(score(run) for run in those):.1%}" for score in scores]
            out.append(f"| {those[0]['model']}, {those[0]['effort']}{role} | {len(those)} | {' | '.join(cells)} | {statistics.mean(run['findings'] for run in those):.1f} | {statistics.mean(run['seconds'] for run in those) / 60:.0f} |")
    return "\n".join(out)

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
    parser.add_argument("--note", default="", help="shown on the chart, for example for simulated data")
    options = parser.parse_args()
    everything = load(options.runs)
    options.out.mkdir(exist_ok=True)
    with (options.out / "runs.csv").open("w", newline="") as file:
        writer = csv.DictWriter(file, COLUMNS)
        writer.writeheader()
        writer.writerows(everything)
    valid = [row for row in everything if not row["void"]]
    runs, control = (per_run([row for row in valid if row["series"] == name]) for name in (options.series, options.control))
    said = WORDS[verdict(runs, control)]
    models = sorted({f"{run['model']}, {run['effort']} effort" for run in runs})
    if runs:
        (options.out / "chart.svg").write_text(chart(runs, control, said, ", ".join(models), options.note))
    void = {row["run"]: row["void"] for row in everything if row["void"]}
    summary = {"series": options.series, "verdict": said, "days": split(runs)[1] if runs else {}, "void": [{"run": run, "reason": reason} for run, reason in void.items()]}
    (options.out / "summary.json").write_text(json.dumps(summary, indent=2))
    readme, start, end = ROOT / "README.md", "<!-- results -->", "<!-- /results -->"
    text, shown = readme.read_text(), table(runs, control, said) + screenshot(runs, options.runs, options.out)
    if options.out == ROOT / "results" and start in text:
        readme.write_text(text[:text.index(start) + len(start)] + "\n" + shown + "\n" + text[text.index(end):])
    print(shown)

if __name__ == "__main__":
    main()
