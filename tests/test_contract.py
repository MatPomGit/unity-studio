"""Contract, security and release-gate tests; no hardware or participant data."""
from __future__ import annotations

import hashlib
import json
import shutil
import subprocess
import sys
import tempfile
import unittest

import yaml
from pathlib import Path
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
from validate_repository import check


class ContractTests(unittest.TestCase):
    def fixture(self, destination: Path) -> Path:
        shutil.copytree(
            ROOT, destination, dirs_exist_ok=True,
            ignore=shutil.ignore_patterns(".git", ".venv", ".venv-ci",
                                          "__pycache__", "build", "outputs"),
        )
        return destination

    def test_scaffold_passes(self):
        self.assertEqual([], check(ROOT, "scaffold"))

    def test_release_remains_blocked_by_default(self):
        errors = check(ROOT, "release")
        self.assertIn("GATE BLOCKED: tests_executed", errors)
        self.assertNotIn("LICENSE: placeholder or missing license text", errors)
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            (root / "LICENSE").write_text("LICENSE UNDECIDED")
            self.assertIn("LICENSE: placeholder or missing license text", check(root, "release"))

    def test_missing_required_file_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            (root / "README.md").unlink()
            self.assertTrue(any("README.md" in e for e in check(root, "scaffold")))

    def test_wrong_component_kind_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            p = root / "config/component.json"
            obj = json.loads(p.read_text(encoding="utf-8"))
            obj["type"] = "lib"
            p.write_text(json.dumps(obj), encoding="utf-8")
            self.assertIn("WRONG KIND: config/component.json:type", check(root))






    def test_private_raw_path_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            path = root / "data/raw/participants.csv"
            path.parent.mkdir(parents=True)
            path.write_text("synthetic-only\n", encoding="utf-8")
            self.assertTrue(any("UNSAFE TRACKED PATH: data/raw/participants.csv" in e
                                for e in check(root)))

    def test_new_source_and_optional_directories_allowed(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            for rel in (
                "src/desktop/widgets/example.py",
                "src/android/app/src/main/res/raw/example.json",
                "src/web/assets/example.js",
                "src/common/models/example.py",
                "src/experimental/example.py",
                "examples/example.py",
                "tests/platforms/example.py",
                "docs/platforms/example.md",
            ):
                path = root / rel
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("{}", encoding="utf-8")
            self.assertEqual([], check(root, "scaffold"))

    def test_android_private_data_still_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            rel = "src/android/data/raw/example.json"
            path = root / rel
            path.parent.mkdir(parents=True)
            path.write_text("{}", encoding="utf-8")
            self.assertIn("UNSAFE TRACKED PATH: " + rel, check(root))

    def test_secret_pattern_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            p = root / "unsafe.txt"
            p.write_text("ghp_" + "X" * 40, encoding="utf-8")
            self.assertIn("POTENTIAL SECRET: unsafe.txt", check(root))

    def test_citation_must_keep_primary_author(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            p = root / "CITATION.cff"
            p.write_text('cff-version: 1.2.0\ntype: software\nauthors:\n'
                         '  - family-names: Someone\n    given-names: Else\n',
                         encoding="utf-8")
            self.assertIn("AUTHOR: Mateusz Pomianek must remain in CITATION.cff",
                          check(root))

    def test_project_state_must_agree_on_version(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            p = root / "PROJECT_STATE.yaml"
            p.write_text(p.read_text(encoding="utf-8").replace(
                f'source_version: {json.loads((root / "config/component.json").read_text())["version"]}', 'source_version: invalid'), encoding="utf-8")
            self.assertIn("VERSION: state/source version mismatch", check(root))

    def release_fixture(self, root: Path, checksum: str) -> Path:
        self.fixture(root)
        config_path = root / "config/component.json"
        comp = json.loads(config_path.read_text(encoding="utf-8"))
        comp.update({
            "component_id": "app-example", "display_name": "Example",
            "owner": "Mateusz Pomianek",
            "repository_url": "https://github.com/MatPomGit/app-example",
            "license_spdx": "MIT", "runtime": "Python 3.12",
            "release_status": "ready", "platforms": ["linux"],
            "data_classification": "synthetic", "network_egress": "none",
        })
        config_path.write_text(json.dumps(comp), encoding="utf-8")
        citation_path = root / "CITATION.cff"
        citation_path.write_text(
            citation_path.read_text(encoding="utf-8")
            .replace('title: "Unity Studio"', 'title: "Example"'),
            encoding="utf-8",
        )
        state = root / "PROJECT_STATE.yaml"
        state.write_text(state.read_text(encoding="utf-8")
                         .replace("unity-studio", "app-example")

                         .replace("release_status: not_released", "release_status: ready"),
                         encoding="utf-8")
        (root / "LICENSE").write_text(
            "MIT License\n\nCopyright 2026 Mateusz Pomianek\n\n"
            "Permission is hereby granted, free of charge, to any person obtaining a "
            "copy of this software to use and distribute the software, subject to "
            "the appropriate terms and conditions.\n", encoding="utf-8"
        )
        artifact = root / "outputs/app-example.zip"
        artifact.parent.mkdir(exist_ok=True)
        artifact.write_bytes(b"synthetic package fixture")
        report = {
            "schema_version": 1,
            "tested_commit_sha": "a" * 40, "status": "passed",
            "checks": {key: "passed" for key in (
                "unit", "contract", "installation", "dependencies",
                "compatibility", "privacy"
            )},
        }
        (root / "outputs/test-report.json").write_text(json.dumps(report), encoding="utf-8")
        gate = {
            "schema_version": 1, "tests_executed": True,
            "license_reviewed": True, "privacy_reviewed": True,
            "dependency_audit_passed": True, "installation_verified": True,
            "compatibility_documented": True, "publisher_approved": True,
            "hardware_verified": False, "hardware_report_path": None,
            "tested_commit_sha": "a" * 40,
            "test_report_path": "outputs/test-report.json",
            "test_report_sha256": hashlib.sha256(
                (root / "outputs/test-report.json").read_bytes()
            ).hexdigest(),
            "release_artifact_path": "outputs/app-example.zip",
            "release_artifact_sha256": checksum,
        }
        evidence = root / "outputs/release-evidence.json"
        evidence.write_text(json.dumps(gate), encoding="utf-8")
        return evidence

    def test_artifact_checksum_mismatch_blocks_release(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            evidence = self.release_fixture(root, "0" * 64)
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                result = check(root, "release", evidence)
            self.assertIn("ARTIFACT CHECKSUM MISMATCH", result)

    def test_mismatched_tested_sha_blocks_release(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            with patch("validate_repository.git_revision", return_value=("b" * 40, True)):
                result = check(root, "release", evidence)
            self.assertIn("TESTED SHA MISMATCH: must match HEAD", result)

    def test_consistent_fixture_validates_only_declared_evidence(self):
        """Positive gate fixture checks consistency, not third-party attestations."""
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                result = check(root, "release", evidence)
            self.assertEqual([], result)






    def test_invalid_semver_leading_zero_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            p = root / "config/component.json"
            c = json.loads(p.read_text(encoding="utf-8"))
            c["version"] = "01.2.3"
            p.write_text(json.dumps(c), encoding="utf-8")
            self.assertIn("VERSION: invalid SemVer", check(root))

    def test_citation_title_mismatch_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(Path(tmp))
            p = root / "CITATION.cff"
            p.write_text(p.read_text(encoding="utf-8").replace(
                'title: "Unity Studio"', 'title: "Mismatched"'), encoding="utf-8")
            self.assertIn("CITATION: title/manifest mismatch", check(root))

    def test_release_unsupported_spdx_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            path = root / "config/component.json"
            c = json.loads(path.read_text(encoding="utf-8"))
            c["license_spdx"] = "UNKNOWN-LICENSE"
            path.write_text(json.dumps(c), encoding="utf-8")
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                self.assertIn("LICENSE: unsupported SPDX identifier; manual review required",
                              check(root, "release", evidence))

    def test_release_state_mismatch_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            path = root / "PROJECT_STATE.yaml"
            path.write_text(path.read_text(encoding="utf-8")
                            .replace("release_status: ready", "release_status: released"),
                            encoding="utf-8")
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                self.assertIn("RELEASE STATUS: manifest/state mismatch",
                              check(root, "release", evidence))

    def test_release_evidence_schema_missing_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            obj = json.loads(evidence.read_text(encoding="utf-8"))
            del obj["schema_version"]
            evidence.write_text(json.dumps(obj), encoding="utf-8")
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                self.assertIn("EVIDENCE: unsupported schema_version",
                              check(root, "release", evidence))

    def test_release_report_tamper_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            report_file = root / "outputs/test-report.json"
            report_file.write_text(report_file.read_text(encoding="utf-8") + "\n",
                                   encoding="utf-8")
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                self.assertIn("TEST REPORT: SHA256 mismatch or missing",
                              check(root, "release", evidence))


    def test_non_scalar_spdx_rejected_without_exception(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            p = root / "config/component.json"
            obj = json.loads(p.read_text(encoding="utf-8"))
            obj["license_spdx"] = ["MIT"]
            p.write_text(json.dumps(obj), encoding="utf-8")
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                errors = check(root, "release", evidence)
            self.assertIn("LICENSE: unsupported SPDX identifier; manual review required", errors)




    def test_release_wrong_supported_spdx_text_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            checksum = hashlib.sha256(b"synthetic package fixture").hexdigest()
            evidence = self.release_fixture(root, checksum)
            path = root / "config/component.json"
            obj = json.loads(path.read_text(encoding="utf-8"))
            obj["license_spdx"] = "Apache-2.0"
            path.write_text(json.dumps(obj), encoding="utf-8")
            with patch("validate_repository.git_revision", return_value=("a" * 40, True)):
                errors = check(root, "release", evidence)
            self.assertIn("LICENSE: SPDX declaration inconsistent with text", errors)


if __name__ == "__main__":
    unittest.main()
