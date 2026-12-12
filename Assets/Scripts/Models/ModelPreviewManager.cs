
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Создаёт и обновляет изображения-превью моделей.
/// </summary>
public class ModelPreviewManager : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    [Header("Preview Settings")]
    [SerializeField, Min(64)]
    private int previewResolutionWidth = 512;
    private int previewResolutionHight = 921;    

    [Header("Screenshot")]
    [SerializeField] private LayerMask previewCullingMask;

    private ModelData currentModel;
    private bool isCapturing;

    private RenderTexture renderTexture;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void OnDestroy()
    {
        ReleaseRenderTexture();
    }

    /// <summary>
    /// Устанавливает модель, для которой создаётся превью.
    /// Автоматически создаёт изображение, если его ещё нет.
    /// </summary>
    public void SetCurrentModel(ModelData model)
    {
        currentModel = model;

        if (currentModel == null)
            return;

        string previewPath =
            ModelStorageManager.Instance.GetPreviewAbsolutePath(currentModel);

        if (!string.IsNullOrEmpty(previewPath) &&
            File.Exists(previewPath))
        {
            Debug.Log("Превью уже существует: " + currentModel.modelName);
            return;
        }

        CapturePreview();
    }

    /// <summary>
    /// Принудительно создаёт новое превью.
    /// Используется кнопкой обновления изображения.
    /// </summary>
    public void CapturePreview()
    {
        if (currentModel == null)
        {
            Debug.LogWarning("ModelPreviewManager: модель не выбрана.");
            return;
        }

        if (isCapturing)
        {
            Debug.LogWarning("Создание превью уже выполняется.");
            return;
        }

        if (targetCamera == null)
        {
            Debug.LogError("ModelPreviewManager: камера не найдена.");
            return;
        }

        if (ModelStorageManager.Instance == null)
        {
            Debug.LogError("ModelStorageManager не найден.");
            return;
        }

        StartCoroutine(CaptureCoroutine());
    }


    private IEnumerator CaptureCoroutine()
    {
        isCapturing = true;

        // Сохраняем исходные настройки камеры.
        int previousCullingMask = targetCamera.cullingMask;
        RenderTexture previousTarget = targetCamera.targetTexture;
        RenderTexture previousActive = RenderTexture.active;

        Texture2D screenshot = null;

        try
        {
            CreateRenderTexture();

            // Настраиваем камеру для создания превью.
            targetCamera.targetTexture = renderTexture;
            targetCamera.cullingMask = previewCullingMask;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("Ошибка настройки камеры превью: " + exception);

            RestoreCamera(
                previousCullingMask,
                previousTarget,
                previousActive
            );

            isCapturing = false;
            yield break;
        }

        // Ожидаем завершения кадра.
        yield return new WaitForEndOfFrame();

        try
        {
            // Рендерим только выбранные слои.
            targetCamera.Render();

            RenderTexture.active = renderTexture;

            screenshot = new Texture2D(
                previewResolutionWidth,
                previewResolutionWidth,
                TextureFormat.RGB24,
                false
            );

            screenshot.ReadPixels(
                new Rect(0, 0, previewResolutionWidth, previewResolutionWidth),
                0,
                0
            );

            screenshot.Apply();

            byte[] imageBytes = screenshot.EncodeToPNG();

            bool saved = ModelStorageManager.Instance.SavePreview(
                currentModel.id,
                imageBytes
            );

            if (saved)
            {
                Debug.Log("Превью успешно сохранено: " + currentModel.modelName);
            }
            else
            {
                Debug.LogError("Не удалось сохранить превью модели.");
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogError("Ошибка создания превью: " + exception);
        }
        finally
        {
            RestoreCamera(
                previousCullingMask,
                previousTarget,
                previousActive
            );

            if (screenshot != null)
                Destroy(screenshot);

            isCapturing = false;
        }
    }

    // Восстанавливает исходные настройки камеры.
    private void RestoreCamera(
        int previousCullingMask,
        RenderTexture previousTarget,
        RenderTexture previousActive)
    {
        targetCamera.cullingMask = previousCullingMask;
        targetCamera.targetTexture = previousTarget;
        RenderTexture.active = previousActive;
    }


    private void CreateRenderTexture()
    {
        if (renderTexture != null &&
            renderTexture.width == previewResolutionWidth)
            return;

        ReleaseRenderTexture();

        renderTexture = new RenderTexture(
            previewResolutionWidth,
            previewResolutionWidth,
            24,
            RenderTextureFormat.ARGB32
        );

        renderTexture.Create();
    }

    private void ReleaseRenderTexture()
    {
        if (renderTexture == null)
            return;

        renderTexture.Release();
        Destroy(renderTexture);
        renderTexture = null;
    }
}
