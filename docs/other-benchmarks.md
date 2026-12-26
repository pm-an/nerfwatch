# What other benchmarks do, and what was taken from them

| Source | How it works | Taken from it |
|---|---|---|
| livenerf | 78 fixed tasks a day, 10-day baseline, 10-day windows, a change must hold in two windows and be absent from a control model. A lower effort setting proves that a drop is visible. | Two windows in a row, the control model, the lower-effort check, a pinned tool version |
| MarginLab tracker | 50 tasks from SWE-Bench-Pro a day, one attempt each. Shows intervals and a running sum that reacts to small lasting changes. | A day needs enough valid runs to count, intervals on the chart |
| SlopCodeBench (arXiv 2603.24755) | Watches code get worse as a model keeps extending it. Measures erosion, the share of complexity in complex functions, and verbosity. Agents never see the tests. | Erosion, duplicated lines, hidden tests |
| On Randomness in Agentic Evals (arXiv 2602.07150) | Single runs of the same setup differ by 2.2 to 6.0 points. | Several runs a day, no verdict from one day |
| Adding Error Bars to Evals (arXiv 2411.00640) | Paired comparison, errors grouped by task, sample size planned first. | Each stage compared with itself, the run as the unit |

The difference here: the others score fixes to existing code or short tasks. This one has the model build the parts of one small application every day, and scores how the code is written as well as whether it works.
