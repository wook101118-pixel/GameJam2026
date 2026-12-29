using System.Collections.Generic;
using UnityEngine;

public class SoundManager1 : Singleton<SoundManager1>
{
    private readonly Dictionary<string, AudioClip> _bgmDict = new();
    private readonly Dictionary<string, AudioClip> _sfxDict = new();
    private readonly Dictionary<string, float> _lastPlayTime = new();

    private AudioSource _bgmSource;
    private AudioSource[] _sfxSources;
    private float[] _sfxVolumes;

    private const int PoolSize = 20;

    private float _currentBGMVolume = 1f;

    public float MasterVolume { get; private set; }
    public float BGMVolume { get; private set; }
    public float SFXVolume { get; private set; }

    #region Initialize

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);

        LoadVolume();
        InitAudioSource();
        LoadSound();
    }

    private void InitAudioSource()
    {
        _bgmSource = CreateAudioSource("BGM");
        _bgmSource.loop = true;

        _sfxSources = new AudioSource[PoolSize];
        _sfxVolumes = new float[PoolSize];

        for (int i = 0; i < PoolSize; i++)
        {
            _sfxSources[i] = CreateAudioSource($"SFX_{i}");
        }
    }

    private AudioSource CreateAudioSource(string sourceName)
    {
        GameObject go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);

        AudioSource source = go.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;

        return source;
    }

    private void LoadSound()
    {
        AudioClip[] bgms = Resources.LoadAll<AudioClip>("Sounds/BGM");
        AudioClip[] sfxs = Resources.LoadAll<AudioClip>("Sounds/SFX");

        foreach (AudioClip clip in bgms)
        {
            if (!_bgmDict.TryAdd(clip.name, clip))
                Debug.LogWarning($"중복된 BGM : {clip.name}");
        }

        foreach (AudioClip clip in sfxs)
        {
            if (!_sfxDict.TryAdd(clip.name, clip))
                Debug.LogWarning($"중복된 SFX : {clip.name}");
        }
    }

    #endregion

    #region BGM

    public void PlayBGM(string soundName, float volume = 1f, bool loop = true)
    {
        if (!_bgmDict.TryGetValue(soundName, out AudioClip clip))
        {
            Debug.LogWarning($"BGM을 찾을 수 없습니다 : {soundName}");
            return;
        }

        _currentBGMVolume = Mathf.Clamp01(volume);

        _bgmSource.volume = MasterVolume * BGMVolume * _currentBGMVolume;
        _bgmSource.loop = loop;

        if (_bgmSource.clip == clip && _bgmSource.isPlaying)
            return;

        _bgmSource.Stop();
        _bgmSource.clip = clip;
        _bgmSource.Play();
    }

    public void StopBGM()
    {
        _bgmSource.Stop();
        _bgmSource.clip = null;
    }

    public void PauseBGM()
    {
        _bgmSource.Pause();
    }

    public void ResumeBGM()
    {
        _bgmSource.UnPause();
    }

    #endregion

    #region SFX

    public void PlaySFX(string soundName, float volume = 1f,
        float randomPitch = 0f, float cooldown = 0.05f, float maxDuration = 0f, float startAt = 0f)
    {
        PlayEffect(soundName, null, volume, randomPitch, cooldown, 1f, 500f, maxDuration, startAt);
    }

    public void PlaySFX3D(string soundName, Vector3 position, float volume = 1f,
        float minDistance = 15f, float maxDistance = 45f,
        float randomPitch = 0f, float cooldown = 0.05f, float maxDuration = 0f)
    {
        PlayEffect(soundName, position, volume, randomPitch, cooldown, minDistance, maxDistance, maxDuration);
    }

    private void PlayEffect(string soundName, Vector3? position, float volume,
        float randomPitch, float cooldown, float minDistance, float maxDistance, float maxDuration, float startAt = 0f)
    {
        if (!_sfxDict.TryGetValue(soundName, out AudioClip clip))
        {
            Debug.LogWarning($"SFX를 찾을 수 없습니다 : {soundName}");
            return;
        }

        if (MasterVolume <= 0f || SFXVolume <= 0f)
            return;

        if (_lastPlayTime.TryGetValue(soundName, out float lastTime))
        {
            if (Time.unscaledTime - lastTime < cooldown)
                return;
        }

        int index = GetAvailableSource();

        if (index == -1)
            return;

        AudioSource source = _sfxSources[index];

        // A pooled source can switch between world effects and UI sounds.
        source.spatialBlend = position.HasValue ? 1f : 0f;
        source.dopplerLevel = 0f;
        if (position.HasValue)
        {
            source.transform.position = position.Value;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = Mathf.Max(0.01f, minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.01f, maxDistance);
        }
        else
        {
            source.transform.localPosition = Vector3.zero;
        }

        _sfxVolumes[index] = Mathf.Clamp01(volume);

        randomPitch = Mathf.Clamp(randomPitch, 0f, 0.5f);

        source.clip = clip;
        source.time = startAt < clip.length ? Mathf.Max(0f, startAt) : 0f;
        source.volume = MasterVolume * SFXVolume * _sfxVolumes[index];
        source.pitch = Random.Range(1f - randomPitch, 1f + randomPitch);

        source.Play();
        if (maxDuration > 0f && maxDuration < clip.length / source.pitch)
            source.SetScheduledEndTime(AudioSettings.dspTime + maxDuration);

        _lastPlayTime[soundName] = Time.unscaledTime;
    }

    private int GetAvailableSource()
    {
        for (int i = 0; i < _sfxSources.Length; i++)
        {
            if (!_sfxSources[i].isPlaying)
                return i;
        }

        return -1;
    }

    public void StopSFX(string soundName)
    {
        foreach (AudioSource source in _sfxSources)
        {
            if (source.clip != null && source.clip.name == soundName)
                source.Stop();
        }

        _lastPlayTime.Remove(soundName);
    }

    public void StopAllSFX()
    {
        foreach (AudioSource source in _sfxSources)
        {
            source.Stop();
        }

        _lastPlayTime.Clear();
    }

    #endregion

    #region Volume

    public void SetMasterVolume(float volume)
    {
        MasterVolume = Mathf.Clamp01(volume);

        PlayerPrefs.SetFloat("MasterVolume", MasterVolume);

        UpdateVolume();
    }

    public void SetBGMVolume(float volume)
    {
        BGMVolume = Mathf.Clamp01(volume);

        PlayerPrefs.SetFloat("BGMVolume", BGMVolume);

        UpdateVolume();
    }

    public void SetSFXVolume(float volume)
    {
        SFXVolume = Mathf.Clamp01(volume);

        PlayerPrefs.SetFloat("SFXVolume", SFXVolume);

        UpdateVolume();
    }

    private void UpdateVolume()
    {
        _bgmSource.volume = MasterVolume * BGMVolume * _currentBGMVolume;

        for (int i = 0; i < _sfxSources.Length; i++)
        {
            _sfxSources[i].volume =
                MasterVolume * SFXVolume * _sfxVolumes[i];
        }
    }

    private void LoadVolume()
    {
        MasterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        BGMVolume = PlayerPrefs.GetFloat("BGMVolume", 1f);
        SFXVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);
    }

    public void SaveVolume()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
            SaveVolume();
    }

    #endregion

    #region Control

    public void StopAllSound()
    {
        StopBGM();
        StopAllSFX();
    }

    #endregion
}
