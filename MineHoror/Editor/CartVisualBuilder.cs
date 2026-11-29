using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class CartVisualBuilder
    {
        private const string LayoutPath = "Assets/_Project/EditorData/RailCartVisuals.json";
        private const string PrefabPath = "Assets/_Project/Prefabs/RailCart.prefab";
        private const string SteelPath = "Assets/_Project/Materials/Rail steel.mat";
        private const string BodyPath = "Assets/_Project/Materials/Cart ochre.mat";
        private const string WoodPath = "Assets/_Project/Materials/Sleeper wood.mat";
        private const string WoodMeshPath = "Assets/_Project/Meshes/SleeperCube.asset";
        private const string VisualRootName = "Cart visuals";
        private const int WoodMaterialIndex = 2;
        private static readonly HashSet<string> s_legacyNames = new()
        {
            "Chassis", "Bin floor", "Bin side", "Bin end", "Wheel", "Push handle"
        };

        [MenuItem("Mine Prototype/Rebuild Cart Visuals")]
        public static void RebuildPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);

            try
            {
                Rebuild(root, AssetDatabase.LoadAssetAtPath<Material>(SteelPath), AssetDatabase.LoadAssetAtPath<Material>(BodyPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
        }

        public static void Rebuild(GameObject root, Material steel, Material body)
        {
            ModelBakeBuilder.RemoveBaked(root);
            BlenderKitBuilder.Remove(root);
            Transform crafted = root.transform.Find("Crafted cart details");

            if (crafted != null)
                Object.DestroyImmediate(crafted.gameObject);

            TextAsset source = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
            CartVisualLayout layout = JsonUtility.FromJson<CartVisualLayout>(source.text);

            for (int index = root.transform.childCount - 1; index >= 0; index--)
            {
                Transform child = root.transform.GetChild(index);

                if (child.name == VisualRootName || s_legacyNames.Contains(child.name))
                    Object.DestroyImmediate(child.gameObject);
            }

            Transform visuals = new GameObject(VisualRootName).transform;
            visuals.SetParent(root.transform, false);
            Material wood = AssetDatabase.LoadAssetAtPath<Material>(WoodPath);
            Material[] materials = { steel, body, wood != null ? wood : body };
            Mesh woodMesh = AssetDatabase.LoadAssetAtPath<Mesh>(WoodMeshPath);

            foreach (CartVisualPart part in layout.Parts)
            {
                GameObject item = GameObject.CreatePrimitive(part.Primitive);
                item.name = part.Name;
                item.transform.SetParent(visuals, false);
                item.transform.SetLocalPositionAndRotation(part.Position, Quaternion.Euler(part.Rotation));
                item.transform.localScale = part.Size;
                item.GetComponent<Renderer>().sharedMaterial = materials[part.MaterialIndex];
                Object.DestroyImmediate(item.GetComponent<Collider>());

                if (part.MaterialIndex == WoodMaterialIndex && woodMesh != null)
                    item.GetComponent<MeshFilter>().sharedMesh = woodMesh;
            }

            CargoLootBuilder.ConfigureCart(root);
            CartCraftBuilder.Apply(root);
            ModelBakeBuilder.PublishGenerated(root);
        }
    }
}
