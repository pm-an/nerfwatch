# Method

A change to the task, the starting point, the hidden harbours, the tool version or the decision rule starts a new series. Corrections made on the first day of `github-1` are listed at the end.

## Question

Does the same model, on the same settings, write measurably worse code than it did during its baseline?

## One day

Opus on high effort runs at 01:17 UTC and again at 14:17 UTC, when offices in the US open, because load on the service changes over a day. Sonnet on high effort runs once, after the first Opus run. GitHub can start a run late; the real start is in its name. Each run starts in a fresh folder, with no memory of earlier runs. The model gets the specification, the standards, the task and a fixed starting point. Model, effort, tool version, tools, packages and environment variables are fixed.

The daily run covers the day plan only. The repository can also have the model build the whole application, but that is not part of the daily result.

## What is measured

**Day plan score** decides the verdict. The model writes a planner that places all ships of a harbour with as little waiting as possible. On 24 hidden harbours the cost lies between a simple planner (0) and the best plan known (1). It has no pass mark to saturate at: in the pilots the whole application reached every hidden test on high and on low effort, so it could not show a drop.

**Correctness**, for the whole application, is the share of hidden tests that pass. A solution that does not compile scores zero. One that compiles but has warnings is tested, and the warnings are reported separately. A run that reaches the time limit is graded as it is. The model never sees the tests.

**Quality findings** is the weighted number of findings from the fixed rules in `grader/quality.py`, per 100 lines of production code. Only folders that belong to the application count. Scratch folders a run leaves behind are listed as `leftoverFolders`. The rules look for suppressed warnings, swallowed errors, blocking waits, wall-clock use, null-forgiving operators, leftover notes, comments that repeat the code, tests without a check, long or complex methods and duplicated blocks. No model judges another.

Supporting numbers, never used for the verdict on their own: output tokens, turns, duration, lines, complexity erosion, duplicated lines, own tests.

## Comparing

- The unit is a run. The tests inside one run are not independent, so they are never counted as separate samples.
- Every stage is compared only with its own baseline. The daily value is the mean over stages of the difference from the stage baseline: in points for correctness, in baseline standard deviations for quality findings. That deviation is never taken as less than 0.5 findings, so a very even baseline does not turn one finding into an alarm.
- A day counts only when every stage has a valid run.
- The baseline is 10 days. Until then the chart says "baseline" and no verdict is given.
- After it, the last 7 days are compared with the baseline by a permutation test over days, 10,000 shuffles, two-sided.

The rule is code: `runner/verdict.py`, with tests on simulated data in `runner/test_verdict.py`.

**Drift is reported only when all of these hold:** p below 0.01, a drop of at least 1 point in the day plan score (5 points for hidden tests) or at least 0.5 standard deviations in quality findings, the same in two windows in a row that do not overlap, and no such change in the control model over the same days.

**The control is another model, Sonnet.** If both models fall together, the chart says so separately, because the cause is then more likely the service, the tool or the machine. The same model on a lower effort would be a poor control: a real drop would hit it too and hide itself.

One bad day is never called drift.

## Checks of the benchmark itself

- **What it can see, as far as tested.** Opus on high, six runs: 97.6 to 100.2, mean 98.6. Opus on low, four runs: 96.9 to 98.9, mean 97.7. Sonnet on high, two runs: 93.9 and 94.3. The step to the smaller model is clear. The step to low effort is not proven.
- **It has to keep seeing it.** Sonnet must keep scoring below Opus. If it does not, the task is too easy and the benchmark says nothing.
- **Smallest drop it can find.** Simulated with a run-to-run spread of 1.15 points and up to 0.5 points between days, checked every day as in real use. The spread comes from a handful of runs and will be measured again after the baseline.

| Real drop | Reported within 14 days | Within 21 days |
|---|---|---|
| 1 point | 2 to 8% | 15 to 22% |
| 1.5 points | 32 to 48% | 55 to 72% |
| 2 points | 68 to 90% | 88 to 98% |
| 3 points | 97% | 100% |

- **It rarely sees ghosts.** With no drop at all, about 1% of simulated series raised an alarm within 60 days. A longer series has more chances for one.
- **The hidden tests catch mistakes.** Each hidden suite is run against versions that were broken on purpose. All must be caught.
- **The task can be done.** A reference solution passes every hidden test with no findings.

## What does not count

- A run is void only for a fault outside the model: no service, a usage limit, a broken machine, a fault in the grader. A run that reaches the time limit counts. Void runs are listed with their reason. They are never deleted and never counted as zero.
- A run answered by another model than the one asked for is listed and left out.
- A day with void runs is shown with the number of valid runs. A day with none is a gap in the chart.

## Limits

- The model is reached through a subscription and a command-line tool. A new tool version can change results, so it starts a new series.
- A pinned tool version cannot show a drop that a newer Claude Code causes, for example through a changed system prompt or default effort. The result is about the model and the service behind one fixed tool.
- It runs at two times of day. The verdict uses the mean of both, so a drop at busy hours only counts half, and one at other hours stays unseen.
- It runs on a subscription. The API or a cloud provider may behave differently.
- The task is public, so a vendor could recognise it or train on it. The harbours are private. Every grade from 27 December 2026 carries the SHA-256 of the private judge and its data, `a6e7aa2136cbe6192775a1c0df1d1331e234acc84b16d5e2992e22424261cfbe`, so a silent change would show.
- GitHub picks the machine. Its processor is recorded with every grade, because a planner has 10 seconds of processor time.
- The day plan is one kind of problem: an algorithm with a measurable result. A drop in other skills can stay unseen.
- A few small tasks in one stack do not stand for all programming work.

## Corrections

All made on 26 December 2026, the first day of `github-1`, before any verdict was possible:

- The control changed from Opus on low effort to Sonnet on high effort. Its own baseline starts one day later.
- One of the two Opus runs moved from the night to 14:17 UTC. On the first day both ran in the evening.
- A run stopped by a usage limit, or answered by another model, is now void. None had occurred.
- Tests with an expected result are no longer counted as tests without a check. Every published run was measured again; one changed.

The first series, `baseline-1` and `control-low`, ran on a Mac and is never mixed with the runs on GitHub.
