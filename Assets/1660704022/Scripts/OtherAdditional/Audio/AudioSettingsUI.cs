using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [SerializeField] private Slider overallSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;
    private void OnEnable()
    {
        Bind(overallSlider, AudioManager.Overall, AudioManager.SetOverall);
        Bind(bgmSlider, AudioManager.BGM, AudioManager.SetBGM);
        Bind(sfxSlider, AudioManager.SFX, AudioManager.SetSFX);
    }
    private void Bind(Slider slider, float value, UnityEngine.Events.UnityAction<float> callback)
    {
        if (slider == null) return;
        slider.minValue = 0f; slider.maxValue = 1f; slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(value); slider.onValueChanged.AddListener(callback);
    }
    private void OnDisable()
    {
        if (overallSlider != null) overallSlider.onValueChanged.RemoveListener(AudioManager.SetOverall);
        if (bgmSlider != null) bgmSlider.onValueChanged.RemoveListener(AudioManager.SetBGM);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(AudioManager.SetSFX);
        AudioManager.SaveVolumes();
    }
}
