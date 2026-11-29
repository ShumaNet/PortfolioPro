using TMPro;
using UnityEngine;

namespace GhostRun
{
    /// <summary>
    /// Монета: вращается, при подборе игроком добавляет кэш и обновляет UI.
    /// </summary>
    public sealed class CoinScript : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 3f;
        [SerializeField] private TextMeshProUGUI textCoin;

        private void Update()
        {
            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            var ghost = other.GetComponentInParent<GhostScript>();
            if (ghost == null)
            {
                Debug.LogWarning("GhostScript not found on collider.", this);
                return;
            }

            ghost.AddCash();
            if (textCoin != null)
                textCoin.SetText("Coin: {0}", ghost.Cash);

            Destroy(gameObject);
        }
    }
}
