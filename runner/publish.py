"""Copies finished runs into the public archive. Only named files leave the machine; transcripts never do."""
import argparse, pathlib, re, shutil, sys

from stages import BUILT

ROOT = pathlib.Path(__file__).resolve().parent.parent
RECORDS = ["run.json", "grade.json", "void.json"]
SECRETS = re.compile(r"sk-ant-[\w-]{10,}|gh[pousr]_\w{20,}|github_pat_\w{20,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----|eyJ[\w-]{20,}\.eyJ[\w-]{20,}")
PERSONAL = re.compile(r"/Users/(?!runner\b)[\w.-]+|/home/(?!runner\b|app\b|node\b)[\w.-]+")

def leaks(folder: pathlib.Path) -> list[str]:
    found = []
    for file in folder.rglob("*"):
        if file.is_file():
            text = file.read_bytes().decode("utf-8", "ignore")
            found += [f"{file.relative_to(folder)}: {kind}" for kind, pattern in (("secret", SECRETS), ("personal path", PERSONAL)) if pattern.search(text)]
    return found

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--runs", type=pathlib.Path, default=ROOT / ".runs")
    parser.add_argument("--archive", type=pathlib.Path, required=True)
    options = parser.parse_args()
    refused = 0
    for run in sorted(options.runs.iterdir()):
        target = options.archive / run.name
        if run.name.startswith(("REF-", "VOID-")) or target.exists() or not (run / "work").exists() or not any((run / name).exists() for name in RECORDS[1:]):
            continue
        shutil.copytree(run / "work", target / "code", ignore=shutil.ignore_patterns(*BUILT, "spec"))
        for name in RECORDS:
            if (run / name).exists():
                shutil.copy(run / name, target / name)
        if (run / "screenshots").exists():
            shutil.copytree(run / "screenshots", target / "screenshots")
        if found := leaks(target):
            shutil.rmtree(target)
            refused += 1
            print(f"{run.name} was not published: {'; '.join(found[:5])}")
        else:
            print(f"{run.name} published")
    return 1 if refused else 0

if __name__ == "__main__":
    sys.exit(main())
