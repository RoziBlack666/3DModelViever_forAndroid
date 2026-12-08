using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class GalleryController : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GalleryUI galleryUI;

    [Header("Gallery")]
    [SerializeField] private Transform cardsContainer;
    [SerializeField] private GameObject modelCardPrefab;

    [Header("Scene")]
    [SerializeField] private SceneController sceneController;

    // Созданные карточки: ID модели -> объект карточки.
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

        // Повторная подписка после Awake всех объектов сцены.
        SubscribeToImportEvents();

        // Загружаем существующие модели из базы.
        LoadAllModels();
    }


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

    private void Initialize()
    {
        if (galleryUI == null)
        {
            Debug.LogError("GalleryController: GalleryUI не назначен.");
            return;
        }

        if (cardsContainer == null)
        {
            Debug.LogError("GalleryController: Cards Container не назначен.");
            return;
        }

        if (modelCardPrefab == null)
        {
            Debug.LogError("GalleryController: Model Card Prefab не назначен.");
            return;
        }

        galleryUI.setEnabledButPlay(false);
        galleryUI.setEnabledButTrash(false);
    }

    // Загрузка всех моделей из базы данных.
    private void LoadAllModels()
    {
        if (ModelStorageManager.Instance == null)
        {
            Debug.LogError("GalleryController: ModelStorageManager не найден.");
            return;
        }

        IReadOnlyList<ModelData> models = ModelStorageManager.Instance.Models;

        foreach (ModelData model in models)
        {
            CreateModelCard(model);
        }

        Debug.Log($"Gallery: загружено карточек: {modelCards.Count}");
    }

    // Вызывается только после импорта новой модели.
    private void OnModelAdded(ModelData modelData)
    {
        //if (modelData == null)
        //    return;

        //// Создаём только одну карточку.
        //CreateModelCard(modelData);

        //Debug.Log($"Gallery: добавлена карточка: {modelData.modelName}");


        Debug.Log("GalleryController: получено событие ModelAdded.");

        if (modelData == null)
        {
            Debug.LogError("GalleryController: ModelData равен null.");
            return;
        }

        CreateModelCard(modelData);

        Debug.Log(
            $"GalleryController: карточка создана для {modelData.modelName}. " +
            $"Всего карточек: {modelCards.Count}"
        );
    }

    // Создание одной карточки.
    private void CreateModelCard(ModelData modelData)
    {
        if (modelData == null || string.IsNullOrEmpty(modelData.id))
            return;

        // Не допускаем появления дубликатов.
        if (modelCards.ContainsKey(modelData.id))
            return;

        if (cardsContainer == null || modelCardPrefab == null)
            return;

        GameObject card = Instantiate(
            modelCardPrefab,
            cardsContainer
        );

        card.name = "Model_" + modelData.id;

        // Получаем дочерние элементы существующего prefab.
        Transform nameTransform = card.transform.Find("Name");
        Transform imageTransform = card.transform.Find("Image");

        if (nameTransform == null)
        {
            Debug.LogError("Model prefab: не найден объект Name.");
            Destroy(card);
            return;
        }

        if (imageTransform == null)
        {
            Debug.LogError("Model prefab: не найден объект Image.");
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

        // Название файла без расширения.
        nameText.text = modelData.modelName;

        // Загружаем существующее превью, если оно есть.
        LoadPreview(modelData, previewImage);

        modelCards.Add(modelData.id, card);
    }

    // Загрузка изображения из хранилища.
    private void LoadPreview(ModelData modelData, Image targetImage)
    {
        if (string.IsNullOrEmpty(modelData.previewPath))
            return;

        if (ModelStorageManager.Instance == null)
            return;

        string previewPath =
            ModelStorageManager.Instance.GetPreviewAbsolutePath(modelData);

        if (string.IsNullOrEmpty(previewPath) ||
            !File.Exists(previewPath))
        {
            return;
        }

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

    // Удаление всех карточек перед повторной загрузкой.
    private void ClearGallery()
    {
        foreach (GameObject card in modelCards.Values)
        {
            if (card != null)
                Destroy(card);
        }

        modelCards.Clear();
    }

    public void onClickButBack()
    {
        if (sceneController != null)
            sceneController.OpenMainScene();
    }
}
