using UnityEngine;
using UnityEngine.EventSystems;

public class GallerySwipeController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Swipe Settings")]
    [SerializeField] private float swipeThreshold = 80f;
    [SerializeField] private float verticalTolerance = 1.3f;

    private Vector2 startPosition;

    private bool isDragging;

    private GalleryPreviewController previewController;

    public void Initialize(GalleryPreviewController controller)
    {
        previewController = controller;

        Debug.Log(
            "GallerySwipeController: PreviewController assigned."
        );
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = false;

        if (previewController == null ||
            !previewController.IsOpened)
            return;

        startPosition = eventData.position;

        previewController.BeginSwipe(startPosition);

        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || previewController == null)
            return;

        previewController.UpdateSwipe(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;

        if (previewController == null)
            return;

        Vector2 delta = eventData.position - startPosition;

        bool horizontalSwipe =
            Mathf.Abs(delta.x) >= swipeThreshold &&
            Mathf.Abs(delta.x) >=
            Mathf.Abs(delta.y) * verticalTolerance;

        previewController.EndSwipe(
            delta,
            horizontalSwipe
        );
    }
}
