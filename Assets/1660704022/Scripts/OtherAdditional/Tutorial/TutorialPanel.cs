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
    Topic topic;
    int index;
    bool opened, ready;
    Action completed;
    public static string[] Capture() { var result = new string[seen.Count]; seen.CopyTo(result); return result; }
    public static void ResetNewGame() { seen.Clear(); if (Instance != null) { Instance.queue.Clear(); Instance.ready = false; } }
    public static void Restore(string[] ids) { seen.Clear(); if (ids != null) foreach (var id in ids) seen.Add(id); if (Instance != null) { Instance.queue.Clear(); Instance.ready = true; } }
    public static void Request(Topic id) { if (Instance != null && Instance.ready && !seen.Contains(id.ToString()) && !Instance.queue.Contains(id) && !(Instance.opened && Instance.topic == id)) Instance.queue.Enqueue(id); }
    void Awake() { Instance = this; if (previousButton) previousButton.onClick.AddListener(Previous); if (nextButton) nextButton.onClick.AddListener(Next); if (panelRoot) panelRoot.SetActive(false); }
    void OnDestroy() { if (previousButton) previousButton.onClick.RemoveListener(Previous); if (nextButton) nextButton.onClick.RemoveListener(Next); if (Instance == this) Instance = null; }
    public bool TryOpen(Action callback) { ready = true; return Open(Topic.BasicControls, callback); }
    bool Open(Topic id, Action callback)
    {
        if (opened || seen.Contains(id.ToString()) || !panelRoot || !pageImage || !previousButton || !nextButton) return false;
        Sprite[] source = null;
        if (tutorialGroups != null) foreach (var group in tutorialGroups) if (group != null && group.tutorialId == id) { source = group.pages; break; }
        if ((source == null || source.Length == 0) && id == Topic.BasicControls) source = pages;
        if (source == null) return false;
        var valid = new List<Sprite>(); foreach (var sprite in source) if (sprite != null) valid.Add(sprite);
        if (valid.Count == 0) return false;
        current = valid.ToArray(); topic = id; completed = callback; index = 0; opened = true;
        panelRoot.transform.SetAsLastSibling(); panelRoot.SetActive(true); Refresh(); return true;
    }
    void LateUpdate()
    {
        if (!ready || opened || queue.Count == 0 || GameManager.instance == null || !GameManager.instance.PlayerTurn || GameManager.instance.HasPendingActions() || (DialogManager.instance != null && DialogManager.instance.TutorialDialogOpen)) return;
        while (queue.Count > 0) if (Open(queue.Dequeue(), null)) break;
    }
    public void Previous() { if (opened && index > 0) { index--; Refresh(); } }
    public void Next() { if (!opened) return; if (index + 1 < current.Length) { index++; Refresh(); return; } seen.Add(topic.ToString()); opened = false; panelRoot.SetActive(false); var callback = completed; completed = null; callback?.Invoke(); }
    void Refresh() { pageImage.sprite = current[index]; pageImage.enabled = true; if (pageNumberText) pageNumberText.text = $"{index + 1} / {current.Length}"; previousButton.interactable = index > 0; }
}
