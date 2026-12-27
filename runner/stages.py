"""What each stage starts from. Used by the runner and by the grader, so both always agree."""
import os, pathlib, shutil

ROOT = pathlib.Path(__file__).resolve().parent.parent
HIDDEN = pathlib.Path(os.environ.get("BENCH_HIDDEN", ROOT.parent / f"{ROOT.name}-grader"))
PROMPTS = {"5": "day-plan.md", "app": "app.md"}
PARTS = {"app": ["1", "2", "3", "4", "5"]}
SPECS = {"5": ["app", "day-plan", "standards"], "app": ["app", "day-plan", "api", "board", "infra", "standards"]}
BUILT = ("bin", "obj", "node_modules", "dist", ".terraform")
IGNORED = shutil.ignore_patterns(*BUILT)
GIVEN_FOR_THE_DAY_PLAN = "src/SlackWater.Domain/VisitPlanner.cs"

def assemble(stage: str, target: pathlib.Path) -> pathlib.Path:
    """The starter plus the fixed files of every part. All of it is public, because the machine that runs the model never holds the hidden tests."""
    parts = PARTS.get(stage, [stage])
    if {"1", "2", "5"} & set(parts):
        shutil.copytree(ROOT / "starter", target, ignore=IGNORED, dirs_exist_ok=True)
    for part in parts:
        if (start := ROOT / "starts" / part).exists():
            shutil.copytree(start, target, ignore=IGNORED, dirs_exist_ok=True)
    if stage == "app":
        (target / GIVEN_FOR_THE_DAY_PLAN).unlink()
    return target
