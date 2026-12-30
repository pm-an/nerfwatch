"""Each model runs once a day, however often and however late the schedule asks."""
import datetime, unittest

from due import due

ROWS = [{"day": "2026-12-29", "series": "app-1"}, {"day": "2026-12-29", "series": "app-1-sonnet"}]

def at(day: int, hour: int) -> datetime.datetime:
    return datetime.datetime(2026, 12, day, hour, 30, tzinfo=datetime.UTC)

class Due(unittest.TestCase):
    def test_a_new_day_is_due_from_the_first_hour(self):
        self.assertEqual(due(ROWS, "app-1", at(30, 2), True), [])
        self.assertEqual(due(ROWS, "app-1", at(30, 3), True), ["opus-1", "sonnet-1"])
        self.assertEqual(due(ROWS, "app-1", at(30, 23), True), ["opus-1", "sonnet-1"])

    def test_a_measured_day_is_not_repeated(self):
        self.assertEqual(due(ROWS, "app-1", at(29, 15), True), [])
        self.assertEqual(due(ROWS, "app-1", at(29, 15), False), [])

    def test_only_the_missing_model_is_due(self):
        self.assertEqual(due(ROWS[:1], "app-1", at(29, 15), True), ["sonnet-1"])
        self.assertEqual(due(ROWS[1:], "app-1", at(29, 15), True), ["opus-1"])

    def test_a_start_by_hand_does_not_wait_for_the_first_hour(self):
        self.assertEqual(due(ROWS, "app-1", at(30, 1), False), ["opus-1", "sonnet-1"])

    def test_another_series_does_not_count(self):
        self.assertEqual(due(ROWS, "app-2", at(29, 15), True), ["opus-1", "sonnet-1"])

if __name__ == "__main__":
    unittest.main()
