
using System;
using UnityEngine;

public enum ZombieSoundType
{
    Breathing,
    Groan,
    DetectionScream,
    Chase,
    Pain,
    Death
}

[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public sealed class ZombieSoundEmitter : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource _audioSource;

    [Header("Breathing")]
    [SerializeField] private AudioClip[] _breathingClips;
    [SerializeField, Range(0f, 1f)] private float _breathingVolume = 0.3f;

    [Header("Groans")]
    [SerializeField] private AudioClip[] _groanClips;
    [SerializeField, Range(0f, 1f)] private float _groanVolume = 0.5f;

    [Header("Detection")]
    [SerializeField] private AudioClip _detectionScreamClip;
    [SerializeField, Range(0f, 1f)] private float _detectionVolume = 1f;

    [Header("Chase")]
    [SerializeField] private AudioClip[] _chaseClips;
    [SerializeField, Range(0f, 1f)] private float _chaseVolume = 0.7f;

    [Header("Damage")]
    [SerializeField] private AudioClip[] _painClips;
    [SerializeField, Range(0f, 1f)] private float _painVolume = 0.7f;

    [Header("Death")]
    [SerializeField] private AudioClip _deathClip;
    [SerializeField, Range(0f, 1f)] private float _deathVolume = 0.8f;

    [Header("3D Audio")]
    [SerializeField, Min(0f)] private float _minDistance = 1f;
    [SerializeField, Min(0f)] private float _maxDistance = 20f;

    private Zombie _zombie;
    private bool _isInitialized;

    public bool IsInitialized => _isInitialized;

    public event Action<Vector3, float, ZombieSoundType> OnSoundEmitted;

    public void Initialize()
    {
        if (_isInitialized)
        {
            Debug.LogWarning(
                "ZombieSoundEmitter: Already initialized.", this);
            return;
        }

        if (!TryGetComponent(out _zombie) || !_zombie.IsInitialized)
        {
            Debug.LogError(
                "ZombieSoundEmitter: Zombie must be initialized first.",
                this);
            return;
        }

        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }

        if (_audioSource == null)
        {
            Debug.LogError(
                "ZombieSoundEmitter: AudioSource is missing.", this);
            return;
        }

        ConfigureAudioSource();

        _isInitialized = true;
    }

    public void PlayBreathing()
    {
        PlayRandomClip(
            _breathingClips,
            _breathingVolume,
            ZombieSoundType.Breathing);
    }

    public void PlayGroan()
    {
        PlayRandomClip(
            _groanClips,
            _groanVolume,
            ZombieSoundType.Groan);
    }

    public void PlayDetectionScream()
    {
        PlayClip(
            _detectionScreamClip,
            _detectionVolume,
            ZombieSoundType.DetectionScream);
    }

    public void PlayChaseSound()
    {
        PlayRandomClip(
            _chaseClips,
            _chaseVolume,
            ZombieSoundType.Chase);
    }

    public void PlayPainSound()
    {
        PlayRandomClip(
            _painClips,
            _painVolume,
            ZombieSoundType.Pain);
    }

    public void PlayDeathSound(bool isQuietKill)
    {
        if (isQuietKill)
        {
            return;
        }

        PlayClip(
            _deathClip,
            _deathVolume,
            ZombieSoundType.Death);
    }

    public void StopSound()
    {
        if (!_isInitialized)
        {
            return;
        }

        _audioSource.Stop();
    }

    private void PlayRandomClip(
        AudioClip[] clips,
        float volume,
        ZombieSoundType soundType)
    {
        if (clips == null || clips.Length == 0)
        {
            return;
        }

        int randomIndex = UnityEngine.Random.Range(0, clips.Length);
        PlayClip(clips[randomIndex], volume, soundType);
    }

    private void PlayClip(
        AudioClip clip,
        float volume,
        ZombieSoundType soundType)
    {
        if (!_isInitialized || clip == null)
        {
            return;
        }

        float finalVolume = Mathf.Clamp01(volume);

        _audioSource.PlayOneShot(clip, finalVolume);

        OnSoundEmitted?.Invoke(
            transform.position,
            finalVolume,
            soundType);
    }

    private void ConfigureAudioSource()
    {
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 1f;
        _audioSource.minDistance = _minDistance;
        _audioSource.maxDistance = Mathf.Max(
            _minDistance,
            _maxDistance);
    }

    private void OnValidate()
    {
        _minDistance = Mathf.Max(0f, _minDistance);
        _maxDistance = Mathf.Max(_minDistance, _maxDistance);
    }
}
