using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public sealed class ModelBakeRecipe : ScriptableObject
    {
        public GameObject Source;
        public GameObject Baked;
    }

    [CustomEditor(typeof(ModelBakeRecipe))]
    public sealed class ModelBakeRecipeEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Bake source into game prefab"))
                ModelBakeBuilder.BakeRecipe((ModelBakeRecipe)target);
        }
    }
}
