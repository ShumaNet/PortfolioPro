using UnityEngine;

namespace FpsShooter.Combat
{
    /// <summary>
    /// Оружие: стрельба рейкастом с темпом, эффектами и уроном.
    /// Эффект попадания создаётся только при реальном попадании.
    /// </summary>
    public sealed class Weapon : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] private float shotsPerSecond = 2.5f;
        [SerializeField] private float damage = 23f;
        [SerializeField] private float range = 100f;

        [Header("References")]
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform bulletSpawn;
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField] private GameObject hitEffectPrefab;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip shotClip;

        [Header("FX")]
        [SerializeField] private float hitEffectLifetime = 10f;

        private float _nextShotTime;

        private void Update()
        {
            if (Input.GetButton("Fire1") && Time.time >= _nextShotTime)
            {
                _nextShotTime = Time.time + 1f / Mathf.Max(0.01f, shotsPerSecond);
                Shoot();
            }
        }

        private void Shoot()
        {
            PlayShotFeedback();

            if (Physics.Raycast(aimCamera.transform.position, aimCamera.transform.forward,
                                out var hit, range))
            {
                SpawnHitEffect(hit);

                // Урон применяем только если цель его поддерживает.
                var target = hit.collider.GetComponentInParent<IDamageable>();
                target?.TakeDamage(damage);
            }
        }

        private void PlayShotFeedback()
        {
            if (audioSource != null && shotClip != null)
                audioSource.PlayOneShot(shotClip);

            if (muzzleFlashPrefab != null && bulletSpawn != null)
                Instantiate(muzzleFlashPrefab, bulletSpawn.position, bulletSpawn.rotation);
        }

        private void SpawnHitEffect(RaycastHit hit)
        {
            if (hitEffectPrefab == null) return;

            var impact = Instantiate(hitEffectPrefab, hit.point,
                                     Quaternion.LookRotation(hit.normal));
            Destroy(impact, hitEffectLifetime);
        }
    }
}
