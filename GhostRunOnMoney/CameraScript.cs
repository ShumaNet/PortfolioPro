using UnityEngine;

namespace GhostRun
{
    /// <summary>
    /// Следит за призраком по XZ, сохраняя высоту камеры.
    /// </summary>
    public sealed class CameraScript : MonoBehaviour
    {
        [SerializeField] private Transform ghostTransform;
        [SerializeField] private float followSharpness = 10f;

        private void LateUpdate()
        {
            if (ghostTransform == null) return;

            var target = new Vector3(
                ghostTransform.position.x,
                transform.position.y,
                ghostTransform.position.z);

            // Экспоненциальное сглаживание, независимое от FPS.
            var t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, target, t);
        }
    }
}
