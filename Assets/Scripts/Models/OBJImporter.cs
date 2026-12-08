using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Импорт моделей формата OBJ.
/// Создаёт Unity GameObject на основе геометрии OBJ.
/// </summary>
public class OBJImporter : IModelImporter
{
    private class FaceVertex
    {
        public int vertexIndex;
        public int uvIndex = -1;
        public int normalIndex = -1;
    }

    private struct VertexKey : IEquatable<VertexKey>
    {
        public int vertex;
        public int uv;
        public int normal;

        public VertexKey(int vertex, int uv, int normal)
        {
            this.vertex = vertex;
            this.uv = uv;
            this.normal = normal;
        }

        public bool Equals(VertexKey other)
        {
            return vertex == other.vertex &&
                   uv == other.uv &&
                   normal == other.normal;
        }

        public override bool Equals(object obj)
        {
            return obj is VertexKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = vertex;
                hash = hash * 397 ^ uv;
                hash = hash * 397 ^ normal;
                return hash;
            }
        }
    }

    /// <summary>
    /// Проверяет расширение файла.
    /// </summary>
    public bool CanImport(string extension)
    {
        return !string.IsNullOrEmpty(extension) &&
               extension.Equals(
                   ".obj",
                   StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Загружает OBJ и создаёт GameObject.
    /// </summary>
    public Task<GameObject> ImportAsync(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("Путь к OBJ-файлу пуст.");

        if (!File.Exists(filePath))
            throw new FileNotFoundException(
                "OBJ-файл не найден.", filePath);

        GameObject model = ImportOBJ(filePath);

        return Task.FromResult(model);
    }

    private GameObject ImportOBJ(string filePath)
    {
        List<Vector3> sourceVertices = new List<Vector3>();
        List<Vector3> sourceNormals = new List<Vector3>();
        List<Vector2> sourceUVs = new List<Vector2>();

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        Dictionary<VertexKey, int> vertexMap =
            new Dictionary<VertexKey, int>();

        bool missingNormals = false;

        string[] lines = File.ReadAllLines(filePath);

        foreach (string originalLine in lines)
        {
            string line = originalLine.Trim();

            if (string.IsNullOrEmpty(line) ||
                line.StartsWith("#"))
                continue;

            string[] parts = line.Split(
                (char[])null,
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                continue;

            switch (parts[0])
            {
                // Координаты вершин
                case "v":
                    if (parts.Length >= 4)
                    {
                        sourceVertices.Add(new Vector3(
                            ParseFloat(parts[1]),
                            ParseFloat(parts[2]),
                            ParseFloat(parts[3])
                        ));
                    }
                    break;

                // Нормали
                case "vn":
                    if (parts.Length >= 4)
                    {
                        sourceNormals.Add(new Vector3(
                            ParseFloat(parts[1]),
                            ParseFloat(parts[2]),
                            ParseFloat(parts[3])
                        ).normalized);
                    }
                    break;

                // Текстурные координаты
                case "vt":
                    if (parts.Length >= 3)
                    {
                        sourceUVs.Add(new Vector2(
                            ParseFloat(parts[1]),
                            ParseFloat(parts[2])
                        ));
                    }
                    break;

                // Грани
                case "f":
                    if (parts.Length < 4)
                        continue;

                    List<FaceVertex> face =
                        new List<FaceVertex>();

                    for (int i = 1; i < parts.Length; i++)
                    {
                        FaceVertex faceVertex =
                            ParseFaceVertex(
                                parts[i],
                                sourceVertices.Count,
                                sourceUVs.Count,
                                sourceNormals.Count
                            );

                        face.Add(faceVertex);
                    }

                    // Проверка корректности грани
                    if (face.Count < 3)
                        continue;

                    // Триангуляция многоугольника
                    for (int i = 1; i < face.Count - 1; i++)
                    {
                        AddTriangle(
                            face[0],
                            face[i],
                            face[i + 1],
                            sourceVertices,
                            sourceNormals,
                            sourceUVs,
                            vertices,
                            normals,
                            uvs,
                            triangles,
                            vertexMap,
                            ref missingNormals
                        );
                    }
                    break;
            }
        }

        if (vertices.Count == 0 || triangles.Count == 0)
            throw new Exception(
                "OBJ-файл не содержит корректной геометрии.");

        Mesh mesh = new Mesh();

        mesh.name = Path.GetFileNameWithoutExtension(filePath);

        if (vertices.Count > 65535)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);

        if (missingNormals)
            mesh.RecalculateNormals();
        else
            mesh.SetNormals(normals);

        mesh.RecalculateBounds();

        GameObject model = new GameObject(
            Path.GetFileNameWithoutExtension(filePath));

        MeshFilter meshFilter =
            model.AddComponent<MeshFilter>();

        MeshRenderer meshRenderer =
            model.AddComponent<MeshRenderer>();

        meshFilter.sharedMesh = mesh;

        meshRenderer.sharedMaterial = CreateDefaultMaterial();

        Debug.Log(
            $"OBJ импортирован: {model.name}. " +
            $"Вершин: {vertices.Count}, " +
            $"Треугольников: {triangles.Count / 3}");

        return model;
    }

    /// <summary>
    /// Разбирает одну вершину грани OBJ.
    /// Поддерживает v, v/vt, v//vn и v/vt/vn.
    /// </summary>
    private FaceVertex ParseFaceVertex(
        string token,
        int vertexCount,
        int uvCount,
        int normalCount)
    {
        string[] indices = token.Split('/');

        if (indices.Length == 0 ||
            string.IsNullOrEmpty(indices[0]))
            throw new FormatException("Некорректная вершина OBJ: " + token);

        FaceVertex result = new FaceVertex();

        result.vertexIndex = ParseIndex(
            indices[0], vertexCount);

        if (indices.Length > 1 &&
            !string.IsNullOrEmpty(indices[1]))
        {
            result.uvIndex = ParseIndex(
                indices[1], uvCount);
        }

        if (indices.Length > 2 &&
            !string.IsNullOrEmpty(indices[2]))
        {
            result.normalIndex = ParseIndex(
                indices[2], normalCount);
        }

        return result;
    }

    /// <summary>
    /// Преобразует индекс OBJ в индекс списка C#.
    /// Отрицательные индексы отсчитываются с конца.
    /// </summary>
    private int ParseIndex(string value, int count)
    {
        int index = int.Parse(
            value,
            CultureInfo.InvariantCulture);

        index = index > 0 ? index - 1 : count + index;

        if (index < 0 || index >= count)
            throw new FormatException(
                "Индекс OBJ выходит за пределы списка.");

        return index;
    }

    /// <summary>
    /// Добавляет вершину в Unity Mesh с учётом UV и нормалей.
    /// </summary>
    private int GetVertexIndex(
        FaceVertex faceVertex,
        List<Vector3> sourceVertices,
        List<Vector3> sourceNormals,
        List<Vector2> sourceUVs,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<Vector2> uvs,
        Dictionary<VertexKey, int> vertexMap,
        ref bool missingNormals)
    {
        VertexKey key = new VertexKey(
            faceVertex.vertexIndex,
            faceVertex.uvIndex,
            faceVertex.normalIndex);

        if (vertexMap.TryGetValue(key, out int existingIndex))
            return existingIndex;

        int newIndex = vertices.Count;

        vertices.Add(sourceVertices[faceVertex.vertexIndex]);

        if (faceVertex.uvIndex >= 0)
            uvs.Add(sourceUVs[faceVertex.uvIndex]);
        else
            uvs.Add(Vector2.zero);

        if (faceVertex.normalIndex >= 0)
        {
            normals.Add(sourceNormals[faceVertex.normalIndex]);
        }
        else
        {
            normals.Add(Vector3.zero);
            missingNormals = true;
        }

        vertexMap.Add(key, newIndex);

        return newIndex;
    }

    /// <summary>
    /// Добавляет треугольник в результирующую сетку.
    /// </summary>
    private void AddTriangle(
        FaceVertex a,
        FaceVertex b,
        FaceVertex c,
        List<Vector3> sourceVertices,
        List<Vector3> sourceNormals,
        List<Vector2> sourceUVs,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> triangles,
        Dictionary<VertexKey, int> vertexMap,
        ref bool missingNormals)
    {
        int indexA = GetVertexIndex(
            a, sourceVertices, sourceNormals, sourceUVs,
            vertices, normals, uvs, vertexMap,
            ref missingNormals);

        int indexB = GetVertexIndex(
            b, sourceVertices, sourceNormals, sourceUVs,
            vertices, normals, uvs, vertexMap,
            ref missingNormals);

        int indexC = GetVertexIndex(
            c, sourceVertices, sourceNormals, sourceUVs,
            vertices, normals, uvs, vertexMap,
            ref missingNormals);

        triangles.Add(indexA);
        triangles.Add(indexB);
        triangles.Add(indexC);
    }

    /// <summary>
    /// Создаёт материал по умолчанию.
    /// </summary>
    private Material CreateDefaultMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader == null)
            throw new Exception("Не удалось найти Shader для материала.");

        Material material = new Material(shader);
        material.color = Color.white;

        return material;
    }

    private float ParseFloat(string value)
    {
        return float.Parse(
            value,
            CultureInfo.InvariantCulture);
    }
}