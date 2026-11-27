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
    }

    /// Запускает выбор модели.
    public void StartImport()
    {
        string filePath = FilePickerService.PickModelFile();

        if (string.IsNullOrEmpty(filePath))
        {
            Debug.Log("Импорт отменён.");

            return;
        }

        ImportModel(filePath);
    }
    
    /// Начинает импорт указанного файла.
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

        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if (!FilePickerService.IsSupportedFile(filePath))
        {
            HandleImportError($"Формат {extension} не поддерживается.");

            return;
        }

        Debug.Log($"Начинаем импорт: {filePath}");

        /*
         * На этом этапе сохраняем исходный файл
         * в Application.persistentDataPath.
         */

        if (ModelStorageManager.Instance == null)
        {
            HandleImportError("ModelStorageManager не найден.");

            return;
        }

        ModelData modelData = ModelStorageManager.Instance.SaveModel(filePath);

        if (modelData == null)
        {
            HandleImportError("Не удалось сохранить модель.");

            return;
        }

        /*
         * Ищем подходящий импортёр.
         */

        IModelImporter importer = FindImporter(extension);

        if (importer == null)
        {
            HandleImportError($"Импортёр для {extension} " + $"ещё не подключён.\n\n" + $"Файл сохранён в:\n" + $"{modelData.filePath}");

            return;
        }

        /*
         * Реальный импорт GameObject
         * будет выполняться здесь.
         */

        ImportWithImporter(importer, modelData);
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
            GameObject model = await importer.ImportAsync(modelData.filePath);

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