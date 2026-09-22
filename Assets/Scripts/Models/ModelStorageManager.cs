using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ModelStorageManager : MonoBehaviour
{
    public static ModelStorageManager Instance { get; private set; }

    private const string ModelsFolderName = "Models";
    private const string DatabaseFileName = "ModelDatabase.json";

    private readonly List<ModelData> models =
        new List<ModelData>();

    public IReadOnlyList<ModelData> Models => models;

    private string ModelsFolderPath =>
        Path.Combine(
            Application.persistentDataPath,
            ModelsFolderName);

    private string DatabasePath =>
        Path.Combine(
            Application.persistentDataPath,
            DatabaseFileName);


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        InitializeStorage();
        LoadDatabase();
    }


    /// <summary>
    /// Создаёт необходимые папки.
    /// </summary>
    private void InitializeStorage()
    {
        if (!Directory.Exists(ModelsFolderPath))
        {
            Directory.CreateDirectory(ModelsFolderPath);
        }
    }


    /// <summary>
    /// Копирует выбранную пользователем модель
    /// во внутреннее хранилище приложения.
    /// </summary>
    public ModelData SaveModel(string sourceFilePath)
    {
        if (string.IsNullOrEmpty(sourceFilePath))
        {
            Debug.LogError(
                "ModelStorageManager: путь к файлу пуст.");

            return null;
        }

        if (!File.Exists(sourceFilePath))
        {
            Debug.LogError(
                $"ModelStorageManager: файл не найден: {sourceFilePath}");

            return null;
        }


        string fileName =
            Path.GetFileName(sourceFilePath);

        string extension =
            Path.GetExtension(sourceFilePath)
                .ToLowerInvariant();


        if (!IsSupportedExtension(extension))
        {
            Debug.LogError(
                $"Неподдерживаемый формат: {extension}");

            return null;
        }


        string modelName =
            Path.GetFileNameWithoutExtension(fileName);


        // Проверяем, не импортирована ли уже такая модель.
        ModelData existingModel = models.Find(
            model =>
                string.Equals(
                    model.fileName,
                    fileName,
                    StringComparison.OrdinalIgnoreCase));


        if (existingModel != null)
        {
            Debug.LogWarning(
                $"Модель уже существует: {fileName}");

            return existingModel;
        }


        string uniqueFileName =
            CreateUniqueFileName(fileName);

        string destinationPath =
            Path.Combine(
                ModelsFolderPath,
                uniqueFileName);


        try
        {
            File.Copy(
                sourceFilePath,
                destinationPath,
                false);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Ошибка копирования модели: {exception}");

            return null;
        }


        ModelData modelData =
            new ModelData(destinationPath);

        modelData.modelName = modelName;
        modelData.fileName = uniqueFileName;
        modelData.fileExtension = extension;
        modelData.filePath = destinationPath;


        models.Add(modelData);

        SaveDatabase();

        Debug.Log(
            $"Модель сохранена: {modelData.modelName}");

        return modelData;
    }


    /// <summary>
    /// Создаёт уникальное имя файла,
    /// если файл с таким названием уже существует.
    /// </summary>
    private string CreateUniqueFileName(string fileName)
    {
        string destinationPath =
            Path.Combine(
                ModelsFolderPath,
                fileName);


        if (!File.Exists(destinationPath))
        {
            return fileName;
        }


        string name =
            Path.GetFileNameWithoutExtension(fileName);

        string extension =
            Path.GetExtension(fileName);


        int number = 1;

        while (true)
        {
            string newFileName =
                $"{name}_{number}{extension}";

            destinationPath =
                Path.Combine(
                    ModelsFolderPath,
                    newFileName);


            if (!File.Exists(destinationPath))
            {
                return newFileName;
            }

            number++;
        }
    }


    /// <summary>
    /// Загружает базу моделей.
    /// </summary>
    public void LoadDatabase()
    {
        models.Clear();


        if (!File.Exists(DatabasePath))
        {
            Debug.Log(
                "ModelDatabase.json пока не существует.");

            return;
        }


        try
        {
            string json =
                File.ReadAllText(DatabasePath);


            ModelDatabase database =
                JsonUtility.FromJson<ModelDatabase>(json);


            if (database == null ||
                database.models == null)
            {
                return;
            }


            foreach (ModelData model in database.models)
            {
                if (File.Exists(model.filePath))
                {
                    models.Add(model);
                }
                else
                {
                    Debug.LogWarning(
                        $"Файл модели отсутствует: " +
                        $"{model.filePath}");
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Ошибка загрузки базы моделей: {exception}");
        }
    }


    /// <summary>
    /// Сохраняет базу моделей в JSON.
    /// </summary>
    public void SaveDatabase()
    {
        try
        {
            ModelDatabase database =
                new ModelDatabase();

            database.models =
                new List<ModelData>(models);


            string json =
                JsonUtility.ToJson(
                    database,
                    true);


            File.WriteAllText(
                DatabasePath,
                json);


            Debug.Log(
                "База моделей сохранена.");
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Ошибка сохранения базы моделей: {exception}");
        }
    }


    /// <summary>
    /// Удаляет модель из Gallery и хранилища.
    /// </summary>
    public bool DeleteModel(string id)
    {
        ModelData model =
            models.Find(
                item => item.id == id);


        if (model == null)
        {
            Debug.LogWarning(
                $"Модель с ID {id} не найдена.");

            return false;
        }


        try
        {
            if (File.Exists(model.filePath))
            {
                File.Delete(model.filePath);
            }


            if (!string.IsNullOrEmpty(model.previewPath) &&
                File.Exists(model.previewPath))
            {
                File.Delete(model.previewPath);
            }


            models.Remove(model);

            SaveDatabase();

            Debug.Log(
                $"Модель удалена: {model.modelName}");

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Ошибка удаления модели: {exception}");

            return false;
        }
    }


    /// <summary>
    /// Проверяет поддерживаемый формат.
    /// </summary>
    public bool IsSupportedExtension(string extension)
    {
        if (string.IsNullOrEmpty(extension))
        {
            return false;
        }

        extension =
            extension.ToLowerInvariant();

        return extension == ".obj" ||
               extension == ".stl" ||
               extension == ".fbx" ||
               extension == ".glb" ||
               extension == ".gltf";
    }


    [Serializable]
    private class ModelDatabase
    {
        public List<ModelData> models =
            new List<ModelData>();
    }
}
