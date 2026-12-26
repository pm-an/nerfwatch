"""Prints one line per graded run of a series, to compare models and effort levels."""
import json, pathlib, sys

for folder in sorted((pathlib.Path(__file__).resolve().parent.parent / ".runs").iterdir()):
    if not (folder / "grade.json").exists():
        continue
    grade = json.loads((folder / "grade.json").read_text())
    if grade["series"] != sys.argv[1]:
        continue
    for part, row in grade["parts"].items():
        harbours = row.get("harbours", [])
        print(grade["model"][7:], grade["effort"], folder.name[-6:], "part", part, "score", row["correctness"], "faults", [(h["harbour"], h["fault"]) for h in harbours if h["fault"]],
              "slowest", max((h["seconds"] for h in harbours), default=None), "own", row.get("ownTests"), row.get("ownTestsPass"), "builds", row["builds"], "findings", row["quality"]["score"], row["quality"]["byRule"],
              "tokens", grade["outputTokens"], "seconds", grade["seconds"], "price", round(grade["listPriceUsd"] or 0, 2))
