using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

public class OBJImporter : IModelImporter
{
    public bool CanImport(string extension)
    {
        return extension == ".obj";
    }

    public async Task<GameObject> ImportAsync(string filePath)
    {
        string[] lines =
            await File.ReadAllLinesAsync(filePath);

        List<Vector3> vertices = new List<Vector3>();

        List<int> triangles = new List<int>();

        foreach (string line in lines)
        {
            if (line.StartsWith("v "))
            {
            }

            if (line.StartsWith("f "))
            {
            }
        }

        // создание Mesh

        return null;
    }
}
