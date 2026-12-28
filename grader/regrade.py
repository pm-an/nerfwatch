"""Grades the board of every archived run again, after a fault in a hidden board test was corrected.

Runs code written by a model. Never give this step a secret.
"""
import argparse, json, pathlib, shutil, sys, tempfile

from grade import HIDDEN, assemble, fingerprint, restore_given, stage3

BOARD = "3"

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("archive", type=pathlib.Path)
    parser.add_argument("--series", required=True)
    parser.add_argument("--out", type=pathlib.Path, required=True)
    options = parser.parse_args()
    hidden = HIDDEN.resolve()
    tests_now = fingerprint(hidden)
    for file in sorted(options.archive.glob("*/grade.json")):
        grade = json.loads(file.read_text())
        if grade["series"] not in (options.series, f"{options.series}-sonnet") or grade["hiddenTests"] == tests_now:
            continue
        with tempfile.TemporaryDirectory() as folder:
            start, copy = assemble(grade["stage"], pathlib.Path(folder) / "grading/start"), pathlib.Path(folder) / "grading/copy"
            shutil.copytree(file.parent / "code", copy)
            restore_given(grade["stage"], start, copy)
            _, tests = stage3(copy, hidden)
        part = grade["parts"][BOARD]
        if tests and len(tests) != part["hiddenTotal"]:
            raise SystemExit(f"{len(tests)} hidden tests ran, {part['hiddenTotal']} expected")
        before, passed = part["hiddenPassed"], sum(tests.values())
        part.update(correctness=round(passed / part["hiddenTotal"], 4), hiddenPassed=passed, failed=sorted(name for name, fine in tests.items() if not fine))
        grade["regraded"] = [*grade.get("regraded", []), {"part": BOARD, "hiddenTestsBefore": grade["hiddenTests"], "hiddenPassedBefore": before}]
        grade["hiddenTests"] = tests_now
        target = options.out / file.parent.name / "grade.json"
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(json.dumps(grade, indent=2))
        print(f"{file.parent.name}: {before} to {passed} of {part['hiddenTotal']}", flush=True)
    return 0

if __name__ == "__main__":
    sys.exit(main())
