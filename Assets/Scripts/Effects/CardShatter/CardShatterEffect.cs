
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CardShatterEffect : MonoBehaviour
{
    [Header("Canvas")]
    [SerializeField] private RectTransform effectRoot;

    [Header("Fragment Settings")]
    [SerializeField, Range(3, 20)] private int columns = 9;
    [SerializeField, Range(3, 20)] private int rows = 9;

    [Header("Animation")]
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private float minSpeed = 100f;
    [SerializeField] private float maxSpeed = 350f;
    [SerializeField] private float gravity = 300f;
    [SerializeField] private float maxRotationSpeed = 240f;

    private bool isPlaying;

    public bool IsPlaying => isPlaying;

    public void Play(RectTransform target, Action onComplete)
    {
        if (isPlaying || target == null || effectRoot == null)
        {
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(PlayRoutine(target, onComplete));
    }

    private IEnumerator PlayRoutine(
        RectTransform target,
        Action onComplete)
    {
        isPlaying = true;

        // Дожидаемся отрисовки карточки.
        yield return new WaitForEndOfFrame();

        Canvas.ForceUpdateCanvases();

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);

        Vector2 screenMin = RectTransformUtility.WorldToScreenPoint(
            null, corners[0]);

        Vector2 screenMax = RectTransformUtility.WorldToScreenPoint(
            null, corners[2]);

        int x = Mathf.Clamp(
            Mathf.FloorToInt(screenMin.x), 0, Screen.width - 1);

        int y = Mathf.Clamp(
            Mathf.FloorToInt(screenMin.y), 0, Screen.height - 1);

        int width = Mathf.Clamp(
            Mathf.CeilToInt(screenMax.x) - x, 1, Screen.width - x);

        int height = Mathf.Clamp(
            Mathf.CeilToInt(screenMax.y) - y, 1, Screen.height - y);

        Texture2D snapshot = new Texture2D(
            width, height, TextureFormat.RGBA32, false);

        snapshot.ReadPixels(
            new Rect(x, y, width, height), 0, 0);

        snapshot.Apply();

        CreateFragments(snapshot, x, y, width, height);

        // Скрываем оригинал, чтобы он не был виден под фрагментами.
        target.gameObject.SetActive(false);

        TriangleShatterGraphic graphic =
            effectRoot.GetComponentInChildren<TriangleShatterGraphic>();

        if (graphic != null)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float delta = Time.unscaledDeltaTime;
                elapsed += delta;

                graphic.UpdateAnimation(delta);

                yield return null;
            }
        }

        if (graphic != null)
            Destroy(graphic.gameObject);

        Destroy(snapshot);

        isPlaying = false;

        onComplete?.Invoke();
    }

    private void CreateFragments(
        Texture2D texture,
        int screenX,
        int screenY,
        int width,
        int height)
    {
        GameObject fragmentObject = new GameObject(
            "CardShatterFragments",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TriangleShatterGraphic)
        );

        RectTransform fragmentRect =
            fragmentObject.GetComponent<RectTransform>();

        fragmentRect.SetParent(effectRoot, false);
        fragmentRect.anchorMin = Vector2.zero;
        fragmentRect.anchorMax = Vector2.one;
        fragmentRect.offsetMin = Vector2.zero;
        fragmentRect.offsetMax = Vector2.zero;

        TriangleShatterGraphic graphic =
            fragmentObject.GetComponent<TriangleShatterGraphic>();

        int pointCount = (columns + 1) * (rows + 1);

        Vector2[,] points = new Vector2[columns + 1, rows + 1];
        Vector2[,] textureUvs = new Vector2[columns + 1, rows + 1];

        float cellWidth = width / (float)columns;
        float cellHeight = height / (float)rows;

        // Создаём сетку с небольшими случайными смещениями.
        for (int row = 0; row <= rows; row++)
        {
            for (int column = 0; column <= columns; column++)
            {
                float px = column * cellWidth;
                float py = row * cellHeight;

                if (column > 0 && column < columns)
                    px += UnityEngine.Random.Range(
                        -cellWidth * 0.3f, cellWidth * 0.3f);

                if (row > 0 && row < rows)
                    py += UnityEngine.Random.Range(
                        -cellHeight * 0.3f, cellHeight * 0.3f);

                Vector2 screenPoint = new Vector2(
                    screenX + px,
                    screenY + py
                );

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    effectRoot,
                    screenPoint,
                    null,
                    out Vector2 localPoint
                );

                points[column, row] = localPoint;

                textureUvs[column, row] = new Vector2(
                    px / width,
                    py / height
                );
            }
        }

        int triangleCount = columns * rows * 2;

        Vector2[] vertices = new Vector2[triangleCount * 3];
        Vector2[] uvs = new Vector2[triangleCount * 3];
        Vector2[] velocities = new Vector2[triangleCount];
        float[] rotations = new float[triangleCount];

        Vector2 localCenter = (
            points[0, 0] +
            points[columns, rows]
        ) * 0.5f;

        float localScale = effectRoot.rect.width / Screen.width;

        int triangleIndex = 0;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Vector2 a = points[column, row];
                Vector2 b = points[column + 1, row];
                Vector2 c = points[column, row + 1];
                Vector2 d = points[column + 1, row + 1];

                Vector2 uvA = textureUvs[column, row];
                Vector2 uvB = textureUvs[column + 1, row];
                Vector2 uvC = textureUvs[column, row + 1];
                Vector2 uvD = textureUvs[column + 1, row + 1];

                if (UnityEngine.Random.value > 0.5f)
                {
                    AddTriangle(
                        a, b, d, uvA, uvB, uvD,
                        triangleIndex++, vertices, uvs,
                        localCenter, localScale,
                        velocities, rotations);

                    AddTriangle(
                        a, d, c, uvA, uvD, uvC,
                        triangleIndex++, vertices, uvs,
                        localCenter, localScale,
                        velocities, rotations);
                }
                else
                {
                    AddTriangle(
                        a, b, c, uvA, uvB, uvC,
                        triangleIndex++, vertices, uvs,
                        localCenter, localScale,
                        velocities, rotations);

                    AddTriangle(
                        b, d, c, uvB, uvD, uvC,
                        triangleIndex++, vertices, uvs,
                        localCenter, localScale,
                        velocities, rotations);
                }
            }
        }

        graphic.Initialize(
            texture,
            vertices,
            uvs,
            velocities,
            rotations,
            duration,
            gravity * localScale
        );
    }

    private void AddTriangle(
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 uvA,
        Vector2 uvB,
        Vector2 uvC,
        int index,
        Vector2[] vertices,
        Vector2[] uvs,
        Vector2 center,
        float localScale,
        Vector2[] velocities,
        float[] rotations)
    {
        int vertexIndex = index * 3;

        vertices[vertexIndex] = a;
        vertices[vertexIndex + 1] = b;
        vertices[vertexIndex + 2] = c;

        uvs[vertexIndex] = uvA;
        uvs[vertexIndex + 1] = uvB;
        uvs[vertexIndex + 2] = uvC;

        Vector2 triangleCenter = (a + b + c) / 3f;

        Vector2 direction = (
            triangleCenter - center
        ).normalized;

        direction += UnityEngine.Random.insideUnitCircle * 0.8f;
        direction.y += 0.35f;
        direction.Normalize();

        float speed = UnityEngine.Random.Range(minSpeed, maxSpeed);

        velocities[index] = direction * speed * localScale;

        rotations[index] = UnityEngine.Random.Range(
            -maxRotationSpeed,
            maxRotationSpeed
        );
    }
}
