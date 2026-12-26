# nerfwatch

Does a coding model quietly get worse after launch? The same model gets the same task every day, in a fresh folder, with fixed settings. Fixed checks score what it writes. No model judges another.

![Daily scores](results/chart.svg)

<!-- results -->
**Baseline is being collected.** 1 of 10 baseline days, 4 valid runs.

| Stage | Runs | Result | Findings per 100 lines | Output tokens | Minutes |
|---|---|---|---|---|---|
| Day plan | 4 | 98.6% | 0.11 | 86,310 | 51.8 |
<!-- /results -->

## The task

**Slack Water** plans ships into a tidal harbour. The model writes the day planner in C#: it places 18 to 40 ships so that they wait as little as possible, without breaking a rule about water depth, berths, traffic or closures. 24 harbours it never sees give the score: 0% is a simple planner that takes ships one by one, 100% is the best plan known when the series started. A better plan can score above 100%.

The model can also build the whole application: rules, API, database, board and Azure infrastructure. That shows what it can do, but it does not decide the verdict, because high and low effort both passed all 132 hidden tests.

## When we call it worse

Ten days of baseline, then the last seven days against it. All of this has to hold: p below 0.01, a drop of at least one point, the same in two separate weeks in a row, and no such drop in the control. One bad day is never called drift. The full rule is in [the method](docs/method.md).

## What it can and cannot see so far

These are small samples, taken before the first ten days are complete:

- A step from Opus to Sonnet is clear: about 98.6% against 94.1%.
- A step from high to low effort is not proven: the runs overlap.

## Where the numbers come from

The first day, series `baseline-1`, ran on a Mac. The daily runs on GitHub are a new series, `github-1`, because the speed of the machine affects the score. The two are never mixed. The code of every published run is in the [`runs` branch](../../tree/runs).

## Read more

- [Method](docs/method.md) and [scoring](docs/scoring.md)
- [Application](spec/app.md), [day plan](spec/day-plan.md) and [coding standards](spec/standards.md)
- [Other benchmarks](docs/other-benchmarks.md)
