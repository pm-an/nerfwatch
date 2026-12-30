# Method

A change to the task, the starting point, the hidden tests, the tool version or the decision rule starts a new series.

There is one exception. When a hidden test turns out to fail correct code, it is corrected and every run of the series is graded again with it. The code of the runs stays as it was, and each grade lists what was graded again. This has happened twice, both times with two board tests.

**28 December 2026,** the day after the baseline. One test wanted a ship's name to show whole at one scroll position. The specification does not ask for that, and whether a long name fits depends on the fonts of the computer that grades. Now every piece of the name has to show at some position. The other wanted the words "Nothing here" inside the empty list, while the specification does not say whether they stand in it or beside it.

**29 December 2026.** We looked at these tests because Opus had failed four of them that day, so the reason came after a weak score. One wanted a ship's name within 24 pixels of its bar. The specification says "in the bar or beside it", and that board stacked long names under short stays, each whole and with a line to its bar. Now a name may also stand straight above or below its bar, up to 100 pixels away, as long as no other bar is nearer. The other test measured where the button of a bar starts, and a board by Sonnet made the whole row the button, with the bar drawn at the right time in it. Now the drawn bar is measured. Every board was graded again with both: Opus went from 54 to 58 of 58 for that day, Sonnet from 57 to 58, and no other run changed. All 66 versions broken on purpose are still caught.

## Question

Does the same model, on the same settings, build measurably worse software than it did during its baseline?

## One day

On the first day GitHub Actions runs Opus 8 times and Sonnet, the control, 5 times. After that it runs each once a day. Each run starts in a fresh folder, with no memory of earlier runs and no network. The model gets the specification, the standards, the task and a fixed starting point: project files, locked packages, design tokens, a few shared components and the API contract. The task lists the given files that must not change, and they are put back before grading. Model, effort, tool version, tools, packages and environment variables are fixed. A run has two hours.

## What is measured

**Layers.** Rules, API, board and infrastructure are scored by the share of hidden tests that pass. The day plan is scored on 24 hidden harbours, where the cost lies between a simple planner (0) and the best plan known (1). It has no pass mark, so it can still show a drop when all tests pass. A layer that does not compile scores zero. One that compiles with warnings is tested, and the warnings are reported separately. The model never sees the tests.

**Overall score** is the mean of the five layers. It is the headline, not the basis of the verdict. The normal range in the first chart is the mean of the baseline runs, plus and minus 2.5 standard deviations: about 19 of 20 single days land in it when nothing has changed. It helps to read the chart and decides nothing.

**Quality findings** is the weighted number of findings from the fixed rules in `grader/quality.py`, per 100 lines of production code. The rules look for suppressed warnings, untyped values, swallowed errors, blocking waits, wall-clock use, hard-coded colours, leftover notes, comments that repeat the code, tests without a check, long or complex methods and duplicated blocks. Only folders that belong to the application count.

Recorded, never used for the verdict: tokens, turns, duration, lines, erosion, own tests, screenshots.

## Comparing

- The unit is a run. The tests inside one run are not independent, so they are never counted as separate samples.
- Three measures decide: the share of all hidden tests passed, the day plan score, and the quality findings.
- The baseline is the first 8 valid runs of Opus, and the first 5 of Sonnet.
- After it, the last 5 days are compared with the baseline runs by a permutation test, 10,000 shuffles, two-sided.

**Drift is reported only when all of these hold for one measure:** p below 0.005; a drop of at least 2 points in the tests, 1 point in the day plan, or half a baseline standard deviation in the findings (never taken as less than 0.5 findings); the same in two windows in a row that do not overlap; and no such drop in the control model, tested at 0.05.

**The control is another model, Sonnet.** If both models fall together, the chart says so separately, because the cause is then more likely the service, the tool or the machine. The same model on a lower effort would be a poor control: a real drop would hit it too and hide itself.

The rule is code: `runner/verdict.py`, with tests on simulated data in `runner/test_verdict.py`.

## Checks of the benchmark itself

- **How small a drop shows.** Simulated with the code of the verdict and the spread measured before the start, a standard deviation of 0.95 points in the day plan. The drop starts on day 6 and stays. Share of series in which the alarm came:

  | Lasting drop | Within 2 weeks | Within 3 weeks | By day 60 |
  |---|---|---|---|
  | None, 700 series | 0.4% | 0.4% | 0.4% |
  | 1 point in the day plan | 6% | 11% | 24% |
  | 1.5 points in the day plan | 19% | 29% | 50% |
  | 2 points in the day plan | 48% | 63% | 78% |
  | 3 points in the day plan | 93% | 97% | 100% |
  | 3 points in the hidden tests | 100% | 100% | 100% |
  | 1.5 more findings per 100 lines | 44% | 53% | 78% |

  60 to 120 series for each row with a drop. The first possible day for an alarm is day 11. When both models drop by 3 points, 90% of the series say so.
- **Why the baseline is one day.** A baseline of many days would swallow an early drop: with 10 days, a drop of 2 points on day 6 was found within three weeks in only 4% of simulated series. The price is that a day on which the service itself is unusual can shift the baseline.
- **The day plan tells models apart.** Before the start, Opus scored 98.7% on average in 8 runs and Sonnet 94.9% in 3, both on high effort.
- **The hidden tests catch mistakes.** Each suite is run against versions that were broken on purpose. All are caught.
- **The task can be done.** A reference solution passes every hidden test with no findings.

## What does not count

- A run is void only for a fault outside the model: no service, a usage limit, a broken machine, a fault in the grader. A run that reaches the time limit is graded as it is.
- A run answered by another model than the one asked for is void.
- Void runs are listed with their reason. They are never deleted and never counted as zero. A day with none left is a gap in the chart.

## Limits

- A pinned tool version cannot show a drop that a newer Claude Code causes, for example through a changed system prompt or default effort. The result is about the model and the service behind one fixed tool.
- GitHub starts scheduled runs hours late. The schedule therefore asks every two hours, and the first time after 03:00 UTC each model runs, once a day (`runner/due.py`). The time of day is still not controlled. The real start is in the name of every run.
- It runs on a subscription. The API or a cloud provider may behave differently.
- The task is public, so a vendor could recognise it or train on it. The hidden tests are private, only the names of failed ones are published. Every grade carries the SHA-256 of all of them, so a silent change would show.
- GitHub picks the machine. Its processor is recorded with every grade, because a planner has 10 seconds of processor time.
- One application in one stack does not stand for all programming work. Work on large existing code is not covered.

## Earlier series

`baseline-1` and `control-low` ran on a Mac on 26 December 2026, `github-1` on GitHub until 27 December 2026. All three had the model write only the day plan. The daily run now builds the whole application, because that says more about real work. The old runs stay in the archive and are never mixed with the new series.
