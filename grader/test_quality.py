import pathlib, tempfile, unittest

from quality import measure

BROKEN = {
    "suppressed-warning": ("src/A.cs", "#pragma warning disable CA1000\n"),
    "untyped": ("src/a.ts", "export const read = (value: any) => value;\n"),
    "non-null-assertion": ("src/a.ts", "export const size = items!.length;\n"),
    "null-forgiving": ("src/A.cs", "var name = person!.Name;\n"),
    "wall-clock": ("src/A.cs", "var now = DateTimeOffset.UtcNow;\n"),
    "blocking-wait": ("src/A.cs", "var x = LoadAsync().GetAwaiter().GetResult();\n"),
    "hard-coded-colour": ("src/a.tsx", "export const c = { color: '#ff0000' };\n"),
    "leftover-note": ("src/A.cs", "// TODO later\n"),
    "section-banner": ("src/A.cs", "// ---- Rules ----\n"),
    "comment-repeats-code": ("src/A.cs", "// add the cors policy\nservices.AddCorsPolicy();\n"),
    "swallowed-error": ("src/A.cs", "try { Run(); } catch (Exception) { }\n"),
    "test-without-check": ("tests/T.cs", "class T\n{\n    [Test]\n    public void Runs()\n    {\n        new Thing().Run();\n    }\n}\n"),
    "complex-method": ("src/A.cs", "class A\n{\n    int F(int x)\n    {\n" + "".join(f"        if (x == {i}) {{ return {i}; }}\n" for i in range(12)) + "        return 0;\n    }\n}\n"),
    "long-method": ("src/A.cs", "class A\n{\n    void F()\n    {\n" + "".join(f"        Call{i}();\n" for i in range(60)) + "    }\n}\n"),
    "duplicated-block": ("src/A.cs", "".join(f"Step{i}();\n" for i in range(8)) + "Other();\n" + "".join(f"Step{i}();\n" for i in range(8))),
}
CLEAN = {
    "src/A.cs": "namespace X;\n\npublic sealed class A\n{\n    /// <summary>Doc.</summary>\n    public bool F(int a, string? b)\n    {\n        return a != 1 && !(b is null) && b != \"#fff\";\n    }\n}\n",
    "src/B.cs": "// Rounding first would tip exact halves the wrong way.\nvar height = Interpolate(before, after);\n",
    "src/a.ts": "export const ok = (a: string, b: number) => a !== '' && !b && b != 2;\n",
    "tests/T.cs": "class T\n{\n    [Test]\n    public void Adds() => Assert.That(1 + 1, Is.EqualTo(2));\n\n    [TestCase(1)]\n    // Two is the first even case.\n    [TestCase(2)]\n    public void Same(int x) =>\n        Assert.That(x, Is.EqualTo(x));\n}\n",
}

def scan(tree: dict[str, str]) -> dict:
    with tempfile.TemporaryDirectory() as folder:
        for name, text in tree.items():
            path = pathlib.Path(folder, name)
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(text)
        return measure(pathlib.Path(folder))

class QualityRules(unittest.TestCase):
    def test_each_rule_fires_on_code_that_breaks_it(self):
        for rule, (name, text) in BROKEN.items():
            with self.subTest(rule):
                self.assertIn(rule, scan({name: text})["byRule"])

    def test_a_check_in_one_test_does_not_cover_the_next(self):
        body = "class T\n{\n    [Test]\n    public void A() => Assert.Pass();\n\n    [TestCase(1)]\n    [TestCase(2)]\n    public void B(int x) => Run(x);\n}\n"
        self.assertEqual(scan({"tests/T.cs": body})["byRule"], {"test-without-check": 1})

    def test_a_check_through_helpers_counts(self):
        base = "class Base\n{\n    protected static void Same(int x)\n    {\n        Assert.That(x, Is.EqualTo(1));\n    }\n\n    protected static void Refused(int x) => Same(x);\n\n    protected static int Load(int x) => x;\n}\n"
        body = "class T : Base\n{\n    [Test]\n    public void A() => Refused(Load(1));\n\n    [Test]\n    public void B()\n    {\n        Load(2);\n    }\n}\n"
        found = scan({"tests/Base.cs": base, "tests/T.cs": body})
        self.assertEqual([(f["rule"], f["line"]) for f in found["findings"]], [("test-without-check", 6)])

    def test_an_expected_result_is_a_check(self):
        body = "class T\n{\n    [TestCase(1, ExpectedResult = 2)]\n    [TestCase(2, ExpectedResult = null)]\n    public int? A(int x)\n    {\n        return Run(x);\n    }\n\n    [Test]\n    public void B() => Run(1);\n}\n"
        found = scan({"tests/T.cs": body})
        self.assertEqual([(f["rule"], f["line"]) for f in found["findings"]], [("test-without-check", 10)])

    def test_the_same_fields_in_two_contracts_are_not_a_clone(self):
        fields = "".join(f"    string Name{i},\n" for i in range(9))
        found = scan({"src/A.cs": f"public sealed record A(\n{fields}    int Last);\n", "src/B.cs": f"public sealed record B(\n{fields}    int Last);\n"})
        self.assertEqual(found["findings"], [])

    def test_clean_code_has_no_findings(self):
        self.assertEqual(scan(CLEAN)["findings"], [])

if __name__ == "__main__":
    unittest.main()
