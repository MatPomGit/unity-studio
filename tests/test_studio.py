"""Offline project checks. Real Unity import and capture are separate gates."""
import json
from pathlib import Path
import unittest
import re

ROOT = Path(__file__).resolve().parents[1]

class StudioTests(unittest.TestCase):
    def test_editor_and_pins(self):
        version = (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text().strip().split(': ')[1]
        manifest = json.loads((ROOT / 'Packages/manifest.json').read_text())['dependencies']
        self.assertRegex(version, r'^6000\.7\.\d+f\d+$')
        self.assertEqual('17.7.0', manifest['com.unity.render-pipelines.universal'])
        self.assertEqual('5.1.8', manifest['com.unity.recorder'])
        self.assertRegex(manifest['com.matpom.cinematic'], r'^https://github\.com/MatPomGit/lib-cinematic\.git\?path=/Packages/com\.matpom\.cinematic#[0-9a-f]{40}$')

        self.assertRegex(manifest['com.matpom.assets'], r'^https://github\.com/MatPomGit/lib-assets\.git\?path=/Packages/com\.matpom\.assets#[0-9a-f]{40}$')
        self.assertCountEqual(json.loads((ROOT / 'Packages/manifest.json').read_text())['testables'],
                              ['com.matpom.cinematic', 'com.matpom.assets'])

    def test_model_intake_is_local_and_batch_callable(self):
        script = (ROOT / 'studio.ps1').read_text()
        self.assertIn("'PrepareModels'", script)
        self.assertIn("MatPom.Assets.Editor.ModelIntake.PrepareInbox", script)
        ignores = (ROOT / '.gitignore').read_text().splitlines()
        for path in ('/Assets/ModelInbox/', '/Assets/PreparedModels/'):
            self.assertIn(path, ignores)

    def test_windows_entrypoints(self):
        script = (ROOT / 'studio.ps1').read_text()
        code = (ROOT / 'Assets/Studio/Editor/StudioBootstrap.cs').read_text()
        for name in ('Initialize', 'Verify'):
            self.assertIn('MatPom.Studio.Editor.StudioBootstrap.' + name, script)
            self.assertIn('public static void ' + name + '()', code)
        self.assertIn('ExitCode', script)
        self.assertIn('AssetDatabase.LoadAssetAtPath', code)
        self.assertIn('SceneTemplateService.CreateTemplateFromScene', code)
        self.assertIn('m_LocalRotation.x', code)
        self.assertIn('AnimationUtility.SetEditorCurves', code)
        self.assertIn('director.playOnAwake = false', code)
        self.assertIn('-runTests -testPlatform EditMode', script)
        self.assertIn('outputs/', (ROOT / '.gitignore').read_text())

if __name__ == '__main__':
    unittest.main()
