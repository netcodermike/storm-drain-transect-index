"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert (report["routeLengthM"], report["coveredSegmentCount"], report["locatedCount"]) == (100, 3, 3)
assert report["skippedSegments"] == [{"segment": "C", "startM": 68, "lengthM": 18}]
assert [row["kind"] for row in report["issues"]] == ["duplicate-survey-id", "offset-outside-segment", "unknown-segment"]
assert [(row["id"], row["chainageM"]) for row in report["observations"]] == [("N01", 12.5), ("N04", 68), ("N12", 86)]
empty = variant({**sample, "observations": []})
assert empty["skippedSegmentCount"] == 4 and empty["issueCount"] == 0
assert "length" in variant({**sample, "segments": [{"id": "A", "lengthM": 0}]}, 2)
assert "unique" in variant({**sample, "segments": [sample["segments"][0]] * 2}, 2)
print("Sample, edge case and invalid input checks passed.")
