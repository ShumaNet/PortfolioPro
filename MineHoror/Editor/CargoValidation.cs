using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    public static class CargoValidation
    {
        public static void Validate(Scene scene)
        {
            MineRoute route = null;

            foreach (GameObject root in scene.GetRootGameObjects())
                route ??= root.GetComponentInChildren<MineRoute>();

            Require(route != null, "Demo route missing.");
            GameObject cartPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/RailCart.prefab");
            GameObject lootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LootDemoBuilder.Folder + "/CopperSalvage.prefab");
            GameObject cartRoot = UnityEngine.Object.Instantiate(cartPrefab, new Vector3(5000f, 0f, 5000f), Quaternion.identity);
            GameObject hand = new("Cargo validation hand");
            List<LootItem> items = new();
            List<ItemDefinition> definitions = new();
            SimulationMode previousSimulation = Physics.simulationMode;

            if (Application.isPlaying)
                Physics.simulationMode = SimulationMode.Script;

            try
            {
                CargoLootBuilder.ConfigureCart(cartRoot);
                CartCargo cargo = cartRoot.GetComponent<CartCargo>();
                CartCargoDisplay display = cartRoot.GetComponent<CartCargoDisplay>();
                Vector3 actor = cartRoot.transform.TransformPoint(new Vector3(0f, 0f, -2f));
                hand.transform.position = actor + Vector3.up;
                Require(cargo.DollarValue == 0 && display.Text.text == "$0", "Empty cart value.");
                LootItem first = CreateItem(lootPrefab, items, definitions, 25);
                first.gameObject.AddComponent<SphereCollider>().radius = 0.12f;
                BoxCollider disabledCollider = new GameObject("Disabled collider").AddComponent<BoxCollider>();
                disabledCollider.transform.SetParent(first.transform, false);
                disabledCollider.enabled = false;
                Require(cargo.TryStore(first, hand.transform, actor, out string reason) == false, "Uncarried loot accepted.");
                Require(first.TryCarry(hand.transform), "Pickup failed.");
                Require(cargo.DollarValue == 0, "Carried loot counted.");
                Require(cargo.TryStore(first, hand.transform, actor + Vector3.right * 100f, out reason) == false, "Distant load accepted.");
                Require(cargo.TryStore(first, hand.transform, actor, out reason), "Load failed.");
                Require(cargo.TryStore(first, hand.transform, actor, out reason) == false && cargo.Count == 1 && cargo.DollarValue == 25, "Duplicate counted.");
                LootItem second = CreateItem(lootPrefab, items, definitions, 75);
                Require(second.TryCarry(hand.transform) && cargo.TryStore(second, hand.transform, actor, out reason), "Second load failed.");
                Require(cargo.DollarValue == 100 && display.Text.text == "$100", "Sum or text failed.");
                Require(cargo.TryUnload(first, hand.transform, actor) && cargo.DollarValue == 75, "Unload value failed.");
                first.Release(actor + Vector3.right * 2f, Quaternion.identity);
                Rigidbody body = first.GetComponent<Rigidbody>();
                Require(body.isKinematic == false && body.useGravity && body.detectCollisions && first.GetComponent<BoxCollider>().enabled
                    && first.GetComponent<SphereCollider>().enabled && disabledCollider.enabled == false, "Free physics was not restored.");
                Require(first.TryCarry(hand.transform) && cargo.TryStore(first, hand.transform, actor, out reason), "Reload failed.");
                first.gameObject.SetActive(false);
                Require(cargo.DollarValue == 75 && display.Text.text == "$75", "Disabled object still counted.");
                first.gameObject.SetActive(true);
                Require(cargo.DollarValue == 75, "Reenabled object automatically counted.");
                UnityEngine.Object.DestroyImmediate(second.gameObject);
                Require(cargo.DollarValue == 0, "Destroyed item still counted.");
                UnityEngine.Object.DestroyImmediate(first.gameObject);
                LootItem invalid = CreateItem(lootPrefab, items, definitions, -9);
                Require(invalid.DollarValue == 0, "Negative value accepted.");
                GameObject nested = new("Foreign nested rigidbody");
                nested.transform.SetParent(invalid.transform, false);
                nested.AddComponent<Rigidbody>();
                Require(invalid.TryCarry(hand.transform) == false && invalid.GetComponent<Rigidbody>().isKinematic == false, "Invalid rigidbody hierarchy changed.");
                long expected = 0;
                List<Pose> poses = new();

                for (int index = 0; index < CartCargo.Capacity; index++)
                {
                    int value = index % 3 == 0 ? 25 : index % 3 == 1 ? 75 : 200;
                    LootItem item = CreateItem(lootPrefab, items, definitions, value);
                    Require(item.TryCarry(hand.transform) && cargo.TryStore(item, hand.transform, actor, out reason), "Slot load failed.");
                    expected += value;
                    poses.Add(new Pose(item.transform.localPosition, item.transform.localRotation));
                }

                LootItem extra = CreateItem(lootPrefab, items, definitions, 200);
                Require(extra.TryCarry(hand.transform) && cargo.TryStore(extra, hand.transform, actor, out reason) == false && reason.Contains("full"), "Capacity failed.");
                Require(cargo.DollarValue == expected && cargo.Count == CartCargo.Capacity, "Full value failed.");
                RailCart cart = cartRoot.GetComponent<RailCart>();
                cart.Configure(route);
                cart.ResetPosition();

                for (int direction = -1; direction <= 1; direction += 2)
                {
                    for (int step = 0; step < 100; step++)
                    {
                        cart.Advance(-direction, 1f);
                        Physics.SyncTransforms();

                        if (Application.isPlaying)
                            Physics.Simulate(0.02f);

                        Require(cargo.DollarValue == expected, "Cargo value changed during travel.");

                        for (int index = 0; index < CartCargo.Capacity; index++)
                        {
                            Transform item = cargo.Root.GetChild(index);
                            Require(Vector3.Distance(item.localPosition, poses[index].position) < 0.001f && Quaternion.Angle(item.localRotation, poses[index].rotation) < 0.01f
                                && item.GetComponent<Rigidbody>().isKinematic && item.GetComponent<Collider>().enabled == false, "Cargo moved or regained collisions.");
                        }
                    }
                }

                LootItem disabled = cargo.Root.GetChild(0).GetComponent<LootItem>();
                disabled.enabled = false;
                Require(cargo.DollarValue == expected - disabled.DollarValue, "Disabled component still counted.");
                Transform displaced = cargo.Root.GetChild(1);
                int displacedValue = displaced.GetComponent<LootItem>().DollarValue;
                displaced.SetParent(hand.transform, true);
                Require(cargo.DollarValue == expected - disabled.DollarValue - displacedValue, "External removal still counted.");
                display.Refresh();
                Require(display.Text.font != null && display.Text.GetComponent<Renderer>().sharedMaterial != null && display.Text.GetComponent<Collider>() == null, "Plate font/material/collider invalid.");
                Vector3 textSize = Vector3.Scale(display.Text.GetComponent<Renderer>().localBounds.size, display.Text.transform.localScale);
                Require(textSize.x > 0.1f && textSize.x <= 0.65f && textSize.y > 0.1f && textSize.y <= 0.21f, "Text does not fit the physical panel.");
                string result = (Application.isPlaying ? "PLAY" : "EDITOR") + ": empty/add/remove/duplicate/disable/destroy/reparent/value/capacity/body restoration passed; 12 items remain fixed through forward/reverse curved travel; plate text assigned. Fitted text bounds: " + textSize;
                Directory.CreateDirectory("Library/CargoQA");
                File.AppendAllText("Library/CargoQA/Report.txt", result + Environment.NewLine);
                Debug.Log(result);
            }
            finally
            {
                Physics.simulationMode = previousSimulation;

                foreach (LootItem item in items)
                {
                    if (item != null)
                        UnityEngine.Object.DestroyImmediate(item.gameObject);
                }

                foreach (ItemDefinition definition in definitions)
                    UnityEngine.Object.DestroyImmediate(definition);

                UnityEngine.Object.DestroyImmediate(hand);
                UnityEngine.Object.DestroyImmediate(cartRoot);
            }
        }

        private static LootItem CreateItem(GameObject prefab, List<LootItem> items, List<ItemDefinition> definitions, int value)
        {
            LootItem item = UnityEngine.Object.Instantiate(prefab, new Vector3(5000f, 3f, 5005f), Quaternion.identity).GetComponent<LootItem>();
            ItemDefinition definition = ScriptableObject.CreateInstance<ItemDefinition>();
            definition.Configure(item.gameObject, "Validation salvage", value, "validation.salvage");
            item.ConfigureDefinition(definition);
            definitions.Add(definition);
            items.Add(item);

            return item;
        }

        private static void Require(bool condition, string message)
        {
            if (condition == false)
                throw new InvalidOperationException(message);
        }
    }
}
