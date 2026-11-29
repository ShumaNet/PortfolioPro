using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MinePrototype.Editor
{
    [CustomEditor(typeof(MineRoute))]
    public sealed class MineRouteEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Regenerate route preview"))
            {
                MineRoute route = (MineRoute)target;
                route.Generate();
                EditorSceneManager.MarkSceneDirty(route.gameObject.scene);
            }
        }
    }
}
