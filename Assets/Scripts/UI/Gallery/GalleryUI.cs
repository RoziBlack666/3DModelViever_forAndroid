using UnityEngine;
using UnityEngine.UI;

public class GalleryUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private GameObject butTrash;
    [SerializeField] private GameObject butPlay;
    [SerializeField] private GameObject butImport;
    [SerializeField] private GameObject butBack;

    [Header("ThemeUI")]
    [SerializeField] private ThemeUIElement imageTrash;
    [SerializeField] private ThemeUIElement imagePlay;

    [Header("ThemeController")]
    [SerializeField] private ThemeController themeController;

    private void Awake()
    {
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
        themeController.SetButtonEnabledOrDisabled(imageTrash, enabled);
    }

    public void SetEnabledButPlay(bool enabled)
    {
        SetButtonState(butPlay, enabled);
        themeController.SetButtonEnabledOrDisabled(imagePlay, enabled);
    }

    private void SetButtonState(GameObject buttonObject, bool enabled)
    {
        if (buttonObject == null)
            return;

        Button button = buttonObject.GetComponent<Button>();

        if (button != null)
            button.interactable = enabled;
    }

    // Совместимость со старыми вызовами.
    public void setenabledbuttrash(bool enabled)
    {
        setenabledbuttrash(enabled);
        themeController.SetButtonEnabledOrDisabled(imageTrash, enabled);
    }

    public void setenabledbutplay(bool enabled)
    {
        setenabledbutplay(enabled);
        themeController.SetButtonEnabledOrDisabled(imagePlay, enabled);
    }
}
