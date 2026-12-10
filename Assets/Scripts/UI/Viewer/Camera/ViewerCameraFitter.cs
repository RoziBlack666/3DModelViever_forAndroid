using UnityEngine;

public class ViewerCameraFitter : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    [Header("Scale Normalization")]
    [Tooltip("Желаемый максимальный размер модели в единицах Unity.")]
    [SerializeField, Min(0.01f)]
    private float targetMaxDimension = 2f;

    [Tooltip("Минимальный допустимый размер модели до нормализации.")]
    [SerializeField, Min(0.000001f)]
    private float minModelDimension = 0.0001f;

    [Header("Framing")]
    [SerializeField, Range(1.05f, 2f)]
    private float framingMargin = 1.2f;

    [SerializeField]
    private float minDistance = 1f;

    [SerializeField]
    private float maxDistance = 500f;

    [SerializeField]
    private float verticalOffset = 0f;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    public void FitModel(GameObject model)
    {
        if (model == null || targetCamera == null)
        {
            Debug.LogError(
                "ViewerCameraFitter: модель или камера не найдены."
            );
            return;
        }

        Renderer[] renderers =
            model.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
        {
            Debug.LogWarning(
                "ViewerCameraFitter: у модели отсутствуют Renderer."
            );
            return;
        }

        // 1. Получаем исходные габариты модели.
        Bounds bounds = CalculateBounds(renderers);

        // 2. Нормализуем масштаб.
        NormalizeModelScale(model, bounds);

        // 3. Повторно рассчитываем габариты после масштабирования.
        bounds = CalculateBounds(renderers);

        // 4. Центрируем модель.
        Vector3 offset = bounds.center - model.transform.position;
        model.transform.position -= offset;

        // 5. Обновляем Bounds после центрирования.
        bounds = CalculateBounds(renderers);

        // 6. Рассчитываем расстояние до камеры.
        Vector3 extents = bounds.extents;

        float verticalFov =
            targetCamera.fieldOfView * Mathf.Deg2Rad;

        float horizontalFov =
            2f * Mathf.Atan(
                Mathf.Tan(verticalFov / 2f) *
                targetCamera.aspect
            );

        float distanceVertical =
            extents.y / Mathf.Tan(verticalFov / 2f);

        float distanceHorizontal =
            extents.x / Mathf.Tan(horizontalFov / 2f);

        float depth = extents.z;

        float distance = Mathf.Max(
            distanceVertical + depth,
            distanceHorizontal + depth
        );

        distance *= framingMargin;

        distance = Mathf.Clamp(
            distance,
            minDistance,
            maxDistance
        );

        // 7. Размещаем камеру.
        Vector3 direction = targetCamera.transform.forward;

        Vector3 center =
            bounds.center + Vector3.up * verticalOffset;

        targetCamera.transform.position =
            center - direction * distance;

        targetCamera.transform.LookAt(center);

        Debug.Log(
            $"Модель размещена. " +
            $"Размер: {GetMaxDimension(bounds):F3}, " +
            $"Расстояние камеры: {distance:F2}"
        );
    }

    private void NormalizeModelScale(
        GameObject model,
        Bounds bounds)
    {
        float currentMaxDimension = GetMaxDimension(bounds);

        if (currentMaxDimension < minModelDimension)
        {
            Debug.LogWarning(
                "ViewerCameraFitter: слишком маленькие габариты модели."
            );
            return;
        }

        float scaleFactor =
            targetMaxDimension / currentMaxDimension;

        model.transform.localScale *= scaleFactor;

        Debug.Log(
            $"Нормализация масштаба: " +
            $"коэффициент {scaleFactor:F5}"
        );
    }

    private float GetMaxDimension(Bounds bounds)
    {
        Vector3 size = bounds.size;

        return Mathf.Max(size.x, size.y, size.z);
    }

    private Bounds CalculateBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            if (renderer != null)
                bounds.Encapsulate(renderer.bounds);
        }

        return bounds;
    }
}