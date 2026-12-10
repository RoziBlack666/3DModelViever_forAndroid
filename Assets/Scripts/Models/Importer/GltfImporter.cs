using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using GLTFast;

public class GltfImporter : IModelImporter
{
    public bool CanImport(string extension)
    {
        if (string.IsNullOrEmpty(extension))
            return false;

        return extension.Equals(
                   ".glb",
                   StringComparison.OrdinalIgnoreCase)
               ||
               extension.Equals(
                   ".gltf",
                   StringComparison.OrdinalIgnoreCase);
    }

    public async Task<GameObject> ImportAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException(
                "Путь к glTF-файлу не указан.");

        string fullPath = Path.GetFullPath(filePath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException(
                "Файл glTF не найден.", fullPath);

        string extension = Path.GetExtension(fullPath);

        if (!CanImport(extension))
            throw new NotSupportedException(
                "Поддерживаются только GLB и glTF.");

        GltfImport gltf = new GltfImport();

        GameObject model = null;

        try
        {
            // Преобразуем путь в URI.
            // Это необходимо для корректной загрузки
            // внешних BIN-файлов и текстур по относительным путям.
            string fileUri = new Uri(fullPath).AbsoluteUri;

            // 1. Загружаем данные glTF.
            bool loaded = await gltf.Load(fileUri);

            if (!loaded)
                throw new Exception(
                    "Не удалось загрузить данные glTF.");

            // 2. Создаём корневой объект.
            string modelName =
                Path.GetFileNameWithoutExtension(fullPath);

            model = new GameObject(modelName);

            // 3. Создаём всю основную сцену.
            // Сохраняются иерархия, Mesh, материалы,
            // текстуры и трансформации объектов.
            bool instantiated =
                await gltf.InstantiateMainSceneAsync(
                    model.transform);

            if (!instantiated)
                throw new Exception(
                    "Не удалось создать объекты сцены glTF.");

            // 4. Передаём управление ресурсами компоненту,
            // который освободит их при удалении модели.
            GltfImportLifetime lifetime =
                model.AddComponent<GltfImportLifetime>();

            lifetime.Initialize(gltf);

            // После передачи владения importer не уничтожаем.
            gltf = null;

            Debug.Log(
                $"GltfImporter: модель '{modelName}' успешно загружена.");

            return model;
        }
        catch (Exception exception)
        {
            if (model != null)
                UnityEngine.Object.Destroy(model);

            if (gltf != null)
                gltf.Dispose();

            Debug.LogError(
                $"GltfImporter: ошибка импорта '{filePath}'.\n" +
                exception);

            throw;
        }
    }
}