"""Regression tests for the static UPM validator."""
import json
from pathlib import Path
import tempfile
import unittest

from scripts.validate_upm import validate, LINUX_ROOTS, LINUX_SYSROOT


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
        self.catalog = {"schema_version": 1, "libraries": {}}
        for suffix in ("assets", "landscape", "materials", "vfx", "characters", "cinematic"):
            name = "com.matpom." + suffix
            repo = "lib-" + suffix
            self.catalog["libraries"][name] = {"repository": repo, "required": True}
            self.manifest["dependencies"][name] = (
                f"https://github.com/MatPomGit/{repo}.git?path=/Packages/{name}#{self.sha}")
        self.manifest["testables"] = list(self.catalog["libraries"])
        self.write("studio-libraries.json", self.catalog)
        self.lock = {"dependencies": {
            name: {"version": version, "depth": 0, "source": "registry",
                   "dependencies": {}}
            for name, version in self.manifest["dependencies"].items()
        }}
        for name in self.catalog["libraries"]:
            self.lock["dependencies"][name].update(source="git", hash=self.sha)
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

    def test_manifest_only_defers_stale_lock(self):
        self.lock["dependencies"][self.name]["hash"] = "b" * 40
        self.write("packages-lock.json", self.lock)
        errors, warnings = validate(self.root, manifest_only=True)
        self.assertFalse(errors)
        self.assertTrue(warnings)
        self.assertTrue(validate(self.root, require_lock=True)[0])

    def test_manifest_only_rejects_invalid_manifest(self):
        self.manifest["enableLockFile"] = False
        self.write("manifest.json", self.manifest)
        self.assertTrue(validate(self.root, manifest_only=True)[0])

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

    def test_missing_required_library(self):
        del self.manifest["dependencies"][self.name]
        self.manifest["testables"].remove(self.name)
        self.write("manifest.json", self.manifest)
        self.assertTrue(validate(self.root)[0])

    def test_duplicate_json_key(self):
        (self.root / "Packages" / "manifest.json").write_text(
            '{"dependencies": {}, "dependencies": {}}', encoding="utf-8")
        self.assertTrue(any("duplicate JSON key" in e for e in validate(self.root)[0]))

    def test_invalid_depth(self):
        self.lock["dependencies"][self.name]["depth"] = -1
        self.write("packages-lock.json", self.lock)
        self.assertTrue(validate(self.root)[0])

    def test_unreachable_lock_entry(self):
        self.lock["dependencies"]["orphan"] = {
            "version": "1.0.0", "depth": 1, "dependencies": {}}
        self.write("packages-lock.json", self.lock)
        self.assertTrue(any("unreachable" in e for e in validate(self.root)[0]))

    def add_linux_toolchain(self):
        for name in LINUX_ROOTS | {LINUX_SYSROOT}:
            base = name == LINUX_SYSROOT
            self.lock["dependencies"][name] = {
                "version": "1.1.1", "depth": 1 if base else 0,
                "source": "registry", "url": "https://packages.unity.com",
                "dependencies": {} if base else {LINUX_SYSROOT: "1.1.1"},
            }

    def test_implicit_linux_toolchain_matches_editor_graph(self):
        self.add_linux_toolchain()
        self.write("packages-lock.json", self.lock)
        self.assertEqual(validate(self.root, True), ([], []))

    def test_linux_toolchain_does_not_allow_arbitrary_edges(self):
        self.add_linux_toolchain()
        self.lock["dependencies"][LINUX_SYSROOT]["dependencies"]["orphan"] = "1.0.0"
        self.lock["dependencies"]["orphan"] = {
            "version": "1.0.0", "depth": 2, "dependencies": {}}
        self.write("packages-lock.json", self.lock)
        self.assertTrue(any("unreachable" in e for e in validate(self.root, True)[0]))

    def test_partial_or_wrong_registry_toolchain_is_rejected(self):
        self.add_linux_toolchain()
        del self.lock["dependencies"]["com.unity.sdk.linux-arm64"]
        self.write("packages-lock.json", self.lock)
        self.assertTrue(validate(self.root, True)[0])
        self.add_linux_toolchain()
        self.lock["dependencies"][LINUX_SYSROOT]["url"] = "https://example.invalid"
        self.write("packages-lock.json", self.lock)
        self.assertTrue(validate(self.root, True)[0])

    def test_optional_future_library(self):
        name = "com.matpom.future-tools"
        self.catalog["libraries"][name] = {"repository": "lib-future-tools", "required": False}
        self.write("studio-libraries.json", self.catalog)
        self.assertFalse(validate(self.root)[0])
        self.manifest["dependencies"][name] = (
            f"https://github.com/MatPomGit/lib-future-tools.git?path=/Packages/{name}#{self.sha}")
        self.manifest["testables"].append(name)
        self.write("manifest.json", self.manifest)
        self.assertFalse(validate(self.root)[0])

    def test_unregistered_library(self):
        del self.catalog["libraries"][self.name]
        self.write("studio-libraries.json", self.catalog)
        self.assertTrue(any("unregistered" in e for e in validate(self.root)[0]))


if __name__ == "__main__":
    unittest.main()
