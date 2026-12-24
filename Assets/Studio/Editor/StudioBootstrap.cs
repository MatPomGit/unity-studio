using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.SceneTemplate;
using UnityEngine.Playables;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using System.Linq;
using UnityEngine.Rendering.Universal;
using MatPom.Cinematic.Editor;
using CinematicRenderQueue = MatPom.Cinematic.Editor.RenderQueue;

namespace MatPom.Studio.Editor
{
    public static class StudioBootstrap
    {
        private const string Root = "Assets/Studio";
        private const string Settings = Root + "/Settings";
        private const string Scenes = Root + "/Scenes";
        private const string Materials = Root + "/Materials";
        private const string Animations = Root + "/Animations";
        private const string TemplatePath = Scenes + "/MaterialStudy.scenetemplate";
        private const string ProfilePath = Settings + "/Profiles.asset";
        private const string DemoPath = Scenes + "/MaterialStudy.unity";
        private const string QueuePath = Settings + "/DemoQueue.asset";

        [MenuItem("Tools/Studio/Initialize")]
        public static void Initialize()
        {
            if (QueueRunner.Running || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Finish or stop the queue before initializing.");
            VerifyEditorVersion(File.ReadAllText("ProjectSettings/ProjectVersion.txt"), Application.unityVersion);
            EnsureAdditiveSceneContext(Application.isBatchMode);
            Folder(Root, "Settings");
            Folder(Root, "Scenes");
            Folder(Root, "Materials");
            Folder(Root, "Animations");
            EditorSettings.serializationMode = SerializationMode.ForceText;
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
                CreateDemo();
            if (AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(TemplatePath) == null)
                SceneTemplateService.CreateTemplateFromScene(AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoPath), TemplatePath);
            if (AssetDatabase.LoadAssetAtPath<CinematicRenderQueue>(QueuePath) == null)
            {
                var queue = ScriptableObject.CreateInstance<CinematicRenderQueue>();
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

        // ProjectVersion.txt is the canonical Editor revision for all entrypoints.
        public static void VerifyEditorVersion(string projectVersionText, string actualVersion)
        {
            const string key = "m_EditorVersion:";
            var versions = projectVersionText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(line => line.StartsWith(key, StringComparison.Ordinal))
                .Select(line => line.Substring(key.Length).Trim()).ToArray();
            if (versions.Length != 1 || string.IsNullOrWhiteSpace(versions[0]))
                throw new InvalidDataException("ProjectVersion.txt must specify exactly one m_EditorVersion.");
            if (!string.Equals(versions[0], actualVersion, StringComparison.Ordinal))
                throw new InvalidOperationException("Unity " + versions[0] + " is required; found " + actualVersion);
        }

        // Unity does not allow additive scene creation while an untitled scene is open.
        // Preserve the initial scene in the ignored local workspace, never overwrite a user asset.
        public static void EnsureAdditiveSceneContext(bool allowDirtyUntitled)
        {
            var untitled = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .Where(scene => scene.isLoaded && string.IsNullOrEmpty(scene.path)).ToArray();
            if (untitled.Length == 0) return;
            if (!allowDirtyUntitled && untitled.Any(scene => scene.isDirty))
                throw new InvalidOperationException("Save your untitled scene before preparing the studio.");

            const string folder = StudioWorkspace.Root;
            const string path = folder + "/BootstrapContext.unity";
            Folder("Assets", "GeneratedStudio");
            if (!AssetDatabase.IsValidFolder(folder))
                throw new IOException("Cannot create the local studio context folder.");
            foreach (var scene in untitled)
            {
                string target = AssetDatabase.GenerateUniqueAssetPath(path);
                if (!EditorSceneManager.SaveScene(scene, target))
                    throw new IOException("Cannot preserve the untitled scene: " + target);
                Debug.Log("Studio preserved untitled scene: " + target);
            }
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

        private static void CreateCameraShot(Camera camera)
        {
            var rig = new GameObject("Camera shot");
            var pivot = new GameObject("Orbit");
            pivot.transform.SetParent(rig.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1f, 0f);
            camera.transform.SetParent(pivot.transform, true);
            var animator = rig.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var clipPath = Animations + "/CameraOrbit.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = 30f };
                string[] properties = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
                var curves = new AnimationCurve[4];
                var bindings = new EditorCurveBinding[4];
                for (int component = 0; component < curves.Length; component++)
                {
                    var keys = new Keyframe[13];
                    for (int point = 0; point < keys.Length; point++)
                    {
                        float angle = 360f * point / (keys.Length - 1);
                        Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                        keys[point] = new Keyframe(10f * point / (keys.Length - 1), rotation[component]);
                    }
                    curves[component] = new AnimationCurve(keys);
                    bindings[component] = EditorCurveBinding.FloatCurve("Orbit", typeof(Transform), properties[component]);
                }
                AnimationUtility.SetEditorCurves(clip, bindings, curves);
                clip.EnsureQuaternionContinuity();
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            var shotPath = Animations + "/CameraShot.asset";
            var shot = AssetDatabase.LoadAssetAtPath<StudioClipAsset>(shotPath);
            if (shot == null)
            {
                shot = ScriptableObject.CreateInstance<StudioClipAsset>();
                shot.clip = clip;
                AssetDatabase.CreateAsset(shot, shotPath);
            }
            var director = rig.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.playableAsset = shot;
            director.SetGenericBinding(shot, animator);
        }

        private static void CreateLook()
        {
            string path = Settings + "/Look.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var tonemap = profile.Add<Tonemapping>(true);
                tonemap.mode.Override(TonemappingMode.ACES);
                AssetDatabase.AddObjectToAsset(tonemap, profile);
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.1f);
                bloom.threshold.Override(1.2f);
                AssetDatabase.AddObjectToAsset(bloom, profile);
                EditorUtility.SetDirty(profile);
            }
            var volume = new GameObject("Global look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        public static bool TryActivateScene(Scene scene)
        {
            if (!scene.IsValid()) return false;
            if (SceneManager.GetActiveScene() != scene && !SceneManager.SetActiveScene(scene)) return false;
            return scene.isLoaded && SceneManager.GetActiveScene() == scene;
        }

        // Match the package builders: a newly-created additive scene may need to be
        // saved and reopened before it can become active on a batch Editor.
        public static void ActivateNewAdditiveScene(ref Scene scene, string stagingPath)
        {
            if (TryActivateScene(scene)) return;
            if (!EditorSceneManager.SaveScene(scene, stagingPath))
                throw new IOException("Cannot initialize the temporary demo scene.");
            if (scene.IsValid() && !EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Cannot close the temporary demo scene.");
            scene = EditorSceneManager.OpenScene(stagingPath, OpenSceneMode.Additive);
            if (!TryActivateScene(scene))
                throw new InvalidOperationException("Cannot activate saved demo scene: " + stagingPath);
        }

        private static void CreateDemo()
        {
            var original = SceneManager.GetActiveScene();
            Folder("Assets", "GeneratedStudio");
            string stagingPath = AssetDatabase.GenerateUniqueAssetPath(StudioWorkspace.Root + "/BootstrapDemo.unity");
            var scene = default(Scene);
            try
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                ActivateNewAdditiveScene(ref scene, stagingPath);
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
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                CreateCameraShot(camera);
                CreateLook();
                camera.gameObject.AddComponent<AudioListener>();
                if (!EditorSceneManager.SaveScene(scene, DemoPath)) throw new InvalidOperationException("Could not save demo scene.");
            }
            finally
            {
                try { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
                finally
                {
                    if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                    if (!SceneManager.GetSceneByPath(stagingPath).isLoaded && File.Exists(stagingPath) &&
                        !AssetDatabase.DeleteAsset(stagingPath))
                        Debug.LogWarning("Temporary demo scene retained: " + stagingPath);
                }
            }
        }

        [MenuItem("Tools/Studio/Open Material Study")]
        public static void OpenDemo()
        {
            if (QueueRunner.Running || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Finish or stop the queue before changing scenes.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save modified scenes before opening the demo.");
            EditorSceneManager.OpenScene(DemoPath);
        }

        [MenuItem("Tools/Studio/Film Renderer Settings")]
        public static void OpenFilmRenderer() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Settings + "/FilmRenderer.asset");

        [MenuItem("Tools/Studio/Photo Renderer Settings")]
        public static void OpenPhotoRenderer() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Settings + "/PhotoRenderer.asset");

        private static void VerifyDemoScene()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Animations + "/CameraOrbit.anim");
            if (clip == null || clip.length < 9.99f || AnimationUtility.GetCurveBindings(clip).Length < 4)
                throw new InvalidOperationException("Missing or incomplete authored animation clip.");
            var scene = SceneManager.GetSceneByPath(DemoPath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenPreviewScene(DemoPath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var directors = roots.SelectMany(root => root.GetComponentsInChildren<PlayableDirector>(true)).ToArray();
                var cameras = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).ToArray();
                if (directors.Length != 1 || directors[0].playOnAwake || directors[0].playableAsset == null ||
                    cameras.Count(camera => camera.CompareTag("MainCamera") && camera.enabled) != 1)
                    throw new InvalidOperationException("Demo must have one MainCamera and one prepared director with Play On Awake disabled.");
            }
            finally { if (opened) EditorSceneManager.ClosePreviewScene(scene); }
        }

        [MenuItem("Tools/Studio/Verify")]
        public static void Verify()
        {
            if (QueueRunner.Running || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Finish or stop the queue before verifying.");
            var profiles = AssetDatabase.LoadAssetAtPath<CinematicProfiles>(ProfilePath);
            if (profiles == null || profiles.draft == null || profiles.lookDev == null || profiles.film == null || profiles.photo == null)
                throw new InvalidOperationException("Missing cinematic profiles. Run Initialize.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoPath) == null)
                throw new InvalidOperationException("Missing material study. Run Initialize.");
            if (AssetDatabase.LoadAssetAtPath<SceneTemplateAsset>(TemplatePath) == null)
                throw new InvalidOperationException("Missing scene template. Run Initialize.");
            var queue = AssetDatabase.LoadAssetAtPath<CinematicRenderQueue>(QueuePath);
            if (queue == null || queue.profiles == null || queue.shots == null || queue.shots.Length == 0)
                throw new InvalidOperationException("Missing demo render queue. Run Initialize.");
            foreach (var packageName in new[] { "com.unity.timeline", "com.unity.cinemachine" })
            {
                bool installed = Array.Exists(UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages(), package => package.name == packageName);
                if (!installed) Debug.LogWarning(packageName + " is not registered. Enable the core package in Package Manager before using it.");
            }
            VerifyDemoScene();
            Debug.Log("Studio initialization verification: PASS (generated asset and scene structure only)");
        }
    }
}
