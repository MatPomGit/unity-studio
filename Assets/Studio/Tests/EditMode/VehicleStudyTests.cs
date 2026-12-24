using System.IO;
using System.Linq;
using MatPom.Studio.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;

namespace UnityStudio.Tests.EditMode
{
    public sealed class VehicleStudyTests
    {
        [Test]
        public void MissingLocalOutputRootIsCreatedWithoutReplacingExistingFolder()
        {
            string folder = "Assets/VehicleRootTest-" + System.Guid.NewGuid().ToString("N");
            try
            {
                Assert.IsFalse(AssetDatabase.IsValidFolder(folder));
                StudioVehicleStudy.EnsureOutputRoot(folder);
                Assert.IsTrue(AssetDatabase.IsValidFolder(folder));
                string guid = AssetDatabase.AssetPathToGUID(folder);
                Assert.IsNotEmpty(guid);
                StudioVehicleStudy.EnsureOutputRoot(folder);
                Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(folder));
            }
            finally
            {
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void SeparateVehicleSceneHasAuthoredMotionAndFollowCamera()
        {
            string path = StudioVehicleStudy.Build();
            var scene = EditorSceneManager.OpenPreviewScene(path);
            string prefabFolder = null;
            try
            {
                var roots = scene.GetRootGameObjects();
                var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>()).Single();
                Assert.AreEqual("CameraAnchor", camera.transform.parent.name);
                Assert.IsTrue(camera.usePhysicalProperties);
                var director = roots.SelectMany(r => r.GetComponentsInChildren<PlayableDirector>()).Single();
                Assert.IsFalse(director.playOnAwake);
                Assert.Greater(director.duration, 1d);
                Assert.IsTrue(File.Exists(Path.Combine(Path.GetDirectoryName(path), "VehicleQueue.asset")));
                var root = camera.transform.root.gameObject;
                string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
                if (prefab.StartsWith("Assets/GeneratedVehicles/")) prefabFolder = Path.GetDirectoryName(prefab).Replace('\\','/');
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (path.StartsWith("Assets/GeneratedStudio/VehicleStudy-")) AssetDatabase.DeleteAsset(Path.GetDirectoryName(path).Replace('\\','/'));
                if (prefabFolder != null) AssetDatabase.DeleteAsset(prefabFolder);
            }
        }
    }
}
