using System;
using System.Collections.Generic;
using System.IO;

[Serializable]
public class ModelData
{
    public string id;
    public string modelName;
    public string fileName;
    public string fileExtension;

    // Все пути в базе относительны Application.persistentDataPath.
    public string filePath;
    public string previewPath;

    // Относительные пути зависимых файлов (материалы, текстуры, буферы и т.д.).
    public List<string> dependencyPaths = new List<string>();

    public ModelData() { }

    // Оставлен для совместимости с ранее созданным кодом.
    public ModelData(string path)
    {
        id = Guid.NewGuid().ToString("N");
        fileName = Path.GetFileName(path);
        modelName = Path.GetFileNameWithoutExtension(path);
        fileExtension = Path.GetExtension(path).ToLowerInvariant();
        filePath = path;
        previewPath = string.Empty;
        dependencyPaths = new List<string>();
    }
}
