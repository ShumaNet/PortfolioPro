using UnityEngine;

namespace MinePrototype
{
    [DisallowMultipleComponent]
    public sealed class ItemSpawnPoint : MonoBehaviour
    {
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private string _itemId;
        private LootItem _instance;

        private void Awake() =>
            Spawn();

        public void Configure(ItemCatalog catalog, string itemId)
        {
            _catalog = catalog;
            _itemId = itemId;
        }

        public LootItem Spawn()
        {
            if (_instance != null)
                return _instance;

            if (_catalog == null)
            {
                Debug.LogError("Item spawn point has no Item Catalog assigned.", this);

                return null;
            }

            if (_catalog.TryCreate(_itemId, transform.position, transform.rotation, null, out _instance, out string error) == false)
                Debug.LogError("Cannot spawn item at " + name + ": " + error, this);

            return _instance;
        }
    }
}
