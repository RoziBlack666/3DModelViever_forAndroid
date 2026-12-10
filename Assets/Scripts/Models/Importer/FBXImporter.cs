using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class FBXImporter : IModelImporter
{
    public bool CanImport(string extension) 
    {
        return !string.IsNullOrEmpty(extension) && extension.Equals(".fbx", StringComparison.OrdinalIgnoreCase);
    }
    public Task<GameObject> ImportAsync(string filePath)
    {
        throw new NotSupportedException("Импорт данного формата пока не реализован.");
    }
}
