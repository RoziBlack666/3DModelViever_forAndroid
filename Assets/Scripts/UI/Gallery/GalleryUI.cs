using UnityEngine;
using UnityEngine.UI;

public class GalleryUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private GameObject butTrash;
    [SerializeField] private GameObject butPlay;
    [SerializeField] private GameObject butImport;
    [SerializeField] private GameObject butBack;

    private void Awake()
    {
        //  нопки всегда видимы.
        SetPreviewMode(false);
    }

    public void SetPreviewMode(bool enabled)
    {
        SetEnabledButTrash(enabled);
        SetEnabledButPlay(enabled);
    }

    public void SetEnabledButTrash(bool enabled)
    {
        SetButtonState(butTrash, enabled);
    }

    public void SetEnabledButPlay(bool enabled)
    {
        SetButtonState(butPlay, enabled);
    }

    private void SetButtonState(GameObject buttonObject, bool enabled)
    {
        if (buttonObject == null)
            return;

        Button button = buttonObject.GetComponent<Button>();

        if (button != null)
            button.interactable = enabled;
    }

    // —овместимость со старыми вызовами.
    public void setEnabledButTrash(bool enabled)
    {
        SetEnabledButTrash(enabled);
    }

    public void setEnabledButPlay(bool enabled)
    {
        SetEnabledButPlay(enabled);
    }
}
