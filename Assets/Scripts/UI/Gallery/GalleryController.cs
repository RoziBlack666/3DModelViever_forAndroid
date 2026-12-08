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
            Debug.LogError(
                "GalleryController: Не назначены необходимые компоненты."
            );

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
            onClickButBack();
        }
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
    public void onClickButBack()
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
    private void LoadPreview(
        ModelData modelData,
        Image targetImage)
    {
        if (string.IsNullOrEmpty(modelData.previewPath))
            return;

        if (ModelStorageManager.Instance == null)
            return;

        string previewPath =
            ModelStorageManager.Instance.GetPreviewAbsolutePath(modelData);

        if (string.IsNullOrEmpty(previewPath) ||
            !File.Exists(previewPath))
            return;

        byte[] imageBytes = File.ReadAllBytes(previewPath);

        Texture2D texture = new Texture2D(2, 2);

        if (!texture.LoadImage(imageBytes))
        {
            Destroy(texture);

            Debug.LogWarning(
                $"Не удалось загрузить превью: {modelData.modelName}"
            );

            return;
        }

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );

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
