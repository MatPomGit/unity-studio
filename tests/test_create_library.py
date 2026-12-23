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

    def make_template(self):
        template = self.root / "template"
        files = {
            "config/component.json": json.dumps({"schema_version": 1, "type": "lib", "template_version": "1.0.0"}),
            "config/api.json": json.dumps({"name": "REPLACE_PACKAGE_ID"}),
            ".github/workflows/ci.yml": "name: Scaffold CI\n",
            "CITATION.cff": 'title: "REPLACE_LIB_TITLE"\nauthors:\n  - family-names: Pomianek\n',
            "PROJECT_STATE.yaml": "component_id: REPLACE_COMPONENT_ID\nowner: REPLACE_OWNER\nupdated: null\nevidence_status: not_run\n",
            "README.md": "# REPLACE_LIB_TITLE\n",
            "mkdocs.yml": 'site_name: "Biblioteka"\n',
            "ROADMAP.md": "# Canonical roadmap\n",
            "docs/profiles/unity/README.md": "Unity\n",
            "docs/profiles/python/README.md": "Python\n",
            "SECURITY.md": "REPLACE_CONTACT\n",
            "config/release-gate.json": '{"tests_executed": false}\n',
            ".git/config": "not copied\n",
        }
        for relative, data in files.items():
            path = template / relative
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(data, encoding="utf-8")
        return template

    def test_template_integration(self):
        template = self.make_template()
        target = generate("future-tools", self.destination, "Tools", self.studio, template)
        contract = json.loads((target / "config/component.json").read_text(encoding="utf-8"))
        self.assertEqual(contract["component_id"], "lib-future-tools")
        self.assertEqual(contract["package_identifier"], "com.matpom.future-tools")
        self.assertEqual(contract["template_version"], "1.0.0")
        self.assertEqual(contract["release_status"], "scaffold")
        self.assertEqual(json.loads((target / "config/api.json").read_text(encoding="utf-8"))["name"], "com.matpom.future-tools")
        for relative in ("CITATION.cff", "PROJECT_STATE.yaml", "README.md"):
            self.assertNotIn("REPLACE_", (target / relative).read_text(encoding="utf-8"))
        self.assertIn("evidence_status: not_run", (target / "PROJECT_STATE.yaml").read_text(encoding="utf-8"))
        for relative in (".github/workflows/ci.yml", "ROADMAP.md", "SECURITY.md", "config/release-gate.json"):
            self.assertEqual((target / relative).read_bytes(), (template / relative).read_bytes())
        self.assertTrue((target / "docs/profiles/unity").is_dir())
        self.assertFalse((target / "docs/profiles/python").exists())
        self.assertTrue((template / "docs/profiles/python").is_dir())
        self.assertFalse((target / ".git").exists())

    def test_template_unresolved_identity_rejected(self):
        template = self.make_template()
        with (template / "README.md").open("a", encoding="utf-8") as handle:
            handle.write("REPLACE_UNKNOWN")
        with self.assertRaisesRegex(ValueError, "Unresolved identity placeholder"):
            generate("future-tools", self.destination, "Tools", self.studio, template)
        self.assertEqual(list(self.destination.iterdir()), [])

    def test_template_missing_ci_rejected(self):
        template = self.make_template()
        (template / ".github/workflows/ci.yml").unlink()
        with self.assertRaisesRegex(ValueError, "Template CI missing"):
            generate("future-tools", self.destination, "Tools", self.studio, template)
        self.assertEqual(list(self.destination.iterdir()), [])


if __name__ == "__main__":
    unittest.main()
