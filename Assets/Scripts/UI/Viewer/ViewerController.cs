using UnityEngine;
using UnityEngine.UIElements;

public class ViewerController : MonoBehaviour
{
    [Header("Model")]
    [SerializeField] private Transform modelContainer;

    [Header("Camera")]
    [SerializeField] private ViewerCameraFitter cameraFitter;
    [SerializeField] private CameraController cameraController;

    [Header("Scene")]
    [SerializeField] private SceneController sceneController;

    [Header("Preview")]
    [SerializeField] private ModelPreviewManager previewManager;

    private GameObject currentModel;

    private void Start()
    {
        InitializeViewer();
    }
    private void OnEnable()
    {
        SubscribeEvents();
    }
    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    public void OnClickButBack()
    {
        if (sceneController != null)
            sceneController.OpenGallery();
    }
    private void InitializeViewer()
    {
        if (ModelImportManager.Instance == null)
        {
            Debug.LogError("ModelImportManager не найден.");
            return;
        }
        if (ModelStorageManager.Instance == null)
        {
            Debug.LogError("ModelStorageManager не найден.");
            return;
        }
        if (modelContainer == null || cameraFitter == null)
        {
            Debug.LogError("ViewerController: не назначены компоненты.");
            return;
        }
        if (cameraController == null && Camera.main != null)
        {
            cameraController = Camera.main.GetComponent<CameraController>();
        }
        if (cameraController == null)
        {
            Debug.LogError("ViewerController: CameraController не найден.");

            return;
        }
        if (previewManager == null)
        {
            previewManager = GetComponent<ModelPreviewManager>();
        }

        if (previewManager == null)
        {
            Debug.LogError("ViewerController: ModelPreviewManager не найден.");
            return;
        }

        string modelId = ViewerLaunchData.ConsumeModelId();

        if (string.IsNullOrEmpty(modelId))
        {
            Debug.LogWarning("Не выбрана модель для просмотра.");
            return;
        }

        ModelData selectedModel = null;

        foreach (ModelData model in ModelStorageManager.Instance.Models)
        {
            if (model.id == modelId)
            {
                selectedModel = model;
                break;
            }
        }

        if (selectedModel == null)
        {
            Debug.LogError("Модель не найдена в хранилище.");
            return;
        }

        ModelImportManager.Instance.LoadModelForViewer(selectedModel);
    }
     
    private void SubscribeEvents()
    {
        if (ModelImportManager.Instance != null)
        {
            ModelImportManager.Instance.ModelLoaded -= OnModelLoaded;
            ModelImportManager.Instance.ModelLoaded += OnModelLoaded;

            ModelImportManager.Instance.ImportFailed -= OnImportFailed;
            ModelImportManager.Instance.ImportFailed += OnImportFailed;
        }
    }

    private void UnsubscribeEvents()
    {
        if (ModelImportManager.Instance != null)
        {
            ModelImportManager.Instance.ModelLoaded -= OnModelLoaded;
            ModelImportManager.Instance.ImportFailed -= OnImportFailed;
        }
    }

    private void OnModelLoaded(GameObject model, ModelData data)
    {
        if (model == null)
            return;
        if (currentModel != null)
            Destroy(currentModel);

        currentModel = model;

        currentModel.transform.SetParent(modelContainer, false);
        SetLayerRecursively(currentModel, LayerMask.NameToLayer("Model"));
        currentModel.transform.localPosition = Vector3.zero;
        currentModel.transform.localRotation = Quaternion.identity;
        currentModel.transform.localScale = Vector3.one;

        currentModel.SetActive(true);

        // Настраиваем положение камеры.
        cameraFitter.FitModel(currentModel);

        // Передаём модель контроллеру камеры.
        cameraController.SetTarget(currentModel);

        // Передаём данные модели менеджеру превью.
        if (previewManager != null)
        {
            previewManager.SetCurrentModel(data);
        }
        else
        {
            Debug.LogError("ModelPreviewManager не назначен.");
        }

        Debug.Log("Viewer: модель открыта — " + data.modelName);
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null || layer < 0)
            return;

        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    private void OnImportFailed(string message)
    {
        Debug.LogError("Viewer: " + message);
    }
}
