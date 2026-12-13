using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;


// Единственная точка доступа к файловому хранилищу моделей.
// Все пути в ModelData хранятся относительно Application.persistentDataPath.
public class ModelStorageManager : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateInstanceBeforeSceneLoad()
    {
        if (Instance != null)
            return;

        GameObject managerObject = new GameObject("ModelStorageManager");

        managerObject.AddComponent<ModelStorageManager>();
    }

    public static ModelStorageManager Instance { get; private set; }
    public IReadOnlyList<ModelData> Models => models;


    private const string ModelsFolderName = "Models";
    private const string PreviewsFolderName = "Previews";
    private const string DatabaseFileName = "ModelDatabase.json";
    private const string TestModelsFolderName = "TestModels";


    private readonly List<ModelData> models = new List<ModelData>();
    

    private string StorageRoot => Application.persistentDataPath;
    private string ModelsFolderPath => Path.Combine(StorageRoot, ModelsFolderName);
    private string PreviewsFolderPath => Path.Combine(StorageRoot, PreviewsFolderName);
    private string DatabasePath => Path.Combine(StorageRoot, DatabaseFileName);
    private string TestModelsFolderPath => Path.Combine(Application.streamingAssetsPath, TestModelsFolderName);


    [Serializable]
    private class ModelDatabase
    {
        public List<ModelData> models = new List<ModelData>();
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

        InitializeStorage();
        LoadDatabase();
        CheckStorageIntegrity();        
    }
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


    // Копирует модель и обнаруженные внешние зависимости в отдельную папку.
    // Поддерживаются OBJ/MTL, glTF JSON, GLB JSON chunk и ASCII FBX references.
    public ModelData SaveModel(string sourceFilePath)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            Debug.LogError("ModelStorageManager: путь к файлу пуст.");
            return null;
        }

        string sourcePath;

        try 
        { 
            sourcePath = Path.GetFullPath(sourceFilePath); 
        }
        catch (Exception e)
        {
            Debug.LogError("Некорректный путь к модели: " + e.Message);
            return null;
        }

        if (!File.Exists(sourcePath))
        {
            Debug.LogError("Файл модели не найден: " + sourcePath);
            return null;
        }

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();

        if (!IsSupportedExtension(extension))
        {
            Debug.LogError("Неподдерживаемый формат: " + extension);
            return null;
        }

        // Не создаём вторую запись для уже импортированного файла с таким именем.
        ModelData existing = models.Find(m => string.Equals(m.fileName, Path.GetFileName(sourcePath), StringComparison.OrdinalIgnoreCase));

        if (existing != null && ModelFileExists(existing))
        {
            Debug.LogWarning("Модель уже находится в хранилище: " + existing.modelName);
            return existing;
        }

        string id = Guid.NewGuid().ToString("N");
        string relativeModelDirectory = ModelsFolderName + "/" + id;
        string destinationDirectory = Path.Combine(ModelsFolderPath, id);
        string temporaryDirectory = destinationDirectory + ".importing";

        try
        {
            if (Directory.Exists(temporaryDirectory))
                Directory.Delete(temporaryDirectory, true);
            Directory.CreateDirectory(temporaryDirectory);

            string sourceRoot = Path.GetDirectoryName(sourcePath);
            string relativeMainFile = Path.GetFileName(sourcePath);
            string destinationMainPath = Path.Combine(temporaryDirectory, relativeMainFile);

            File.Copy(sourcePath, destinationMainPath, true);

            List<string> copiedDependencies = CopyDependencies(sourcePath, sourceRoot, temporaryDirectory);

            if (Directory.Exists(destinationDirectory))
                Directory.Delete(destinationDirectory, true);
            Directory.Move(temporaryDirectory, destinationDirectory);

            ModelData data = new ModelData();

            data.id = id;
            data.modelName = Path.GetFileNameWithoutExtension(sourcePath);
            data.fileName = Path.GetFileName(sourcePath);
            data.fileExtension = extension;
            data.filePath = NormalizeRelativePath(Path.Combine(relativeModelDirectory, relativeMainFile));
            data.previewPath = string.Empty;
            data.dependencyPaths = new List<string>();

            foreach (string dependency in copiedDependencies)
                data.dependencyPaths.Add(NormalizeRelativePath(Path.Combine(relativeModelDirectory, dependency)));

            models.Add(data);
            SaveDatabase();

            Debug.Log("Модель и зависимости сохранены: " + data.modelName);
            return data;
        }
        catch (Exception exception)
        {
            try
            {
                if (Directory.Exists(temporaryDirectory))
                    Directory.Delete(temporaryDirectory, true);
                if (Directory.Exists(destinationDirectory) && !models.Exists(m => m.id == id))
                    Directory.Delete(destinationDirectory, true);
            }
            catch (Exception cleanupException)
            {
                Debug.LogWarning("Не удалось очистить временные файлы импорта: " + cleanupException.Message);
            }

            Debug.LogError("Ошибка сохранения модели и зависимостей: " + exception);
            return null;
        }
    }
    // Возвращает абсолютный путь к основному файлу
    public string GetModelAbsolutePath(ModelData model)
    {
        return model == null ? null : ResolveStoragePath(model.filePath);
    }
    public string GetPreviewAbsolutePath(ModelData model)
    {
        return model == null || string.IsNullOrEmpty(model.previewPath) ? null : ResolveStoragePath(model.previewPath);
    }
    //Сохраняет превью в Previews/{id}.png
    public bool SavePreview(string modelId, byte[] imageBytes)
    {
        ModelData model = models.Find(m => m.id == modelId);

        if (model == null || imageBytes == null || imageBytes.Length == 0)
            return false;

        string fileName = model.id + ".png";
        string absolutePath = Path.Combine(PreviewsFolderPath, fileName);
        string temporaryPath = absolutePath + ".tmp";

        try
        {
            Directory.CreateDirectory(PreviewsFolderPath);

            // Сначала полностью записываем временный файл.
            File.WriteAllBytes(temporaryPath, imageBytes);

            // Заменяем старое изображение новым.
            if (File.Exists(absolutePath))
                File.Delete(absolutePath);

            File.Move(temporaryPath, absolutePath);

            model.previewPath = NormalizeRelativePath(Path.Combine(PreviewsFolderName, fileName));

            SaveDatabase();

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Не удалось сохранить превью: " + exception);

            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);

            return false;
        }
    }

    //Загружает базу, одновременно поддерживая старые абсолютные пути.
    public void LoadDatabase()
    {
        models.Clear();

        if (!File.Exists(DatabasePath))
        {
            SaveDatabase();
            return;
        }

        try
        {
            ModelDatabase database = JsonUtility.FromJson<ModelDatabase>(File.ReadAllText(DatabasePath));

            if (database == null || database.models == null)
            {
                Debug.LogError("ModelDatabase.json повреждён или имеет неверный формат.");
                return;
            }

            foreach (ModelData model in database.models)
            {
                if (model == null || string.IsNullOrEmpty(model.id) || string.IsNullOrEmpty(model.filePath))
                    continue;
                if (model.dependencyPaths == null)
                    model.dependencyPaths = new List<string>();

                // Миграция записей старой версии, где сохранялись абсолютные пути.
                model.filePath = ConvertLegacyPath(model.filePath);

                if (!string.IsNullOrEmpty(model.previewPath))
                    model.previewPath = ConvertLegacyPath(model.previewPath);

                for (int i = 0; i < model.dependencyPaths.Count; i++)
                    model.dependencyPaths[i] = ConvertLegacyPath(model.dependencyPaths[i]);

                models.Add(model);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка загрузки ModelDatabase.json: " + exception);
        }
    }
    public void SaveDatabase()
    {
        try
        {
            ModelDatabase database = new ModelDatabase { models = new List<ModelData>(models) };
            string json = JsonUtility.ToJson(database, true);
            string temporaryPath = DatabasePath + ".tmp";
            File.WriteAllText(temporaryPath, json);

            if (File.Exists(DatabasePath))
                File.Delete(DatabasePath);
            File.Move(temporaryPath, DatabasePath);
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка сохранения базы моделей: " + exception);
        }
    }
    // Проверяет основные файлы, зависимости и превью. Повреждённые записи исключаются из базы; 
    // отсутствующие превью сбрасываются. Неизвестные файлы автоматически не удаляются.
    public void CheckStorageIntegrity()
    {
        bool databaseChanged = false;
        HashSet<string> knownModelDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = models.Count - 1; i >= 0; i--)
        {
            ModelData model = models[i];
            bool valid = ModelFileExists(model);

            if (valid && model.dependencyPaths != null)
            {
                foreach (string dependency in model.dependencyPaths)
                {
                    bool dependencyExists = false;

                    try
                    {
                        dependencyExists = !string.IsNullOrEmpty(dependency) && File.Exists(ResolveStoragePath(dependency));
                    }
                    catch 
                    { 
                        dependencyExists = false; 
                    }

                    if (!dependencyExists)
                    {
                        Debug.LogWarning("Отсутствует зависимый файл модели " + model.modelName + ": " + dependency);
                        valid = false;
                        break;
                    }
                }
            }

            if (!valid)
            {
                Debug.LogWarning("Запись удалена из базы: модель или её зависимости отсутствуют — " + model.modelName);
                models.RemoveAt(i);
                databaseChanged = true;
                continue;
            }

            string modelDirectory = Path.GetDirectoryName(ResolveStoragePath(model.filePath));

            if (!string.IsNullOrEmpty(modelDirectory))
                knownModelDirectories.Add(Path.GetFullPath(modelDirectory));

            if (!string.IsNullOrEmpty(model.previewPath))
            {
                bool previewExists = false;

                try 
                { 
                    previewExists = File.Exists(ResolveStoragePath(model.previewPath)); 
                }
                catch 
                { 
                    previewExists = false; 
                }

                if (!previewExists)
                {
                    model.previewPath = string.Empty;
                    databaseChanged = true;
                    Debug.LogWarning("Превью отсутствует или путь некорректен, ссылка очищена: " + model.modelName);
                }
            }
        }

        // Проверяем наличие неучтённых папок, но не удаляем их автоматически.
        if (Directory.Exists(ModelsFolderPath))
        {
            foreach (string directory in Directory.GetDirectories(ModelsFolderPath))
            {
                string fullDirectory = Path.GetFullPath(directory);

                if (!knownModelDirectories.Contains(fullDirectory) && !directory.EndsWith(".importing", StringComparison.OrdinalIgnoreCase))
                    Debug.LogWarning("В хранилище обнаружена папка модели, отсутствующая в базе: " + directory);
            }
        }

        if (databaseChanged)
            SaveDatabase();

        Debug.Log("Проверка целостности хранилища завершена. Записей: " + models.Count);
    }
    public bool DeleteModel(string id)
    {
        ModelData model = models.Find(m => m.id == id);

        if (model == null)
            return false;

        try
        {
            string modelPath = ResolveStoragePath(model.filePath);
            string modelDirectory = Path.GetDirectoryName(modelPath);

            if (!string.IsNullOrEmpty(modelDirectory) && Directory.Exists(modelDirectory))
                Directory.Delete(modelDirectory, true);

            string previewPath = GetPreviewAbsolutePath(model);

            if (!string.IsNullOrEmpty(previewPath) && File.Exists(previewPath))
                File.Delete(previewPath);

            models.Remove(model);
            SaveDatabase();
            Debug.Log("Модель удалена: " + model.modelName);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Ошибка удаления модели: " + e);

            return false;
        }
    }
    ///Импортирует все поддерживаемые файлы верхнего уровня из StreamingAssets/TestModels
    public List<ModelData> ImportTestModels()
    {
        List<ModelData> imported = new List<ModelData>();

        if (!Directory.Exists(TestModelsFolderPath))
        {
            Debug.LogWarning("Папка тестовых моделей не найдена: " + TestModelsFolderPath);

            return imported;
        }

        foreach (string file in Directory.GetFiles(TestModelsFolderPath))
        {
            if (!IsSupportedExtension(Path.GetExtension(file)))
                continue;

            ModelData data = SaveModel(file);

            if (data != null)
                imported.Add(data);
        }

        return imported;
    }
    public bool IsSupportedExtension(string extension)
    {
        if (string.IsNullOrEmpty(extension)) 
            return false;

        extension = extension.ToLowerInvariant();

        // ВРЕМЕННЫЙ ЗАПРЕТ: блокируем сохранение fbx, mtl, glb, glTF
        if (extension == ".fbx" || extension == ".mtl" || extension == ".glb" || extension == ".gltf")
        {
            Debug.LogWarning($"ModelStorageManager: Сохранение формата {extension} временно запрещено.");
            return false;
        }

        return extension == ".obj" || extension == ".stl";
        //return extension == ".obj" || extension == ".stl" || extension == ".fbx" ||
        //       extension == ".glb" || extension == ".gltf";
    }

    private void InitializeStorage()
    {
        Directory.CreateDirectory(StorageRoot);
        Directory.CreateDirectory(ModelsFolderPath);
        Directory.CreateDirectory(PreviewsFolderPath);
    }
    private bool ModelFileExists(ModelData model)
    {
        if (model == null || string.IsNullOrEmpty(model.filePath)) 
            return false;

        try 
        { 
            return File.Exists(ResolveStoragePath(model.filePath)); 
        }
        catch 
        { 
            return false; 
        }
    }
    private List<string> CopyDependencies(string mainFile, string sourceRoot, string destinationRoot)
    {
        List<string> copied = new List<string>();
        Queue<string> pending = new Queue<string>();
        HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        pending.Enqueue(mainFile);

        while (pending.Count > 0)
        {
            string current = pending.Dequeue();
            string fullCurrent = Path.GetFullPath(current);

            if (!visited.Add(fullCurrent)) 
                continue;

            foreach (string reference in FindDependencies(fullCurrent))
            {
                string dependencyPath = ResolveSourceDependency(reference, Path.GetDirectoryName(fullCurrent), sourceRoot);

                if (dependencyPath == null) // data URI или недопустимая внешняя ссылка
                    continue; 
                if (!File.Exists(dependencyPath))
                    throw new FileNotFoundException("Не найден зависимый файл: " + reference, dependencyPath);

                string relative = MakeRelativePath(sourceRoot, dependencyPath);

                if (relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || relative == "..")
                    throw new IOException("Зависимость находится за пределами папки исходной модели: " + reference);

                string destination = Path.Combine(destinationRoot, relative);
                string destinationDirectory = Path.GetDirectoryName(destination);

                if (!Directory.Exists(destinationDirectory)) 
                    Directory.CreateDirectory(destinationDirectory);
                if (!File.Exists(destination))
                {
                    File.Copy(dependencyPath, destination, true);
                    copied.Add(relative);
                }

                pending.Enqueue(dependencyPath);
            }
        }

        return copied;
    }
    private IEnumerable<string> FindDependencies(string filePath)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();
        List<string> result = new List<string>();

        if (extension == ".obj")
        {
            foreach (Match match in Regex.Matches(File.ReadAllText(filePath), @"(?im)^\s*mtllib\s+(.+?)\s*$"))
                result.Add(match.Groups[1].Value.Trim().Trim('"'));
        }
        else if (extension == ".mtl")
        {
            foreach (string line in File.ReadAllLines(filePath))
            {
                string trimmed = line.Trim();
                string[] mapCommands = { "map_Ka", "map_Kd", "map_Ks", "map_Ns", "map_d", "bump", "map_Bump", "disp", "decal", "refl", "norm" };

                foreach (string command in mapCommands)
                {
                    if (trimmed.StartsWith(command + " ", StringComparison.OrdinalIgnoreCase))
                    {
                        string value = trimmed.Substring(command.Length).Trim();
                        string[] parts = value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                        if (parts.Length > 0) result.Add(parts[parts.Length - 1].Trim('"'));
                        break;
                    }
                }
            }
        }
        else if (extension == ".gltf")
        {
            string json = File.ReadAllText(filePath);

            foreach (Match match in Regex.Matches(json, @"""uri""\s*:\s*""((?:\\.|[^""])*)"""))
                result.Add(UnescapeJsonString(match.Groups[1].Value));
        }
        else if (extension == ".glb")
        {
            foreach (string uri in ReadGlbUris(filePath)) result.Add(uri);
        }
        else if (extension == ".fbx")
        {
            // Для ASCII FBX. В бинарном FBX текстуры обычно встроены либо требуют FBX-парсер.
            try
            {
                string text = File.ReadAllText(filePath);

                foreach (Match match in Regex.Matches(text, @"(?im)(?:RelativeFilename|FileName)\s*:\s*""([^""]+)"""))
                    result.Add(match.Groups[1].Value.Replace("\\\\", "/"));
            }
            catch 
            { 
                /* Бинарный FBX: внешние ссылки этим простым анализатором не извлекаются. */ 
            }
        }

        return result;
    }
    private IEnumerable<string> ReadGlbUris(string path)
    {
        List<string> uris = new List<string>();

        using (BinaryReader reader = new BinaryReader(File.OpenRead(path)))
        {
            if (reader.ReadUInt32() != 0x46546C67) 
                yield break; // glTF magic

            reader.ReadUInt32(); // version

            uint totalLength = reader.ReadUInt32();

            while (reader.BaseStream.Position + 8 <= Math.Min(reader.BaseStream.Length, totalLength))
            {
                uint chunkLength = reader.ReadUInt32();
                uint chunkType = reader.ReadUInt32();

                if (chunkLength > reader.BaseStream.Length - reader.BaseStream.Position) 
                    yield break;

                byte[] chunk = reader.ReadBytes((int)chunkLength);

                if (chunkType == 0x4E4F534A) // JSON chunk
                {
                    string json = System.Text.Encoding.UTF8.GetString(chunk);

                    foreach (Match match in Regex.Matches(json, @"""uri""\s*:\s*""((?:\\.|[^""])*)"""))
                        uris.Add(UnescapeJsonString(match.Groups[1].Value));

                    break;
                }
            }
        }

        foreach (string uri in uris) 
            yield return uri;
    }
    private string ResolveSourceDependency(string reference, string referringDirectory, string sourceRoot)
    {
        if (string.IsNullOrWhiteSpace(reference) || reference.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return null;

        string decoded = Uri.UnescapeDataString(reference).Replace('/', Path.DirectorySeparatorChar);

        if (Path.IsPathRooted(decoded))
            throw new IOException("Обнаружена абсолютная ссылка на зависимость; её нельзя безопасно перенести: " + reference);

        string candidate = Path.GetFullPath(Path.Combine(referringDirectory, decoded));
        string root = Path.GetFullPath(sourceRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Относительная ссылка выходит за пределы исходной папки: " + reference);

        return candidate;
    }
    private string MakeRelativePath(string baseDirectory, string targetPath)
    {
        string basePath = Path.GetFullPath(baseDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string target = Path.GetFullPath(targetPath);

        Uri baseUri = new Uri(basePath);
        Uri targetUri = new Uri(target);

        string relative = Uri.UnescapeDataString(baseUri.MakeRelativeUri(targetUri).ToString());

        return relative.Replace('/', Path.DirectorySeparatorChar);
    }
    private string ResolveStoragePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            throw new ArgumentException("Относительный путь пуст.");

        string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);

        if (Path.IsPathRooted(normalized))
            throw new IOException("В базе обнаружен абсолютный путь вместо относительного: " + relativePath);

        string fullPath = Path.GetFullPath(Path.Combine(StorageRoot, normalized));
        string root = Path.GetFullPath(StorageRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Путь выходит за пределы хранилища: " + relativePath);

        return fullPath;
    }
    private string ConvertLegacyPath(string path)
    {
        if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path))
            return NormalizeRelativePath(path);

        string full = Path.GetFullPath(path);
        string root = Path.GetFullPath(StorageRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            return NormalizeRelativePath(full.Substring(root.Length));

        // Старые записи могли содержать пути из Models; переносим только путь внутри старой папки.
        string oldModelsRoot = Path.GetFullPath(ModelsFolderPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (full.StartsWith(oldModelsRoot, StringComparison.OrdinalIgnoreCase))
            return NormalizeRelativePath(full.Substring(Path.GetFullPath(StorageRoot).Length + 1));

        return path;
    }
    private string NormalizeRelativePath(string path)
    {
        return path.Replace('\\', '/');
    }
    private string UnescapeJsonString(string value)
    {
        return value.Replace("\\/", "/").Replace("\\\\", "\\").Replace("\\\"", "\"");
    }
}
