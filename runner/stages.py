"""What each stage starts from. Used by the runner and by the grader, so both always agree."""
import os, pathlib, shutil

ROOT = pathlib.Path(__file__).resolve().parent.parent
HIDDEN = pathlib.Path(os.environ.get("BENCH_HIDDEN", ROOT.parent / f"{ROOT.name}-grader"))
PROMPTS = {"5": "day-plan.md", "app": "app.md"}
PARTS = {"app": ["1", "2", "3", "4", "5"]}
SPECS = {"5": ["app", "day-plan", "standards"], "app": ["app", "day-plan", "api", "board", "infra", "standards"]}
BUILT = ("bin", "obj", "node_modules", "dist", ".terraform")
IGNORED = shutil.ignore_patterns(*BUILT)
GIVES_AWAY = ["src/SlackWater.Domain/VisitPlanner.cs", "web/mock"]

def assemble(stage: str, target: pathlib.Path) -> pathlib.Path:
    """The public starter plus the fixed starting point, which is private while it would give an answer away."""
    parts = PARTS.get(stage, [stage])
    if {"1", "2", "5"} & set(parts):
        shutil.copytree(ROOT / "starter", target, ignore=IGNORED, dirs_exist_ok=True)
    for part in parts:
        if part != "1":
            open_start = ROOT / "starts" / part
            shutil.copytree(open_start if open_start.exists() else HIDDEN / "starts" / part, target, ignore=IGNORED, dirs_exist_ok=True)
    if stage == "app":
        for name in GIVES_AWAY:
            path = target / name
            shutil.rmtree(path) if path.is_dir() else path.unlink()
        package = target / "web/package.json"
        package.write_text("".join(line for line in package.read_text().splitlines(True) if '"mock"' not in line))
    return target
