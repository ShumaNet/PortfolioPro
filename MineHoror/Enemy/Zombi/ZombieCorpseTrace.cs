
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZombieCorpseTrace : MonoBehaviour
{
    [Header("Lifetime")]
    [SerializeField, Min(0f)]
    private float _lifetime = 30f;

    [Header("Visual")]
    [SerializeField]
    private GameObject _visualRoot;

    private bool _isInitialized;

    public bool IsInitialized => _isInitialized;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieCorpseTrace: Already initialized.", this);
            return;
        }

        if (_visualRoot != null)
        {
            _visualRoot.SetActive(true);
        }

        _isInitialized = true;

        if (_lifetime > 0f)
        {
            Destroy(gameObject, _lifetime);
        }
    }

    private void OnValidate()
    {
        _lifetime = Mathf.Max(0f, _lifetime);
    }
}
