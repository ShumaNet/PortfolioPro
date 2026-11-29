using UnityEngine;

namespace MinePrototype
{
    [DisallowMultipleComponent, RequireComponent(typeof(PrototypePlayer))]
    public sealed class PlayerLoot : MonoBehaviour
    {
        [SerializeField] private PrototypePlayer _player;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _hand;
        [SerializeField, Min(0.5f)] private float _interactionReach = 3.5f;
        [SerializeField, Range(0.02f, 0.25f)] private float _aimRadius = 0.14f;
        [SerializeField] private LayerMask _interactionMask = ~0;
        private LootOutline _outline;
        private CartCargo _targetCargo;
        private LootItem _held;
        private string _message;
        private float _messageUntil;

        public bool HasItem =>
            _held != null && _held.isActiveAndEnabled && _held.Carrier == _hand;

        public LootItem HeldItem =>
            HasItem ? _held : null;

        public Transform Hand =>
            _hand;

        public LootItem TargetItem { get; private set; }

        public bool HasContextAction =>
            HasItem || TargetItem != null;

        private void Awake() =>
            _outline = GetComponent<LootOutline>();

        private void OnEnable()
        {
            _player.Teleported += DropAfterTeleport;
        }

        private void OnDisable()
        {
            _player.Teleported -= DropAfterTeleport;

            if (HasItem)
                _held.DeferRelease();

            _held = null;

            if (_outline != null)
                _outline.SetTarget(null);
        }

        private void LateUpdate()
        {
            RefreshTarget();
            Vector3 offset = _camera.transform.TransformVector(new Vector3(0.32f, -0.32f, 0.8f));

            if (HasItem && _targetCargo != null)
            {
                offset = _camera.transform.TransformVector(new Vector3(0.2f, -0.15f, 1.1f));
                Vector3 position = _targetCargo.transform.InverseTransformPoint(_camera.transform.position + offset);
                position.y = Mathf.Max(position.y, 1.4f + _held.PackingSize.y * 0.5f);
                offset = _targetCargo.transform.TransformPoint(position) - _camera.transform.position;
            }

            float radius = HasItem ? Mathf.Max(_held.PackingSize.x, _held.PackingSize.y, _held.PackingSize.z) * 0.5f + 0.02f : 0.24f;
            float distance = LootInteraction.GetClearDistance(new Ray(_camera.transform.position, offset.normalized), radius, offset.magnitude, transform);

            _hand.position = _camera.transform.position + offset.normalized * distance;
        }

        public void Configure(PrototypePlayer player, Camera camera, Transform hand)
        {
            _player = player;
            _camera = camera;
            _hand = hand;
        }

        public void Use()
        {
            if (_player.IsPush)
                return;

            RefreshTarget();
            LootItem item = TargetItem;
            CartCargo cargo = _targetCargo;

            if (HasItem)
            {
                if (cargo != null)
                {
                    if (cargo.TryStore(_held, _hand, transform.position, out string message))
                        _held = null;

                    ShowMessage(message);
                }

                RefreshTarget();

                return;
            }

            if (item != null && item.Cargo == null)
            {
                if (item.TryCarry(_hand))
                    _held = item;
            }
            else if (cargo != null && cargo.TryUnload(item, _hand, transform.position))
            {
                _held = item;
            }

            RefreshTarget();
        }

        public bool Drop()
        {
            if (_player.IsPush || HasItem == false)
                return false;

            Collider[] overlaps = Physics.OverlapBox(_hand.position, _held.PackingSize * 0.5f, _hand.rotation, ~0, QueryTriggerInteraction.Ignore);

            foreach (Collider overlap in overlaps)
            {
                if (overlap.transform.IsChildOf(transform) == false)
                {
                    ShowMessage("No room to drop here. Step back from the wall or cart");

                    return false;
                }
            }

            _held.Release(_hand.position, _hand.rotation);
            _held = null;
            RefreshTarget();

            return true;
        }

        public string GetPrompt()
        {
            if (_player.IsPush)
                return "Hold E / Y: release cart";

            LootItem item = TargetItem;
            CartCargo cargo = _targetCargo;
            bool haveTarget = item != null || cargo != null;

            if (Time.unscaledTime < _messageUntil && item == null && (HasItem || cargo != null) && (cargo == null || cargo.Count < CartCargo.Capacity))
                return _message;

            if (haveTarget)
            {
                if (HasItem == false && item != null && item.Cargo == null)
                {
                    if (item.Definition == null || item.Definition.TryGetError(out string error))
                        return "This item needs setup before it can be carried";

                    string full = cargo != null && cargo.Count >= CartCargo.Capacity ? "Cart full (12/12). " : string.Empty;

                    return full + "E / Y: take " + item.DisplayName + " ($" + item.DollarValue + ")";
                }

                if (cargo != null)
                {
                    if (HasItem)
                        return cargo.Count >= CartCargo.Capacity ? "Cart full (12/12). Q / LB: drop" : "E / Y: load " + _held.DisplayName + " | Q / LB: release over bin";

                    string full = cargo.Count >= CartCargo.Capacity ? "Cart full (12/12). " : string.Empty;

                    return item != null ? full + "E / Y: take out " + item.DisplayName + " ($" + item.DollarValue + ")"
                        : cargo.IntakeHint.Length > 0 ? cargo.IntakeHint
                        : _player.CanUseCartHandle ? "Hold E / Y: take cart handle"
                        : cargo.Count > 0 ? full + "Look at an item over the bin rim" : "Cart empty. Release salvage over the bin";
                }
            }

            return HasItem ? "Q / LB: drop " + _held.DisplayName + " ($" + _held.DollarValue + ")"
                : _player.CanUseCartHandle ? "Hold E / Y: take cart handle" : string.Empty;
        }

        public void RefreshTarget()
        {
            if (_player.IsPush)
            {
                TargetItem = null;
                _targetCargo = null;
            }
            else
            {
                Ray ray = new(_camera.transform.position, _camera.transform.forward);
                LootInteraction.TryResolve(ray, transform, _interactionReach, _aimRadius, _interactionMask, out LootItem item, out _targetCargo);
                TargetItem = item;
            }

            if (_outline != null)
                _outline.SetTarget(HasItem == false && _player.IsPush == false && _player.IsPaused == false ? TargetItem : null);
        }

        private void ShowMessage(string message)
        {
            _message = message;
            _messageUntil = Time.unscaledTime + 2f;
        }

        private void DropAfterTeleport() =>
            Drop();
    }
}
