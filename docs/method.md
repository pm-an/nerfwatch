# Method

A change to the task, the starting point, the hidden tests, the tool version or the decision rule starts a new series.

## Question

Does the same model, on the same settings, build measurably worse software than it did during its baseline?

## One day

GitHub Actions starts two runs a day, one after the other: Opus, then Sonnet as the control. Each run starts in a fresh folder, with no memory of earlier runs and no network. The model gets the specification, the standards, the task and a fixed starting point: project files, locked packages, design tokens, a few shared components and the API contract. The task lists the given files that must not change, and they are put back before grading. Model, effort, tool version, tools, packages and environment variables are fixed. A run has two hours.

## What is measured

**Layers.** Rules, API, board and infrastructure are scored by the share of hidden tests that pass. The day plan is scored on 24 hidden harbours, where the cost lies between a simple planner (0) and the best plan known (1). It has no pass mark, so it can still show a drop when all tests pass. A layer that does not compile scores zero. One that compiles with warnings is tested, and the warnings are reported separately. The model never sees the tests.

**Overall score** is the mean of the five layers. It is the headline, not the basis of the verdict.

**Quality findings** is the weighted number of findings from the fixed rules in `grader/quality.py`, per 100 lines of production code. The rules look for suppressed warnings, untyped values, swallowed errors, blocking waits, wall-clock use, hard-coded colours, leftover notes, comments that repeat the code, tests without a check, long or complex methods and duplicated blocks. Only folders that belong to the application count.

Recorded, never used for the verdict: tokens, turns, duration, lines, erosion, own tests, screenshots.

## Comparing

- The unit is a run. The tests inside one run are not independent, so they are never counted as separate samples.
- Three measures decide: the share of all hidden tests passed, the day plan score, and the quality findings.
- The baseline is 10 days. Until then no verdict is given.
- After it, the last 7 days are compared with the baseline by a permutation test over days, 10,000 shuffles, two-sided.

**Drift is reported only when all of these hold for one measure:** p below 0.01; a drop of at least 2 points in the tests, 1 point in the day plan, or half a baseline standard deviation in the findings (never taken as less than 0.5 findings); the same in two windows in a row that do not overlap; and no such drop in the control model.

**The control is another model, Sonnet.** If both models fall together, the chart says so separately, because the cause is then more likely the service, the tool or the machine. The same model on a lower effort would be a poor control: a real drop would hit it too and hide itself.

The rule is code: `runner/verdict.py`, with tests on simulated data in `runner/test_verdict.py`.

## Checks of the benchmark itself

- **How small a drop shows.** Simulated with one run of each model a day and the spread measured before the start, a standard deviation of 0.95 points in the day plan. Share of series in which the alarm came:

  | Lasting drop from day 11 | Within 2 weeks | Within 3 weeks | Within 7 weeks |
  |---|---|---|---|
  | None, 150 series | 0% | 0% | 0% |
  | 1 point in the day plan | 8% | 17% | 37% |
  | 1.5 points in the day plan | 35% | 55% | 90% |
  | 2 points in the day plan | 78% | 92% | 100% |
  | 3 points in the hidden tests | 100% | 100% | 100% |

  60 series for each row with a drop. The first possible day for an alarm is day 24.
- **The day plan tells models apart.** Before the start, Opus scored 98.7% on average in 8 runs and Sonnet 94.9% in 3, both on high effort.
- **The hidden tests catch mistakes.** Each suite is run against versions that were broken on purpose. All are caught.
- **The task can be done.** A reference solution passes every hidden test with no findings.

## What does not count

- A run is void only for a fault outside the model: no service, a usage limit, a broken machine, a fault in the grader. A run that reaches the time limit is graded as it is.
- A run answered by another model than the one asked for is void.
- Void runs are listed with their reason. They are never deleted and never counted as zero. A day with none left is a gap in the chart.

## Limits

- A pinned tool version cannot show a drop that a newer Claude Code causes, for example through a changed system prompt or default effort. The result is about the model and the service behind one fixed tool.
- GitHub can start a run hours late, so the time of day is not controlled. The real start is in the name of every run.
- It runs on a subscription. The API or a cloud provider may behave differently.
- The task is public, so a vendor could recognise it or train on it. The hidden tests are private, only the names of failed ones are published. Every grade carries the SHA-256 of all of them, so a silent change would show.
- GitHub picks the machine. Its processor is recorded with every grade, because a planner has 10 seconds of processor time.
- One application in one stack does not stand for all programming work. Work on large existing code is not covered.

## Earlier series

`baseline-1` and `control-low` ran on a Mac on 26 December 2026, `github-1` on GitHub until 27 December 2026. All three had the model write only the day plan. The daily run now builds the whole application, because that says more about real work. The old runs stay in the archive and are never mixed with the new series.
