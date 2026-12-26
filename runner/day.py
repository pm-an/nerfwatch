"""Runs and grades every stage of one day. A fault outside the model makes a run void, never a zero."""
import argparse, concurrent.futures, json, pathlib, subprocess, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent

def last_json(text: str) -> dict:
    start = text.find("\n{\n")
    return json.JSONDecoder().raw_decode(text[start + 1:] if start >= 0 else text[text.find("{"):])[0]

def usage(run: pathlib.Path) -> float | None:
    """The highest share of a plan limit that the service reported during the run."""
    shares = []
    for line in (run / "transcript.jsonl").read_text().splitlines():
        if '"rate_limit_event"' in line:
            windows = json.loads(line).get("rate_limit_info", {}).get("unifiedWindows", {})
            shares.extend(window.get("utilization") for window in windows.values())
    known = [share for share in shares if isinstance(share, (int, float))]
    return max(known) if known else None

def void_reason(record: dict) -> str | None:
    if record["served"] and record["served"] != [record["model"]]:
        return "answered by " + ", ".join(record["served"])
    if not record["finished"] and not record["timedOut"]:
        return "the run did not finish for a reason outside the task"
    return None

def attempt(stage: str, options: argparse.Namespace) -> dict:
    done = subprocess.run([sys.executable, str(ROOT / "runner/bench.py"), "--stage", stage, "--model", options.model, "--effort", options.effort, "--series", options.series],
                          capture_output=True, text=True)
    try:
        record = last_json(done.stdout)
    except (ValueError, IndexError):
        return {"stage": stage, "void": "the runner failed: " + done.stderr[-300:]}
    folder = ROOT / ".runs" / record["run"]
    outcome = {"run": record["run"], "stage": stage, "usage": usage(folder), "void": void_reason(record)}
    if outcome["void"] is None:
        graded = subprocess.run([sys.executable, str(ROOT / "grader/grade.py"), str(folder)], capture_output=True, text=True)
        if graded.returncode:
            outcome["void"] = "the grader failed: " + graded.stderr[-300:]
    if outcome["void"]:
        (folder / "void.json").write_text(json.dumps({"reason": outcome["void"]}))
    return outcome

def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--stages", default="1,2,3")
    parser.add_argument("--repeats", type=int, default=1)
    parser.add_argument("--parallel", type=int, default=2)
    parser.add_argument("--model", default="claude-opus-5-6")
    parser.add_argument("--effort", default="high")
    parser.add_argument("--series", required=True)
    parser.add_argument("--usage-stop", type=float, default=0.80, help="stop when this share of a plan limit is used; 1 means never")
    options = parser.parse_args()
    queue = [stage for _ in range(options.repeats) for stage in options.stages.split(",")]
    with concurrent.futures.ThreadPoolExecutor(options.parallel) as pool:
        while queue:
            batch, queue = queue[:options.parallel], queue[options.parallel:]
            outcomes = list(pool.map(lambda stage: attempt(stage, options), batch))
            for outcome in outcomes:
                print(json.dumps(outcome), flush=True)
            shares = [outcome["usage"] for outcome in outcomes if outcome.get("usage") is not None]
            if queue and shares and max(shares) >= options.usage_stop:
                print(f"Stopped: {max(shares):.0%} of a plan limit is used. Not run: {', '.join(queue)}")
                return 2
    return 0

if __name__ == "__main__":
    sys.exit(main())
