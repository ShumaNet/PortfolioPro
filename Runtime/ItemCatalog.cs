using System;
using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype
{
    [CreateAssetMenu(fileName = "ItemCatalog", menuName = "Mine Prototype/Items/Item Catalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> _items = new();
        private readonly Dictionary<string, ItemDefinition> _byId = new(StringComparer.Ordinal);

        public IReadOnlyList<ItemDefinition> Items =>
            _items;

        public void Configure(IEnumerable<ItemDefinition> items) =>
            _items = new List<ItemDefinition>(items);

        public string[] GetErrors()
        {
            List<string> errors = new();
            _byId.Clear();

            for (int index = 0; index < _items.Count; index++)
            {
                ItemDefinition item = _items[index];

                if (item == null)
                {
                    errors.Add("Entry " + index + ": definition is missing.");
                    continue;
                }

                if (item.TryGetError(out string error))
                    errors.Add(item.name + ": " + error);

                if (string.IsNullOrWhiteSpace(item.Id))
                    continue;

                if (_byId.TryGetValue(item.Id, out ItemDefinition previous))
                    errors.Add("Duplicate Id '" + item.Id + "': " + previous.name + " and " + item.name + ". Assign distinct type IDs manually.");
                else
                    _byId.Add(item.Id, item);
            }

            return errors.ToArray();
        }

        public bool TryGet(string id, out ItemDefinition definition, out string error)
        {
            definition = null;
            string[] errors = GetErrors();
            error = string.Join("\n", errors);

            if (errors.Length > 0)
                return false;

            if (string.IsNullOrWhiteSpace(id) || _byId.TryGetValue(id, out definition) == false)
            {
                error = "Unknown item Id '" + id + "' in " + name + ".";

                return false;
            }

            return true;
        }

        public bool TryCreate(string id, Vector3 position, Quaternion rotation, Transform parent, out LootItem item, out string error)
        {
            item = null;

            return TryGet(id, out ItemDefinition definition, out error) && definition.TryCreate(position, rotation, parent, out item, out error);
        }
    }
}
