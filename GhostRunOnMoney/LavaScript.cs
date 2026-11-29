using UnityEngine;

namespace GhostRun
{
    /// <summary>
    /// Лава убивает игрока при входе в триггер.
    /// </summary>
    public sealed class LavaScript : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            var ghost = other.GetComponentInParent<GhostScript>();
            ghost?.TakeLavaDamage();
        }
    }
}
