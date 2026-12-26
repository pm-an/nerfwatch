# Method

Written before the first baseline run. A change to anything here, to a stage text, a starting point, a hidden test or a quality rule starts a new series.

## Question

Does the same model, on the same settings, write measurably worse code than it did during its baseline?

## One day

Each stage is run the same number of times, in a fresh folder, with no memory of earlier runs. The model gets the specification, the standards, the stage text and a fixed starting point. Model, effort, tool version, tools, packages and environment variables are fixed. Runs start at different hours, because load on the service changes over a day.

## What is measured

**Day plan score** decides the verdict. The model writes a planner that places all ships of a harbour with as little waiting as possible. On 24 hidden harbours the cost lies between a simple planner (0) and the best plan known (1). It has no pass mark to saturate at: in the pilots the whole application reached every hidden test on high and on low effort, so it could not show a drop.

**Correctness**, for the whole application, is the share of hidden tests that pass. A solution that does not compile scores zero. One that compiles but has warnings is tested, and the warnings are reported separately. A run that reaches the time limit is graded as it is. The model never sees the tests.

**Quality findings** is the weighted number of findings from the fixed rules in `grader/quality.py`, per 100 lines of production code. Only folders that belong to the application count. Scratch folders a run leaves behind are listed as `leftoverFolders`. This was corrected on the first baseline day and applied to every run from the start. No model judges another.

Supporting numbers, never used for the verdict on their own: output tokens, turns, duration, lines, complexity erosion, duplicated lines, own tests.

## Comparing

- The unit is a run. The tests inside one run are not independent, so they are never counted as separate samples.
- Every stage is compared only with its own baseline. The daily value is the mean over stages of the difference from the stage baseline: in points for correctness, in baseline standard deviations for quality findings. That deviation is never taken as less than 0.5 findings, so a very even baseline does not turn one finding into an alarm.
- A day counts only when every stage has a valid run.
- The baseline is 10 days. Until then the chart says "baseline" and no verdict is given.
- After it, the last 7 days are compared with the baseline by a permutation test over days, 10,000 shuffles, two-sided.

The rule is code: `runner/verdict.py`, with tests on simulated data in `runner/test_verdict.py`.

**Drift is reported only when all of these hold:** p below 0.01, a drop of at least 1 point in the day plan score (5 points for hidden tests) or at least 0.5 standard deviations in quality findings, the same in two windows in a row that do not overlap, and no such change in the control model over the same days.

One bad day is never called drift.

## Checks of the benchmark itself

- **What it can see, as far as tested.** Opus on high, six runs: 97.6 to 100.2, mean 98.6. Opus on low, four runs: 96.9 to 98.9, mean 97.7. Sonnet on high, two runs: 93.9 and 94.3. The step to the smaller model is clear. The step to low effort is not proven.
- **It has to keep seeing it.** The same model on a lower effort must score lower. If it does not, the stages are too easy and the benchmark says nothing.
- **It does not see ghosts.** Two halves of the baseline are compared with each other and must show no difference.
- **The hidden tests catch mistakes.** Each hidden suite is run against versions that were broken on purpose. All must be caught.
- **The task can be done.** A reference solution passes every hidden test with no findings.

## What does not count

- A run is void only for a fault outside the model: no service, a usage limit, a broken machine, a fault in the grader. Void runs are listed with their reason. They are never deleted and never counted as zero.
- A run answered by another model than the one asked for is listed and left out.
- A day with void runs is shown with the number of valid runs. A day with none is a gap in the chart.

## Limits

- The model is reached through a subscription and a command-line tool. A new tool version can change results, so it starts a new series.
- The published code can end up in training data. Later models may know the task.
- The day plan is one kind of problem: an algorithm with a measurable result. A drop in other skills can stay unseen.
- A few small tasks in one stack do not stand for all programming work.
