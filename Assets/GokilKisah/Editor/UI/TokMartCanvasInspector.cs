using UnityEditor;
using UnityEngine;

namespace GokilKisah.Editor
{
    [CustomEditor(typeof(TokMartCanvas))]
    public sealed class TokMartCanvasInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var canvas = (TokMartCanvas)target;
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Open UI Layout Editor")) TokMartUIWorkspace.Open(canvas);
                if (GUILayout.Button("Validate UI References"))
                    Debug.Log(TokMartUiAudit.Summarize(canvas), canvas);
            }
            DrawDefaultInspector();
        }
    }
}
