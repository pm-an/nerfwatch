"""The decision rule from docs/method.md. Nothing here may be tuned after the first run of a series."""
import random, statistics

BASELINE_RUNS = 8
CONTROL_RUNS = 5
WINDOW_DAYS = 5
SHUFFLES = 10_000
ALPHA = 0.005
CONTROL_ALPHA = 0.05
TESTS, PLAN, FINDINGS = "tests", "plan", "findings"
SMALLEST_DROP = {TESTS: 2.0, PLAN: 1.0, FINDINGS: 0.5}
SMALLEST_SD = 0.5

def split(runs: list[dict], first: int = BASELINE_RUNS) -> tuple[list[dict[str, float]], dict[str, dict[str, float]]]:
    """The baseline runs one by one and then one value a day, where lower is always worse: points against the baseline for
    the hidden tests and the day plan, baseline standard deviations for the quality findings."""
    runs = sorted(runs, key=lambda run: run["day"])
    measures = [name for name in SMALLEST_DROP if all(run.get(name) is not None for run in runs)]
    centre = {name: statistics.mean(run[name] for run in runs[:first]) for name in measures}
    spread = max(statistics.pstdev(run[FINDINGS] for run in runs[:first]), SMALLEST_SD)
    scale = {TESTS: 100, PLAN: 100, FINDINGS: -1 / spread}
    scaled = [{name: (run[name] - centre[name]) * scale[name] for name in measures} for run in runs]
    days: dict[str, list[dict[str, float]]] = {}
    for run, values in zip(runs[first:], scaled[first:]):
        days.setdefault(run["day"], []).append(values)
    return scaled[:first], {day: {name: statistics.mean(run[name] for run in those) for name in measures} for day, those in days.items()}

def permutation_p(before: list[float], after: list[float]) -> float:
    observed = abs(statistics.mean(after) - statistics.mean(before))
    pool, size, chance = before + after, len(after), random.Random(20261225)
    hits = 0
    for _ in range(SHUFFLES):
        chance.shuffle(pool)
        hits += abs(statistics.mean(pool[:size]) - statistics.mean(pool[size:])) >= observed - 1e-12
    return (hits + 1) / (SHUFFLES + 1)

def dropped(baseline: list[dict], window: list[dict], alpha: float = ALPHA) -> bool:
    for name in baseline[0]:
        before, after = [run[name] for run in baseline], [day[name] for day in window]
        if statistics.mean(before) - statistics.mean(after) >= SMALLEST_DROP[name] and permutation_p(before, after) < alpha:
            return True
    return False

def verdict(runs: list[dict], control: list[dict]) -> str:
    """One of: baseline, collecting, no change, watch, control needed, both, drift. The control is another model on the same days."""
    if len(runs) < BASELINE_RUNS:
        return "baseline"
    baseline, days = split(runs)
    later = list(days.values())
    if len(later) < WINDOW_DAYS:
        return "collecting"
    if not dropped(baseline, later[-WINDOW_DAYS:]):
        return "no change"
    if len(later) < 2 * WINDOW_DAYS or not dropped(baseline, later[-2 * WINDOW_DAYS:-WINDOW_DAYS]):
        return "watch"
    if len(control) < CONTROL_RUNS:
        return "control needed"
    beside, days = split(control, CONTROL_RUNS)
    if len(days) < WINDOW_DAYS:
        return "control needed"
    return "both" if dropped(beside, list(days.values())[-WINDOW_DAYS:], CONTROL_ALPHA) else "drift"
