using System;
using System.IO;
using MatPom.Studio.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UnityStudio.Tests.EditMode
{
    public sealed class StudioBootstrapTests
    {
        [Test]
        public void UntitledSceneIsPreservedBeforeAdditiveGeneration()
        {
            // Establish a saved context without discarding the test runner's original scenes.
            StudioBootstrap.EnsureAdditiveSceneContext(Application.isBatchMode);
            var original = SceneManager.GetActiveScene();
            var unsaved = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Scene added = default;
            string saved = null;
            string stagingPath = AssetDatabase.GenerateUniqueAssetPath(StudioWorkspace.Root + "/BootstrapDemoTest.unity");
            try
            {
                var marker = new GameObject("Acceptance marker");
                if (marker.scene != unsaved) SceneManager.MoveGameObjectToScene(marker, unsaved);
                EditorSceneManager.MarkSceneDirty(unsaved);
                Assert.That(unsaved.path, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => StudioBootstrap.EnsureAdditiveSceneContext(false));
                Assert.That(unsaved.path, Is.Empty);
                Assert.That(unsaved.isDirty, Is.True);

                StudioBootstrap.EnsureAdditiveSceneContext(true);
                saved = unsaved.path;
                Assert.That(saved, Does.StartWith(StudioWorkspace.Root + "/BootstrapContext"));
                Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(saved), Is.Not.Null);
                Assert.That(marker.scene, Is.EqualTo(unsaved));
                Assert.That(unsaved.isDirty, Is.False);
                Assert.That(SceneManager.GetSceneByPath(original.path).isLoaded, Is.True);
                added = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                StudioBootstrap.ActivateNewAdditiveScene(ref added, stagingPath);
                Assert.That(added.IsValid(), Is.True);
                Assert.That(added.isLoaded, Is.True);
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(added));
            }
            finally
            {
                if (added.IsValid() && added.isLoaded) EditorSceneManager.CloseScene(added, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                if (unsaved.IsValid() && unsaved.isLoaded) EditorSceneManager.CloseScene(unsaved, true);
                if (!string.IsNullOrEmpty(saved)) AssetDatabase.DeleteAsset(saved);
                if (File.Exists(stagingPath)) AssetDatabase.DeleteAsset(stagingPath);
            }
        }

        [Test]
        public void CurrentEditorMatchesProjectVersion()
        {
            Assert.DoesNotThrow(() => StudioBootstrap.VerifyEditorVersion(
                File.ReadAllText("ProjectSettings/ProjectVersion.txt"), Application.unityVersion));
        }

        [Test]
        public void OnlyCanonicalEditorFieldIsUsed()
        {
            Assert.DoesNotThrow(() => StudioBootstrap.VerifyEditorVersion(
                "m_EditorVersion: 6000.7.1f1\r\nm_EditorVersionWithRevision: 6000.7.1f1 (revision)\r\n",
                "6000.7.1f1"));
        }

        [Test]
        public void MismatchedEditorIsRejected()
        {
            Assert.Throws<InvalidOperationException>(() => StudioBootstrap.VerifyEditorVersion(
                "m_EditorVersion: 6000.7.1f1", "6000.7.0f1"));
        }

        [TestCase("m_EditorVersionWithRevision: 6000.7.1f1 (revision)")]
        [TestCase("m_EditorVersion:")]
        [TestCase("m_EditorVersion: 6000.7.1f1\nm_EditorVersion: 6000.7.1f1")]
        public void AmbiguousOrMissingProjectVersionIsRejected(string text)
        {
            Assert.Throws<InvalidDataException>(() => StudioBootstrap.VerifyEditorVersion(text, "6000.7.1f1"));
        }
    }

    public sealed class WorkspaceAcceptanceSnapshotTests
    {
        private string folder;
        private StudioWorkspace.Workspace workspace;
        private static readonly DateTime BaselineTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "studio-acceptance-" + Guid.NewGuid().ToString("N"));
            workspace = CreateWorkspace(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        static StudioWorkspace.Workspace CreateWorkspace(string path)
        {
            Directory.CreateDirectory(path);
            foreach (string name in new[] { "workspace.json", "GardenStudy.unity", "PreviewQueue.asset", "FilmQueue.asset" })
            {
                string file = Path.Combine(path, name);
                File.WriteAllText(file, name);
                File.SetLastWriteTimeUtc(file, BaselineTime);
            }
            return new StudioWorkspace.Workspace {
                packageFingerprint = "fixture",
                scene = Path.Combine(path, "GardenStudy.unity"),
                previewQueue = Path.Combine(path, "PreviewQueue.asset"),
                filmQueue = Path.Combine(path, "FilmQueue.asset")
            };
        }

        string[] SaveAndReadReceipt()
        {
            string receipt = Path.Combine(folder, "receipt.txt");
            File.WriteAllLines(receipt, StudioWorkspace.WorkspaceSnapshot(workspace));
            return File.ReadAllLines(receipt);
        }

        [Test]
        public void UnchangedWorkspaceMatchesSavedReceipt()
        {
            Assert.DoesNotThrow(() => StudioWorkspace.VerifyWorkspaceSnapshot(SaveAndReadReceipt(), workspace));
        }

        [TestCase("workspace.json")]
        [TestCase("GardenStudy.unity")]
        [TestCase("PreviewQueue.asset")]
        [TestCase("FilmQueue.asset")]
        public void ChangedBytesWithOriginalTimestampAreRejected(string name)
        {
            string[] receipt = SaveAndReadReceipt();
            string path = Path.Combine(folder, name);
            DateTime timestamp = File.GetLastWriteTimeUtc(path);
            File.WriteAllText(path, "changed");
            File.SetLastWriteTimeUtc(path, timestamp);
            Assert.Throws<IOException>(() => StudioWorkspace.VerifyWorkspaceSnapshot(receipt, workspace));
        }

        [Test]
        public void ChangedTimestampWithOriginalBytesIsRejected()
        {
            string[] receipt = SaveAndReadReceipt();
            File.SetLastWriteTimeUtc(workspace.scene, BaselineTime.AddDays(1));
            Assert.Throws<IOException>(() => StudioWorkspace.VerifyWorkspaceSnapshot(receipt, workspace));
        }

        [Test]
        public void ChangedPackageFingerprintIsRejected()
        {
            string[] receipt = SaveAndReadReceipt();
            workspace.packageFingerprint = "different";
            Assert.Throws<IOException>(() => StudioWorkspace.VerifyWorkspaceSnapshot(receipt, workspace));
        }

        [Test]
        public void DifferentWorkspaceWithIdenticalBytesIsRejected()
        {
            string[] receipt = SaveAndReadReceipt();
            var other = CreateWorkspace(Path.Combine(folder, "other"));
            Assert.Throws<IOException>(() => StudioWorkspace.VerifyWorkspaceSnapshot(receipt, other));
        }
    }
}
