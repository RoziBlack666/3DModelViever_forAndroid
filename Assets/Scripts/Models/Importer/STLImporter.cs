using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Импорт моделей формата STL.
/// Поддерживает ASCII STL и Binary STL.
/// Создаёт Unity GameObject с MeshFilter и MeshRenderer.
/// </summary>
public class STLImporter : IModelImporter
{
    private const int BinaryHeaderSize = 80;
    private const int BinaryTriangleSize = 50;
    private const int BinaryDataOffset = 84;

    /// <summary>
    /// Проверяет расширение файла.
    /// </summary>
    public bool CanImport(string extension)
    {
        return !string.IsNullOrEmpty(extension) &&
               extension.Equals(".stl", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Загружает STL и создаёт GameObject.
    /// </summary>
    public Task<GameObject> ImportAsync(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            throw new ArgumentException("Путь к STL-файлу пуст.");

        if (!File.Exists(filePath))
            throw new FileNotFoundException("STL-файл не найден.", filePath);

        GameObject model = ImportSTL(filePath);

        return Task.FromResult(model);
    }

    /// <summary>
    /// Определяет тип STL и запускает соответствующий парсер.
    /// </summary>
    private GameObject ImportSTL(string filePath)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<int> triangles = new List<int>();

        bool isBinary = IsBinarySTL(filePath);

        if (isBinary)
        {
            ImportBinarySTL(filePath, vertices, normals, triangles);
        }
        else
        {
            ImportAsciiSTL(filePath, vertices, normals, triangles);
        }

        if (vertices.Count == 0 || triangles.Count == 0)
            throw new FormatException("STL-файл не содержит корректной геометрии.");

        return CreateModel(
            Path.GetFileNameWithoutExtension(filePath),
            vertices,
            normals,
            triangles
        );
    }

    /// <summary>
    /// Проверяет, является ли файл бинарным STL.
    /// Основной критерий — соответствие размера файла
    /// стандартной структуре Binary STL.
    /// </summary>
    private bool IsBinarySTL(string filePath)
    {
        using (FileStream stream = File.OpenRead(filePath))
        {
            if (stream.Length < BinaryDataOffset)
                return false;

            stream.Position = BinaryHeaderSize;

            using (BinaryReader reader = new BinaryReader(stream))
            {
                uint triangleCount = reader.ReadUInt32();

                long expectedSize =
                    BinaryDataOffset +
                    (long)triangleCount * BinaryTriangleSize;

                return expectedSize == stream.Length;
            }
        }
    }

    /// <summary>
    /// Импорт Binary STL.
    /// Структура треугольника:
    /// 12 байт — нормаль;
    /// 36 байт — три вершины;
    /// 2 байта — атрибут.
    /// </summary>
    private void ImportBinarySTL(
        string filePath,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<int> triangles)
    {
        using (FileStream stream = File.OpenRead(filePath))
        using (BinaryReader reader = new BinaryReader(stream))
        {
            stream.Position = BinaryHeaderSize;

            uint triangleCount = reader.ReadUInt32();

            long expectedSize =
                BinaryDataOffset +
                (long)triangleCount * BinaryTriangleSize;

            if (expectedSize != stream.Length)
                throw new FormatException("Некорректная структура Binary STL.");

            for (uint i = 0; i < triangleCount; i++)
            {
                Vector3 normal = ReadVector3(reader);

                Vector3 a = ReadVector3(reader);
                Vector3 b = ReadVector3(reader);
                Vector3 c = ReadVector3(reader);

                // Два байта атрибута треугольника.
                reader.ReadUInt16();

                AddTriangle(
                    a, b, c,
                    normal,
                    vertices,
                    normals,
                    triangles
                );
            }
        }

        Debug.Log(
            $"Binary STL импортирован. Треугольников: {triangles.Count / 3}"
        );
    }

    /// <summary>
    /// Импорт ASCII STL.
    /// Извлекает координаты вершин и нормали граней.
    /// </summary>
    private void ImportAsciiSTL(
        string filePath,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<int> triangles)
    {
        string[] tokens = File.ReadAllText(filePath).Split(
            (char[])null,
            StringSplitOptions.RemoveEmptyEntries
        );

        Vector3 currentNormal = Vector3.zero;

        List<Vector3> faceVertices = new List<Vector3>(3);

        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i].ToLowerInvariant();

            if (token == "normal")
            {
                if (i + 3 >= tokens.Length)
                    throw new FormatException("Некорректная нормаль в ASCII STL.");

                currentNormal = new Vector3(
                    ParseFloat(tokens[++i]),
                    ParseFloat(tokens[++i]),
                    ParseFloat(tokens[++i])
                );
            }
            else if (token == "vertex")
            {
                if (i + 3 >= tokens.Length)
                    throw new FormatException("Некорректная вершина в ASCII STL.");

                Vector3 vertex = new Vector3(
                    ParseFloat(tokens[++i]),
                    ParseFloat(tokens[++i]),
                    ParseFloat(tokens[++i])
                );

                faceVertices.Add(vertex);

                if (faceVertices.Count == 3)
                {
                    AddTriangle(
                        faceVertices[0],
                        faceVertices[1],
                        faceVertices[2],
                        currentNormal,
                        vertices,
                        normals,
                        triangles
                    );

                    faceVertices.Clear();
                }
            }
        }

        if (faceVertices.Count != 0)
            throw new FormatException("В ASCII STL обнаружена неполная грань.");

        Debug.Log(
            $"ASCII STL импортирован. Треугольников: {triangles.Count / 3}"
        );
    }

    /// <summary>
    /// Читает три координаты из Binary STL.
    /// </summary>
    private Vector3 ReadVector3(BinaryReader reader)
    {
        return new Vector3(
            reader.ReadSingle(),
            reader.ReadSingle(),
            reader.ReadSingle()
        );
    }

    /// <summary>
    /// Добавляет треугольник и его нормали.
    /// Вершины не объединяются, чтобы сохранить плоское
    /// затенение каждой грани STL.
    /// </summary>
    private void AddTriangle(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 normal,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<int> triangles)
    {
        ValidateVertex(a);
        ValidateVertex(b);
        ValidateVertex(c);

        Vector3 calculatedNormal = Vector3.Cross(
            b - a,
            c - a
        ).normalized;

        // Если нормаль из STL отсутствует или некорректна,
        // вычисляем её самостоятельно.
        if (!IsValidVector(normal) || normal.sqrMagnitude < 0.000001f)
        {
            normal = calculatedNormal;
        }
        else
        {
            normal.Normalize();
        }

        int startIndex = vertices.Count;

        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);

        normals.Add(normal);
        normals.Add(normal);
        normals.Add(normal);

        triangles.Add(startIndex);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex + 2);
    }

    /// <summary>
    /// Создаёт Unity Mesh и GameObject.
    /// </summary>
    private GameObject CreateModel(
        string modelName,
        List<Vector3> vertices,
        List<Vector3> normals,
        List<int> triangles)
    {
        Mesh mesh = new Mesh();

        mesh.name = modelName;

        if (vertices.Count > 65535)
            mesh.indexFormat = IndexFormat.UInt32;

        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        GameObject model = new GameObject(modelName);

        MeshFilter meshFilter = model.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = model.AddComponent<MeshRenderer>();

        meshFilter.sharedMesh = mesh;
        meshRenderer.sharedMaterial = CreateDefaultMaterial();

        Debug.Log(
            $"STL импортирован: {modelName}. " +
            $"Вершин: {vertices.Count}, " +
            $"Треугольников: {triangles.Count / 3}"
        );

        return model;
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

    /// <summary>
    /// Преобразует строку в float с invariant culture.
    /// </summary>
    private float ParseFloat(string value)
    {
        float result = float.Parse(
            value,
            CultureInfo.InvariantCulture
        );

        if (float.IsNaN(result) || float.IsInfinity(result))
            throw new FormatException("Обнаружено некорректное значение координаты.");

        return result;
    }

    private void ValidateVertex(Vector3 vertex)
    {
        if (!IsValidVector(vertex))
            throw new FormatException("STL содержит некорректные координаты вершины.");
    }

    private bool IsValidVector(Vector3 vector)
    {
        return
            !float.IsNaN(vector.x) && !float.IsInfinity(vector.x) &&
            !float.IsNaN(vector.y) && !float.IsInfinity(vector.y) &&
            !float.IsNaN(vector.z) && !float.IsInfinity(vector.z);
    }
}