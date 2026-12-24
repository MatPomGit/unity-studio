using System;
using System.IO;
using MatPom.Studio.Editor;
using NUnit.Framework;
using UnityEngine;

namespace UnityStudio.Tests.EditMode
{
    public sealed class StudioBootstrapTests
    {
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
}
