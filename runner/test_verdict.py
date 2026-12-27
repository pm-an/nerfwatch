"""The rule must see a real drop and stay quiet on noise. All data here is simulated."""
import random, unittest

from verdict import day_values, verdict

def runs(days: int, seed: int, drop_from: int | None = None, tests: float = 0.0, plan: float = 0.0, findings: float = 0.0, a_day: int = 2) -> list[dict]:
    chance, made = random.Random(seed), []
    for day in range(days):
        worse = drop_from is not None and day >= drop_from
        for _ in range(a_day):
            made.append({"day": f"d{day:03}", "tests": min(1.0, 0.985 + chance.gauss(0, 0.012) - tests * worse),
                         "plan": 0.985 + chance.gauss(0, 0.012) - plan * worse, "findings": max(0.0, 2 + chance.gauss(0, 1) + findings * worse)})
    return made

class Verdict(unittest.TestCase):
    def test_too_few_days(self):
        self.assertEqual(verdict([], []), "baseline")
        self.assertEqual(verdict(runs(9, 1), []), "baseline")
        self.assertEqual(verdict(runs(12, 1), []), "collecting")

    def test_noise_is_not_drift(self):
        said = [verdict(runs(30, seed), runs(30, seed + 500)) for seed in range(25)]
        self.assertEqual(said.count("drift"), 0)
        self.assertGreaterEqual(said.count("no change"), 23)

    def test_a_lasting_drop_in_any_measure_is_drift(self):
        for drop in ({"tests": 0.06}, {"plan": 0.05}, {"findings": 2.5}):
            with self.subTest(drop):
                self.assertEqual(verdict(runs(30, 3, 12, **drop), runs(30, 4)), "drift")

    def test_perfect_tests_that_start_to_fail_are_drift(self):
        perfect = [run | {"tests": 1.0} for run in runs(30, 3)]
        falling = [run | {"tests": 0.95 if run["day"] >= "d012" else 1.0} for run in perfect]
        self.assertEqual(verdict(falling, perfect), "drift")

    def test_one_window_is_only_watched(self):
        self.assertEqual(verdict(runs(24, 5, 17, plan=0.05), runs(24, 6)), "watch")

    def test_the_control_decides(self):
        falling = runs(30, 7, 12, plan=0.05)
        self.assertEqual(verdict(falling, []), "control needed")
        self.assertEqual(verdict(falling, runs(30, 8, 12, plan=0.05)), "both")

    def test_an_improvement_is_not_drift(self):
        self.assertEqual(verdict(runs(30, 10, 12, plan=-0.05, findings=-2), runs(30, 11)), "no change")

    def test_a_measure_that_a_series_does_not_have_is_left_out(self):
        self.assertEqual(set(day_values([run | {"tests": None} for run in runs(5, 9)])["d000"]), {"plan", "findings"})

if __name__ == "__main__":
    unittest.main()
