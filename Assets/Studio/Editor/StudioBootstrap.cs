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
                profiles.draft = Pipeline("Draft");
                profiles.lookDev = Pipeline("LookDev");
                profiles.film = Pipeline("Film");
                profiles.photo = Pipeline("Photo");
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

        private const string PostProcessPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        private static UniversalRenderPipelineAsset Pipeline(string name)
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
            ApplyProfile(name, pipeline, renderer);
            AssetDatabase.CreateAsset(pipeline, path);
            return pipeline;
        }

        // Serialized URP 17.7 Inspector properties without public setters.
        // Fail explicitly if a future package changes the schema.
        private static SerializedProperty RequiredProperty(SerializedObject target, string name)
        {
            return target.FindProperty(name) ??
                throw new InvalidOperationException("Missing URP 17.7 setting: " + name);
        }

        private static void SetEnum(SerializedObject target, string name, string value)
        {
            var property = RequiredProperty(target, name);
            int index = Array.IndexOf(property.enumNames, value);
            if (index < 0) throw new InvalidOperationException("Unsupported URP setting: " + name + "=" + value);
            property.enumValueIndex = index;
        }

        public static void ApplyProfile(string name, UniversalRenderPipelineAsset pipeline, UniversalRendererData renderer)
        {
            (float scale, int samples, float distance, int cascades, int atlas, int additionalAtlas, int lut) settings = name switch
            {
                "Draft" => (0.6f, 1, 150f, 1, 1024, 1024, 32),
                "LookDev" => (1f, 2, 400f, 2, 2048, 2048, 32),
                "Film" => (1f, 4, 800f, 4, 4096, 4096, 64),
                "Photo" => (1f, 8, 1200f, 4, 8192, 4096, 64),
                _ => throw new ArgumentOutOfRangeException(nameof(name))
            };
            bool draft = name == "Draft";
            bool final = name == "Film" || name == "Photo";
            var postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessPath);
            if (postProcess == null) throw new InvalidOperationException("URP post-processing resources are missing: " + PostProcessPath);

            var serialized = new SerializedObject(pipeline);
            SetEnum(serialized, "m_ScalingMode", draft ? "Upscaling" : "None");
            SetEnum(serialized, "m_HDRColorBufferPrecision", final ? "_64Bits" : "_32Bits");
            SetEnum(serialized, "m_ColorGradingMode", "HighDynamicRange");
            SetEnum(serialized, "m_MainLightShadowmapResolution", "_" + settings.atlas);
            SetEnum(serialized, "m_AdditionalLightsShadowmapResolution", "_" + settings.additionalAtlas);
            SetEnum(serialized, "m_SoftShadowQuality", final ? "High" : "Medium");
            SetEnum(serialized, "m_MainLightRenderingMode", "PerPixel");
            SetEnum(serialized, "m_AdditionalLightsRenderingMode", "PerPixel");
            RequiredProperty(serialized, "m_ShadowCascadeCount").intValue = settings.cascades;
            RequiredProperty(serialized, "m_MainLightShadowsSupported").boolValue = true;
            RequiredProperty(serialized, "m_AdditionalLightShadowsSupported").boolValue = !draft;
            RequiredProperty(serialized, "m_SoftShadowsSupported").boolValue = !draft;
            RequiredProperty(serialized, "m_ColorGradingLutSize").intValue = settings.lut;
            RequiredProperty(serialized, "m_ReflectionProbeBlending").boolValue = !draft;
            RequiredProperty(serialized, "m_ReflectionProbeBoxProjection").boolValue = !draft;
            RequiredProperty(serialized, "m_UseAdaptivePerformance").boolValue = false;
            RequiredProperty(serialized, "m_UseSRPBatcher").boolValue = true;
            serialized.ApplyModifiedProperties();

            pipeline.renderScale = settings.scale;
            pipeline.msaaSampleCount = settings.samples;
            pipeline.shadowDistance = settings.distance;
            // Keep ACES and exposure consistent even in the lower-resolution preview.
            pipeline.supportsHDR = true;
            pipeline.supportsCameraDepthTexture = !draft;
            pipeline.supportsCameraOpaqueTexture = !draft;
            renderer.renderingMode = draft ? RenderingMode.Forward : RenderingMode.ForwardPlus;
            renderer.tileOnlyMode = false;
            renderer.postProcessData = postProcess;
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(pipeline);
        }

        [MenuItem("Tools/Studio/Apply Recommended Profiles")]
        public static void ApplyRecommendedProfiles()
        {
            if (QueueRunner.Running || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Finish or stop recording before applying profiles.");
            VerifyEditorVersion(File.ReadAllText("ProjectSettings/ProjectVersion.txt"), Application.unityVersion);
            var profiles = AssetDatabase.LoadAssetAtPath<CinematicProfiles>(ProfilePath);
            if (profiles == null) { Initialize(); return; }

            var names = new[] { "Draft", "LookDev", "Film", "Photo" };
            var assets = new[] { profiles.draft, profiles.lookDev, profiles.film, profiles.photo };
            var renderers = new UniversalRendererData[names.Length];
            // Validate ownership and renderer links before modifying any asset.
            for (int i = 0; i < names.Length; i++)
            {
                var asset = assets[i] as UniversalRenderPipelineAsset;
                string path = Settings + "/" + names[i];
                renderers[i] = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path + "Renderer.asset");
                if (asset == null || AssetDatabase.GetAssetPath(asset) != path + ".asset" || renderers[i] == null)
                    throw new InvalidOperationException("Expected Studio-owned assets for " + names[i]);
                var serialized = new SerializedObject(asset);
                var list = RequiredProperty(serialized, "m_RendererDataList");
                int index = RequiredProperty(serialized, "m_DefaultRendererIndex").intValue;
                if (index < 0 || index >= list.arraySize || list.GetArrayElementAtIndex(index).objectReferenceValue != renderers[i])
                    throw new InvalidOperationException("Default renderer differs from Studio profile: " + names[i]);
            }
            for (int i = 0; i < names.Length; i++)
            {
                if (!Application.isBatchMode)
                    Undo.RecordObjects(new UnityEngine.Object[] { assets[i], renderers[i] }, "Apply Studio profile");
                ApplyProfile(names[i], (UniversalRenderPipelineAsset)assets[i], renderers[i]);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Studio recommended profiles applied. Scenes and renderer features unchanged.");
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
                camera.allowHDR = true;
                camera.allowMSAA = true;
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
