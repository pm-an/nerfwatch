"""A run that says nothing about the model must be left out, and only such a run. The charts must say what the verdict says."""
import unittest
import xml.etree.ElementTree as xml

from report import answer, details, fault, glance, scale, table

GOOD = {"model": "a", "served": ["a"], "finished": True, "timedOut": False}

class Fault(unittest.TestCase):
    def test_a_finished_run_counts(self):
        self.assertEqual(fault(GOOD), "")

    def test_the_time_limit_counts_against_the_model(self):
        self.assertEqual(fault(GOOD | {"finished": False, "timedOut": True, "served": []}), "")

    def test_a_stopped_run_is_void(self):
        self.assertIn("limit", fault(GOOD | {"finished": False}))

    def test_another_model_is_void(self):
        self.assertEqual(fault(GOOD | {"served": ["a", "b"]}), "answered by b")

def series(model: str, first: int, later: list[float], plan: float) -> list[dict]:
    """A baseline with a day plan around `plan`, then one run a day with the given drops in it."""
    made = []
    for index, drop in enumerate([0.0] * first + later):
        layers = {"1": 1.0, "5": plan - drop + 0.004 * (index % 3 - 1)}
        day = f"2027-01-{max(index - first + 1, 1):02}"
        made.append({"run": f"{model}{index}", "day": day, "model": model, "effort": "high", "seconds": 3600, "layers": layers, "overall": sum(layers.values()) / 2, "tests": 1.0, "plan": layers["5"], "findings": 0.5})
    return made

class Charts(unittest.TestCase):
    cases = {"Learning what is normal": (3, [], []), "Too early to tell": (8, [0.0] * 4, [0.0] * 4), "Yes, no drop so far": (8, [0.0] * 12, [0.0] * 12), "A dip, not confirmed": (8, [0.0] * 5 + [0.06] * 5, [0.0] * 10),
             "No, Opus got worse": (8, [0.06] * 12, [0.0] * 12), "Both models dipped": (8, [0.06] * 12, [0.06] * 12)}

    def test_every_verdict_is_said_and_drawn(self):
        for headline, (first, opus, sonnet) in self.cases.items():
            with self.subTest(headline):
                runs, control = series("claude-opus-5-6", first, opus, 0.97), series("claude-sonnet-5-6", 5, sonnet, 0.94)
                self.assertEqual(answer(runs, control)[1], headline)
                self.assertIn(headline, glance(runs, control, ""))
                for drawing in (glance(runs, control, ""), details(runs, control, ""), glance(runs, [], ""), details(runs, [], "")):
                    xml.fromstring(drawing)
                self.assertIn("first day", table(runs, control))

    def test_a_value_never_leaves_the_axis(self):
        for low in (0.0, 12.0, 60.0, 89.9, 94.0, 99.0):
            for high in (100.0, 104.0):
                bottom, top = scale([low, high])
                self.assertLessEqual(bottom, low)
                self.assertGreaterEqual(top, high)

if __name__ == "__main__":
    unittest.main()
