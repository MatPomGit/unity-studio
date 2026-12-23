using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MatPom.Cinematic.Editor;

namespace MatPom.Studio.Editor
{
    public static class StudioBootstrap
    {
        private const string Root = "Assets/Studio";
        private const string Settings = Root + "/Settings";
        private const string Scenes = Root + "/Scenes";
        private const string Materials = Root + "/Materials";
        private const string ProfilePath = Settings + "/Profiles.asset";
        private const string DemoPath = Scenes + "/MaterialStudy.unity";
        private const string QueuePath = Settings + "/DemoQueue.asset";

        [MenuItem("Tools/Studio/Initialize")]
        public static void Initialize()
        {
            if (Application.unityVersion != "6000.7.0f1")
                throw new InvalidOperationException("Unity 6000.7.0f1 is required; found " + Application.unityVersion);
            Folder(Root, "Settings");
            Folder(Root, "Scenes");
            Folder(Root, "Materials");
            var profiles = AssetDatabase.LoadAssetAtPath<CinematicProfiles>(ProfilePath);
            if (profiles == null)
            {
                profiles = ScriptableObject.CreateInstance<CinematicProfiles>();
                profiles.draft = Pipeline("Draft", 0.6f, 1, 150f, false);
                profiles.lookDev = Pipeline("LookDev", 1f, 2, 500f, true);
                profiles.film = Pipeline("Film", 1f, 4, 1500f, true);
                profiles.photo = Pipeline("Photo", 1f, 8, 2000f, true);
                AssetDatabase.CreateAsset(profiles, ProfilePath);
                GraphicsSettings.defaultRenderPipeline = profiles.draft;
                QualitySettings.renderPipeline = profiles.draft;
                PlayerSettings.colorSpace = ColorSpace.Linear;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoPath) == null)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                CreateDemo();
            }
            if (AssetDatabase.LoadAssetAtPath<RenderQueue>(QueuePath) == null)
            {
                var queue = ScriptableObject.CreateInstance<RenderQueue>();
                queue.profiles = profiles;
                var demo = AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoPath);
                queue.shots = new[]
                {
                    new RenderShot { id = "material-study-film", scene = demo, mode = CinematicMode.Film, frames = 300, fps = 30, width = 3840, height = 2160 },
                    new RenderShot { id = "material-study-photo", scene = demo, mode = CinematicMode.Photo, frames = 1, fps = 30, width = 3840, height = 2160 }
                };
                AssetDatabase.CreateAsset(queue, QueuePath);
            }
            AssetDatabase.SaveAssets();
            Verify();
            if (!Application.isBatchMode) Selection.activeObject = profiles;
        }

        private static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        private static UniversalRenderPipelineAsset Pipeline(string name, float scale, int samples, float shadows, bool hdr)
        {
            string path = Settings + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (existing != null) return existing;
            string rendererPath = Settings + "/" + name + "Renderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.renderScale = scale;
            pipeline.msaaSampleCount = samples;
            pipeline.shadowDistance = shadows;
            pipeline.supportsHDR = hdr;
            pipeline.supportsCameraDepthTexture = hdr;
            pipeline.supportsCameraOpaqueTexture = hdr;
            AssetDatabase.CreateAsset(pipeline, path);
            return pipeline;
        }

        private static Material Surface(string name, Color color, float metallic, float smoothness)
        {
            string path = Materials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is unavailable.");
            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void CreateDemo()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(300f, 1f, 300f);
            ground.GetComponent<Renderer>().sharedMaterial = Surface("Ground", new Color(.22f, .29f, .20f), 0f, .15f);
            for (int i = 0; i < 3; i++)
            {
                var shape = GameObject.CreatePrimitive(i == 1 ? PrimitiveType.Cube : PrimitiveType.Sphere);
                shape.name = "Material sample " + (i + 1);
                shape.transform.position = new Vector3((i - 1) * 2.4f, 1f, 0f);
                shape.transform.localScale = Vector3.one * 2f;
                shape.GetComponent<Renderer>().sharedMaterial = Surface("Sample" + i, new Color(.65f, .42f + .1f*i, .27f), i * .45f, .25f + i*.3f);
            }
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(35f, -40f, 0f);
            RenderSettings.sun = sun;
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 8000f;
            camera.transform.position = new Vector3(0f, 5f, 12f);
            camera.transform.LookAt(new Vector3(0f, 1f, 0f));
            camera.gameObject.AddComponent<DemoOrbit>();
            camera.gameObject.AddComponent<AudioListener>();
            if (!EditorSceneManager.SaveScene(scene, DemoPath)) throw new InvalidOperationException("Could not save demo scene.");
        }

        [MenuItem("Tools/Studio/Open Material Study")]
        public static void OpenDemo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(DemoPath);
        }

        [MenuItem("Tools/Studio/Verify")]
        public static void Verify()
        {
            var profiles = AssetDatabase.LoadAssetAtPath<CinematicProfiles>(ProfilePath);
            if (profiles == null || profiles.draft == null || profiles.lookDev == null || profiles.film == null || profiles.photo == null)
                throw new InvalidOperationException("Missing cinematic profiles. Run Initialize.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoPath) == null)
                throw new InvalidOperationException("Missing material study. Run Initialize.");
            var queue = AssetDatabase.LoadAssetAtPath<RenderQueue>(QueuePath);
            if (queue == null || queue.profiles == null || queue.shots == null || queue.shots.Length == 0)
                throw new InvalidOperationException("Missing demo render queue. Run Initialize.");
            foreach (var packageName in new[] { "com.unity.timeline", "com.unity.cinemachine" })
            {
                bool installed = Array.Exists(UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages(), package => package.name == packageName);
                if (!installed) Debug.LogWarning(packageName + " is not registered. Enable the core package in Package Manager before using it.");
            }
            Debug.Log("Studio initialization verification: PASS (asset presence only)");
        }
    }
}
