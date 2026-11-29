using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MinePrototype.Editor
{
    public static class ItemCatalogValidation
    {
        [MenuItem("Mine Prototype/Items/Validate Catalog Integration")]
        public static void Validate()
        {
            ItemCatalog catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(ItemCatalogBuilder.CatalogPath);
            Require(catalog != null && catalog.GetErrors().Length == 0 && catalog.Items.Count > 0, "Demo catalog invalid.");
            ItemDefinition original = catalog.Items[0];
            ItemCatalog fixture = ScriptableObject.CreateInstance<ItemCatalog>();
            ItemDefinition invalid = ScriptableObject.CreateInstance<ItemDefinition>();
            ItemDefinition zero = ScriptableObject.CreateInstance<ItemDefinition>();
            GameObject zeroPrefab = new("Zero price fixture");
            zeroPrefab.AddComponent<Rigidbody>();
            zeroPrefab.AddComponent<BoxCollider>().size = new Vector3(0.3f, 0.25f, 0.3f);
            zeroPrefab.AddComponent<LootItem>().ConfigureDefinition(zero);
            GameObject cart = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/RailCart.prefab"), new Vector3(5000f, 0f, 5000f), Quaternion.identity);
            GameObject hand = new("Item validation hand");
            LootItem first = null;
            LootItem second = null;
            ItemDefinition[] entries = catalog.Items.ToArray();
            string originalName = original.DisplayName;
            int originalPrice = original.Price;
            string originalId = original.Id;

            try
            {
                invalid.Configure(original.Prefab, "Invalid", 0, " ");
                Require(invalid.TryGetError(out string error) && error.Contains("Id"), "Empty ID was accepted.");
                invalid.Configure(null, "Invalid", 0, "test.missing");
                Require(invalid.TryGetError(out error) && error.Contains("Prefab"), "Missing prefab was accepted.");
                invalid.Configure(original.Prefab, "Invalid", -1, "test.negative");
                Require(invalid.TryGetError(out error) && error.Contains("Price"), "Negative price was accepted.");
                fixture.Configure(new[] { original, original });
                Require(fixture.TryGet(original.Id, out ItemDefinition duplicate, out error) == false && error.Contains("Duplicate Id"), "Duplicate ID lookup selected an arbitrary type.");
                zero.Configure(zeroPrefab, "Free sample", 0, "test.zero");
                Require(zero.TryGetError(out error) == false, "Zero price rejected: " + error);
                Require(catalog.TryGet(original.Id, out ItemDefinition found, out error) && found == original, "ID lookup failed.");
                Require(catalog.TryCreate(original.Id, hand.transform.position, Quaternion.identity, null, out first, out error), "First spawn failed: " + error);
                Require(catalog.TryCreate(original.Id, hand.transform.position, Quaternion.identity, null, out second, out error), "Second spawn failed: " + error);
                Require(first != second && first.Definition == original && second.Definition == original && first.Id == second.Id
                    && first.DisplayName == original.DisplayName && first.DollarValue == original.Price, "Instances do not share their type data.");
                CargoLootBuilder.ConfigureCart(cart);
                CartCargo cargo = cart.GetComponent<CartCargo>();
                CartCargoDisplay display = cart.GetComponent<CartCargoDisplay>();
                Vector3 actor = cart.transform.position + Vector3.back * 2f;
                hand.transform.position = actor + Vector3.up;
                Require(first.TryCarry(hand.transform) && cargo.TryStore(first, hand.transform, actor, out error), "Catalog item load failed: " + error);
                Require(second.TryCarry(hand.transform) && cargo.TryStore(second, hand.transform, actor, out error), "Second catalog item load failed: " + error);
                Require(cargo.Count == 2 && cargo.DollarValue == 2L * original.Price && display.Text.text == "$" + cargo.DollarValue, "Catalog price was not added to the plate.");
                Require(cargo.TryUnload(first, hand.transform, actor) && cargo.DollarValue == original.Price, "Catalog item unload failed.");
                first.Release(actor, Quaternion.identity);
                Require(cargo.TryUnload(second, hand.transform, actor) && cargo.DollarValue == 0 && display.Text.text == "$0", "Empty plate failed after unloading.");
                original.Configure(original.Prefab, originalName + " user edit", originalPrice + 1, originalId + ".user");
                catalog.Configure(entries.Concat(new[] { original }));
                EditorUtility.SetDirty(original);
                EditorUtility.SetDirty(catalog);
                ItemCatalogBuilder.EnsureCatalog();
                Require(original.DisplayName == originalName + " user edit" && original.Price == originalPrice + 1 && original.Id == originalId + ".user"
                    && catalog.Items.Count == entries.Length + 1, "Builder overwrote edited definitions or catalog entries.");
                Directory.CreateDirectory("Library/ItemsQA");
                string report = "PASS: empty/duplicate ID, missing prefab and negative price diagnosed; zero price accepted; exact ID lookup and two distinct instances sharing one definition; correct name/price/type ID; cargo add/remove and plate sum; repeated builder preserves edited definitions and catalog entries. No room regeneration, route sweep, rendering, network or save implementation.\n";
                File.WriteAllText("Library/ItemsQA/Report.txt", report);
                Debug.Log(report);
            }
            finally
            {
                original.Configure(original.Prefab, originalName, originalPrice, originalId);
                catalog.Configure(entries);
                EditorUtility.SetDirty(original);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();

                if (first != null)
                    UnityEngine.Object.DestroyImmediate(first.gameObject);

                if (second != null)
                    UnityEngine.Object.DestroyImmediate(second.gameObject);

                UnityEngine.Object.DestroyImmediate(cart);
                UnityEngine.Object.DestroyImmediate(hand);
                UnityEngine.Object.DestroyImmediate(zeroPrefab);
                UnityEngine.Object.DestroyImmediate(zero);
                UnityEngine.Object.DestroyImmediate(invalid);
                UnityEngine.Object.DestroyImmediate(fixture);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (condition == false)
                throw new InvalidOperationException(message);
        }
    }
}
