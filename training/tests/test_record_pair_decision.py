import json
import tempfile
import unittest
from pathlib import Path

from training.record_pair_decision import DecisionError, record_decision, sha256


class PairDecisionTests(unittest.TestCase):
    def _fixture(self, root):
        original = root / "original.bmp"
        derivative = root / "derivative.bmp"
        original.write_bytes(b"indexed-original-bytes")
        derivative.write_bytes(b"rgb-derivative-bytes")
        manifest = root / "manifest.json"
        manifest.write_text(json.dumps({
            "files": [
                {"design": "Sample", "role": "original", "fileName": "original.bmp",
                 "relativePath": "original.bmp", "sha256": sha256(original)},
                {"design": "Sample", "role": "derivative", "fileName": "derivative.bmp",
                 "relativePath": "derivative.bmp", "sha256": sha256(derivative)},
            ]
        }), encoding="utf-8")
        return manifest, original, derivative

    def test_records_explicit_decision_bound_to_raw_hashes(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            manifest, original, derivative = self._fixture(root)
            output = root / "curation" / "decisions.json"

            record = record_decision(
                manifest, root, output, "Sample", "derivative.bmp",
                "approved", "reviewer-1", "Visual motif and border alignment checked.")

            self.assertEqual("approved", record["decision"])
            self.assertEqual(sha256(original), record["originalSha256"])
            self.assertEqual(sha256(derivative), record["derivativeSha256"])
            saved = json.loads(output.read_text(encoding="utf-8"))
            self.assertEqual(1, len(saved["decisions"]))

    def test_refuses_duplicate_without_explicit_replace(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            manifest, _, _ = self._fixture(root)
            output = root / "decisions.json"
            record_decision(manifest, root, output, "Sample", "derivative.bmp",
                            "needs-review", "reviewer-1", "Need closer inspection.")
            with self.assertRaises(DecisionError):
                record_decision(manifest, root, output, "Sample", "derivative.bmp",
                                "approved", "reviewer-1", "Now approved.")

    def test_rejects_raw_file_changed_since_manifest(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            manifest, _, derivative = self._fixture(root)
            derivative.write_bytes(b"changed")
            with self.assertRaises(DecisionError):
                record_decision(manifest, root, root / "decisions.json",
                                "Sample", "derivative.bmp", "approved",
                                "reviewer-1", "Visual check completed.")


if __name__ == "__main__":
    unittest.main()
