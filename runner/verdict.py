"""The decision rule from docs/method.md. Nothing here may be tuned after the baseline has started."""
import random, statistics

BASELINE_DAYS = 10
WINDOW_DAYS = 7
SHUFFLES = 10_000
ALPHA = 0.01
TESTS, PLAN, FINDINGS = "tests", "plan", "findings"
SMALLEST_DROP = {TESTS: 2.0, PLAN: 1.0, FINDINGS: 0.5}
SMALLEST_SD = 0.5

def day_values(runs: list[dict]) -> dict[str, dict[str, float]]:
    """One value per day and measure, where lower is always worse: points against the baseline for the
    hidden tests and the day plan, baseline standard deviations for the quality findings."""
    days: dict[str, list[dict]] = {}
    for run in sorted(runs, key=lambda run: run["day"]):
        days.setdefault(run["day"], []).append(run)
    first = [run for day in list(days)[:BASELINE_DAYS] for run in days[day]]
    measures = [name for name in SMALLEST_DROP if all(run.get(name) is not None for run in runs)]
    centre = {name: statistics.mean(run[name] for run in first) for name in measures}
    spread = max(statistics.pstdev(run[FINDINGS] for run in first), SMALLEST_SD)
    scale = {TESTS: 100, PLAN: 100, FINDINGS: -1 / spread}
    return {day: {name: (statistics.mean(run[name] for run in those) - centre[name]) * scale[name] for name in measures} for day, those in days.items()}

def permutation_p(before: list[float], after: list[float]) -> float:
    observed = abs(statistics.mean(after) - statistics.mean(before))
    pool, size, chance = before + after, len(after), random.Random(20261225)
    hits = 0
    for _ in range(SHUFFLES):
        chance.shuffle(pool)
        hits += abs(statistics.mean(pool[:size]) - statistics.mean(pool[size:])) >= observed - 1e-12
    return (hits + 1) / (SHUFFLES + 1)

def dropped(baseline: list[dict], window: list[dict]) -> bool:
    for name in baseline[0]:
        before, after = [day[name] for day in baseline], [day[name] for day in window]
        if statistics.mean(before) - statistics.mean(after) >= SMALLEST_DROP[name] and permutation_p(before, after) < ALPHA:
            return True
    return False

def verdict(runs: list[dict], control: list[dict]) -> str:
    """One of: baseline, collecting, no change, watch, control needed, both, drift. The control is another model on the same days."""
    values = list(day_values(runs).values()) if runs else []
    baseline, later = values[:BASELINE_DAYS], values[BASELINE_DAYS:]
    if len(values) < BASELINE_DAYS:
        return "baseline"
    if len(later) < WINDOW_DAYS:
        return "collecting"
    if not dropped(baseline, later[-WINDOW_DAYS:]):
        return "no change"
    if len(later) < 2 * WINDOW_DAYS or not dropped(baseline, later[-2 * WINDOW_DAYS:-WINDOW_DAYS]):
        return "watch"
    beside = list(day_values(control).values()) if control else []
    if len(beside) < BASELINE_DAYS + WINDOW_DAYS:
        return "control needed"
    return "both" if dropped(beside[:BASELINE_DAYS], beside[-WINDOW_DAYS:]) else "drift"
