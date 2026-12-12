using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    [Serializable] public class AudioEntry { public string keyId; public AudioClip clip; [Range(0f, 1f)] public float volume = 1f; }
    [Serializable] public class SceneMusic { public string sceneName; public string bgmKeyId; }
    [Serializable] public class SceneAmbient { public string sceneName; public string ambientKeyId; }
    [SerializeField] private AudioEntry[] ambient = new AudioEntry[0];
    [SerializeField] private SceneAmbient[] sceneAmbient = new SceneAmbient[0];
    private AudioSource ambientSource;
    private float ambientTrackVolume = 1f;
    public static AudioManager Instance { get; private set; }
    [SerializeField] private AudioEntry[] bgm = new AudioEntry[0];
    [SerializeField] private AudioEntry[] sfx = new AudioEntry[0];
    [SerializeField] private SceneMusic[] sceneMusic = new SceneMusic[0];
    private AudioSource musicSource, effectsSource;
    private float trackVolume = 1f;
    private readonly Dictionary<string, float> lastSfx = new Dictionary<string, float>();
    private string currentAmbientKey;
    private float nextAmbientCheck;
    [SerializeField] private bool contextualAmbient = true;
    private static readonly string[] SfxKeys = "UI_Click TutorialPanel_Open TutorialPanel_Close UI_Hover UI_Back UI_Confirm UI_Error UI_PanelOpen UI_PanelClose UI_SelectNation UI_StartGame UI_LoadGame Unit_Select Unit_Move Unit_MoveComplete Unit_Order Unit_Drag Unit_Drop Unit_AssignTerrain Unit_BoardShip Unit_Disembark Unit_Train Ship_Select Ship_Move Ship_Arrive Ship_Departure Ship_ToEurope Ship_ToNewWorld Explore_NewLand Explore_FirstLandfall Town_Open Town_Close Town_BuildSettlement Town_ClearForest Building_Select Building_Close Building_AssignWorker Building_AssignSpecialist Building_RemoveWorker Production_Food Production_Fish Production_Sugar Production_Tobacco Production_Cotton Production_Fur Production_Lumber Production_IronOre Production_Silver Production_Horse Production_Rum Production_Cigar Production_Clothes Production_Coats Production_Tools Production_Musket Production_Carpenter Production_Complete Production_NoResource Trade_Buy Trade_Sell Trade_GoldGain Trade_GoldSpend Trade_LoadCargo Trade_UnloadCargo Trade_BuyShip Trade_NotEnoughGold Trade_PriceChange Trade_AutoExport Combat_Start Combat_MusketFire Combat_CannonFire Combat_Melee Combat_Hit Combat_UnitDeath Combat_ShipDestroyed Combat_Victory Combat_Defeat Diplomacy_DeclareWar Diplomacy_MakePeace Diplomacy_FirstContact Turn_End Turn_Start Event_Notification Event_King Event_Immigration Event_DialogOpen Event_DialogClose Game_Victory Game_Defeat".Split(' ');
    private static readonly string[] AmbientKeys = "AMB_MainMenu AMB_SelectNation AMB_Gameplay AMB_Ocean AMB_Coast AMB_Forest AMB_Grassland AMB_Mountain AMB_River AMB_Wind AMB_Town AMB_NativeVillage AMB_EuropePort AMB_Ship AMB_Workshop AMB_Blacksmith AMB_Church AMB_Dock AMB_Stable AMB_Textile AMB_Office AMB_Storage AMB_Factory".Split(' ');
    [ContextMenu("Add All Civitas Audio Keys")]
    private void AddAllKeys()
    {
        sfx = MergeKeys(sfx, SfxKeys, 0.7f);
        ambient = MergeKeys(ambient, AmbientKeys, 0.25f);
        bgm = MergeKeys(bgm, new[] { "BGM_MainMenu", "BGM_SelectNation", "BGM_Gameplay" }, 0.5f);
    }
    private static AudioEntry[] MergeKeys(AudioEntry[] entries, string[] keys, float volume)
    {
        var list = new List<AudioEntry>(entries ?? new AudioEntry[0]);
        foreach (string key in keys)
            if (!list.Exists(e => e != null && e.keyId == key)) list.Add(new AudioEntry { keyId = key, volume = volume });
        return list.ToArray();
    }
    private bool HasAmbient(string key) => Array.Exists(ambient, e => e != null && e.keyId == key && e.clip != null);
    public void SetContextAmbient(string key)
    {
        if (!contextualAmbient) return;
        if (HasAmbient(key)) { if (currentAmbientKey != key) PlayAmbient(key); }
        else if (HasAmbient("AMB_Gameplay")) { if (currentAmbientKey != "AMB_Gameplay") PlayAmbient("AMB_Gameplay"); }
        else ApplySceneAmbient(SceneManager.GetActiveScene().name);
    }
    private void Update()
    {
        if (!contextualAmbient || Time.unscaledTime < nextAmbientCheck) return;
        nextAmbientCheck = Time.unscaledTime + 0.3f;
        var g = GameManager.instance; var ui = UIManager.instance;
        if (g == null || ui == null || g.PlayerFaction == null) return;
        if (ui.InEurope) { SetContextAmbient("AMB_EuropePort"); return; }
        if (ui.TownPanel != null && ui.TownPanel.activeInHierarchy)
        {
            foreach (var manager in ui.TownPanel.GetComponentsInChildren<BuildingManager>())
                if (manager.AudioSelectedKind.HasValue) { SetContextAmbient(BuildingAmbient(manager.AudioSelectedKind.Value)); return; }
            SetContextAmbient(g.CurTown != null && !g.CurTown.Faction.IsEuropean ? "AMB_NativeVillage" : "AMB_Town"); return;
        }
        var u = g.CurUnit; var h = u != null ? u.CurHex : null;
        if (h == null) { SetContextAmbient("AMB_Gameplay"); return; }
        if (h.HexType == HexType.Ocean) SetContextAmbient(g.CheckIfHexAroundHasLand(h) ? "AMB_Coast" : u.UnitType == UnitType.Naval && HasAmbient("AMB_Ship") ? "AMB_Ship" : "AMB_Ocean");
        else if (h.HasTown && h.Town != null && !h.Town.Faction.IsEuropean) SetContextAmbient("AMB_NativeVillage");
        else if (h.HasRiver) SetContextAmbient("AMB_River");
        else if (h.HasForest) SetContextAmbient("AMB_Forest");
        else if (h.HexType == HexType.Mountains || h.HexType == HexType.Hills) SetContextAmbient("AMB_Mountain");
        else if (h.HexType == HexType.Grassland || h.HexType == HexType.Prairie || h.HexType == HexType.Plain || h.HexType == HexType.Savanna) SetContextAmbient("AMB_Grassland");
        else SetContextAmbient("AMB_Wind");
    }
    public static string BuildingAmbient(BuildingKind kind)
    {
        switch (kind)
        {
            case BuildingKind.Blacksmith: return "AMB_Blacksmith";
            case BuildingKind.Church: return "AMB_Church";
            case BuildingKind.Dock: return "AMB_Dock";
            case BuildingKind.Stable: return "AMB_Stable";
            case BuildingKind.Weaver: case BuildingKind.FurTrader: return "AMB_Textile";
            case BuildingKind.TownHall: case BuildingKind.Schoolhouse: case BuildingKind.PrintingPress: return "AMB_Office";
            case BuildingKind.Warehouse: case BuildingKind.CustomHouse: return "AMB_Storage";
            case BuildingKind.RumDistiller: case BuildingKind.Tobacconist: return "AMB_Factory";
            default: return "AMB_Workshop";
        }
    }
    public void PlayGameResult(bool won) { PlaySFX(won ? "Game_Victory" : "Game_Defeat"); }
    public void PlayProduction(string key) { PlaySFX(key); }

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
        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.playOnAwake = false;
        ambientSource.spatialBlend = 0f;
        ambientSource.loop = true;
        ApplyVolumes();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void Start() { OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
    private void LateUpdate()
    {
        if (Time.unscaledTime < nextButtonScan) return;
        nextButtonScan = Time.unscaledTime + 0.1f;
        BindButtons();
    }
    private float nextButtonScan;
    private void BindButtons()
    {
        foreach (var button in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include))
            if (button.GetComponent<CivitasButtonAudio>() == null) button.gameObject.AddComponent<CivitasButtonAudio>();
    }
    private void OnDestroy() { if (Instance == this) { SceneManager.sceneLoaded -= OnSceneLoaded; Instance = null; } }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindButtons();
        if (mode == LoadSceneMode.Additive) return;
        ApplySceneAmbient(scene.name);
        foreach (var entry in sceneMusic) if (entry != null && entry.sceneName == scene.name) { if (string.IsNullOrWhiteSpace(entry.bgmKeyId)) StopBGM(); else PlayBGM(entry.bgmKeyId); return; }
        StopBGM();
    }
    private void ApplySceneAmbient(string sceneName)
    {
        foreach (var entry in sceneAmbient)
        {
            if (entry == null || entry.sceneName != sceneName) continue;
            if (string.IsNullOrWhiteSpace(entry.ambientKeyId)) StopAmbient();
            else PlayAmbient(entry.ambientKeyId);
            return;
        }
        StopAmbient();
    }
    public void PlayAmbient(string key)
    {
        var entry = Find(ambient, key);
        if (entry == null) { StopAmbient(); return; }
        currentAmbientKey = key;
        ambientTrackVolume = entry.volume;
        ApplyVolumes();
        if (ambientSource.clip == entry.clip && ambientSource.isPlaying) return;
        ambientSource.clip = entry.clip;
        ambientSource.Play();
    }
    public void StopAmbient()
    {
        currentAmbientKey = null;
        ambientSource.Stop();
        ambientSource.clip = null;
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
    public void PlaySFX(string key)
    {
        if (effectsSource == null || string.IsNullOrEmpty(key)) return;
        var entry = Array.Find(sfx, e => e != null && e.keyId == key && e.clip != null);
        if (entry == null) return;
        float now = Time.unscaledTime;
        float interval = key.StartsWith("Production_") || key == "Trade_AutoExport" ? 1.5f : 0.12f;
        if (key != "UI_Click" && lastSfx.TryGetValue(key, out float previous) && now - previous < interval) return;
        lastSfx[key] = now;
        effectsSource.PlayOneShot(entry.clip, entry.volume);
    }
    private void ApplyVolumes() { musicSource.volume = Overall * BGM * trackVolume; effectsSource.volume = Overall * SFX; ambientSource.volume = Overall * SFX * ambientTrackVolume; }
    private static void SetVolume(string key, float value) { PlayerPrefs.SetFloat(Prefix + key, Mathf.Clamp01(value)); if (Instance != null) Instance.ApplyVolumes(); }
    public static void SetOverall(float value) => SetVolume("Overall", value);
    public static void SetBGM(float value) => SetVolume("BGM", value);
    public static void SetSFX(float value) => SetVolume("SFX", value);
    public static void SaveVolumes() => PlayerPrefs.Save();
    private void OnApplicationPause(bool paused) { if (paused) SaveVolumes(); }
    private void OnApplicationQuit() => SaveVolumes();
}
