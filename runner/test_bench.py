import os, pathlib, subprocess, sys, tempfile, time, unittest

from bench import answered, stop_everything, totals

class Leftovers(unittest.TestCase):
    def test_no_server_outlives_its_run(self):
        with tempfile.TemporaryDirectory() as folder, tempfile.TemporaryDirectory() as elsewhere:
            run = pathlib.Path(folder).resolve() / "run"
            (run / "work").mkdir(parents=True)
            transcript = run / "transcript.jsonl"
            transcript.write_text('{"type":"assistant"}\n')
            self.assertFalse(answered(transcript))
            orphan = f"import subprocess,sys; subprocess.Popen([sys.executable,'-c','import time; time.sleep(60)'],cwd={str(run / 'work')!r},start_new_session=True)"
            subprocess.run([sys.executable, "-c", orphan], check=True)
            stranger = subprocess.Popen([sys.executable, "-c", "import time; time.sleep(60)"], cwd=elsewhere)
            tool = subprocess.Popen([sys.executable, "-c", "import subprocess,sys; subprocess.run([sys.executable,'-c','import time; time.sleep(60)'],cwd='/')"], cwd=run / "work")
            time.sleep(1)
            transcript.write_text('{"type":"assistant"}\n{"type":"result","duration_ms":5}\n')
            self.assertFalse(answered(transcript))
            os.utime(transcript, (time.time() - 200, time.time() - 200))
            self.assertTrue(answered(transcript))
            self.assertEqual(stop_everything(tool, run), 2)
            self.assertIsNotNone(tool.poll())
            self.assertIsNone(stranger.poll())
            stranger.kill()
            stranger.wait()

    def test_every_answer_counts(self):
        answers = [{"type": "result", "duration_ms": 9000, "num_turns": 4, "usage": {"output_tokens": 100}, "total_cost_usd": 1.0},
                   {"type": "result", "duration_ms": 1000, "num_turns": 1, "usage": {"output_tokens": 5}, "total_cost_usd": 1.1}]
        found = totals([{"type": "assistant"}, *answers])
        self.assertEqual((found["outputTokens"], found["seconds"], found["turns"], found["answers"], found["listPriceUsd"]), (105, 10, 5, 2, 1.1))

if __name__ == "__main__":
    unittest.main()
