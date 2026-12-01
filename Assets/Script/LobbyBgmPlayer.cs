using UnityEngine;

/// <summary>로비에 머무르는 동안 반복 음악을 재생하고 배경음 설정을 반영한다.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class LobbyBgmPlayer : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float baseVolume = 0.3f;

    private AudioSource source;

    private void Awake() => source = GetComponent<AudioSource>();

    private void OnEnable()
    {
        if (Application.isBatchMode || source.clip == null)
        {
            enabled = false;
            return;
        }

        ApplyVolume();
        source.Play();
    }

    private void Update() => ApplyVolume();

    private void OnDisable() => source.Stop();

    private void ApplyVolume() => source.volume = baseVolume * GameAudioSettings.MusicVolume;
}
