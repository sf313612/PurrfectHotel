using System.Collections.Generic;
using UnityEngine;

// Scene singleton that plays SFX and music. Works silently if the bank or clips are missing.
public class AudioSystem : MonoBehaviour
{
    public static AudioSystem Instance { get; private set; }

    [SerializeField] AudioBank bank;
    [SerializeField] int poolSize = 8;
    [SerializeField] int maxPerWindow = 3;
    [SerializeField] float windowSeconds = 0.5f;

    AudioSource[] pool;
    AudioSource musicSource;
    SfxRateLimiter limiter;
    readonly HashSet<SfxId> warned = new HashSet<SfxId>();
    bool bankErrorLogged;

    void Awake()
    {
        Instance = this;
        limiter = new SfxRateLimiter(maxPerWindow, windowSeconds);
        pool = new AudioSource[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.ignoreListenerPause = true;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Play(SfxId id) => PlayInternal(id, 0f);

    public void PlayAt(SfxId id, Vector3 worldPos)
    {
        float pan = 0f;
        var cam = Camera.main;
        if (cam != null)
            pan = Mathf.Clamp(cam.WorldToViewportPoint(worldPos).x * 2f - 1f, -1f, 1f);
        PlayInternal(id, pan);
    }

    public void StartMusic()
    {
        if (bank == null || bank.music == null || musicSource.isPlaying) return;
        musicSource.clip = bank.music;
        musicSource.Play();
    }

    public void StopMusic() => musicSource.Stop();

    public void SetMasterVolume(float v) => AudioListener.volume = Mathf.Clamp01(v);

    void PlayInternal(SfxId id, float pan)
    {
        if (GameClock.IsPaused && id != SfxId.ButtonClick) return;
        if (bank == null)
        {
            if (!bankErrorLogged)
            {
                bankErrorLogged = true;
                Debug.LogError("AudioSystem: AudioBank is missing, playing silently.", this);
            }
            return;
        }
        var clip = bank.Get(id);
        if (clip == null)
        {
            if (warned.Add(id)) Debug.LogWarning($"AudioSystem: no clip assigned for {id}.", this);
            return;
        }
        if (!limiter.TryPlay((int)id, Time.unscaledTime)) return;
        foreach (var src in pool)
        {
            if (src.isPlaying) continue;
            src.clip = clip;
            src.panStereo = pan;
            src.Play();
            return;
        }
    }
}
