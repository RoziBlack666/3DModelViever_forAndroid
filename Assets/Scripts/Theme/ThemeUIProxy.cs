using UnityEngine;

public class ThemeUIProxy : MonoBehaviour
{
    public void SelectTheme(int index)
    {
        if (ThemeManager.Instance != null)
        {
            ThemeManager.Instance.SetThemeByIndex(index);
        }
        else
        {
            Debug.LogError("ThemeUIProxy: ThemeManager не найден!");
        }
    }
}