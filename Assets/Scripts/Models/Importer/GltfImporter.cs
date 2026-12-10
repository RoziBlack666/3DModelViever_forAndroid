using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class GltfImporter : IModelImporter
{
    public bool CanImport(string extension)
    {
        return !string.IsNullOrEmpty(extension) &&
           (extension.Equals(".glb", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".gltf", StringComparison.OrdinalIgnoreCase));
    }
    public Task<GameObject> ImportAsync(string filePath)
    {
        throw new NotSupportedException("Импорт данного формата пока не реализован.");
    }
}
