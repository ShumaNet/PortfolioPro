using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class SleeperSurfaceBuilder
    {
        private const string MeshPath = "Assets/_Project/Meshes/SleeperCube.asset";
        private const string MaterialPath = "Assets/_Project/Materials/Sleeper wood.mat";
        private const string TimberPath = "Assets/_Project/Materials/Support timber.mat";
        private const string BaseMap = "_BaseMap";
        private const float ShortSideTiling = 0.125f;
        private const float TextureOffset = 0.4375f;
        private static readonly string[] s_moduleNames = { "Straight", "TurnLeft", "TurnRight" };

        public static void Configure(GameObject sleeper, Material timber)
        {
            MeshFilter filter = sleeper.GetComponent<MeshFilter>();
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);

            if (mesh == null)
            {
                mesh = Object.Instantiate(filter.sharedMesh);
                mesh.name = "Sleeper cube with rotated wood coordinates";
                Vector2[] coordinates = mesh.uv;

                for (int index = 0; index < coordinates.Length; index++)
                    coordinates[index] = new Vector2(coordinates[index].y, 1f - coordinates[index].x);

                mesh.uv = coordinates;
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            if (material == null)
            {
                material = new Material(timber) { name = "Sleeper wood" };
                material.SetTextureScale(BaseMap, new Vector2(ShortSideTiling, 1f));
                material.SetTextureOffset(BaseMap, new Vector2(TextureOffset, 0f));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            filter.sharedMesh = mesh;
            sleeper.GetComponent<Renderer>().sharedMaterial = material;
        }

        [MenuItem("Mine Prototype/Apply Sleeper Wood Orientation")]
        public static void ApplyExisting()
        {
            Material timber = AssetDatabase.LoadAssetAtPath<Material>(TimberPath);

            foreach (string moduleName in s_moduleNames)
            {
                string path = "Assets/_Project/Prefabs/" + moduleName + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                ApplyHierarchy(root, timber);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            Scene scene = SceneManager.GetSceneByPath(PrototypeBuilder.ScenePath);
            bool isLoaded = scene.IsValid() && scene.isLoaded;

            if (isLoaded == false)
                scene = EditorSceneManager.OpenScene(PrototypeBuilder.ScenePath, OpenSceneMode.Additive);

            foreach (GameObject root in scene.GetRootGameObjects())
                ApplyHierarchy(root, timber);

            EditorSceneManager.MarkSceneDirty(scene);

            if (isLoaded == false)
            {
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Sleeper UV rotated 90 degrees; geometry unchanged, timber material preserved.");
        }

        private static void ApplyHierarchy(GameObject root, Material timber)
        {
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name == "Sleeper")
                    Configure(filter.gameObject, timber);
            }
        }
    }
}
