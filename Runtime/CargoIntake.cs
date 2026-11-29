using System.Collections.Generic;
using UnityEngine;

namespace MinePrototype
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class CargoIntake : MonoBehaviour
    {
        private const float SettleDuration = 0.06f;
        [SerializeField] private CartCargo _cargo;
        [SerializeField] private BoxCollider _zone;
        private readonly Collider[] _overlaps = new Collider[64];
        private readonly HashSet<LootItem> _candidates = new();
        private readonly Dictionary<LootItem, float> _arrivalTimes = new();
        private readonly List<LootItem> _stale = new();

        private void OnDisable() =>
            _arrivalTimes.Clear();

        private void FixedUpdate()
        {
            if (_cargo == null || _zone == null || _cargo.isActiveAndEnabled == false)
                return;

            _candidates.Clear();
            Physics.SyncTransforms();
            Vector3 size = Vector3.Scale(_zone.size, _zone.transform.lossyScale) * 0.5f;
            int count = Physics.OverlapBoxNonAlloc(_zone.transform.TransformPoint(_zone.center), size, _overlaps, _zone.transform.rotation, ~0, QueryTriggerInteraction.Collide);

            for (int index = 0; index < count; index++)
            {
                LootItem item = _overlaps[index].GetComponentInParent<LootItem>();

                if (item != null && item.Cargo == null)
                {
                    if (_cargo.CanReceive(item))
                        _candidates.Add(item);
                    else
                        _cargo.ReportIntakeIssue(item);
                }
            }

            foreach (LootItem item in _candidates)
            {
                if (_arrivalTimes.TryGetValue(item, out float arrival) == false)
                    _arrivalTimes.Add(item, Time.fixedTime);
                else if (Time.fixedTime - arrival >= SettleDuration)
                    _cargo.TryReceive(item, out string message);
            }

            _stale.Clear();

            foreach (LootItem item in _arrivalTimes.Keys)
            {
                if (item == null || _candidates.Contains(item) == false || item.Cargo != null)
                    _stale.Add(item);
            }

            foreach (LootItem item in _stale)
                _arrivalTimes.Remove(item);
        }

        public void Configure(CartCargo cargo, BoxCollider zone)
        {
            _cargo = cargo;
            _zone = zone;
        }
    }
}
