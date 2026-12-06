using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    [Serializable] public class AudioEntry { public string keyId; public AudioClip clip; [Range(0f, 1f)] public float volume = 1f; }
    [Serializable] public class SceneMusic { public string sceneName; public string bgmKeyId; }
    public static AudioManager Instance { get; private set; }
    [SerializeField] private AudioEntry[] bgm = new AudioEntry[0];
    [SerializeField] private AudioEntry[] sfx = new AudioEntry[0];
    [SerializeField] private SceneMusic[] sceneMusic = new SceneMusic[0];
    private AudioSource musicSource, effectsSource;
    private float trackVolume = 1f;
    private const string Prefix = "Civitas.Audio.";
    public static float Overall => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Overall", 1f));
    public static float BGM => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "BGM", 1f));
    public static float SFX => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "SFX", 1f));
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = gameObject.AddComponent<AudioSource>();
        effectsSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = effectsSource.playOnAwake = false;
        musicSource.spatialBlend = effectsSource.spatialBlend = 0f;
        musicSource.loop = true;
        ApplyVolumes();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void Start() { OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
    private void OnDestroy() { if (Instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; Instance = null; } }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        foreach (var entry in sceneMusic) if (entry != null && entry.sceneName == scene.name) { if (string.IsNullOrWhiteSpace(entry.bgmKeyId)) StopBGM(); else PlayBGM(entry.bgmKeyId); return; }
        StopBGM();
    }
    private AudioEntry Find(AudioEntry[] entries, string key)
    {
        foreach (var entry in entries) if (entry != null && entry.keyId == key && entry.clip != null && !string.IsNullOrWhiteSpace(key)) return entry;
        Debug.LogWarning("Audio key missing or clip not assigned: " + key, this); return null;
    }
    public void PlayBGM(string key)
    {
        var entry = Find(bgm, key); if (entry == null) return;
        trackVolume = entry.volume; ApplyVolumes();
        if (musicSource.clip == entry.clip && musicSource.isPlaying) return;
        musicSource.clip = entry.clip; musicSource.Play();
    }
    public void StopBGM() { musicSource.Stop(); musicSource.clip = null; }
    public void PlaySFX(string key) { var entry = Find(sfx, key); if (entry != null) effectsSource.PlayOneShot(entry.clip, entry.volume); }
    private void ApplyVolumes() { musicSource.volume = Overall * BGM * trackVolume; effectsSource.volume = Overall * SFX; }
    private static void SetVolume(string key, float value) { PlayerPrefs.SetFloat(Prefix + key, Mathf.Clamp01(value)); if (Instance != null) Instance.ApplyVolumes(); }
    public static void SetOverall(float value) => SetVolume("Overall", value);
    public static void SetBGM(float value) => SetVolume("BGM", value);
    public static void SetSFX(float value) => SetVolume("SFX", value);
    public static void SaveVolumes() => PlayerPrefs.Save();
    private void OnApplicationPause(bool paused) { if (paused) SaveVolumes(); }
    private void OnApplicationQuit() => SaveVolumes();
}
