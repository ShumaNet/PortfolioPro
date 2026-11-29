using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    [CustomEditor(typeof(ItemDefinition))]
    public sealed class ItemDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            ItemDefinition definition = (ItemDefinition)target;

            if (definition.TryGetError(out string error))
                EditorGUILayout.HelpBox(error, MessageType.Error);

            EditorGUILayout.HelpBox("Id identifies the item type. Copies share it. Keep IDs unique in the catalog and stable after use. Prepare Prefab binds manual placement and catalog spawning to the same definition.", MessageType.Info);

            if (GUILayout.Button("Prepare Prefab"))
                ItemAuthoring.Prepare(definition);
        }
    }
}
