
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.EventSystems;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Управляет отображением активной 3D-модели в Viewer.
/// Отвечает за вращение, приближение, перемещение и сброс положения.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    [Header("Rotation")]
    [SerializeField, Min(0.01f)]
    private float rotationSpeed = 0.2f;

    [Header("Zoom")]
    [SerializeField, Min(0.01f)]
    private float zoomSpeed = 2f;

    [SerializeField, Min(0.01f)]
    private float minDistanceMultiplier = 0.15f;

    [SerializeField, Min(1f)]
    private float maxDistanceMultiplier = 10f;

    [Header("Pan")]
    [SerializeField, Min(0.01f)]
    private float panSpeed = 1f;

    // Активная модель.
    private Transform targetModel;

    // Геометрический центр модели.
    private Vector3 pivotPoint;

    // Начальное состояние модели.
    private Vector3 initialModelPosition;
    private Quaternion initialModelRotation;

    // Начальное состояние камеры.
    private Vector3 initialCameraPosition;
    private Quaternion initialCameraRotation;

    // Начальная точка вращения.
    private Vector3 initialPivotPoint;

    // Начальное расстояние камеры.
    private float initialDistance;

    // Текущие ограничения приближения.
    private float minDistance;
    private float maxDistance;

    private bool isInitialized;
    private bool resetTriggered;

    // --------------------------------------------------
    // INITIALIZATION
    // --------------------------------------------------

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
        {
            Debug.LogError(
                "CameraController: камера не найдена."
            );

            enabled = false;
            return;
        }

        EnhancedTouchSupport.Enable();
    }

    private void OnDestroy()
    {
        if (EnhancedTouchSupport.enabled)
            EnhancedTouchSupport.Disable();
    }

    // --------------------------------------------------
    // TARGET MODEL
    // --------------------------------------------------

    /// <summary>
    /// Устанавливает активную модель и сохраняет
    /// её исходное положение после кадрирования.
    /// </summary>
    public void SetTarget(GameObject model)
    {
        if (model == null)
        {
            ClearTarget();
            return;
        }

        if (targetCamera == null)
        {
            Debug.LogError(
                "CameraController: отсутствует камера."
            );

            return;
        }

        targetModel = model.transform;

        pivotPoint = CalculateModelCenter();

        SaveInitialState();

        isInitialized = true;
        resetTriggered = false;

        Debug.Log(
            "CameraController: активная модель установлена — "
            + model.name
        );
    }

    /// <summary>
    /// Сбрасывает ссылку на активную модель.
    /// </summary>
    public void ClearTarget()
    {
        targetModel = null;
        isInitialized = false;
        resetTriggered = false;
    }

    // --------------------------------------------------
    // INITIAL STATE
    // --------------------------------------------------

    private void SaveInitialState()
    {
        initialModelPosition = targetModel.position;
        initialModelRotation = targetModel.rotation;

        initialCameraPosition = targetCamera.transform.position;
        initialCameraRotation = targetCamera.transform.rotation;

        initialPivotPoint = pivotPoint;

        initialDistance = Vector3.Distance(
            targetCamera.transform.position,
            pivotPoint
        );

        minDistance = Mathf.Max(
            0.01f,
            initialDistance * minDistanceMultiplier
        );

        maxDistance = Mathf.Max(
            minDistance,
            initialDistance * maxDistanceMultiplier
        );
    }

    // --------------------------------------------------
    // UPDATE
    // --------------------------------------------------

    private void Update()
    {
        if (!isInitialized || targetModel == null)
            return;

        HandleTouchInput();

#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouseInput();
#endif
    }

    // --------------------------------------------------
    // TOUCH INPUT
    // --------------------------------------------------

    private void HandleTouchInput()
    {
        var touches = Touch.activeTouches;

        if (touches.Count == 0)
        {
            resetTriggered = false;
            return;
        }

        // Три касания — сброс.
        if (touches.Count >= 3)
        {
            if (!resetTriggered)
            {
                foreach (var touch in touches)
                {
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                    {
                        ResetTransform();
                        resetTriggered = true;
                        return;
                    }
                }
            }

            return;
        }

        resetTriggered = false;

        // Не обрабатываем касания по UI.
        if (IsPointerOverUI(touches[0].touchId))
            return;

        // Один палец — вращение.
        if (touches.Count == 1)
        {
            HandleRotation(touches[0]);
        }

        // Два пальца — приближение и перемещение.
        else if (touches.Count == 2)
        {
            HandlePinch(touches[0], touches[1]);
            HandlePan(touches[0], touches[1]);
        }
    }

    // --------------------------------------------------
    // ROTATION
    // --------------------------------------------------

    private void HandleRotation(Touch touch)
    {
        if (touch.phase != UnityEngine.InputSystem.TouchPhase.Moved)
            return;

        Vector2 delta = touch.delta;

        RotateModel(delta);
    }

    private void RotateModel(Vector2 delta)
    {
        float horizontal = delta.x * rotationSpeed;
        float vertical = delta.y * rotationSpeed;

        // Вращение вокруг вертикальной оси мира.
        targetModel.RotateAround(
            pivotPoint,
            Vector3.up,
            horizontal
        );

        // Вращение относительно горизонтальной оси камеры.
        targetModel.RotateAround(
            pivotPoint,
            targetCamera.transform.right,
            -vertical
        );
    }

    // --------------------------------------------------
    // ZOOM
    // --------------------------------------------------

    private void HandlePinch(Touch touch0, Touch touch1)
    {
        Vector2 current0 = touch0.screenPosition;
        Vector2 current1 = touch1.screenPosition;

        Vector2 previous0 = current0 - touch0.delta;
        Vector2 previous1 = current1 - touch1.delta;

        float currentDistance = Vector2.Distance(
            current0,
            current1
        );

        float previousDistance = Vector2.Distance(
            previous0,
            previous1
        );

        float delta = currentDistance - previousDistance;

        Zoom(delta);
    }

    private void Zoom(float delta)
    {
        if (Mathf.Approximately(delta, 0f))
            return;

        float currentDistance = Vector3.Distance(
            targetCamera.transform.position,
            pivotPoint
        );

        // Разведение пальцев приближает камеру.
        float distanceChange =
            delta * initialDistance / Mathf.Max(1, Screen.height)
            * zoomSpeed;

        float newDistance = Mathf.Clamp(
            currentDistance - distanceChange,
            minDistance,
            maxDistance
        );

        Vector3 direction =
            (targetCamera.transform.position - pivotPoint).normalized;

        targetCamera.transform.position =
            pivotPoint + direction * newDistance;

        targetCamera.transform.LookAt(pivotPoint);
    }

    // --------------------------------------------------
    // PAN
    // --------------------------------------------------

    private void HandlePan(Touch touch0, Touch touch1)
    {
        Vector2 averageDelta = (touch0.delta + touch1.delta) * 0.5f;

        Pan(averageDelta);
    }

    private void Pan(Vector2 delta)
    {
        if (delta.sqrMagnitude < 0.001f)
            return;

        float distance = Vector3.Distance(targetCamera.transform.position, pivotPoint);
        float scale = distance / Mathf.Max(1, Screen.height) * panSpeed;

        Vector3 translation = targetCamera.transform.right * delta.x * scale + targetCamera.transform.up * delta.y * scale;

        //Меняем направление смещение, что бы следовало за пальцами
        translation *= -1;

        // Перемещаем камеру и точку вращения вместе.
        // Координаты модели при этом не меняются.
        targetCamera.transform.position += translation;
        pivotPoint += translation;
    }

    // --------------------------------------------------
    // MOUSE INPUT
    // --------------------------------------------------

#if UNITY_EDITOR || UNITY_STANDALONE

    private void HandleMouseInput()
    {
        if (Mouse.current == null)
            return;

        Mouse mouse = Mouse.current;

        // Не взаимодействуем с моделью через UI.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        // Левая кнопка — вращение.
        if (mouse.leftButton.isPressed)
        {
            RotateModel(mouse.delta.ReadValue());
        }

        // Правая кнопка — перемещение.
        if (mouse.rightButton.isPressed)
        {
            Pan(mouse.delta.ReadValue());
        }

        // Колесо — приближение.
        float scroll = mouse.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) > 0.01f)
        {
            Zoom(scroll * 10f);
        }
    }

#endif

    // --------------------------------------------------
    // RESET
    // --------------------------------------------------

    /// <summary>
    /// Восстанавливает исходное положение модели и камеры.
    /// </summary>
    public void ResetTransform()
    {
        if (!isInitialized || targetModel == null)
            return;

        targetModel.position = initialModelPosition;
        targetModel.rotation = initialModelRotation;

        targetCamera.transform.position = initialCameraPosition;
        targetCamera.transform.rotation = initialCameraRotation;

        pivotPoint = initialPivotPoint;

        Debug.Log(
            "CameraController: положение камеры и модели сброшено."
        );
    }

    // --------------------------------------------------
    // MODEL BOUNDS
    // --------------------------------------------------

    private Vector3 CalculateModelCenter()
    {
        Renderer[] renderers =
            targetModel.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return targetModel.position;

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            if (renderer != null)
                bounds.Encapsulate(renderer.bounds);
        }

        return bounds.center;
    }

    // --------------------------------------------------
    // UI CHECK
    // --------------------------------------------------

    private bool IsPointerOverUI(int pointerId)
    {
        if (EventSystem.current == null)
            return false;

        return EventSystem.current.IsPointerOverGameObject(
            pointerId
        );
    }
}
