"""Regression tests for the static UPM validator."""
import json
from pathlib import Path
import tempfile
import unittest

from scripts.validate_upm import validate


class UpmValidationTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / "Packages").mkdir()
        self.name = "com.matpom.assets"
        self.sha = "a" * 40
        self.pin = ("https://github.com/MatPomGit/lib-assets.git"
                    "?path=/Packages/com.matpom.assets#" + self.sha)
        self.manifest = {
            "dependencies": {
                self.name: self.pin,
                "com.unity.render-pipelines.universal": "17.7.0",
                "com.unity.recorder": "5.1.8",
            },
            "enableLockFile": True,
            "testables": [self.name],
        }
        self.lock = {"dependencies": {
            name: {"version": version, "depth": 0, "source": "registry",
                   "dependencies": {}}
            for name, version in self.manifest["dependencies"].items()
        }}
        self.lock["dependencies"][self.name].update(source="git", hash=self.sha)
        self.write("manifest.json", self.manifest)

    def write(self, name, value):
        (self.root / "Packages" / name).write_text(
            json.dumps(value), encoding="utf-8")

    def test_missing_lock_warns(self):
        errors, warnings = validate(self.root)
        self.assertFalse(errors)
        self.assertTrue(warnings)

    def test_strict_missing_lock_fails(self):
        errors, _ = validate(self.root, require_lock=True)
        self.assertTrue(errors)

    def test_valid_lock(self):
        self.write("packages-lock.json", self.lock)
        self.assertEqual(validate(self.root, True), ([], []))

    def test_unpinned_git(self):
        self.manifest["dependencies"][self.name] = self.pin.split("#")[0]
        self.write("manifest.json", self.manifest)
        self.assertTrue(validate(self.root)[0])

    def test_duplicate_testables(self):
        self.manifest["testables"].append(self.name)
        self.write("manifest.json", self.manifest)
        self.assertTrue(validate(self.root)[0])

    def test_wrong_hash(self):
        self.lock["dependencies"][self.name]["hash"] = "b" * 40
        self.write("packages-lock.json", self.lock)
        self.assertTrue(validate(self.root)[0])

    def test_wrong_version(self):
        self.lock["dependencies"]["com.unity.recorder"]["version"] = "5.0.0"
        self.write("packages-lock.json", self.lock)
        self.assertTrue(validate(self.root)[0])

    def test_missing_transitive_dependency(self):
        self.lock["dependencies"][self.name]["dependencies"] = {"missing": "1.0.0"}
        self.write("packages-lock.json", self.lock)
        self.assertTrue(validate(self.root)[0])

    def test_invalid_json(self):
        (self.root / "Packages" / "manifest.json").write_text("{", encoding="utf-8")
        self.assertTrue(validate(self.root)[0])

    def test_disabled_lock(self):
        self.manifest["enableLockFile"] = False
        self.write("manifest.json", self.manifest)
        self.assertTrue(validate(self.root)[0])


if __name__ == "__main__":
    unittest.main()
