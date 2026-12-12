using UnityEngine;
using UnityEngine.UI;

public class BuildingInformationPanel : MonoBehaviour
{
    [SerializeField] Image informationImage;

    public void Show(Sprite sprite)
    {
        if (informationImage == null)
        {
            Close();
            return;
        }
        informationImage.sprite = sprite;
        informationImage.enabled = sprite != null;
        gameObject.SetActive(sprite != null);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
}
