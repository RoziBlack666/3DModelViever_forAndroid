using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ModelImportManager : MonoBehaviour
{
    //[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    //private static void CreateInstanceBeforeSceneLoad()
    //{
    //    if (Instance != null)
    //        return;

    //    GameObject managerObject = new GameObject("ModelImportManager");

    //    managerObject.AddComponent<ModelImportManager>();
    //}
   

    public static ModelImportManager Instance { get; private set; }
    private readonly List<IModelImporter> importers = new List<IModelImporter>
    {
        new STLImporter(),
        new OBJImporter(),
        new FBXImporter(),
        new GltfImporter()
    };


    // Вызывается после успешного импорта модели.
    public event Action<GameObject, ModelData> ModelImported;
    // Вызывается при ошибке импорта.
    public event Action<string> ImportFailed;
    // Модель добавлена в хранилище и готова к отображению в Gallery.
    public event Action<ModelData> ModelAdded;
    // Модель действительно загружена в Viewer.
    public event Action<GameObject, ModelData> ModelLoaded;


    // Запускает выбор модели.    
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
    // Начинает импорт указанного файла.    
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
        if (ModelStorageManager.Instance == null)
        {
            HandleImportError("ModelStorageManager не найден.");
            return;
        }

        IModelImporter importer = FindImporter(modelData.fileExtension);

        if (importer == null)
        {
            HandleImportError($"Импортёр для {modelData.fileExtension} не найден.");
            return;
        }

        try
        {
            string path = ModelStorageManager.Instance.GetModelAbsolutePath(modelData);

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                HandleImportError("Файл модели не найден.");
                return;
            }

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
            HandleImportError("Ошибка загрузки модели: " + exception.Message);
        }
    }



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
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


    // Регистрирует импортёры форматов.
    private void RegisterImporters()
    {
        importers.Clear();

        importers.Add(new STLImporter());
        importers.Add(new FBXImporter());
        importers.Add(new GltfImporter());
        importers.Add(new OBJImporter());
    }    
    // Ищет импортёр по расширению.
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
    // Выполняет импорт через найденный импортёр.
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

            model.name = modelData.modelName;

            Debug.Log($"Модель импортирована: " + $"{modelData.modelName}");

            ModelImported?.Invoke(model, modelData);
        }
        catch (Exception exception)
        {
            HandleImportError($"Ошибка импорта:\n{exception.Message}");
        }
    }
    // Обрабатывает ошибку импорта.
    private void HandleImportError(string message)
    {
        Debug.LogError($"ModelImportManager: {message}");

        ImportFailed?.Invoke(message);
    }
}