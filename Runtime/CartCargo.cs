using System;
using UnityEngine;

namespace MinePrototype
{
    [DisallowMultipleComponent]
    public sealed class CartCargo : MonoBehaviour
    {
        public const int Capacity = 12;
        [SerializeField] private Transform _root;
        [SerializeField] private BoxCollider _intake;
        [SerializeField] private BoxCollider _floor;
        private readonly LootItem[] _slots = new LootItem[Capacity];
        private long _dollarValue;
        private int _count;
        private string _intakeHint;
        private float _hintUntil;

        public string IntakeHint =>
            Time.unscaledTime < _hintUntil ? _intakeHint : string.Empty;

        public event Action Changed;

        public Transform Root =>
            _root;

        public long DollarValue
        {
            get
            {
                Refresh();

                return _dollarValue;
            }
        }

        public int Count
        {
            get
            {
                Refresh();

                return _count;
            }
        }

        private void LateUpdate() =>
            Refresh();

        public void Configure(Transform root, BoxCollider intake = null, BoxCollider floor = null)
        {
            _root = root;

            if (intake != null)
                _intake = intake;

            if (floor != null)
                _floor = floor;
        }

        public bool CanReceive(LootItem item) =>
            item != null && item.Cargo == null && GetReceiveIssue(item).Length == 0;

        public string GetReceiveIssue(LootItem item)
        {
            if (isActiveAndEnabled == false || _root == null || _intake == null || _floor == null || _intake.enabled == false)
                return "Cart intake is unavailable";

            if (item == null || item.Cargo != null)
                return "";

            if (item.Carrier != null)
                return "Q: release the item over the open bin";

            if (item.Definition == null || item.Definition.TryGetError(out string error) || CargoMath.FitsSlot(item.PackingSize) == false)
                return "This item needs setup before it can be loaded";

            if (item.IsFree == false)
                return "Release the item before loading";

            if (CargoMath.IsInside(_intake, item, _floor) == false)
                return "Place the item inside, down on the bin floor";

            return Count >= Capacity ? "Cart full (12/12). Take out an item first" : string.Empty;
        }

        public void ReportIntakeIssue(LootItem item)
        {
            string issue = GetReceiveIssue(item);

            if (issue.Length == 0)
                return;

            _intakeHint = issue;
            _hintUntil = Time.unscaledTime + 0.5f;
        }

        public bool TryReceive(LootItem item, out string message)
        {
            message = GetReceiveIssue(item);

            if (message.Length > 0 || item == null || item.Cargo != null)
                return false;

            bool accepted = TryAccept(item, null, out message);

            if (accepted)
                _intakeHint = string.Empty;

            return accepted;
        }

        public bool TryStore(LootItem item, Transform carrier, Vector3 actorPosition, out string message)
        {
            Refresh();
            message = "Approach the cart and aim at its bin";

            if (isActiveAndEnabled == false || _root == null || item == null || item.Carrier != carrier || carrier == null
                || item.Cargo != null || CargoMath.IsNear(transform, actorPosition) == false)
                return false;

            return TryAccept(item, carrier, out message);
        }

        public bool TryUnload(LootItem item, Transform hand, Vector3 actorPosition)
        {
            Refresh();

            return isActiveAndEnabled && item != null && Array.IndexOf(_slots, item) >= 0 && item.Cargo == this
                && CargoMath.IsNear(transform, actorPosition) && item.TryCarry(hand, this);
        }

        public LootItem GetTarget(Ray ray, float reach = 3.5f, Transform actor = null)
        {
            Refresh();
            LootItem result = null;
            float closest = float.PositiveInfinity;

            foreach (LootItem item in _slots)
            {
                if (item == null)
                    continue;

                Vector3 top = item.transform.TransformPoint(Vector3.up * item.PackingSize.y * 0.5f);
                float distanceToItem = Vector3.Distance(ray.origin, top);

                if (distanceToItem > reach)
                    continue;

                Ray localRay = new(item.transform.InverseTransformPoint(ray.origin), item.transform.InverseTransformDirection(ray.direction));
                Bounds bounds = new(Vector3.zero, item.PackingSize + Vector3.one * 0.16f);
                if (bounds.IntersectRay(localRay, out float distance) == false || distance > reach
                    || LootInteraction.IsVisible(ray.origin, ray.GetPoint(distance), item.transform, actor) == false)
                    continue;

                float score = distance;

                if (score < closest)
                {
                    closest = score;
                    result = item;
                }
            }

            return result;
        }

        public void Forget(LootItem item)
        {
            for (int index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] == item)
                    _slots[index] = null;
            }

            Refresh();
        }

        private bool TryAccept(LootItem item, Transform carrier, out string message)
        {
            Refresh();
            message = "This item does not fit the cart slots";

            if (CargoMath.FitsSlot(item.PackingSize) == false)
                return false;

            for (int index = 0; index < _slots.Length; index++)
            {
                if (_slots[index] != null)
                    continue;

                if (item.TrySecure(this, carrier, CargoMath.GetSlotPose(index)) == false)
                    return false;

                _slots[index] = item;
                Refresh();
                message = "Cargo secured";

                return true;
            }

            message = "Cart full (12/12). Take out an item to make room";

            return false;
        }

        private void Refresh()
        {
            long value = 0;
            int count = 0;

            for (int index = 0; index < _slots.Length; index++)
            {
                LootItem item = _slots[index];

                if (item == null || item.isActiveAndEnabled == false || item.Cargo != this || item.transform.parent != _root)
                {
                    _slots[index] = null;
                    continue;
                }

                value += item.DollarValue;
                count++;
            }

            if (value == _dollarValue && count == _count)
                return;

            _dollarValue = value;
            _count = count;
            Changed?.Invoke();
        }
    }
}
