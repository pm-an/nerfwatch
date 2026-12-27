"""Runs one stage with one model in an isolated folder and keeps everything it produced."""
import argparse, datetime, fcntl, hashlib, json, os, pathlib, shutil, signal, subprocess, sys, time, uuid

from stages import BUILT, HIDDEN, PARTS, PROMPTS, SPECS, assemble

ROOT = pathlib.Path(__file__).resolve().parent.parent
WORK = pathlib.Path("/private/tmp/slackwater" if sys.platform == "darwin" else "/tmp/slackwater")
TOOLS = "Bash,Read,Edit,Write,Glob,Grep"
BLIND = "\n\nThere is no shell in this run. You cannot build, run or test anything, so the checks named above run after you finish, once. Read your code again before you stop.\n"
SECRETS = ["CLAUDE_CODE_OAUTH_TOKEN", "BENCH_CANARY"]
CLI_VERSION = "2.1.356"
POSTGRES = os.environ.get("BENCH_PG", "Host=127.0.0.1;Port=55432;Username=postgres;Password=local-only")
# On Linux the sandbox has no route to the host, so the model reaches the database through a socket file.
POSTGRES_INSIDE = os.environ.get("BENCH_PG_INSIDE", POSTGRES)
DOCKER = pathlib.Path("/var/run/docker.sock")

KEPT = ROOT / ".runs"
PATHS = ["/opt/homebrew/bin", "/usr/local/share/dotnet", "/usr/local/bin", "/usr/bin", "/bin", "/usr/sbin", "/sbin"]

def settings(run: pathlib.Path) -> str:
    return json.dumps({
        "permissions": {"blockReadsOutsideWorkingDirectories": True, "allow": TOOLS.split(",")},
        "sandbox": {
            "credentials": {"envVars": [{"name": name, "mode": "deny"} for name in SECRETS]},
            "enabled": True, "failIfUnavailable": True, "autoAllowBashIfSandboxed": True, "allowUnsandboxedCommands": False,
            "network": {"allowLocalBinding": True, "allowedDomains": [], "allowUnixSockets": [str(run / "home")], "allowAllUnixSockets": POSTGRES_INSIDE != POSTGRES},
            "filesystem": {
                "allowWrite": [str(run / "home")],
                "denyRead": [str(folder) for folder in (WORK / "runs", HIDDEN, ROOT, DOCKER) if folder.exists()],
                "allowRead": [str(run / "work"), str(run / "home")],
            },
        },
    })

def environment(run: pathlib.Path) -> dict[str, str]:
    """A fixed environment, so nothing personal or accidental reaches the model."""
    kept = {name: os.environ[name] for name in ("HOME", "USER", "TMPDIR", "CLAUDE_CODE_OAUTH_TOKEN") if name in os.environ}
    tools = [str(pathlib.Path(found).parent) for name in ("claude", "dotnet", "node", "tofu") if (found := shutil.which(name))]
    return kept | {
        "PATH": ":".join(dict.fromkeys(tools + PATHS)), "LANG": "en_US.UTF-8", "TZ": "UTC", "DISABLE_AUTOUPDATER": "1",
        "NUGET_PACKAGES": str(WORK / "nuget"), "TF_PLUGIN_CACHE_DIR": str(WORK / "tofu"), "TF_CLI_CONFIG_FILE": str(run / "home/tofu.rc"), "PLUGIN_UNIX_SOCKET_DIR": str(run / "home"), "CHECKPOINT_DISABLE": "1", "DOTNET_CLI_HOME": str(run / "home"), "DOTNET_NOLOGO": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1",
        "MSBUILDDISABLENODEREUSE": "1", "DOTNET_CLI_USE_MSBUILD_SERVER": "0", "UseSharedCompilation": "false",
        "DOTNET_SYSTEM_NET_DISABLEIPV6": "1", "DOTNET_PROCESSOR_COUNT": "1",
        "DOTNET_USE_POLLING_FILE_WATCHER": "1", "DOTNET_hostBuilder__reloadConfigOnChange": "false",
    }

def starting_point(stage: str, target: pathlib.Path) -> None:
    assemble(stage, target)
    (target / "spec").mkdir(exist_ok=True)
    for name in SPECS[stage]:
        shutil.copy(ROOT / "spec" / f"{name}.md", target / "spec" / f"{name}.md")

def tree_hash(folder: pathlib.Path, prompt: str) -> str:
    digest = hashlib.sha256(prompt.encode())
    for file in sorted(file for file in folder.rglob("*") if file.is_file()):
        digest.update(str(file.relative_to(folder)).encode() + b"\0" + file.read_bytes() + b"\0")
    return digest.hexdigest()[:16]

def install(stage: str, work: pathlib.Path, env: dict[str, str]) -> None:
    """Everything that needs the network happens before the model starts."""
    parts = set(PARTS.get(stage, [stage]))
    steps = []
    if parts & {"1", "2", "5"}:
        steps.append(("", ["dotnet", "restore", "SlackWater.slnx", "-v", "q"]))
    if "2" in parts:
        steps.append(("", ["dotnet", "tool", "restore"]))
    if "3" in parts:
        steps.append(("web", ["npm", "ci", "--silent", "--no-audit", "--no-fund"]))
    if "4" in parts:
        steps.append(("infra", ["tofu", "init", "-no-color"]))
    for folder, step in steps:
        subprocess.run(step, cwd=work / folder, env=env, check=True, stdout=subprocess.DEVNULL)

def database(name: str) -> str:
    fields = dict(field.split("=", 1) for field in POSTGRES.split(";"))
    subprocess.run(["psql", "-q", "-h", fields["Host"], "-p", fields["Port"], "-U", fields["Username"], "-d", "postgres", "-c", f'CREATE DATABASE "{name}"'],
                   env=os.environ | {"PGPASSWORD": fields["Password"]}, check=True)
    return f"{POSTGRES_INSIDE};Database={name}"

def events_of(transcript: pathlib.Path) -> list[dict]:
    found = []
    for line in transcript.read_text(errors="replace").splitlines():
        try:
            found.append(json.loads(line))
        except ValueError:
            continue
    return [event for event in found if isinstance(event, dict)]

def answered(transcript: pathlib.Path, quiet: float = 180) -> bool:
    """The last event is a final answer and nothing followed it. The tool itself stays up while a server the model started
    is running, and a command that ends in the background can still wake the model, so the answer has to stand for a while."""
    if time.time() - transcript.stat().st_mtime < quiet:
        return False
    events = events_of(transcript)
    return bool(events) and events[-1].get("type") == "result"

def totals(events: list[dict]) -> dict:
    """Usage and time are reported per answer, the price for the whole session."""
    results = [event for event in events if event.get("type") == "result"]
    usage = [result.get("usage", {}) for result in results]
    return {
        "seconds": round(sum(result.get("duration_ms", 0) for result in results) / 1000), "answers": len(results),
        "turns": sum(result.get("num_turns", 0) for result in results),
        "inputTokens": sum(part.get(key, 0) for part in usage for key in ("input_tokens", "cache_creation_input_tokens", "cache_read_input_tokens")),
        "outputTokens": sum(part.get("output_tokens", 0) for part in usage),
        "listPriceUsd": max((result.get("total_cost_usd") or 0 for result in results), default=None),
    }

def stop_everything(process: subprocess.Popen, run: pathlib.Path) -> int:
    """Stops the tool, its children and every process that still works in the run's folder, so no server outlives its run."""
    table = [line.split(None, 1) for line in subprocess.run(["ps", "-axo", "pid=,ppid="], capture_output=True, text=True).stdout.splitlines()]
    parents = {int(pid): int(parent) for pid, parent in table}
    def ours(pid: int) -> bool:
        while pid > 1:
            if pid == process.pid:
                return True
            pid = parents.get(pid, 0)
        return False
    folder = str(run.resolve())
    owners = subprocess.run(["lsof", "-a", "-u", str(os.getuid()), "-d", "cwd", "-F", "pn"], capture_output=True, text=True).stdout.split("\np")
    inside = {int(owner.lstrip("p").split("\n", 1)[0]) for owner in owners if f"\nn{folder}/" in f"{owner}\n" or owner.endswith(f"\nn{folder}")}
    found = ({pid for pid in parents if ours(pid)} | inside) - {process.pid, os.getpid()}
    for sign in (signal.SIGTERM, signal.SIGKILL):
        for pid in found | ({process.pid} if process.poll() is None else set()):
            try:
                os.kill(pid, sign)
            except ProcessLookupError:
                pass
        time.sleep(3)
    process.wait(30)
    return len(found)

def main() -> int:
    args = argparse.ArgumentParser()
    args.add_argument("--stage", required=True, choices=PROMPTS)
    args.add_argument("--model", default="claude-opus-5-6")
    args.add_argument("--effort", default="high")
    args.add_argument("--series", default="pilot")
    args.add_argument("--blind", action="store_true", help="no commands: the model cannot build or test what it writes")
    args.add_argument("--timeout", type=int, default=2400)
    options = args.parse_args()

    version = subprocess.run(["claude", "--version"], capture_output=True, text=True).stdout.split()[0]
    if version != CLI_VERSION:
        sys.exit(f"expected Claude Code {CLI_VERSION}, found {version}")

    started = datetime.datetime.now(datetime.UTC)
    name = f"{started:%Y%m%dT%H%M%S}-s{options.stage}-{options.effort}-{uuid.uuid4().hex[:6]}"
    run = WORK / "runs" / name
    work = run / "work"
    (run / "home").mkdir(parents=True)
    (run / "home/tofu.rc").touch()
    starting_point(options.stage, work)
    prompt = (ROOT / "stages" / PROMPTS[options.stage]).read_text()
    tools = TOOLS
    if options.blind:
        prompt, tools = prompt + BLIND, TOOLS.removeprefix("Bash,")
    fingerprint = tree_hash(work, prompt)
    (WORK / "tofu").mkdir(exist_ok=True)
    env = environment(run)
    install(options.stage, work, env)
    if options.stage in ("2", "app"):
        env["ConnectionStrings__SlackWater"] = database(name)

    command = ["claude", "-p", prompt, "--safe-mode", "--restricted", "--strict-mcp-config",
               "--tools", tools, "--settings", settings(run), "--permission-mode", "acceptEdits", "--permission-prompts", "none",
               "--model", options.model, "--effort", options.effort, "--output-format", "stream-json", "--verbose", "--no-session-persistence"]
    lock = (WORK / "one-run-at-a-time.lock").open("w")
    if options.stage in ("2", "3", "app"):
        fcntl.flock(lock, fcntl.LOCK_EX)
    clock = time.monotonic()
    timed_out = False
    with (run / "transcript.jsonl").open("w") as transcript, (run / "stderr.txt").open("w") as errors:
        process = subprocess.Popen(command, cwd=work, env=env, stdin=subprocess.DEVNULL, stdout=transcript, stderr=errors)
        while process.poll() is None and not answered(run / "transcript.jsonl"):
            if time.monotonic() - clock > options.timeout:
                timed_out = True
                break
            time.sleep(2)
        leftovers = stop_everything(process, run)

    events = events_of(run / "transcript.jsonl")
    result = next((event for event in reversed(events) if event.get("type") == "result"), {})
    record = {
        "run": name, "series": options.series, "stage": options.stage, "started": started.isoformat(timespec="seconds"),
        "model": options.model, "effort": options.effort, "blind": options.blind, "cli": version,
        "spec": fingerprint,
        "served": sorted(result.get("modelUsage", {})), "timedOut": timed_out,
        "finished": result.get("subtype") == "success" and not result.get("is_error", False), **totals(events),
        "leftProcesses": leftovers, "denied": len(result.get("permission_denials", [])),
    }
    (run / "run.json").write_text(json.dumps(record, indent=2))
    KEPT.mkdir(exist_ok=True)
    shutil.rmtree(run / "home", ignore_errors=True)
    for folder in BUILT:
        for found in list(work.rglob(folder)):
            shutil.rmtree(found, ignore_errors=True)
    shutil.move(run, KEPT / name)
    print(json.dumps(record, indent=2))
    print(KEPT / name)
    return 0 if record["finished"] else 1

if __name__ == "__main__":
    sys.exit(main())
