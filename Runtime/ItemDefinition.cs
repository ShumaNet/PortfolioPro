using UnityEngine;

namespace MinePrototype
{
    [CreateAssetMenu(fileName = "NewItem", menuName = "Mine Prototype/Items/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private string _displayName;
        [SerializeField] private int _price;
        [SerializeField] private string _id;

        public GameObject Prefab =>
            _prefab;

        public string DisplayName =>
            _displayName;

        public int Price =>
            Mathf.Max(0, _price);

        public string Id =>
            _id;

        public void Configure(GameObject prefab, string displayName, int price, string id)
        {
            _prefab = prefab;
            _displayName = displayName;
            _price = price;
            _id = id;
        }

        public bool TryGetError(out string error)
        {
            error = string.IsNullOrWhiteSpace(_id) ? "Id must be a nonempty stable type identifier."
                : string.IsNullOrWhiteSpace(_displayName) ? "Display Name must not be empty."
                : _price < 0 ? "Price must be a nonnegative whole dollar amount; zero is allowed."
                : _prefab == null ? "Prefab is missing."
                : string.Empty;

            if (error.Length > 0)
                return true;

            LootItem item = _prefab.GetComponent<LootItem>();
            Rigidbody body = _prefab.GetComponent<Rigidbody>();
            error = item == null ? "Prefab root needs LootItem. Use Prepare Prefab in this inspector."
                : body == null ? "Prefab root needs Rigidbody. Use Prepare Prefab."
                : item.Definition != this ? "Prefab LootItem must reference this definition. Use Prepare Prefab; use a separate prefab for each type."
                : _prefab.GetComponentsInChildren<Rigidbody>(true).Length != 1 ? "Prefab must have exactly one Rigidbody on its root; remove nested rigidbodies."
                : _prefab.GetComponentsInChildren<Collider>(true).Length == 0 ? "Prefab needs a fitted non-trigger Collider. Use Prepare Prefab."
                : _prefab.activeSelf == false || item.enabled == false ? "Prefab and its LootItem must be enabled."
                : Vector3.Distance(_prefab.transform.localScale, Vector3.one) > 0.001f ? "Prefab root scale must be (1,1,1); scale its visual child instead."
                : CargoMath.FitsSlot(item.PackingSize) == false ? "LootItem Packing Size must fit a cart slot: at most (0.42, 0.32, 0.42) metres."
                : string.Empty;

            if (error.Length == 0)
            {
                bool haveSolidCollider = false;

                foreach (Collider collider in _prefab.GetComponentsInChildren<Collider>(true))
                    haveSolidCollider |= collider.isTrigger == false;

                if (haveSolidCollider == false)
                    error = "Prefab needs a non-trigger Collider for pickup; trigger-only prefabs are not supported.";
            }

            return error.Length > 0;
        }

        public bool TryCreate(Vector3 position, Quaternion rotation, Transform parent, out LootItem item, out string error)
        {
            item = null;

            if (TryGetError(out error))
                return false;

            item = Instantiate(_prefab, position, rotation, parent).GetComponent<LootItem>();

            return true;
        }
    }
}
