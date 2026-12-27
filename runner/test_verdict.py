"""The rule must see a real drop and stay quiet on noise. All data here is simulated."""
import random, unittest

from verdict import split, verdict

def runs(days: int, seed: int, drop_from: int | None = None, tests: float = 0.0, plan: float = 0.0, findings: float = 0.0) -> list[dict]:
    """Eight runs on the first day and one on each of the following days."""
    chance, made = random.Random(seed), []
    for day in range(days):
        worse = drop_from is not None and day >= drop_from
        for _ in range(1 if day else 8):
            made.append({"day": f"d{day:03}", "tests": min(1.0, 0.99 + chance.gauss(0, 0.006) - tests * worse),
                         "plan": 0.985 + chance.gauss(0, 0.0095) - plan * worse, "findings": max(0.0, 2 + chance.gauss(0, 1) + findings * worse)})
    return made

class Verdict(unittest.TestCase):
    def test_too_few_runs(self):
        self.assertEqual(verdict([], []), "baseline")
        self.assertEqual(verdict(runs(1, 1)[:7], []), "baseline")
        self.assertEqual(verdict(runs(5, 1), []), "collecting")
        self.assertNotEqual(verdict(runs(6, 1), []), "collecting")

    def test_noise_is_not_drift(self):
        said = [verdict(runs(25, seed), runs(25, seed + 500)) for seed in range(25)]
        self.assertEqual(said.count("drift"), 0)
        self.assertGreaterEqual(said.count("no change"), 22)

    def test_a_lasting_drop_in_any_measure_is_drift(self):
        for drop in ({"tests": 0.06}, {"plan": 0.05}, {"findings": 4}):
            with self.subTest(drop):
                self.assertEqual(verdict(runs(14, 3, 3, **drop), runs(14, 4)), "drift")

    def test_perfect_tests_that_start_to_fail_are_drift(self):
        perfect = [run | {"tests": 1.0} for run in runs(14, 3)]
        falling = [run | {"tests": 0.95 if run["day"] >= "d003" else 1.0} for run in perfect]
        self.assertEqual(verdict(falling, perfect), "drift")

    def test_one_window_is_only_watched(self):
        self.assertEqual(verdict(runs(16, 5, 11, plan=0.05), runs(16, 6)), "watch")

    def test_the_control_decides(self):
        falling = runs(14, 7, 3, plan=0.05)
        self.assertEqual(verdict(falling, []), "control needed")
        self.assertEqual(verdict(falling, runs(3, 8)), "control needed")
        self.assertEqual(verdict(falling, runs(14, 8, 3, plan=0.05)), "both")

    def test_an_improvement_is_not_drift(self):
        self.assertEqual(verdict(runs(14, 10, 3, plan=-0.05, findings=-2), runs(14, 11)), "no change")

    def test_runs_on_the_first_day_are_the_baseline_and_a_ninth_is_not(self):
        first, days = split(runs(1, 9) + runs(1, 10)[:1])
        self.assertEqual((len(first), list(days)), (8, ["d000"]))
        self.assertAlmostEqual(sum(run["plan"] for run in first), 0)

    def test_a_measure_that_a_series_does_not_have_is_left_out(self):
        self.assertEqual(set(split([run | {"tests": None} for run in runs(3, 9)])[1]["d001"]), {"plan", "findings"})

if __name__ == "__main__":
    unittest.main()
