# nerfwatch

Does Claude quietly get worse at building software after launch? Every day the same model builds the same full-stack application from scratch, and fixed checks score it. No AI judges another.

![The answer today](results/chart.svg)

<!-- results -->
**Yes, no drop so far.** The last 5 days are not clearly worse than the first day.

The board Opus built on 2026-12-31:

![Board built on 2026-12-31](results/board.png)
<!-- /results -->

## How it works

**Slack Water** plans ships into a tidal harbour. From one [specification](spec/app.md) the model builds five layers, and each gets its own score:

| Layer | Built with | Scored by |
|---|---|---|
| Rules | C# | 40 hidden tests |
| API | ASP.NET Core, PostgreSQL | 78 hidden tests over HTTP |
| Board | React, TypeScript | 58 hidden tests in a real browser |
| Infrastructure | OpenTofu for Azure | 29 hidden checks of the plan |
| Day plan | an algorithm in C# | 24 hidden harbours; 100% is the best plan known at the start |

The overall score is the mean of the five. Fixed rules also count [quality findings](docs/method.md#what-is-measured) in the code.

**Alarm:** on the first day Opus builds the application 8 times, and that is the baseline. After that it builds it once a day. The alarm needs two stretches of 5 days in a row clearly below the baseline, while Sonnet, the control, holds. One bad day is never an alarm.

## In detail

![The three measures behind the answer](results/details.svg)

<!-- details -->
| | Opus, first day | Opus, last 5 days | Sonnet, first day | Sonnet, last 5 days |
|---|---|---|---|---|
| **Overall** | 99.3% | 99.3% | 98.9% | 98.6% |
| Rules | 100.0% | 100.0% | 100.0% | 100.0% |
| API | 99.8% | 100.0% | 100.0% | 100.0% |
| Board | 99.8% | 100.0% | 100.0% | 100.0% |
| Infrastructure | 100.0% | 100.0% | 100.0% | 100.0% |
| Day plan | 97.0% | 96.7% | 94.7% | 93.1% |
| Findings per 100 lines | 0.4 | 0.6 | 0.8 | 1.9 |
| Minutes | 62 | 58 | 68 | 66 |
<!-- /details -->

The score of the day is the mean of the five layers. The answer does not rest on it but on the three measures above, by the [rule](docs/method.md#comparing).

## What it can see

The day plan is the sensitive part, because it has no pass mark. In simulations, a lasting drop of 3 points there is reported within three weeks in 97% of cases and one of 2 points in 63%. Without a drop, 0.4% of series raised a false alarm within 60 days. For scale: Sonnet plans about 3.5 points worse than Opus.

The hidden tests are different: both models pass nearly all of them, so they show only a large drop.

It covers one application in one stack, on a subscription, with one pinned version of Claude Code. The rest is under [limits](docs/method.md#limits).

## Check it yourself

Every run is public: the [code and grades](../../tree/runs), the [numbers](results/runs.csv), the [task](stages/app.md) and the [method](docs/method.md). Only the hidden harbours, tests and reference solutions are private, so that nobody can tune for them. If you find a flaw, open an issue. The code is free to reuse under the [MIT licence](LICENSE).

## Who runs it

An engineer at [Angry Nerds](https://angrynerds.co), a software company that builds with these models daily and wants to know when they change. There are no ties to Anthropic, and the runs use an ordinary paid subscription.
