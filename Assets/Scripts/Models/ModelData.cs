using System;

[Serializable]
public class ModelData
{
    public string id;     
    public string modelName;
    public string fileName;
    
    /// Расширение файла.
    public string fileExtension;
  
    /// Путь к сохранённому файлу модели    
    public string filePath;
   
    /// Путь к preview-картинке модели.
    public string previewPath;

    public ModelData()
    {
    }

    public ModelData(string path)
    {
        id = Guid.NewGuid().ToString();

        fileName = System.IO.Path.GetFileName(path);
        modelName = System.IO.Path.GetFileNameWithoutExtension(path);
        fileExtension = System.IO.Path.GetExtension(path).ToLowerInvariant();
        filePath = path;
        previewPath = string.Empty;
    }
}