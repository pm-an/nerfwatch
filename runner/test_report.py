"""A run that says nothing about the model must be left out, and only such a run."""
import unittest

from report import fault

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

if __name__ == "__main__":
    unittest.main()
