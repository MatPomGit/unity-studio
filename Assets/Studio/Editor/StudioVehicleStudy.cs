using System;
using System.IO;
using MatPom.Cinematic.Editor;
using MatPom.Vehicles.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using CinematicRenderQueue = MatPom.Cinematic.Editor.RenderQueue;

namespace MatPom.Studio.Editor
{
    // Separate neutral art study: a delivery van and a camera fixed to its visual anchor.
    public static class StudioVehicleStudy
    {
        [MenuItem("Tools/Studio/Create Vehicle Study")]
        public static void Create()
        {
            var path = Build();
            Debug.Log("Vehicle study saved: " + path);
            if (!Application.isBatchMode) Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }

        // The output root is local and can be absent while a saved scene is open.
        public static void EnsureOutputRoot(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(folder))) ||
                !AssetDatabase.IsValidFolder(folder))
                throw new IOException("Cannot create local Vehicle Study output root.");
        }

        public static string Build()
        {
            if (QueueRunner.Running || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Finish the active queue first.");
            StudioBootstrap.Initialize();
            StudioBootstrap.EnsureAdditiveSceneContext(Application.isBatchMode);
            var original = SceneManager.GetActiveScene();
            EnsureOutputRoot(StudioWorkspace.Root);
            string folder = StudioWorkspace.Root + "/VehicleStudy-" + Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(StudioWorkspace.Root, Path.GetFileName(folder))))
                throw new IOException("Cannot create a separate Vehicle Study folder.");
            string path = folder + "/VehicleStudy.unity";
            string prefabPath = VehicleDemoBuilder.CreateDemoAsset();
            var scene = default(Scene);
            try
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                StudioBootstrap.ActivateNewAdditiveScene(ref scene, path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var anchor = root.transform.Find("Vehicle/CameraAnchor");
                var animator = root.GetComponent<Animator>();
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Path.GetDirectoryName(prefabPath).Replace('\\','/') + "/Drive.anim");
                if (!anchor || !animator || !clip) throw new InvalidDataException("Invalid vehicle art demo.");
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Neutral pavement study";
                ground.transform.position = new Vector3(8, -.02f, 7);
                ground.transform.localScale = new Vector3(5, 1, 5);
                UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>());
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("URP Lit shader is missing.");
                var material = new Material(shader) { color = new Color(.32f,.33f,.34f) };
                AssetDatabase.CreateAsset(material, folder + "/Pavement.mat");
                ground.GetComponent<Renderer>().sharedMaterial = material;
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 2f;
                sun.transform.rotation = Quaternion.Euler(45f,-30f,0f);
                sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun;
                var camera = new GameObject("Follow camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.SetParent(anchor, false);
                camera.transform.localPosition = new Vector3(5,2.4f,-7);
                camera.transform.localRotation = Quaternion.LookRotation(-camera.transform.localPosition, Vector3.up);
                CameraOptics.ApplyLens(camera, LensLook.Film);
                camera.allowHDR = true;
                camera.allowMSAA = true;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var volume = new GameObject("Studio look").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = CameraOptics.CreateProfileCopy(
                    AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Studio/Settings/Look.asset"), folder + "/VehicleLook.asset", LensLook.Film);
                var shot = ScriptableObject.CreateInstance<StudioClipAsset>();
                shot.clip = clip;
                AssetDatabase.CreateAsset(shot, folder + "/DriveShot.asset");
                var director = new GameObject("Authored drive").AddComponent<PlayableDirector>();
                director.playOnAwake = false;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.playableAsset = shot;
                director.SetGenericBinding(shot, animator);
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Cannot save Vehicle Study.");
                var queue = ScriptableObject.CreateInstance<CinematicRenderQueue>();
                queue.profiles = AssetDatabase.LoadAssetAtPath<CinematicProfiles>("Assets/Studio/Settings/Profiles.asset");
                queue.shots = new[] { new RenderShot { id = "vehicle-study", scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path),
                    mode = CinematicMode.Film, frames = Mathf.FloorToInt(clip.length * 24), width = 1920, height = 1080, fps = 24, warmupFrames = 8 } };
                AssetDatabase.CreateAsset(queue, folder + "/VehicleQueue.asset");

            }
            finally
            {
                try { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
                finally { if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true); }
            }
            var report = QueueValidation.Preflight(AssetDatabase.LoadAssetAtPath<CinematicRenderQueue>(folder + "/VehicleQueue.asset"));
            report.Log();
            if (!report.Valid) throw new InvalidDataException("Vehicle Study queue failed preflight.");
            return path;
        }
    }
}
