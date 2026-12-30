"""Prints the runs that are still due today as JSON. GitHub starts scheduled runs hours late or drops them, so the schedule
asks every two hours and this answers with each model once a day. A void run counts too: it is a gap, not a second try."""
import argparse, csv, datetime, json, pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
FIRST_HOUR = 3

def due(rows: list[dict], series: str, now: datetime.datetime, scheduled: bool) -> list[str]:
    if scheduled and now.hour < FIRST_HOUR:
        return []
    measured = {row["series"] for row in rows if row["day"] == f"{now:%Y-%m-%d}"}
    return [run for run, name in (("opus-1", series), ("sonnet-1", f"{series}-sonnet")) if name not in measured]

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--series", required=True)
    parser.add_argument("--scheduled", action="store_true")
    options = parser.parse_args()
    with (ROOT / "results/runs.csv").open(newline="") as file:
        print(json.dumps(due(list(csv.DictReader(file)), options.series, datetime.datetime.now(datetime.UTC), options.scheduled)))
