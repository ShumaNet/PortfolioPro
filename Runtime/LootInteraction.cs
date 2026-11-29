using UnityEngine;

namespace MinePrototype
{
    public static class LootInteraction
    {
        public static bool TryResolve(Ray ray, Transform actor, float reach, float radius, int mask, out LootItem item, out CartCargo cargo)
        {
            item = null;
            cargo = null;
            float nearestItem = float.PositiveInfinity;
            float nearestCart = float.PositiveInfinity;
            RaycastHit[] hits = Physics.SphereCastAll(ray, radius, reach, mask, QueryTriggerInteraction.Collide);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(actor))
                    continue;

                Vector3 point = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(ray.origin + ray.direction * 0.1f);
                LootItem candidate = hit.collider.GetComponentInParent<LootItem>();

                if (candidate != null && candidate.isActiveAndEnabled && candidate.Carrier == null && candidate.Cargo == null
                    && hit.distance < nearestItem && IsVisible(ray.origin, point, candidate.transform, actor))
                {
                    item = candidate;
                    nearestItem = hit.distance;
                }

                CartCargo cart = hit.collider.GetComponentInParent<CartCargo>();

                if (cart != null && hit.distance < nearestCart && IsVisible(ray.origin, point, cart.transform, actor))
                {
                    cargo = cart;
                    nearestCart = hit.distance;
                }
            }

            if (item != null)
                return true;

            if (cargo != null)
                item = cargo.GetTarget(ray, reach, actor);

            return item != null || cargo != null;
        }

        public static bool IsVisible(Vector3 origin, Vector3 point, Transform target, Transform actor)
        {
            Vector3 offset = point - origin;
            RaycastHit[] hits = Physics.RaycastAll(origin, offset.normalized, Mathf.Max(0f, offset.magnitude - 0.01f), ~0, QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if ((actor == null || hit.collider.transform.IsChildOf(actor) == false) && hit.collider.transform.IsChildOf(target) == false)
                    return false;
            }

            return true;
        }

        public static float GetClearDistance(Ray ray, float radius, float distance, Transform actor)
        {
            foreach (RaycastHit hit in Physics.SphereCastAll(ray, radius, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(actor) == false)
                    distance = Mathf.Min(distance, Mathf.Max(0.08f, hit.distance - 0.03f));
            }

            return distance;
        }
    }
}
