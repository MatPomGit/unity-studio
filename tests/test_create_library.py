"""Regression tests for local library generation."""
import json
from pathlib import Path
import tempfile
import unittest

from scripts.create_library import generate


class LibraryScaffoldTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.studio = self.root / "studio"
        (self.studio / "ProjectSettings").mkdir(parents=True)
        self.version = self.studio / "ProjectSettings/ProjectVersion.txt"
        self.version.write_text("m_EditorVersion: 6000.7.0f1\n", encoding="utf-8")
        (self.studio / "LICENSE").write_text("test license", encoding="utf-8")
        self.destination = self.root / "output"

    def generate(self, slug="future-tools", description="Test tools"):
        return generate(slug, self.destination, description, self.studio)

    def test_package_metadata(self):
        target = self.generate()
        package = target / "Packages/com.matpom.future-tools"
        metadata = json.loads((package / "package.json").read_text(encoding="utf-8"))
        self.assertEqual(metadata["name"], "com.matpom.future-tools")
        self.assertEqual(metadata["unity"], "6000.7")
        self.assertEqual(metadata["version"], "0.1.0")
        self.assertEqual(metadata["dependencies"], {})
        self.assertEqual(metadata["license"], "Apache-2.0")

    def test_assembly_layout(self):
        package = self.generate() / "Packages/com.matpom.future-tools"
        for folder, suffix in (("Runtime", ""), ("Editor", ".Editor"), ("Tests/Editor", ".Tests")):
            name = "MatPom.FutureTools" + suffix
            data = json.loads((package / folder / (name + ".asmdef")).read_text(encoding="utf-8"))
            self.assertEqual(data["name"], name)
            if suffix:
                self.assertEqual(data["includePlatforms"], ["Editor"])
                self.assertIn("MatPom.FutureTools", data["references"])
        self.assertTrue((package / "Tests/Editor/PackageSmokeTests.cs").is_file())

    def test_license_copied(self):
        target = self.generate()
        for path in (target / "LICENSE", target / "Packages/com.matpom.future-tools/LICENSE.md"):
            self.assertEqual(path.read_text(encoding="utf-8"), "test license")

    def test_existing_target_preserved(self):
        target = self.generate()
        marker = target / "marker.txt"
        marker.write_text("keep", encoding="utf-8")
        with self.assertRaises(FileExistsError):
            self.generate()
        self.assertEqual(marker.read_text(encoding="utf-8"), "keep")

    def test_invalid_slug(self):
        for slug in ("../escape", "Upper", "", "a/b", "a--b"):
            with self.subTest(slug=slug), self.assertRaises(ValueError):
                self.generate(slug)
        self.assertFalse(self.destination.exists())

    def test_empty_description(self):
        with self.assertRaises(ValueError):
            self.generate(description="  ")
        self.assertFalse(self.destination.exists())

    def test_invalid_editor_version(self):
        self.version.write_text("invalid", encoding="utf-8")
        with self.assertRaises(ValueError):
            self.generate()
        self.assertFalse(self.destination.exists())

    def test_failed_generation_leaves_no_package(self):
        (self.studio / "LICENSE").unlink()
        with self.assertRaises(OSError):
            self.generate()
        self.assertEqual(list(self.destination.iterdir()), [])

    def test_version_follows_studio(self):
        self.version.write_text("m_EditorVersion: 6000.8.2f1\n", encoding="utf-8")
        package = self.generate() / "Packages/com.matpom.future-tools/package.json"
        self.assertEqual(json.loads(package.read_text(encoding="utf-8"))["unity"], "6000.8")


if __name__ == "__main__":
    unittest.main()
