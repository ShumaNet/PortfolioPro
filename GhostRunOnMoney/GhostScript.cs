using UnityEngine;

namespace GhostRun
{
    /// <summary>
    /// Игрок-призрак: движение, смерть в лаве, растворение и респавн.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class GhostScript : MonoBehaviour
    {
        private static readonly int MoveHash = Animator.StringToHash("Base Layer.move");
        private static readonly int IdleHash = Animator.StringToHash("Base Layer.idle");
        private static readonly int DissolveHash = Animator.StringToHash("Base Layer.dissolve");
        private static readonly int DissolveParam = Shader.PropertyToID("_Dissolve");

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4f;

        [Header("Visuals")]
        [SerializeField] private SkinnedMeshRenderer[] meshRenderers;
        [SerializeField] private float dissolveDuration = 0.5f;

        private Animator _anim;
        private BoxCollider _boxCollider;
        private Rigidbody _rb;
        private bool _isDead;
        private float _dissolveValue = 1f;
        private Vector3 _respawnPoint;

        private int _cash;
        public int Cash => _cash;

        private void Awake()
        {
            _anim = GetComponent<Animator>();
            _boxCollider = GetComponent<BoxCollider>();
            _rb = GetComponent<Rigidbody>();

            if (_rb == null)
            {
                _rb = gameObject.AddComponent<Rigidbody>();
                _rb.useGravity = true;
                _rb.constraints = RigidbodyConstraints.FreezeRotation;
            }

            _respawnPoint = transform.position;
        }

        private void Update()
        {
            if (_isDead)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                    Respawn();
                return;
            }

            Move();
        }

        private void Move()
        {
            var input = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));

            if (input.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(input);
                var move = transform.forward * (moveSpeed * Time.deltaTime);
                _rb.MovePosition(transform.position + move);
                _anim.CrossFade(MoveHash, 0.1f);
            }
            else
            {
                _anim.CrossFade(IdleHash, 0.1f);
            }
        }

        public void TakeLavaDamage()
        {
            if (_isDead) return;
            Die();
        }

        private void Die()
        {
            _isDead = true;
            _anim.CrossFade(DissolveHash, 0.1f);

            // Растворение делает шейдер; анимация — только поза/эффект.
            _dissolveValue = 0f;
            UpdateDissolveShader();

            if (_boxCollider != null) _boxCollider.enabled = false;
            if (_rb != null) _rb.isKinematic = true;
        }

        private void Respawn()
        {
            _isDead = false;

            if (_boxCollider != null) _boxCollider.enabled = true;
            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.linearVelocity = Vector3.zero; // Unity 6+; для 2022 LTS — _rb.velocity
            }

            transform.position = _respawnPoint;

            _dissolveValue = 1f;
            UpdateDissolveShader();

            _anim.CrossFade(IdleHash, 0.1f);
        }

        private void UpdateDissolveShader()
        {
            if (meshRenderers == null) return;

            foreach (var renderer in meshRenderers)
            {
                if (renderer == null) continue;
                // material (не sharedMaterial) создаёт инстанс — ок для одного игрока.
                renderer.material.SetFloat(DissolveParam, _dissolveValue);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Лава помечена тегом "Lava" на своём коллайдере.
            if (other.CompareTag("Lava"))
                TakeLavaDamage();
        }

        public void AddCash(int amount = 10)
        {
            _cash += amount;
        }
    }
}
