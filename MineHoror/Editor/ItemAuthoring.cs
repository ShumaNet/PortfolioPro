using System;
using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class ItemAuthoring
    {
        [MenuItem("Mine Prototype/Items/Prepare Selected Definition Prefab")]
        public static void PrepareSelected()
        {
            if (Selection.activeObject is ItemDefinition definition)
                Prepare(definition);
            else
                Debug.LogError("Select an Item Definition asset, fill its Prefab field, then use Prepare Selected Definition Prefab.");
        }

        public static void Prepare(ItemDefinition definition)
        {
            if (definition.Prefab == null)
            {
                Debug.LogError("Assign the definition's Prefab before preparing it.", definition);

                return;
            }

            string path = AssetDatabase.GetAssetPath(definition.Prefab);

            if (path.StartsWith("Assets/_Project/", StringComparison.Ordinal) == false || path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) == false
                || PrefabUtility.IsPartOfPrefabAsset(definition.Prefab) == false)
            {
                Debug.LogError("Use a prefab asset inside Assets/_Project. Duplicate imported models into an editable prefab first.", definition);

                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);

            try
            {
                LootItem existing = root.GetComponent<LootItem>();

                if (existing != null && existing.Definition != null && existing.Definition != definition)
                    throw new InvalidOperationException("Prefab already belongs to " + existing.Definition.name + ". Duplicate the prefab for another item type.");

                Rigidbody[] bodies = root.GetComponentsInChildren<Rigidbody>(true);

                if (bodies.Length > 1 || (bodies.Length == 1 && bodies[0].gameObject != root))
                    throw new InvalidOperationException("Use exactly one Rigidbody on the prefab root; remove nested rigidbodies before preparation.");

                if (Vector3.Distance(root.transform.localScale, Vector3.one) > 0.001f)
                    throw new InvalidOperationException("Set prefab root scale to (1,1,1). Scale its visual children instead.");

                Bounds bounds = ItemAuthoringMath.GetBounds(root.transform);
                Vector3 envelope = ItemAuthoringMath.GetEnvelope(bounds);

                if (CargoMath.FitsSlot(envelope) == false)
                    throw new InvalidOperationException("Center the model on its root pivot and resize its visual children. Required centered envelope " + envelope + "; cart limit is (0.42, 0.32, 0.42) metres.");

                if (root.GetComponent<Rigidbody>() == null)
                    root.AddComponent<Rigidbody>();

                LootItem item = existing != null ? existing : root.AddComponent<LootItem>();

                if (root.GetComponentsInChildren<Collider>(true).Length == 0)
                {
                    BoxCollider collider = root.AddComponent<BoxCollider>();
                    collider.center = bounds.center;
                    collider.size = bounds.size;
                }

                item.ConfigurePacking(envelope);
                item.ConfigureDefinition(definition);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.SaveAssets();
                Debug.Log("Prepared " + path + ". Review its fitted colliders and add the definition to your Item Catalog.", definition);
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogError(exception.Message, definition);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
