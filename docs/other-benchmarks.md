# What other benchmarks do, and what was taken from them

| Source | How it works | Taken from it |
|---|---|---|
| livenerf | 78 fixed tasks a day, 10-day baseline, 10-day windows, a change must hold in two windows and be absent from a control model. A lower effort setting proves that a drop is visible. | Two windows in a row, another model as the control, a pinned tool version |
| MarginLab tracker | 50 tasks from SWE-Bench-Pro a day, one attempt each. Shows intervals and a running sum that reacts to small lasting changes. | One attempt per task and day, and small lasting changes matter more than single days |
| SlopCodeBench (arXiv 2603.24755) | Watches code get worse as a model keeps extending it. Measures erosion, the share of complexity in complex functions, and verbosity. Agents never see the tests. | Erosion, duplicated lines, hidden tests |
| On Randomness in Agentic Evals (arXiv 2602.07150) | Single runs of the same setup differ by 2.2 to 6.0 points. | No verdict from one day: five days are compared with eight runs |
| Adding Error Bars to Evals (arXiv 2411.00640) | Paired comparison, errors grouped by task, sample size planned first. | Sample size simulated first, the run as the unit |

## What readers criticised, and the answer here

From the Hacker News discussions of [MarginLab](https://news.ycombinator.com/item?id=46810282) and [livenerf](https://news.ycombinator.com/item?id=49901736), and the [livenerf issues](https://github.com/ninjahawk/livenerf/issues).

| Criticism | Here |
|---|---|
| Too few runs, daily noise read as a drop | No verdict from one day, nor from five that nothing confirms |
| Nobody says how small a drop can be found | Table of simulated drops in the [method](method.md) |
| The tool changed, not the model | One pinned version, a second model as the control |
| The vendor can recognise the benchmark | Private harbours with a published hash. The task itself can still be recognised |
| Quality differs by hour | Not controlled; the real start of every run is published |
| Too little real coding | The model builds a whole full-stack application, but always the same one |

## The difference

The others score fixes to existing code or short questions. This one has the model build the same full-stack application every day, scores each layer, publishes the code and a screenshot, and also scores how the code is written.
