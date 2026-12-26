"""Measures the quality of every archived day-plan run again, after a quality rule was corrected."""
import json, pathlib, sys, tempfile

from quality import measure

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent.parent / "runner"))
from stages import assemble  # noqa: E402

def main() -> int:
    with tempfile.TemporaryDirectory() as folder:
        start = assemble("5", pathlib.Path(folder) / "start")
        given = {entry.name for entry in start.iterdir()}
        for file in sorted(pathlib.Path(sys.argv[1]).glob("*/grade.json")):
            grade = json.loads(file.read_text())
            if grade["stage"] != "5":
                continue
            part = grade["parts"]["5"]
            before, after = part["quality"], measure(file.parent / "code", start, lambda path: path.parts[0] in given)
            if before != after:
                print(f"{file.parent.name}: {before['score']} to {after['score']}")
                part["quality"] = after
                file.write_text(json.dumps(grade, indent=2))
    return 0

if __name__ == "__main__":
    sys.exit(main())
