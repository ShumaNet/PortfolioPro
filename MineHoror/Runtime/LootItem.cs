using UnityEngine;
using UnityEngine.Serialization;

namespace MinePrototype
{
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class LootItem : MonoBehaviour
    {
        [SerializeField] private ItemDefinition _definition;
        [SerializeField, HideInInspector, FormerlySerializedAs("_displayName")] private string _legacyDisplayName;
        [SerializeField, HideInInspector, FormerlySerializedAs("_dollarValue")] private int _legacyDollarValue;
        [SerializeField] private Vector3 _packingSize = new(0.36f, 0.3f, 0.36f);
        private Rigidbody _body;
        private Collider[] _colliders;
        private bool[] _colliderStates;
        private bool _wasKinematic;
        private bool _hadGravity;
        private bool _hadCollisions;
        private bool _haveSnapshot;
        private bool _pendingRelease;
        private Transform _carrier;
        private CartCargo _cargo;

        public string DisplayName =>
            _definition != null ? _definition.DisplayName : "Unconfigured loot";

        public int DollarValue =>
            _definition != null ? _definition.Price : 0;

        public string Id =>
            _definition != null ? _definition.Id : string.Empty;

        public ItemDefinition Definition =>
            _definition;

        public Vector3 PackingSize =>
            _packingSize;

        public Transform Carrier =>
            _carrier;

        public CartCargo Cargo =>
            _cargo;

        public bool IsFree =>
            isActiveAndEnabled && _carrier == null && _cargo == null && _pendingRelease == false
                && TryGetComponent(out Rigidbody body) && body.isKinematic == false && body.detectCollisions;

        private void OnDisable()
        {
            if (_cargo != null)
                _cargo.Forget(this);

            _cargo = null;
            _carrier = null;
            _pendingRelease = _haveSnapshot;
        }

        private void OnTransformParentChanged()
        {
            if ((_cargo != null && transform.parent != _cargo.Root) || (_carrier != null && transform.parent != _carrier))
            {
                if (_cargo != null)
                    _cargo.Forget(this);

                _cargo = null;
                _carrier = null;
                _pendingRelease = _haveSnapshot;
            }
        }

        private void LateUpdate()
        {
            if (_cargo != null && _cargo.isActiveAndEnabled == false)
            {
                _cargo.Forget(this);
                _cargo = null;
                _pendingRelease = true;
            }

            if (_pendingRelease)
                Release(transform.position, transform.rotation);
        }

        public void ConfigureDefinition(ItemDefinition definition)
        {
            _definition = definition;
            _legacyDisplayName = string.Empty;
            _legacyDollarValue = 0;
        }

        public void ConfigurePacking(Vector3 packingSize) =>
            _packingSize = packingSize;

        public bool TryGetLegacyData(out string displayName, out int dollarValue)
        {
            displayName = _legacyDisplayName;
            dollarValue = _legacyDollarValue;

            return string.IsNullOrWhiteSpace(displayName) == false;
        }

        public bool TryCarry(Transform anchor, CartCargo previousCargo = null)
        {
            if (anchor == null || isActiveAndEnabled == false || _carrier != null || _cargo != previousCargo || PrepareBody() == false)
                return false;

            if (_cargo != null)
                _cargo.Forget(this);

            _cargo = null;
            transform.SetParent(anchor, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _carrier = anchor;
            _pendingRelease = false;

            return true;
        }

        public bool TrySecure(CartCargo cargo, Transform carrier, Pose localPose)
        {
            if (cargo == null || _carrier != carrier || _cargo != null || isActiveAndEnabled == false
                || (carrier == null && IsFree == false) || PrepareBody() == false)
                return false;

            _carrier = null;
            transform.SetParent(cargo.Root, false);
            transform.SetLocalPositionAndRotation(localPose.position, localPose.rotation);
            _cargo = cargo;
            _pendingRelease = false;

            return true;
        }

        public void Release(Vector3 position, Quaternion rotation)
        {
            if (_cargo != null)
                _cargo.Forget(this);

            _cargo = null;
            _carrier = null;
            _pendingRelease = false;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, rotation);

            if (_haveSnapshot == false || _body == null)
                return;

            _body.isKinematic = _wasKinematic;
            _body.useGravity = _hadGravity;
            _body.detectCollisions = _hadCollisions;

            if (_wasKinematic == false)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            for (int index = 0; index < _colliders.Length; index++)
            {
                if (_colliders[index] != null)
                    _colliders[index].enabled = _colliderStates[index];
            }

            _haveSnapshot = false;
        }

        public void DeferRelease()
        {
            if (_cargo != null)
                _cargo.Forget(this);

            _cargo = null;
            _carrier = null;
            _pendingRelease = _haveSnapshot;
        }

        private bool PrepareBody()
        {
            string definitionError = string.Empty;

            if (_definition == null || _definition.TryGetError(out definitionError))
            {
                string error = _definition == null ? "Assign an Item Definition using Prepare Prefab." : definitionError;
                Debug.LogError("Cannot carry " + name + ": " + error, this);

                return false;
            }

            _body = GetComponent<Rigidbody>();

            if (_body == null || GetComponentsInChildren<Rigidbody>(true).Length != 1)
                return false;

            if (_haveSnapshot == false)
            {
                _colliders = GetComponentsInChildren<Collider>(true);
                _colliderStates = new bool[_colliders.Length];

                if (_colliders.Length == 0)
                    return false;

                for (int index = 0; index < _colliders.Length; index++)
                {
                    if (_colliders[index].GetComponentInParent<Rigidbody>() != _body)
                        return false;

                    _colliderStates[index] = _colliders[index].enabled;
                }

                _wasKinematic = _body.isKinematic;
                _hadGravity = _body.useGravity;
                _hadCollisions = _body.detectCollisions;
                _haveSnapshot = true;
            }

            if (_body.isKinematic == false)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            _body.isKinematic = true;
            _body.useGravity = false;
            _body.detectCollisions = false;

            foreach (Collider collider in _colliders)
            {
                if (collider != null)
                    collider.enabled = false;
            }

            return true;
        }
    }
}
