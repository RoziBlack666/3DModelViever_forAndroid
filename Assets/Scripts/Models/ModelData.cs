using System;

[Serializable]
public class ModelData
{
    /// <summary>
    /// Уникальный идентификатор модели.
    /// </summary>
    public string id;

    /// <summary>
    /// Название модели без расширения файла.
    /// Например: "Robot" из "Robot.fbx".
    /// </summary>
    public string modelName;

    /// <summary>
    /// Имя исходного файла.
    /// Например: "Robot.fbx".
    /// </summary>
    public string fileName;

    /// <summary>
    /// Расширение файла.
    /// Например: ".fbx".
    /// </summary>
    public string fileExtension;

    /// <summary>
    /// Путь к сохранённому файлу модели
    /// внутри Application.persistentDataPath.
    /// </summary>
    public string filePath;

    /// <summary>
    /// Путь к preview-картинке модели.
    /// Пока может быть пустым.
    /// </summary>
    public string previewPath;

    public ModelData()
    {
    }

    public ModelData(string path)
    {
        id = Guid.NewGuid().ToString();

        fileName = System.IO.Path.GetFileName(path);

        modelName =
            System.IO.Path.GetFileNameWithoutExtension(path);

        fileExtension =
            System.IO.Path.GetExtension(path)
                .ToLowerInvariant();

        filePath = path;

        previewPath = string.Empty;
    }
}