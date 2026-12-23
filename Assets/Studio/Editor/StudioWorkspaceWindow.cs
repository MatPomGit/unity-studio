using UnityEditor;
using UnityEngine;

namespace MatPom.Studio.Editor
{
    public sealed class StudioWorkspaceWindow : EditorWindow
    {
        [MenuItem("Tools/Studio/Workspace")]
        static void ShowWindow() => GetWindow<StudioWorkspaceWindow>("Studio Workspace");

        StudioWorkspace.Workspace workspace;
        void OnEnable() => workspace = StudioWorkspace.Existing();

        void OnGUI()
        {
            EditorGUILayout.LabelField("Unity Studio", EditorStyles.boldLabel);
            if (GUILayout.Button("Prepare / open workspace")) { StudioWorkspace.OpenWorkspace(); workspace = StudioWorkspace.Existing(); }
            if (GUILayout.Button("Create new workspace")) { StudioWorkspace.CreateNewWorkspace(); workspace = StudioWorkspace.Existing(); }
            if (GUILayout.Button("Refresh workspace")) workspace = StudioWorkspace.Existing();
            if (workspace == null) { EditorGUILayout.HelpBox("Prepare a workspace first.", MessageType.Info); return; }
            Button("Landscape scene", workspace.landscape);
            Button("Material palette", workspace.materials);
            if (!string.IsNullOrEmpty(workspace.referencePalette)) Button("Local reference palette", workspace.referencePalette);
            Button("Visual effects showcase", workspace.effects);
            Button("Example prop", workspace.prop);
            Button("Example character", workspace.character);
            Button("Preview queue", workspace.previewQueue);
            Button("Film / photo queue", workspace.filmQueue);
            if (GUILayout.Button("Verify workspace")) StudioWorkspace.VerifyWorkspace();
            if (GUILayout.Button("Render quick preview")) StudioWorkspace.RenderPreview();
            if (GUILayout.Button("Render 4K film / photo")) StudioWorkspace.RenderFilm();
        }

        static void Button(string caption, string path)
        {
            if (GUILayout.Button(caption)) {
                Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(path);
                EditorGUIUtility.PingObject(Selection.activeObject);
            }
        }
    }
}
