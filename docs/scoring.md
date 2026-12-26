# Scoring

Fixed code decides every published number. No model grades another model.

**Two headline numbers per day**

1. **Correctness**: share of hidden tests passed, averaged over the four stages. A stage that does not build scores zero.
2. **Quality findings**: weighted findings from the frozen rule set. Reported per stage and per 100 lines of production code, because padding the code would lower a density on its own.

**Quality rule groups**: layer violations, swallowed errors, queries in loops, missing cancellation, duplicated blocks, dead code, needless comments, hard-coded text and colours, `any` and suppressed warnings, tests without a real check, invented packages, vulnerabilities, code nobody asked for.

**Also recorded**: tokens, duration, turns, lines of code, the model that actually answered, tool version.

**Design**: contrast, accessibility, overflow at both widths and token use are checked automatically. Taste is not scored. Screenshots are published, and a blind community vote can be added later.

**What counts as a drop**: written down before the first baseline day, after the pilot shows how much results vary by themselves. Improvements are reported the same way as drops. A day that could not run is a missing day, never a zero.
