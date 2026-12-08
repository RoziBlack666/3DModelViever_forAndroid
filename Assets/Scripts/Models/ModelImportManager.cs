using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ModelImportManager : MonoBehaviour
{
    public static ModelImportManager Instance { get; private set; }

    private readonly List<IModelImporter> importers = new List<IModelImporter>();

    /// Вызывается после успешного импорта модели.
    public event Action<GameObject, ModelData> ModelImported;
    /// Вызывается при ошибке импорта.
    public event Action<string> ImportFailed;


    // Модель добавлена в хранилище и готова к отображению в Gallery.
    public event Action<ModelData> ModelAdded;
    // Модель действительно загружена в Viewer.
    public event Action<GameObject, ModelData> ModelLoaded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
        RegisterImporters();
    }

    /// Регистрирует импортёры форматов.
    private void RegisterImporters()
    {
        /*
         * Пока классы импортёров ещё не создаём.
         *
         * На следующих этапах сюда добавим:
         *
         * importers.Add(new OBJImporter());
         * importers.Add(new STLImporter());
         * importers.Add(new FBXImporter());
         * importers.Add(new GltfImporter());
         */
        importers.Clear();
        importers.Add(new OBJImporter());
    }

    /// Запускает выбор модели.    
    public void StartImport()
    {
        FilePickerService.PickModelFile(filePath =>
        {
            if (string.IsNullOrEmpty(filePath))
            {
                Debug.Log("Импорт отменён.");
                return;
            }

            ImportModel(filePath);
        });
    }


    /// Начинает импорт указанного файла.
    //public void ImportModel(string filePath)
    //{
    //    if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
    //    {
    //        HandleImportError("Файл модели не найден.");
    //        return;
    //    }

    //    string extension = Path.GetExtension(filePath).ToLowerInvariant();

    //    if (!FilePickerService.IsSupportedFile(filePath))
    //    {
    //        HandleImportError($"Формат {extension} не поддерживается.");
    //        return;
    //    }

    //    if (ModelStorageManager.Instance == null)
    //    {
    //        HandleImportError("ModelStorageManager не найден.");
    //        return;
    //    }

    //    // Только сохраняем модель и её зависимости.
    //    ModelData modelData =
    //        ModelStorageManager.Instance.SaveModel(filePath);

    //    if (modelData == null)
    //    {
    //        HandleImportError("Не удалось сохранить модель.");
    //        return;
    //    }

    //    Debug.Log($"Модель добавлена в галерею: {modelData.modelName}");

    //    // Уведомляем GalleryController.
    //    ModelAdded?.Invoke(modelData);
    //}

    public void ImportModel(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            HandleImportError("Путь к файлу пуст.");
            return;
        }

        if (!File.Exists(filePath))
        {
            HandleImportError($"Файл не найден:\n{filePath}");
            return;
        }

        if (!FilePickerService.IsSupportedFile(filePath))
        {
            HandleImportError($"Формат {Path.GetExtension(filePath)} не поддерживается.");
            return;
        }

        if (ModelStorageManager.Instance == null)
        {
            HandleImportError("ModelStorageManager не найден.");
            return;
        }

        // Сохраняем модель и её зависимости.
        ModelData modelData = ModelStorageManager.Instance.SaveModel(filePath);

        if (modelData == null)
        {
            HandleImportError("Не удалось сохранить модель.");
            return;
        }

        // Уведомляем GalleryController о новой модели.
        ModelAdded?.Invoke(modelData);

        Debug.Log($"Модель добавлена в галерею: {modelData.modelName}");
    }


    public async void LoadModelForViewer(ModelData modelData)
    {
        if (modelData == null)
        {
            HandleImportError("Модель не выбрана.");
            return;
        }

        string extension = modelData.fileExtension;

        IModelImporter importer = FindImporter(extension);

        if (importer == null)
        {
            HandleImportError(
                $"Импортёр для {extension} не найден.");
            return;
        }

        try
        {
            string path =
                ModelStorageManager.Instance.GetModelAbsolutePath(modelData);

            GameObject model = await importer.ImportAsync(path);

            if (model == null)
            {
                HandleImportError("Не удалось загрузить модель.");
                return;
            }

            model.name = modelData.modelName;

            ModelLoaded?.Invoke(model, modelData);
        }
        catch (Exception exception)
        {
            HandleImportError(
                "Ошибка загрузки модели: " + exception.Message);
        }
    }


    /// Ищет импортёр по расширению.
    private IModelImporter FindImporter(string extension)
    {
        foreach (IModelImporter importer in importers)
        {
            if (importer.CanImport(extension))
            {
                return importer;
            }
        }

        return null;
    }

    /// Выполняет импорт через найденный импортёр.
    private async void ImportWithImporter(IModelImporter importer, ModelData modelData)
    {
        try
        {
            string absoluteModelPath = ModelStorageManager.Instance.GetModelAbsolutePath(modelData);
            GameObject model = await importer.ImportAsync(absoluteModelPath);

            if (model == null)
            {
                HandleImportError("Импортёр не вернул GameObject.");

                return;
            }

            /*
             * Название GameObject совпадает
             * с названием файла без расширения.
             */

            model.name = modelData.modelName;

            Debug.Log($"Модель импортирована: " + $"{modelData.modelName}");

            ModelImported?.Invoke(model, modelData);
        }
        catch (Exception exception)
        {
            HandleImportError($"Ошибка импорта:\n{exception.Message}");
        }
    }

    /// Обрабатывает ошибку импорта.
    private void HandleImportError(string message)
    {
        Debug.LogError($"ModelImportManager: {message}");

        ImportFailed?.Invoke(message);
    }
}