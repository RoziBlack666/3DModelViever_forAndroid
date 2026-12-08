using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class GltfImporter : IModelImporter
{
    public bool CanImport(string extension)
    {
        return false;
    }
    public Task<GameObject> ImportAsync(string filePath)
    {
        return null;
    }
}
