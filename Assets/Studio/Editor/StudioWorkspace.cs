using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MatPom.Assets.Editor;
using MatPom.Characters.Editor;
using MatPom.Cinematic.Editor;
using MatPom.Landscape.Editor;
using MatPom.Materials.Editor;
using MatPom.Vfx.Editor;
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
    // One workspace recipe orchestrates the libraries; each package owns its sample assets.
    public static class StudioWorkspace
    {
        public const string Root = "Assets/GeneratedStudio";
        private const string Profiles = "Assets/Studio/Settings/Profiles.asset";
        private const string Look = "Assets/Studio/Settings/Look.asset";

        [Serializable]
        public sealed class Workspace
        {
            public int schema = 1;
            public string packageFingerprint, createdUtc, scene, landscape, materials, effects;
            public string prop, character, gesture, previewQueue, filmQueue, referencePalette;
        }

        static string Fingerprint()
        {
            const string lockfile = "Packages/packages-lock.json";
            string reference = ReferencePalette();
            string visualHash = string.Join("|", ReferenceNames.Select(name => {
                string path = reference + "/" + name + ".mat";
                return !string.IsNullOrEmpty(reference) && AssetDatabase.LoadAssetAtPath<Material>(path)
                    ? AssetDatabase.GetAssetDependencyHash(path).ToString() : "";
            }));
            return Hash128.Compute("studio-workspace-recipe-3|" + File.ReadAllText("Packages/manifest.json") +
                "|" + (File.Exists(lockfile) ? File.ReadAllText(lockfile) : "") + "|" + reference + "|" + visualHash).ToString();
        }

        static readonly string[] ReferenceNames = { "M_Ground", "M_Road", "M_TreeLeaves", "M_TreeTrunk", "M_TreePine" };

        static bool CompleteReference(string folder)
        {
            string marker = Path.Combine(folder, "report.txt");
            try
            {
                if (!File.Exists(marker) || new FileInfo(marker).Length > 65536) return false;
                string last = File.ReadLines(marker).LastOrDefault();
                if (last == null || !last.StartsWith("COMPLETE: ", StringComparison.Ordinal) ||
                    !int.TryParse(last.Substring(10), out int count) || count <= 0 || count > ReferenceNames.Length)
                    return false;
                string relative = "Assets/GeneratedMaterials/" + Path.GetFileName(folder);
                int actual = ReferenceNames.Count(name =>
                    AssetDatabase.LoadAssetAtPath<Material>(relative + "/" + name + ".mat") &&
                    AssetDatabase.LoadAssetAtPath<MaterialPreset>(relative + "/" + name + ".asset"));
                return actual == count && (Path.GetFileName(folder) != "Reference-Default" || count == ReferenceNames.Length);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        // Only completed, locally generated neutral material palettes are eligible.
        public static string ReferencePalette()
        {
            const string root = "Assets/GeneratedMaterials";
            if (!Directory.Exists(root)) return "";
            foreach (var path in Directory.GetDirectories(root, "Reference-*")
                .Where(CompleteReference)
                .OrderBy(folder => Path.GetFileName(folder) == "Reference-Default")
                .ThenByDescending(folder => File.GetLastWriteTimeUtc(Path.Combine(folder, "report.txt"))))
            {
                return root + "/" + Path.GetFileName(path);
            }
            return "";
        }

        static void EnsureIdle()
        {
            if (QueueRunner.Running || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Finish or stop the render queue before editing the workspace.");
        }

        static bool ConfirmSavedScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save modified scenes before replacing the current scene.");
            return true;
        }

        static T Require<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidDataException("Missing workspace asset: " + path);
            return asset;
        }

        static string Sibling(string path, string name) =>
            Path.GetDirectoryName(path).Replace('\\', '/') + "/" + name;

        static void ValidatePaths(Workspace workspace)
        {
            if (workspace == null || workspace.schema != 1 || workspace.packageFingerprint != Fingerprint())
                throw new InvalidDataException("Workspace manifest is from a different package revision.");
            Require<SceneAsset>(workspace.scene);
            Require<SceneAsset>(workspace.landscape);
            Require<SceneAsset>(workspace.materials);
            Require<SceneAsset>(workspace.effects);
            Require<GameObject>(workspace.prop);
            Require<GameObject>(workspace.character);
            Require<AnimationClip>(workspace.gesture);
            var preview = Require<CinematicRenderQueue>(workspace.previewQueue);
            var film = Require<CinematicRenderQueue>(workspace.filmQueue);
            if (preview.shots == null || preview.shots.Length != 1 || film.shots == null || film.shots.Length != 2)
                throw new InvalidDataException("Workspace demonstration queues are incomplete.");
        }

        public static Workspace Existing()
        {
            if (!Directory.Exists(Root)) return null;
            foreach (var folder in Directory.GetDirectories(Root).OrderByDescending(Directory.GetLastWriteTimeUtc))
            {
                string manifest = Path.Combine(folder, "workspace.json");
                if (!File.Exists(manifest)) continue;
                try
                {
                    var value = JsonUtility.FromJson<Workspace>(File.ReadAllText(manifest));
                    ValidatePaths(value);
                    if (value.scene.StartsWith(Root + "/", StringComparison.Ordinal)) return value;
                }
                catch (Exception ex) { Debug.LogWarning("Skipped incomplete or older workspace: " + ex.Message); }
            }
            return null;
        }

        [MenuItem("Tools/Studio/Prepare Workspace")]
        public static void PrepareWorkspace()
        {
            var workspace = Prepare(false);
            Debug.Log("Studio workspace ready: " + workspace.scene);
        }

        [MenuItem("Tools/Studio/Create New Workspace")]
        public static void CreateNewWorkspace()
        {
            var workspace = Prepare(true);
            Debug.Log("New studio workspace: " + workspace.scene);
        }

        public static Workspace Prepare(bool fresh)
        {
            EnsureIdle();
            StudioBootstrap.Initialize();
            StudioBootstrap.Verify();
            if (string.IsNullOrEmpty(ReferencePalette())) ReferencePaletteIntake.GenerateDefault();
            var existing = fresh ? null : Existing();
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(Root) &&
                string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "GeneratedStudio")))
                throw new IOException("Cannot create studio output folder.");
            var id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root, id)))
                throw new IOException("Cannot create workspace folder.");
            string folder = Root + "/" + id;
            var workspace = new Workspace {
                packageFingerprint = Fingerprint(), createdUtc = DateTime.UtcNow.ToString("o"),
                referencePalette = ReferencePalette(),
                landscape = LandscapeBuilder.GenerateDemo(),
                materials = MaterialBuilder.GenerateDemo(),
                effects = VfxBuilder.GenerateDemo(),
                prop = ModelIntake.PrepareDemoAsset(ModelIntake.Inbox + "/MatPomDemo/" + id),
                character = CharacterIntake.PrepareDemoAsset(CharacterIntake.Inbox + "/MatPomDemo/" + id),
                scene = folder + "/GardenStudy.unity",
                previewQueue = folder + "/PreviewQueue.asset",
                filmQueue = folder + "/FilmQueue.asset"
            };
            workspace.gesture = Sibling(workspace.character, "Gesture.anim");
            BuildScene(workspace, folder);
            BuildQueues(workspace);
            AssetDatabase.SaveAssets();
            ValidatePaths(workspace);
            Preflight(workspace.previewQueue);
            Preflight(workspace.filmQueue);
            using (var stream = new FileStream(folder + "/workspace.json", FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream)) writer.WriteLine(JsonUtility.ToJson(workspace, true));
            AssetDatabase.ImportAsset(folder + "/workspace.json");
            return workspace;
        }

        static float Ground(Terrain terrain, float x, float z)
        {
            Vector3 position = terrain.GetPosition(), size = terrain.terrainData.size;
            return position.y + terrain.terrainData.GetInterpolatedHeight(
                Mathf.Clamp01((x - position.x) / size.x), Mathf.Clamp01((z - position.z) / size.z));
        }

        static GameObject Place(string path, Scene scene, Vector3 position)
        {
            var prefab = Require<GameObject>(path);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (!obj) throw new InvalidDataException("Could not instantiate sample prefab: " + path);
            obj.transform.position = position;
            return obj;
        }

        static void ApplyReferencePalette(string palette, Scene scene, Terrain[] terrain, string folder)
        {
            if (string.IsNullOrEmpty(palette)) return;
            Material Get(string name) => AssetDatabase.LoadAssetAtPath<Material>(palette + "/" + name + ".mat");
            var ground = Get("M_Ground");
            var baseMap = ground ? ground.GetTexture("_BaseMap") as Texture2D : null;
            bool localMap = baseMap && AssetDatabase.GetAssetPath(baseMap).StartsWith(palette + "/", StringComparison.Ordinal);
            // Preserve the procedural meadow texture if only a reference color is available.
            if (ground && ground.HasProperty("_BaseColor"))
            {
                for (int i = 0; i < terrain.Length; i++)
                {
                    var data = terrain[i].terrainData;
                    var layers = data.terrainLayers;
                    if (layers.Length == 0 || !layers[0]) continue;
                    var copy = UnityEngine.Object.Instantiate(layers[0]);
                    if (localMap) copy.diffuseTexture = baseMap;
                    Color tint = ground.GetColor("_BaseColor");
                    copy.diffuseRemapMin = Vector4.zero;
                    copy.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);
                    copy.metallic = ground.GetFloat("_Metallic");
                    copy.smoothness = ground.GetFloat("_Smoothness");
                    AssetDatabase.CreateAsset(copy, folder + $"/StudyMeadow-{i:00}.terrainlayer");
                    layers[0] = copy;
                    data.terrainLayers = layers;
                }
            }
            foreach (var renderer in SceneComponents<MeshRenderer>(scene))
            {
                var material = renderer.name == "Decorative Path" ? Get("M_Road") :
                    renderer.name == "Trunk" ? Get("M_TreeTrunk") :
                    renderer.name == "Canopy" ? Get("M_TreeLeaves") : null;
                if (!material) continue;
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        static void ApplyMaterial(GameObject obj, Material material)
        {
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        static T[] SceneComponents<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        static void BuildScene(Workspace workspace, string folder)
        {
            if (!AssetDatabase.CopyAsset(workspace.landscape, workspace.scene))
                throw new IOException("Cannot copy landscape into a separate studio scene.");
            var original = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(workspace.scene, OpenSceneMode.Additive);
            try
            {
                if (!StudioBootstrap.TryActivateScene(scene)) throw new InvalidOperationException("Cannot activate studio scene.");
                var terrain = SceneComponents<Terrain>(scene);
                if (terrain.Length == 0) throw new InvalidDataException("Landscape contains no Terrain.");
                // Isolate height assets so the example can be sculpted without changing the landscape original.
                var neighbors = terrain.Select(t => new[] { t.leftNeighbor, t.topNeighbor, t.rightNeighbor, t.bottomNeighbor }).ToArray();
                for (int i = 0; i < terrain.Length; i++)
                {
                    var copy = UnityEngine.Object.Instantiate(terrain[i].terrainData);
                    AssetDatabase.CreateAsset(copy, folder + $"/StudyTerrain-{i:00}.asset");
                    terrain[i].terrainData = copy;
                }
                for (int i = 0; i < terrain.Length; i++)
                    terrain[i].SetNeighbors(neighbors[i][0], neighbors[i][1], neighbors[i][2], neighbors[i][3]);
                ApplyReferencePalette(workspace.referencePalette, scene, terrain, folder);
                var tile = terrain[0];
                var center = tile.GetPosition() + tile.terrainData.size * 0.5f;
                float high = Ground(tile, center.x, center.z);
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                        high = Mathf.Max(high, Ground(tile, center.x + x, center.z + z));
                // Neutral art display plinth, not a physical or operational scenario.
                center.y = high;
                var prop = Place(workspace.prop, scene, center);
                prop.name = "Art display plinth";
                prop.transform.localScale = new Vector3(2f, 1f, 2f);
                var ceramic = Require<Material>(Sibling(workspace.materials, "Material-04.mat"));
                ApplyMaterial(prop, ceramic);
                var character = Place(workspace.character, scene, center + Vector3.up * 0.35f);
                character.name = "Gesture study character";
                ApplyMaterial(character, Require<Material>(Sibling(workspace.materials, "Material-06.mat")));
                var animator = character.GetComponentInChildren<Animator>(true);
                if (!animator) throw new InvalidDataException("Example character has no Animator.");
                var clip = Require<AnimationClip>(workspace.gesture);
                var shot = ScriptableObject.CreateInstance<StudioClipAsset>();
                shot.clip = clip;
                AssetDatabase.CreateAsset(shot, folder + "/GestureShot.asset");
                var director = new GameObject("Authored gesture").AddComponent<PlayableDirector>();
                director.playOnAwake = false;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.playableAsset = shot;
                director.SetGenericBinding(shot, animator);

                var mist = Place(Sibling(workspace.effects, "Mist.prefab"), scene, center + new Vector3(-2, .5f, 1.5f));
                mist.name = "Atmospheric mist (showcase)";
                foreach (var ps in mist.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.playOnAwake = true; // Decorative loop only; artist controls it in custom production scenes.
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
                }
                var camera = SceneComponents<Camera>(scene).Single(c => c.CompareTag("MainCamera") && c.enabled);
                camera.transform.position = center + new Vector3(4, 3.2f, -6);
                camera.transform.position = new Vector3(camera.transform.position.x,
                    Mathf.Max(camera.transform.position.y, Ground(tile, camera.transform.position.x, camera.transform.position.z) + 2.2f),
                    camera.transform.position.z);
                camera.transform.LookAt(center + Vector3.up * 1.2f);
                camera.fieldOfView = 42f;
                camera.nearClipPlane = 0.1f;
                camera.allowHDR = true;
                camera.allowMSAA = true;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var light = SceneComponents<Light>(scene).FirstOrDefault(l => l.type == LightType.Directional);
                if (light) { light.intensity = 2f; light.shadows = LightShadows.Soft; RenderSettings.sun = light; }
                var volume = new GameObject("Studio color look").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = Require<VolumeProfile>(Look);
                if (!EditorSceneManager.SaveScene(scene, workspace.scene))
                    throw new IOException("Cannot save studio showcase.");
            }
            finally
            {
                try { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
                finally { if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true); }
            }
        }

        static void BuildQueues(Workspace workspace)
        {
            var profiles = Require<CinematicProfiles>(Profiles);
            var scene = Require<SceneAsset>(workspace.scene);
            var frames = Mathf.Max(1, Mathf.FloorToInt(Require<AnimationClip>(workspace.gesture).length * 30 + .001f));
            var preview = ScriptableObject.CreateInstance<CinematicRenderQueue>();
            preview.profiles = profiles;
            preview.shots = new[] { new RenderShot { id = "garden-preview", scene = scene, mode = CinematicMode.Draft,
                frames = Mathf.Min(12, frames), fps = 30, width = 640, height = 360, warmupFrames = 2 } };
            AssetDatabase.CreateAsset(preview, workspace.previewQueue);
            var film = ScriptableObject.CreateInstance<CinematicRenderQueue>();
            film.profiles = profiles;
            film.shots = new[] {
                new RenderShot { id = "garden-film", scene = scene, mode = CinematicMode.Film, frames = frames,
                    fps = 30, width = 3840, height = 2160, warmupFrames = 8 },
                new RenderShot { id = "garden-photo", scene = scene, mode = CinematicMode.Photo, frames = 1,
                    fps = 30, width = 3840, height = 2160, warmupFrames = 8 }
            };
            AssetDatabase.CreateAsset(film, workspace.filmQueue);
        }

        [MenuItem("Tools/Studio/Open Workspace")]
        public static void OpenWorkspace()
        {
            EnsureIdle();
            if (!ConfirmSavedScenes()) return;
            var workspace = Prepare(false);
            EditorSceneManager.OpenScene(workspace.scene, OpenSceneMode.Single);
            Selection.activeObject = Require<CinematicRenderQueue>(workspace.previewQueue);
        }

        [MenuItem("Tools/Studio/Render Preview")]
        public static void RenderPreview() => RenderWorkspace(false);

        [MenuItem("Tools/Studio/Render Film and Photo")]
        public static void RenderFilm() => RenderWorkspace(true);

        static void RenderWorkspace(bool film)
        {
            if (Application.isBatchMode)
                throw new InvalidOperationException("Recorder requires an interactive graphics-capable Editor.");
            EnsureIdle();
            if (!ConfirmSavedScenes()) return;
            // Prepare names an untitled context, so decide before it runs.
            // QueueRunner must snapshot the author's setup, or GardenStudy for a new clean scene.
            bool selectWorkspace = SceneManager.sceneCount == 1 &&
                string.IsNullOrEmpty(SceneManager.GetActiveScene().path) && !SceneManager.GetActiveScene().isDirty;
            var workspace = Prepare(false);
            if (selectWorkspace)
                EditorSceneManager.OpenScene(workspace.scene, OpenSceneMode.Single);
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                    throw new InvalidOperationException("Save open untitled scenes before rendering.");
            var queue = Require<CinematicRenderQueue>(film ? workspace.filmQueue : workspace.previewQueue);
            Selection.activeObject = queue;
            EditorApplication.delayCall += () => QueueRunner.Start(queue);
        }

        static void Preflight(string path)
        {
            var report = QueueValidation.Preflight(Require<CinematicRenderQueue>(path));
            report.Log();
            report.ThrowIfInvalid();
        }

        // A unique local receipt connects the two bounded Editor processes of Test.
        static string AcceptanceReceiptPath()
        {
            var args = Environment.GetCommandLineArgs();
            const string flag = "-studioWorkspaceReceipt";
            int index = Array.IndexOf(args, flag);
            if (index < 0 || index + 1 >= args.Length || Array.LastIndexOf(args, flag) != index ||
                !Guid.TryParseExact(args[index + 1], "N", out var id))
                throw new ArgumentException("Supply a unique workspace receipt ID.");
            return Path.Combine("outputs", "workspace-" + id.ToString("N") + ".txt");
        }

        public static void PrepareWorkspaceForAcceptance()
        {
            string receipt = AcceptanceReceiptPath();
            var workspace = Prepare(false);
            using (var stream = new FileStream(receipt, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream))
                foreach (string entry in WorkspaceSnapshot(workspace)) writer.WriteLine(entry);
            Debug.Log("Studio workspace acceptance receipt: " + receipt);
        }

        public static void VerifyWorkspaceReuse()
        {
            EnsureIdle();
            var expected = File.ReadAllLines(AcceptanceReceiptPath());
            var before = Existing();
            ValidatePaths(before);
            VerifyWorkspaceSnapshot(expected, before);
            var after = Prepare(false);
            VerifyWorkspaceSnapshot(expected, after);
            VerifyWorkspace();
            var verified = Existing();
            ValidatePaths(verified);
            VerifyWorkspaceSnapshot(expected, verified);
            Debug.Log("Studio workspace reuse: PASS; identity, manifest, scene and both queues unchanged.");
        }

        public static void VerifyWorkspaceSnapshot(string[] expected, Workspace workspace)
        {
            if (!expected.SequenceEqual(WorkspaceSnapshot(workspace)))
                throw new IOException("Workspace identity or files changed since the first preparation.");
        }

        public static string[] WorkspaceSnapshot(Workspace workspace)
        {
            var paths = new[] { Path.Combine(Path.GetDirectoryName(workspace.scene), "workspace.json"),
                workspace.scene, workspace.previewQueue, workspace.filmQueue };
            using (var sha = SHA256.Create())
                return new[] { workspace.packageFingerprint }.Concat(paths.Select(path =>
                    path + "|" + File.GetLastWriteTimeUtc(path).Ticks + "|" +
                    Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path))))).ToArray();
        }

        [MenuItem("Tools/Studio/Verify Workspace")]
        public static void VerifyWorkspace()
        {
            EnsureIdle();
            var workspace = Existing();
            ValidatePaths(workspace);
            Preflight(workspace.previewQueue);
            Preflight(workspace.filmQueue);
            Debug.Log("Studio workspace structure and queue preflight: PASS; GPU output not verified.");
        }
    }
}
