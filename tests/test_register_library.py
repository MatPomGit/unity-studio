"""Regression tests for non-mutating library registration."""
import json
from pathlib import Path
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
from register_library import plan


class RegistrationTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.packages = self.root / "Packages"
        self.packages.mkdir()
        for name in ("studio-libraries.json", "manifest.json"):
            (self.packages / name).write_bytes((ROOT / "Packages" / name).read_bytes())
        self.sha = "a" * 40

    def test_plan_preserves_existing_entries_and_files(self):
        before = {p.name: p.read_bytes() for p in self.packages.iterdir()}
        result = plan(self.root, "com.matpom.lighting", "lib-lighting", self.sha)
        catalog = result["studio-libraries.json"]["libraries"]
        manifest = result["manifest.json"]
        self.assertEqual(catalog["com.matpom.lighting"], {"repository": "lib-lighting", "required": False})
        self.assertTrue(manifest["dependencies"]["com.matpom.lighting"].endswith("#" + self.sha))
        self.assertIn("com.matpom.lighting", manifest["testables"])
        for name, value in json.loads(before["manifest.json"])["dependencies"].items():
            self.assertEqual(manifest["dependencies"][name], value)
        self.assertEqual(before, {p.name: p.read_bytes() for p in self.packages.iterdir()})

    def test_invalid_sha(self):
        with self.assertRaises(ValueError):
            plan(self.root, "com.matpom.lighting", "lib-lighting", "main")

    def test_duplicate_package(self):
        with self.assertRaises(ValueError):
            plan(self.root, "com.matpom.assets", "lib-other", self.sha)

    def test_duplicate_repository(self):
        with self.assertRaises(ValueError):
            plan(self.root, "com.matpom.other", "lib-assets", self.sha)

    def test_invalid_repository(self):
        with self.assertRaises(ValueError):
            plan(self.root, "com.matpom.lighting", "../lib-lighting", self.sha)


if __name__ == "__main__":
    unittest.main()
