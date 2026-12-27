# nerfwatch

Does Claude quietly get worse at coding after launch? Every day the same model gets the same task, and fixed checks score its code. No AI judges another.

![Daily scores](results/chart.svg)

<!-- results -->
**Baseline is being collected.** 2 of 10 baseline days.

| Model | Runs | Score | Findings per 100 lines | Output tokens | Minutes |
|---|---|---|---|---|---|
| claude-opus-5-6, high | 3 | 98.0% | 1.63 | 84,410 | 46 |
| claude-sonnet-5-6, high (control) | 1 | 96.0% | 0.00 | 43,081 | 58 |
<!-- /results -->

## How it works

- **Task:** write a planner in C# that fits 18 to 40 ships into a tidal harbour with as little waiting as possible.
- **Score:** 24 harbours the model never sees. 0% is a simple planner, 100% is the best plan known at the start.
- **Runs:** Opus twice a day, once at night and once when the US starts work. Sonnet once a day as the control. Same prompt, settings and tool version every time.
- **Alarm:** two separate weeks clearly below a 10-day baseline, while Sonnet holds. One bad day is never an alarm.

## What it can see

In simulations with the spread measured so far, a drop of 3 points was caught within two weeks in 97% of cases, and a drop of 1 point was mostly missed. For scale, Sonnet scores about 4 points below Opus. "No drop" means no drop this test can see, not proof that nothing changed.

It covers one kind of task, on a subscription, with one pinned version of Claude Code. The rest is under [limits](docs/method.md#limits).

## Check it yourself

Every run is public: the [code and grades](../../tree/runs), the [numbers](results/runs.csv), the [task](spec/day-plan.md) and the [method](docs/method.md). Only the hidden harbours, tests and reference solutions are private, so that nobody can tune for them. If you find a flaw, open an issue. The code is free to reuse under the [MIT licence](LICENSE).

## Who runs it

An engineer at [Angry Nerds](https://angrynerds.co), a software company that builds with these models daily and wants to know when they change. There are no ties to Anthropic, and the runs use an ordinary paid subscription.
