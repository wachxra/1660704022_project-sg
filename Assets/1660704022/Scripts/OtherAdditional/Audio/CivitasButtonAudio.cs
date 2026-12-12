using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
[DisallowMultipleComponent]
public class CivitasButtonAudio : MonoBehaviour, IPointerEnterHandler
{
    private Button button;
    void Awake() { button = GetComponent<Button>(); if (button != null) button.onClick.AddListener(Click); }
    void OnDestroy() { if (button != null) button.onClick.RemoveListener(Click); }
    void Click() { AudioManager.Instance?.PlaySFX("UI_Click"); }
    public void OnPointerEnter(PointerEventData e) { if (button != null && button.IsInteractable()) AudioManager.Instance?.PlaySFX("UI_Hover"); }
}
