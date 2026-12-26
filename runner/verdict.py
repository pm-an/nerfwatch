"""The decision rule from docs/method.md. Nothing here may be tuned after the baseline has started."""
import random, statistics
from collections import defaultdict

BASELINE_DAYS = 10
WINDOW_DAYS = 7
SHUFFLES = 10_000
ALPHA = 0.01
POINTS = 5.0
DAY_PLAN, DAY_PLAN_POINTS = "5", 1.0
FINDINGS_SD = 0.5
SMALLEST_SD = 0.5

def day_values(rows: list[dict]) -> dict[str, dict[str, float]]:
    """One value per complete day and metric: the mean over stages of the difference from the stage's own baseline."""
    stages = sorted({row["stage"] for row in rows})
    days = defaultdict(lambda: defaultdict(list))
    for row in rows:
        days[row["day"]][row["stage"]].append(row)
    complete = [day for day in sorted(days) if len(days[day]) == len(stages)]
    baseline = complete[:BASELINE_DAYS]
    centre, spread = {}, {}
    for stage in stages:
        runs = [row for day in baseline for row in days[day][stage]]
        centre[stage] = {metric: statistics.mean(row[metric] for row in runs) for metric in ("correctness", "findings")}
        spread[stage] = max(statistics.pstdev(row["findings"] for row in runs), SMALLEST_SD)
    values = {}
    for day in complete:
        points = [statistics.mean(row["correctness"] for row in days[day][stage]) - centre[stage]["correctness"] for stage in stages]
        findings = [(statistics.mean(row["findings"] for row in days[day][stage]) - centre[stage]["findings"]) / spread[stage] for stage in stages]
        values[day] = {"correctness": statistics.mean(points) * 100, "findings": statistics.mean(findings)}
    return values

def permutation_p(before: list[float], after: list[float]) -> float:
    observed = abs(statistics.mean(after) - statistics.mean(before))
    pool, size, chance = before + after, len(after), random.Random(20261225)
    hits = 0
    for _ in range(SHUFFLES):
        chance.shuffle(pool)
        hits += abs(statistics.mean(pool[:size]) - statistics.mean(pool[size:])) >= observed - 1e-12
    return (hits + 1) / (SHUFFLES + 1)

def dropped(baseline: list[dict], window: list[dict], points: float) -> bool:
    for metric, limit in (("correctness", -points), ("findings", FINDINGS_SD)):
        before, after = [day[metric] for day in baseline], [day[metric] for day in window]
        change = statistics.mean(after) - statistics.mean(before)
        far_enough = change <= limit if limit < 0 else change >= limit
        if far_enough and permutation_p(before, after) < ALPHA:
            return True
    return False

def verdict(rows: list[dict], control: list[dict]) -> str:
    """One of: baseline, collecting, no change, watch, control needed, both, drift. The control is another model on the same days."""
    if not rows:
        return "baseline"
    points = DAY_PLAN_POINTS if {row["stage"] for row in rows} == {DAY_PLAN} else POINTS
    values = list(day_values(rows).values())
    baseline, later = values[:BASELINE_DAYS], values[BASELINE_DAYS:]
    if len(values) < BASELINE_DAYS:
        return "baseline"
    if len(later) < WINDOW_DAYS:
        return "collecting"
    if not dropped(baseline, later[-WINDOW_DAYS:], points):
        return "no change"
    if len(later) < 2 * WINDOW_DAYS or not dropped(baseline, later[-2 * WINDOW_DAYS:-WINDOW_DAYS], points):
        return "watch"
    beside = list(day_values(control).values()) if control else []
    if len(beside) < BASELINE_DAYS + WINDOW_DAYS:
        return "control needed"
    return "both" if dropped(beside[:BASELINE_DAYS], beside[-WINDOW_DAYS:], points) else "drift"
