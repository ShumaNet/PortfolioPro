using UnityEditor;

namespace MinePrototype.Editor
{
    [CustomEditor(typeof(ItemCatalog))]
    public sealed class ItemCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            ItemCatalog catalog = (ItemCatalog)target;

            foreach (string error in catalog.GetErrors())
                EditorGUILayout.HelpBox(error, MessageType.Error);

            EditorGUILayout.HelpBox("Add Item Definition assets to Items. Lookup uses exact, case-sensitive IDs. An invalid or duplicate entry blocks catalog spawning until corrected.", MessageType.Info);
        }
    }
}
