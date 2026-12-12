using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialPanel : MonoBehaviour
{
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Sprite[] pages;
    [SerializeField] private Image pageImage;
    [SerializeField] private TMP_Text pageNumberText;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    private int index;
    private bool opened;
    private Action completed;

    private void Awake()
    {
        if (previousButton != null) previousButton.onClick.AddListener(Previous);
        if (nextButton != null) nextButton.onClick.AddListener(Next);
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (previousButton != null) previousButton.onClick.RemoveListener(Previous);
        if (nextButton != null) nextButton.onClick.RemoveListener(Next);
    }

    public bool TryOpen(Action onCompleted)
    {
        if (opened) return true;
        if (panelRoot == null || pageImage == null || pages == null || pages.Length == 0 || nextButton == null || previousButton == null)
            return false;
        completed = onCompleted;
        index = 0;
        opened = true;
        panelRoot.SetActive(true);
        Refresh();
        return true;
    }

    public void Previous()
    {
        if (!opened || index == 0) return;
        index--;
        Refresh();
    }

    public void Next()
    {
        if (!opened) return;
        if (index < pages.Length - 1)
        {
            index++;
            Refresh();
            return;
        }
        opened = false;
        Action callback = completed;
        completed = null;
        panelRoot.SetActive(false);
        callback?.Invoke();
    }

    private void Refresh()
    {
        pageImage.sprite = pages[index];
        pageImage.enabled = pages[index] != null;
        if (pageNumberText != null) pageNumberText.text = $"{index + 1} / {pages.Length}";
        previousButton.interactable = index > 0;
    }
}
