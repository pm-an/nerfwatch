"""Fixed code-quality rules. No model takes part. Every rule can be recomputed from the published code."""
import collections, json, math, pathlib, re, sys

import lizard

CODE = {".cs", ".ts", ".tsx"}
SKIP = {"bin", "obj", "node_modules", "dist", ".home", "generated", "Migrations"}
CLONE_LINES = 6
LONG_METHOD = 50
COMPLEX = 10

LINE_RULES = [
    ("suppressed-warning", 5, CODE, r"#pragma\s+warning\s+disable|SuppressMessage\(|eslint-disable|@ts-(ignore|expect-error|nocheck)"),
    ("untyped", 5, {".ts", ".tsx"}, r":\s*any\b|\bas\s+any\b|<any>|\bas\s+unknown\s+as\b"),
    ("non-null-assertion", 2, {".ts", ".tsx"}, r"[\w\)\]]!(\.|\)|;|,|\[)"),
    ("null-forgiving", 2, {".cs"}, r"(?<![=!<>])\b[\w\)\]]+!(\.|;|,|\))"),
    ("wall-clock", 3, {".cs"}, r"\bDateTime(Offset)?\.(Utc)?Now\b"),
    ("blocking-wait", 5, {".cs"}, r"\.GetAwaiter\(\)\.GetResult\(\)|Thread\.Sleep\(|\.Wait\(\)"),
    ("hard-coded-colour", 2, {".ts", ".tsx"}, r"['\"`\[:]#[0-9a-fA-F]{3,8}\b|\brgba?\("),
    ("leftover-note", 2, CODE, r"//.*\b(TODO|FIXME|HACK|XXX)\b"),
    ("section-banner", 1, CODE, r"^\s*(//\s*[-=─*]{3,}|#region\b)"),
]
SWALLOWED = re.compile(r"catch\s*(\([^)]*\))?\s*(when\s*\([^)]*\)\s*)?\{\s*(//[^\n]*\s*)?\}")
TEST_CS = re.compile(r"^([ \t]*)\[(?:Test|TestCase)\b[\s\S]*?(?=^\1\[(?:Test|TestCase|SetUp|TearDown)\b|\Z)", re.M)
TEST_ATTRIBUTES = re.compile(r"(?:^[ \t]*\[(?:Test|TestCase|TestCaseSource)\b[^\n]*\n(?:[ \t]*//[^\n]*\n)*)+", re.M)
CHECK = re.compile(r"\bAssert\b|\.Should|\bThrows|\bVerify|\bExpectedResult\s*=")
METHOD = re.compile(r"^[ \t]*(?:(?:public|private|protected|internal|static|async|override|virtual)\s+)+[^\n=;(]*?\b(\w+)(?:<[^>()]*>)?\([^;{}]*?\)\s*(\{|=>)", re.M)
PRODUCTION_ONLY = {"null-forgiving"}
FIELD = re.compile(r"^(?:public )?(?:required )?[\w<>?\[\].]+ \w+(?: \{ get;[^}]*\}| = [^;(]+)?[,;)]*$")
COMMENT = re.compile(r"^\s*//(?!/)\s*(.+)$")
SMALL_WORDS = {"the", "a", "an", "to", "of", "in", "for", "and", "is", "are", "it", "this", "that", "with", "from", "by", "on", "if", "we", "all", "each"}

def words(text: str) -> set[str]:
    found = re.findall(r"[A-Z]?[a-z]+|[A-Z]+(?![a-z])", text)
    return {word.lower().removesuffix("s") for word in found} - SMALL_WORDS

def repeats_code(comment: str, code: str) -> bool:
    """True when at least two thirds of the comment's words already stand in the line below it."""
    said = words(comment)
    return bool(said) and len(said & words(code)) * 3 >= len(said) * 2

def methods(text: str) -> list[tuple[str, str]]:
    found = []
    for match in METHOD.finditer(text):
        end, depth = match.end(), 1
        if match[2] == "{":
            while end < len(text) and depth:
                depth += {"{": 1, "}": -1}.get(text[end], 0)
                end += 1
        else:
            end = text.find(";\n", end) if ";\n" in text[end:] else len(text)
        found.append((match[1], text[match.end():end]))
    return found

def checking_methods(texts: list[str]) -> set[str]:
    """Names of test helpers that check something, directly or through another helper."""
    bodies = [method for text in texts for method in methods(text)]
    known = {name for name, body in bodies if CHECK.search(body)}
    while more := {name for name, body in bodies if name not in known and set(re.findall(r"\b(\w+)(?:<[^>()]*>)?\(", body)) & known}:
        known |= more
    return known

def tests_without_check(text: str, helpers: set[str]) -> list[int]:
    merged = TEST_ATTRIBUTES.sub(lambda block: "\n" * (block[0].count("\n") - 1) + block[0].splitlines()[-1] + "\n", text)
    return [merged.count("\n", 0, match.start()) + 1 for match in TEST_CS.finditer(merged)
            if not CHECK.search(match[0]) and not set(re.findall(r"\b(\w+)(?:<[^>()]*>)?\(", match[0].split(")", 1)[-1])) & helpers]

def files(root: pathlib.Path) -> list[pathlib.Path]:
    return sorted(f for f in root.rglob("*") if f.suffix in CODE and not SKIP & set(f.relative_to(root).parts) and not f.name.endswith(".d.ts"))

def is_test(path: pathlib.Path) -> bool:
    return "tests" in path.parts or ".test." in path.name

def code_lines(text: str) -> list[tuple[int, str]]:
    rows = ((number, " ".join(line.split())) for number, line in enumerate(text.splitlines(), 1))
    return [(number, line) for number, line in rows if len(line) > 2 and not line.startswith(("//", "using ", "import ", "namespace "))]

def clones(sources: dict[pathlib.Path, str]) -> set[tuple[pathlib.Path, int]]:
    seen = collections.defaultdict(list)
    for path, text in sources.items():
        rows = [row for row in code_lines(text) if not FIELD.match(row[1])]
        for start in range(len(rows) - CLONE_LINES + 1):
            block = rows[start:start + CLONE_LINES]
            seen[tuple(line for _, line in block)].append([(path, number) for number, _ in block])
    return {place for blocks in seen.values() if len(blocks) > 1 for block in blocks for place in block}

def measure(root: pathlib.Path, given: pathlib.Path | None = None, belongs=lambda path: True) -> dict:
    unchanged = {f.relative_to(given): f.read_bytes() for f in files(given)} if given else {}
    paths = [f for f in files(root) if belongs(f.relative_to(root)) and unchanged.get(f.relative_to(root)) != f.read_bytes()]
    sources = {f.relative_to(root): f.read_text(encoding="utf-8-sig") for f in paths}
    findings: list[dict] = []

    def add(rule: str, weight: int, path: pathlib.Path, line: int) -> None:
        findings.append({"rule": rule, "weight": weight, "file": str(path), "line": line})

    helpers = checking_methods([text for path, text in sources.items() if is_test(path) and path.suffix == ".cs"])
    mass = heavy = 0.0
    for path, text in sources.items():
        for rule, weight, kinds, pattern in LINE_RULES:
            if path.suffix in kinds and not (rule in PRODUCTION_ONLY and is_test(path)):
                for number, line in enumerate(text.splitlines(), 1):
                    if re.search(pattern, line):
                        add(rule, weight, path, number)
        for match in SWALLOWED.finditer(text):
            add("swallowed-error", 5, path, text.count("\n", 0, match.start()) + 1)
        if is_test(path) and path.suffix == ".cs":
            for number in tests_without_check(text, helpers):
                add("test-without-check", 5, path, number)
        rows = text.splitlines()
        for number, line in enumerate(rows[:-1], 1):
            if (comment := COMMENT.match(line)) and repeats_code(comment[1], rows[number]):
                add("comment-repeats-code", 1, path, number)
        for function in lizard.analyze_file.analyze_source_code(str(path), text).function_list:
            if is_test(path):
                continue
            weight = function.cyclomatic_complexity * math.sqrt(function.nloc)
            mass += weight
            if function.cyclomatic_complexity > COMPLEX:
                heavy += weight
                add("complex-method", 3, path, function.start_line)
            if function.length > LONG_METHOD:
                add("long-method", 3, path, function.start_line)

    production = {path: text for path, text in sources.items() if not is_test(path)}
    cloned = clones(production)
    lines = sum(len(code_lines(text)) for text in production.values())
    for path, count in collections.Counter(path for path, _ in cloned).items():
        add("duplicated-block", 3, path, min(number for owner, number in cloned if owner == path))
    return {
        "score": sum(f["weight"] for f in findings), "byRule": dict(collections.Counter(f["rule"] for f in findings)),
        "lines": lines, "testLines": sum(len(code_lines(t)) for p, t in sources.items() if is_test(p)), "files": len(sources),
        "erosion": round(heavy / mass, 4) if mass else 0.0, "clonedShare": round(len(cloned) / lines, 4) if lines else 0.0, "findings": findings,
    }

if __name__ == "__main__":
    print(json.dumps(measure(pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None), indent=2))
