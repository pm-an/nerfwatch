"""The rule must see a real drop and stay quiet on noise. All data here is simulated."""
import random, unittest

from verdict import day_values, verdict

def rows(days: int, seed: int, drop_from: int | None = None, points: float = 0.0, findings: float = 0.0) -> list[dict]:
    chance, made = random.Random(seed), []
    for day in range(days):
        worse = drop_from is not None and day >= drop_from
        for stage, usual in (("1", 0.98), ("2", 0.93), ("3", 0.88)):
            for _ in range(2):
                made.append({"day": f"d{day:03}", "stage": stage, "correctness": min(1.0, usual + chance.gauss(0, 0.04) - points * worse),
                             "findings": max(0.0, 2 + chance.gauss(0, 1) + findings * worse)})
    return made

class Verdict(unittest.TestCase):
    def test_too_few_days(self):
        self.assertEqual(verdict([], []), "baseline")
        self.assertEqual(verdict(rows(9, 1), []), "baseline")
        self.assertEqual(verdict(rows(12, 1), []), "collecting")

    def test_noise_is_not_drift(self):
        said = [verdict(rows(30, seed), rows(30, seed + 500)) for seed in range(25)]
        self.assertEqual(said.count("drift"), 0)
        self.assertGreaterEqual(said.count("no change"), 23)

    def test_a_lasting_drop_is_drift(self):
        self.assertEqual(verdict(rows(30, 3, 12, points=0.12), rows(30, 4)), "drift")
        self.assertEqual(verdict(rows(30, 3, 12, findings=2), rows(30, 4)), "drift")

    def test_one_window_is_only_watched(self):
        self.assertEqual(verdict(rows(24, 5, 17, points=0.12), rows(24, 6)), "watch")

    def test_the_control_decides(self):
        falling = rows(30, 7, 12, points=0.12)
        self.assertEqual(verdict(falling, []), "control needed")
        self.assertEqual(verdict(falling, rows(30, 8, 12, points=0.12)), "no change")

    def test_a_day_without_every_stage_is_left_out(self):
        data = [row for row in rows(5, 9) if not (row["day"] == "d002" and row["stage"] == "3")]
        self.assertNotIn("d002", day_values(data))

    def test_an_improvement_is_not_drift(self):
        self.assertEqual(verdict(rows(30, 10, 12, points=-0.12), rows(30, 11)), "no change")

if __name__ == "__main__":
    unittest.main()
