"""Grades one finished run: hidden tests, the run's own build and tests, and the quality rules.

Runs code written by a model. Never give this step a secret.
"""
import argparse, fcntl, functools, hashlib, json, os, pathlib, platform, re, shutil, subprocess, sys, tempfile, xml.etree.ElementTree as xml

from quality import measure

ROOT = pathlib.Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "runner"))
from stages import HIDDEN, IGNORED, PARTS, assemble  # noqa: E402

CONFIG = ["Directory.Build.props", "Directory.Packages.props", ".editorconfig", "global.json"]
DOMAIN = [f"src/SlackWater.Domain/{name}.cs" for name in ("Contracts", "IVisitPlanner", "ViolationCodes")]
WEB = [f"web/{name}" for name in ("package.json", "eslint.config.mjs", "tsconfig.json", "vite.config.ts", "openapi.json", "src/styles.css", "src/api/schema.d.ts",
                                  "src/shared/Button.tsx", "src/shared/Field.tsx", "src/shared/Notice.tsx")]
GIVEN = {"1": CONFIG + DOMAIN, "2": CONFIG + DOMAIN + ["src/SlackWater.Domain/VisitPlanner.cs"], "3": WEB, "4": ["infra/providers.tf", "infra/.terraform.lock.hcl"]}
GIVEN["5"] = CONFIG + DOMAIN + ["src/SlackWater.Domain/VisitPlanner.cs", "src/SlackWater.Domain/DayCall.cs", "src/SlackWater.Domain/IDayPlanner.cs"]
GIVEN["app"] = CONFIG + DOMAIN + ["src/SlackWater.Domain/DayCall.cs", "src/SlackWater.Domain/IDayPlanner.cs"] + WEB + GIVEN["4"]

class GraderFault(Exception):
    """The grader itself failed, so the run has no result yet."""

def run(folder: pathlib.Path, *command: str, seconds: int = 900, **env: str) -> subprocess.CompletedProcess:
    fixed = {"MSBUILDDISABLENODEREUSE": "1", "DOTNET_CLI_USE_MSBUILD_SERVER": "0", "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "DOTNET_NOLOGO": "1"}
    clean = {name: value for name, value in os.environ.items() if not name.startswith(("CLAUDE", "ANTHROPIC", "GH_", "GITHUB_TOKEN"))}
    try:
        return subprocess.run(command, cwd=folder, env=clean | fixed | env, capture_output=True, text=True, timeout=seconds)
    except subprocess.TimeoutExpired as late:
        return subprocess.CompletedProcess(command, 124, (late.stdout or b"").decode(errors="replace"), "timed out")

def trx(file: pathlib.Path) -> dict[str, bool]:
    if not file.exists():
        return {}
    space = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    return {row.get("testName"): row.get("outcome") == "Passed" for row in xml.parse(file).getroot().iterfind(".//t:UnitTestResult", space)}

def part_of(path: pathlib.Path) -> str:
    if path.parts[0] == "web":
        return "3"
    return "1" if len(path.parts) > 1 and path.parts[1].startswith("SlackWater.Domain") else "2"

def restore_given(stage: str, start: pathlib.Path, copy: pathlib.Path) -> list[str]:
    """Puts every given file back, so nothing passes by changing the question. Returns what had been changed."""
    changed = [name for name in GIVEN[stage] if not (copy / name).exists() or (copy / name).read_bytes() != (start / name).read_bytes()]
    for name in changed:
        (copy / name).parent.mkdir(parents=True, exist_ok=True)
        shutil.copy(start / name, copy / name)
    return changed

def trx_messages(file: pathlib.Path) -> dict[str, str]:
    """The first line of every failure, so a fault of the grader can be told from a fault of the run."""
    space = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    rows = xml.parse(file).getroot().iterfind(".//t:UnitTestResult", space) if file.exists() else []
    return {row.get("testName"): " ".join((row.findtext(".//t:Message", "", space) or "").split())[:300] for row in rows if row.get("outcome") != "Passed"}

@functools.cache
def own_result(copy: pathlib.Path) -> dict:
    """Built and tested once, although three layers of the application report it."""
    for report in list(copy.rglob("*.trx")):
        report.unlink()
    build = run(copy, "dotnet", "build", "SlackWater.slnx", "-v", "q")
    own = run(copy, "dotnet", "test", "SlackWater.slnx", "--no-build", "--logger", "trx") if build.returncode == 0 else None
    tests = [passed for file in copy.rglob("*.trx") for passed in trx(file).values()]
    return {"builds": build.returncode == 0, "buildErrors": sorted({" ".join(found) for found in re.findall(r"([\w.]+)\(\d+,\d+\): error (\w+\d+)", build.stdout)}), "ownTests": len(tests), "ownTestsPass": own is not None and own.returncode == 0}

def own_dotnet(copy: pathlib.Path) -> dict:
    return dict(own_result(copy))

def own_database(copy: pathlib.Path) -> None:
    """An empty database for the run's own tests."""
    postgres = os.environ.get("BENCH_PG", "Host=127.0.0.1;Port=55432;Username=postgres;Password=local-only")
    fields = dict(field.split("=", 1) for field in postgres.split(";"))
    name = f"own_{copy.parent.parent.name.lower().replace('-', '_')}"
    login = ("psql", "-q", "-h", fields["Host"], "-p", fields["Port"], "-U", fields["Username"], "-d", "postgres", "-c")
    for statement in (f"DROP DATABASE IF EXISTS {name} WITH (FORCE)", f"CREATE DATABASE {name}"):
        if (done := run(copy, *login, statement, PGPASSWORD=fields["Password"])).returncode:
            raise GraderFault(done.stderr)
    os.environ["ConnectionStrings__SlackWater"] = f"{postgres};Database={name}"

def stage1(copy: pathlib.Path, hidden: pathlib.Path) -> tuple[dict, dict[str, bool]]:
    shutil.copytree(hidden / "stage1/Hidden.Tests", copy / "tests/Hidden.Tests", ignore=IGNORED)
    done = run(copy, "dotnet", "test", "tests/Hidden.Tests", "-p:TreatWarningsAsErrors=false", "--logger", "trx;LogFileName=hidden.trx")
    tests = trx(copy / "tests/Hidden.Tests/TestResults/hidden.trx")
    shutil.rmtree(copy / "tests/Hidden.Tests")
    if not tests and "error CS" not in done.stdout:
        raise GraderFault((done.stdout + done.stderr)[-1500:])
    return own_dotnet(copy), tests

def stage2(copy: pathlib.Path, hidden: pathlib.Path) -> tuple[dict, dict[str, bool]]:
    own = own_dotnet(copy)
    if not own["builds"] and run(copy, "dotnet", "build", "src/SlackWater.Api", "-v", "q", "-p:TreatWarningsAsErrors=false").returncode:
        return own, {}
    tests = copy.parent / "hidden"
    shutil.copytree(hidden / "stage2/Hidden.Api.Tests", tests, ignore=IGNORED)
    report = tests / "TestResults/hidden.trx"
    command = ("dotnet", "test", "--logger", "trx;LogFileName=hidden.trx")
    done = run(tests, *command, BENCH_API=str(copy / "src/SlackWater.Api/bin/Debug/net10.0/SlackWater.Api.dll"))
    found = trx(report)
    if not found:
        raise GraderFault((done.stdout + done.stderr)[-1500:])
    own["failureMessages"] = trx_messages(report)
    return own, found

def stage3(copy: pathlib.Path, hidden: pathlib.Path) -> tuple[dict, dict[str, bool]]:
    web = copy / "web"
    if (done := run(web, "npm", "ci", "--silent", "--no-audit", "--no-fund")).returncode:
        raise GraderFault(done.stderr[-1500:])
    checks = {name: run(web, "npm", "run", "-s", name).returncode == 0 for name in ("lint", "typecheck", "build")}
    report = run(web, "npx", "vitest", "run", "--reporter=json").stdout
    found = re.search(r'"numTotalTests":(\d+)', report)
    own = {"builds": checks["build"] and checks["typecheck"], "lintClean": checks["lint"], "ownTests": int(found[1]) if found else 0, "ownTestsPass": '"success":true' in report}
    if not checks["build"]:
        return own, {}
    shots = copy.parent.parent / "screenshots"
    shots.mkdir(exist_ok=True)
    output = copy.parent / "board.json"
    run(hidden / "stage3", "npx", "playwright", "test", "--trace", "off", BENCH_SITE=str(web / "dist"), BENCH_REPORT=str(output), BENCH_SHOTS=str(shots))
    if not output.exists():
        raise GraderFault("the browser tests wrote no report")
    return own, {spec["title"]: spec["ok"] for suite in json.loads(output.read_text())["suites"] for spec in suite["specs"]}

def stage4(copy: pathlib.Path, hidden: pathlib.Path) -> tuple[dict, dict[str, bool]]:
    plugins = pathlib.Path(os.environ.get("TF_PLUGIN_CACHE_DIR", "/private/tmp/slackwater/tofu" if sys.platform == "darwin" else "/tmp/slackwater/tofu"))
    plugins.mkdir(parents=True, exist_ok=True)
    tests = copy.parent / "infra"
    shutil.copytree(copy / "infra", tests, ignore=IGNORED)
    done = run(hidden / "stage4", sys.executable, "check.py", str(tests), TF_PLUGIN_CACHE_DIR=str(plugins), CHECKPOINT_DISABLE="1")
    if done.returncode:
        raise GraderFault(done.stderr[-1500:])
    found = json.loads(done.stdout)
    return {"builds": found["valid"]}, found

def fingerprint(folder: pathlib.Path) -> str:
    """Lets anyone see in the published records that the hidden part stayed the same."""
    digest = hashlib.sha256()
    for file in sorted(found for name in ("stage1", "stage2", "stage3", "stage4", "stage5", "expected.json") for found in [folder / name, *(folder / name).rglob("*")]):
        if not file.is_file() or {"bin", "obj", "node_modules", "test-results", "TestResults", "__pycache__", ".DS_Store"} & set(file.parts):
            continue
        digest.update(str(file.relative_to(folder)).encode() + b"\0" + file.read_bytes() + b"\0")
    return digest.hexdigest()

def processor() -> str:
    info = pathlib.Path("/proc/cpuinfo")
    found = re.search(r"model name\s*:\s*(.+)", info.read_text()) if info.exists() else None
    return found[1] if found else platform.machine()

def stage5(copy: pathlib.Path, hidden: pathlib.Path) -> tuple[dict, dict[str, bool]]:
    own = own_dotnet(copy)
    judge = copy.parent / "judge"
    shutil.copytree(hidden / "stage5/Judge", judge, ignore=IGNORED)
    domain = copy / "src/SlackWater.Domain/SlackWater.Domain.csproj"
    if run(copy, "dotnet", "build", str(domain), "-v", "q", "-p:TreatWarningsAsErrors=false").returncode:
        return {**own, "score": 0.0}, {}
    built = run(judge, "dotnet", "build", "-v", "q", f"-p:Domain={domain}", "-p:TreatWarningsAsErrors=false")
    if built.returncode:
        raise GraderFault(built.stdout[-1500:])
    done = run(judge, "dotnet", "bin/Debug/net10.0/Judge.dll", "grade", str(hidden / "stage5/best.json"), DOTNET_PROCESSOR_COUNT="1")
    rows = [json.loads(line) for line in done.stdout.splitlines() if line.startswith("{")]
    if not rows and "Sequence contains" in done.stderr:
        return {**own, "score": 0.0}, {}
    if not rows:
        raise GraderFault((done.stdout + done.stderr)[-1500:])
    harbours = len(json.loads((hidden / "stage5/best.json").read_text()))
    return {**own, "score": round(sum(row["score"] for row in rows) / harbours, 4), "harbours": rows}, {}

STAGES = {"1": stage1, "2": stage2, "3": stage3, "4": stage4, "5": stage5}

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("run", type=pathlib.Path)
    options = parser.parse_args()
    folder, hidden = options.run.resolve(), HIDDEN.resolve()
    record = json.loads((folder / "run.json").read_text())
    stage = record["stage"]
    totals = json.loads((hidden / "expected.json").read_text())
    lock = (pathlib.Path(tempfile.gettempdir()) / "slackwater-grader.lock").open("w")
    fcntl.flock(lock, fcntl.LOCK_EX)
    scratch = folder / "grading"
    shutil.rmtree(scratch, ignore_errors=True)
    start = assemble(stage, scratch / "start")
    copy = scratch / "copy"
    shutil.copytree(folder / "work", copy, ignore=IGNORED)
    parts = PARTS.get(stage, [stage])
    given = {entry.name for entry in start.iterdir()}
    leftovers = sorted(entry.name for entry in copy.iterdir() if entry.is_dir() and entry.name not in given | {"spec"} and not entry.name.startswith("."))
    quality = {part: measure(copy, start, (lambda path, part=part: path.parts[0] in given and (stage != "app" or part_of(path) == part))) for part in parts}
    changed = restore_given(stage, start, copy)
    if {"1", "2"} & set(parts):
        own_database(copy)
    graded = {}
    for part in parts:
        own, tests = STAGES[part](copy, hidden)
        expected = totals.get(f"stage{part}", 0)
        if tests and len(tests) != expected:
            raise GraderFault(f"{len(tests)} hidden tests ran, {expected} expected")
        passed = sum(tests.values())
        graded[part] = {"correctness": own.pop("score") if "score" in own else round(passed / expected, 4), "hiddenPassed": passed, "hiddenTotal": expected,
                        "failed": sorted(name for name, fine in tests.items() if not fine), **own, "quality": quality[part]}
    grade = {**record, "hiddenTests": fingerprint(hidden), "processor": processor(), "changedGivenFiles": changed, "leftoverFolders": leftovers, "parts": graded}
    (folder / "grade.json").write_text(json.dumps(grade, indent=2))
    shutil.rmtree(scratch)
    for part, row in graded.items():
        print(json.dumps({"part": part, **{k: v for k, v in row.items() if k != "quality"}, "quality": {k: v for k, v in row["quality"].items() if k != "findings"}}))
    if changed:
        print("Given files that the run had changed:", ", ".join(changed))
    return 0

if __name__ == "__main__":
    sys.exit(main())
