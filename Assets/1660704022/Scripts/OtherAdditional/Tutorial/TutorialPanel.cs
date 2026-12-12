using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialPanel : MonoBehaviour
{
    public enum Topic { BasicControls, Exploration, Landfall, PioneerCommands, BoardingShip, EnterTown, TownOverview, TerrainWorkers, TownStock, BuildingWorkers, Specialists, ProductionChain, OrderPanel, TownPort, CargoTransfer, AutoExport, TravelToEurope, EuropeOverview, EuropeTrading, PurchaseShip, RecruitUnit, Immigration, ReturnToNewWorld, Diplomacy, Combat }
    [Serializable] public class Group { public Topic tutorialId; public Sprite[] pages; }
    [SerializeField] GameObject panelRoot;
    [SerializeField] Sprite[] pages;
    [SerializeField] Group[] tutorialGroups;
    [SerializeField] Image pageImage;
    [SerializeField] TMP_Text pageNumberText;
    [SerializeField] Button previousButton, nextButton;
    public static TutorialPanel Instance { get; private set; }
    public static bool Blocking => Instance != null && Instance.opened;
    static readonly HashSet<string> seen = new HashSet<string>();
    readonly Queue<Topic> queue = new Queue<Topic>();
    Sprite[] current;
    readonly List<Topic> activeTopics = new List<Topic>();
    int index;
    bool opened, ready;
    Action completed;
    public static string[] Capture() { var result = new string[seen.Count]; seen.CopyTo(result); return result; }
    public static void ResetNewGame() { seen.Clear(); if (Instance != null) { Instance.ClearSession(); Instance.ready = false; } }
    public static void Restore(string[] ids) { seen.Clear(); if (ids != null) foreach (var id in ids) seen.Add(id); if (Instance != null) { Instance.ClearSession(); Instance.ready = true; } }
    public static void Request(Topic id) { if (Instance != null && Instance.ready && !seen.Contains(id.ToString()) && !Instance.queue.Contains(id) && !Instance.activeTopics.Contains(id)) Instance.queue.Enqueue(id); }
    void ClearSession()
    {
        queue.Clear(); activeTopics.Clear(); current = null; index = 0;
        if (opened) AudioManager.Instance?.PlaySFX("TutorialPanel_Close");
        opened = false; completed = null;
        if (panelRoot) panelRoot.SetActive(false);
    }
    void Awake() { Instance = this; if (previousButton) previousButton.onClick.AddListener(Previous); if (nextButton) nextButton.onClick.AddListener(Next); if (panelRoot) panelRoot.SetActive(false); }
    void OnDestroy() { if (previousButton) previousButton.onClick.RemoveListener(Previous); if (nextButton) nextButton.onClick.RemoveListener(Next); if (Instance == this) Instance = null; }
    public bool TryOpen(Action callback)
    {
        ClearSession(); seen.Clear(); ready = true;
        bool result = Open(Topic.BasicControls, callback);
        if (!result) Debug.LogWarning("Startup tutorial could not open: check BasicControls sprites, Panel Root, Page Image and both buttons.", this);
        return result;
    }
    bool AppendTopic(Topic id, List<Sprite> valid)
    {
        if (seen.Contains(id.ToString()) || activeTopics.Contains(id)) return false;
        Sprite[] source = null;
        if (tutorialGroups != null) foreach (var group in tutorialGroups) if (group != null && group.tutorialId == id) { source = group.pages; break; }
        if ((source == null || source.Length == 0) && id == Topic.BasicControls) source = pages;
        if (source == null) return false;
        int start = valid.Count;
        foreach (var sprite in source) if (sprite != null) valid.Add(sprite);
        if (valid.Count == start) return false;
        activeTopics.Add(id);
        return true;
    }
    bool Open(Topic id, Action callback)
    {
        if (opened || !panelRoot || !pageImage || !previousButton || !nextButton) return false;
        activeTopics.Clear();
        var valid = new List<Sprite>();
        AppendTopic(id, valid);
        // Keep the introductory tutorial separate from the King's Quest callback.
        if (callback == null) while (queue.Count > 0) AppendTopic(queue.Dequeue(), valid);
        if (valid.Count == 0) return false;
        current = valid.ToArray(); completed = callback; index = 0; opened = true;
        panelRoot.transform.SetAsLastSibling(); panelRoot.SetActive(true); AudioManager.Instance?.PlaySFX("TutorialPanel_Open"); Refresh(); return true;
    }
    void AppendQueuedTopics()
    {
        if (!opened || completed != null || queue.Count == 0 || (DialogManager.instance != null && DialogManager.instance.TutorialDialogOpen)) return;
        var valid = new List<Sprite>(current);
        while (queue.Count > 0) AppendTopic(queue.Dequeue(), valid);
        if (valid.Count != current.Length) { current = valid.ToArray(); Refresh(); }
    }
    void LateUpdate()
    {
        if (opened) { AppendQueuedTopics(); return; }
        if (!ready || queue.Count == 0 || GameManager.instance == null || !GameManager.instance.PlayerTurn || GameManager.instance.HasPendingActions() || (DialogManager.instance != null && DialogManager.instance.TutorialDialogOpen)) return;
        while (queue.Count > 0) if (Open(queue.Dequeue(), null)) break;
    }
    public void Previous() { if (opened && index > 0) { index--; Refresh(); } }
    public void Next() { if (!opened) return; AppendQueuedTopics(); if (index + 1 < current.Length) { index++; Refresh(); return; } foreach (var id in activeTopics) seen.Add(id.ToString()); activeTopics.Clear(); opened = false; panelRoot.SetActive(false); AudioManager.Instance?.PlaySFX("TutorialPanel_Close"); var callback = completed; completed = null; callback?.Invoke(); }
    void Refresh() { pageImage.sprite = current[index]; pageImage.enabled = true; if (pageNumberText) pageNumberText.text = $"{index + 1} / {current.Length}"; previousButton.interactable = index > 0; }
}
