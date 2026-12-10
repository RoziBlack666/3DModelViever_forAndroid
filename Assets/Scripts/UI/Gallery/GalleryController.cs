using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class GalleryController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GalleryUI galleryUI;

    [Header("Gallery")]
    [SerializeField] private Transform cardsContainer;
    [SerializeField] private GameObject modelCardPrefab;

    [Header("Preview")]
    [SerializeField] private GalleryPreviewController previewController;
    [SerializeField] private GallerySwipeController swipeController;

    [Header("Scene")]
    [SerializeField] private SceneController sceneController;

    [Header("Deletion")]
    [SerializeField] private CardShatterEffect shatterEffect;

    private bool isDeleting;

    // ID модели -> карточка.
    private readonly Dictionary<string, GameObject> modelCards = new Dictionary<string, GameObject>();


    private void OnEnable()
    {
        SubscribeToImportEvents();
    }
    private void OnDisable()
    {
        UnsubscribeFromImportEvents();
    }
    private void Start()
    {
        Initialize();
        SubscribeToImportEvents();
        LoadAllModels();
    }
    private void Update()
    {
        // Аппаратная кнопка Back на Android.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleBackButton();
        }
    }

    private void Initialize()
    {
        if (galleryUI == null || cardsContainer == null || modelCardPrefab == null || previewController == null)
        {
            Debug.LogError("GalleryController: Не назначены необходимые компоненты.");

            return;
        }
        if (previewController == null)
        {
            Debug.LogError("GalleryController: PreviewController не назначен!");
            return;
        }
        if (swipeController == null)
        {
            Debug.LogError("GalleryController: SwipeController не назначен!");
            return;
        }

        swipeController.Initialize(previewController);

        // Подключаем обработчик свайпов.
        if (swipeController != null)
        {
            swipeController.Initialize(previewController);
        }

        // Начальное состояние интерфейса.
        galleryUI.SetPreviewMode(false);

        previewController.ClearItems();

    }

    // Возврат из предпросмотра.
    public void ClosePreview()
    {
        if (previewController == null)
            return;

        previewController.Close();

        galleryUI.SetPreviewMode(false);
    }
    // Переход в главное меню.
    public void OnClickButBack()
    {
        if (previewController != null &&
            previewController.IsOpened)
        {
            ClosePreview();
            return;
        }

        if (sceneController != null)
            sceneController.OpenMainScene();
    }

    // Открытие выбранной модели в Viewer.
    public void OnClickButPlay()
    {
        if (isDeleting)
            return;
        if (previewController == null || !previewController.IsOpened)
        {
            Debug.LogWarning("Сначала необходимо выбрать модель.");
            return;
        }
        if (ModelStorageManager.Instance == null)
        {
            Debug.LogError("ModelStorageManager не найден.");
            return;
        }

        RectTransform currentCard = previewController.GetCurrentItem();

        if (currentCard == null)
        {
            Debug.LogError("Не удалось получить выбранную карточку.");
            return;
        }

        const string prefix = "Model_";

        if (!currentCard.gameObject.name.StartsWith(prefix))
        {
            Debug.LogError("Не удалось определить ID модели.");
            return;
        }

        string modelId = currentCard.gameObject.name.Substring(prefix.Length);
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
            Debug.LogError("Выбранная модель отсутствует в хранилище.");
            return;
        }

        ViewerLaunchData.SetModel(selectedModel.id);

        if (sceneController != null)
        {
            sceneController.OpenViewer();
        }
        else
        {
            Debug.LogError("SceneController не назначен.");
            ViewerLaunchData.Clear();
        }
    }

    // Обработка нажатия кнопки удаления.
    public void OnClickButTrash()
    {
        if (isDeleting)
            return;
        if (previewController == null || !previewController.IsOpened)
        {
            Debug.LogWarning("Сначала необходимо открыть модель.");
            return;
        }

        RectTransform currentCard = previewController.GetCurrentItem();

        if (currentCard == null)
            return;

        // Получаем ID из имени карточки: Model_ID.
        const string prefix = "Model_";

        if (!currentCard.gameObject.name.StartsWith(prefix))
        {
            Debug.LogError("Не удалось определить ID модели.");
            return;
        }

        string modelId = currentCard.gameObject.name.Substring(prefix.Length);
        isDeleting = true;

        if (shatterEffect == null)
        {
            FinishDeletion(modelId);
            return;
        }
        shatterEffect.Play(currentCard, () =>
        {
            FinishDeletion(modelId);
        });
    }

    // Завершение удаления модели после анимации.
    private void FinishDeletion(string modelId)
    {
        if (ModelStorageManager.Instance == null)
        {
            Debug.LogError("ModelStorageManager не найден.");
            isDeleting = false;
            return;
        }

        bool deleted = ModelStorageManager.Instance.DeleteModel(modelId);

        if (!deleted)
        {
            Debug.LogError("Не удалось удалить модель: " + modelId);

            RectTransform currentCard = previewController.GetCurrentItem();

            if (currentCard != null)
                currentCard.gameObject.SetActive(true);

            isDeleting = false;
            return;
        }

        if (modelCards.TryGetValue(modelId, out GameObject card))
            modelCards.Remove(modelId);

        bool hasRemainingModels = previewController.RemoveCurrentItemAfterDeletion();
        galleryUI.SetPreviewMode(hasRemainingModels);
        Debug.Log("Модель успешно удалена: " + modelId);

        isDeleting = false;
    }
    // Обработка аппаратной кнопки Back.
    private void HandleBackButton()
    {
        if (previewController != null &&
            previewController.IsOpened)
        {
            ClosePreview();
        }
        else
        {
            OnClickButBack();
        }
    }
    // Подписка на события импорта.
    private void SubscribeToImportEvents()
    {
        if (ModelImportManager.Instance != null)
        {
            ModelImportManager.Instance.ModelAdded -= OnModelAdded;
            ModelImportManager.Instance.ModelAdded += OnModelAdded;
        }
    }
    private void UnsubscribeFromImportEvents()
    {
        if (ModelImportManager.Instance != null)
        {
            ModelImportManager.Instance.ModelAdded -= OnModelAdded;
        }
    }
    // Загрузка всех сохранённых моделей.
    private void LoadAllModels()
    {
        if (ModelStorageManager.Instance == null)
        {
            Debug.LogError(
                "GalleryController: ModelStorageManager не найден."
            );

            return;
        }

        IReadOnlyList<ModelData> models =
            ModelStorageManager.Instance.Models;

        foreach (ModelData model in models)
        {
            CreateModelCard(model);
        }

        Debug.Log(
            $"Gallery: загружено карточек: {modelCards.Count}"
        );
    }
    // Обработка импорта новой модели.
    private void OnModelAdded(ModelData modelData)
    {
        if (modelData == null)
            return;

        CreateModelCard(modelData);
    }
    // Создание карточки модели.
    private void CreateModelCard(ModelData modelData)
    {
        if (modelData == null ||
            string.IsNullOrEmpty(modelData.id))
            return;

        if (modelCards.ContainsKey(modelData.id))
            return;

        if (cardsContainer == null || modelCardPrefab == null)
            return;

        GameObject card = Instantiate(
            modelCardPrefab,
            cardsContainer
        );

        card.name = "Model_" + modelData.id;

        Transform nameTransform = card.transform.Find("Name");
        Transform imageTransform = card.transform.Find("Image");

        if (nameTransform == null || imageTransform == null)
        {
            Debug.LogError(
                "Model prefab: не найдены Name или Image."
            );

            Destroy(card);
            return;
        }

        Text nameText = nameTransform.GetComponent<Text>();
        Image previewImage = imageTransform.GetComponent<Image>();

        if (nameText == null || previewImage == null)
        {
            Debug.LogError(
                "Model prefab: отсутствует Text или Image."
            );

            Destroy(card);
            return;
        }

        nameText.text = modelData.modelName;

        LoadPreview(modelData, previewImage);

        // Регистрируем карточку в контроллере предпросмотра.
        RectTransform cardRect = card.GetComponent<RectTransform>();

        if (previewController != null && cardRect != null)
        {
            int index = previewController.RegisterItem(cardRect);

            // Назначаем обработчик нажатия.
            Button cardButton = card.GetComponent<Button>();

            if (cardButton == null)
            {
                cardButton = card.GetComponentInChildren<Button>();
            }

            if (cardButton != null)
            {
                cardButton.onClick.AddListener(() =>
                {
                    OpenPreview(index);
                });
            }
            else
            {
                Debug.LogWarning(
                    $"У карточки {modelData.modelName} нет Button."
                );
            }
        }

        modelCards.Add(modelData.id, card);
    }
    // Открытие выбранной модели.
    private void OpenPreview(int index)
    {
        if (previewController == null)
            return;

        previewController.Open(index);

        if (previewController.IsOpened)
        {
            galleryUI.SetPreviewMode(true);
        }
    }
    // Загрузка изображения превью.
    private void LoadPreview(ModelData modelData, Image targetImage)
    {
        if (string.IsNullOrEmpty(modelData.previewPath))
            return;
        if (ModelStorageManager.Instance == null)
            return;

        string previewPath = ModelStorageManager.Instance.GetPreviewAbsolutePath(modelData);

        if (string.IsNullOrEmpty(previewPath) || !File.Exists(previewPath))
            return;

        byte[] imageBytes = File.ReadAllBytes(previewPath);
        Texture2D texture = new Texture2D(2, 2);

        if (!texture.LoadImage(imageBytes))
        {
            Destroy(texture);
            Debug.LogWarning($"Не удалось загрузить превью: {modelData.modelName}");

            return;
        }

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));

        targetImage.sprite = sprite;
        targetImage.preserveAspect = true;
    }
    // Удаление всех карточек.
    private void ClearGallery()
    {
        foreach (GameObject card in modelCards.Values)
        {
            if (card != null)
                Destroy(card);
        }

        modelCards.Clear();

        if (previewController != null)
            previewController.ClearItems();
    }
}
