using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GalleryPreviewController : MonoBehaviour
{
    [Header("Gallery")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform galleryContent;

    [Header("Preview")]
    [SerializeField] private RectTransform previewArea;

    [Header("Animation")]
    [SerializeField] private float animationDuration = 0.3f;
    [SerializeField] private float previewPadding = 8f;

    [Header("Swipe Animation")]
    [SerializeField] private float swipeResistance = 0.25f;


    private readonly List<RectTransform> items = new List<RectTransform>();
    private readonly Dictionary<RectTransform, int> originalIndexes = new Dictionary<RectTransform, int>();
    private int currentIndex = -1;
    private Coroutine animationCoroutine;
    private bool isTransitioning;    
    private bool isDragging;
    private RectTransform dragOldItem;
    private RectTransform dragNewItem;
    private int dragTargetIndex = -1;
    private float dragStartX;
    private float dragWidth;
    private float dragCurrentX;

    public bool IsOpened { get; private set; }
    public int CurrentIndex => currentIndex;

    // Получение выбранной карточки.
    public RectTransform GetCurrentItem()
    {
        if (!IsOpened)
            return null;

        if (currentIndex < 0 || currentIndex >= items.Count)
            return null;

        return items[currentIndex];
    }


    /// <summary>
    /// Удаляет текущую карточку и выбирает следующую.
    /// Возвращает true, если в галерее остались модели.
    /// </summary>
    public bool RemoveCurrentItemAfterDeletion()
    {
        if (!IsOpened || currentIndex < 0 || currentIndex >= items.Count)
            return false;

        int deletedIndex = currentIndex;

        RectTransform deletedItem = items[deletedIndex];

        items.RemoveAt(deletedIndex);

        if (deletedItem != null)
        {
            originalIndexes.Remove(deletedItem);
            Destroy(deletedItem.gameObject);
        }

        // Если моделей больше нет.
        if (items.Count == 0)
        {
            currentIndex = -1;
            IsOpened = false;
            isTransitioning = false;
            isDragging = false;

            if (scrollRect != null)
                scrollRect.enabled = true;

            if (galleryContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(galleryContent);

            return false;
        }

        // После удаления выбираем карточку на освободившемся индексе.
        // Если удалена последняя карточка — выбираем предыдущую.
        currentIndex = Mathf.Min(deletedIndex, items.Count - 1);

        for (int i = 0; i < items.Count; i++)
        {
            RectTransform item = items[i];

            if (item == null)
                continue;

            if (i == currentIndex)
            {
                item.gameObject.SetActive(true);
                item.SetParent(previewArea, false);

                item.anchorMin = new Vector2(0.5f, 0.5f);
                item.anchorMax = new Vector2(0.5f, 0.5f);
                item.pivot = new Vector2(0.5f, 0.5f);

                item.anchoredPosition = Vector2.zero;
                item.sizeDelta = GetPreviewSize();
                item.SetAsLastSibling();
            }
            else
            {
                RestoreItem(item);
                item.gameObject.SetActive(false);
            }
        }

        IsOpened = true;
        isTransitioning = false;
        isDragging = false;

        if (scrollRect != null)
            scrollRect.enabled = false;

        return true;
    }


    private void Awake()
    {
        if (galleryContent == null || previewArea == null)        
            Debug.LogError("GalleryPreviewController: Не назначены необходимые Transform.");
        
    }

    // Закрытие предпросмотра.
    public void Close()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        // Возвращаем все карточки в исходную сетку.
        for (int i = 0; i < items.Count; i++)
        {
            RectTransform item = items[i];

            if (item == null)
                continue;

            RestoreItem(item);
            item.gameObject.SetActive(true);
        }

        isTransitioning = false;
        IsOpened = false;
        currentIndex = -1;

        if (scrollRect != null)
            scrollRect.enabled = true;
        if (galleryContent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(galleryContent);

        isDragging = false;
        dragOldItem = null;
        dragNewItem = null;
        dragTargetIndex = -1;
        dragCurrentX = 0f;
    }
    // Завершение перетаскивания.
    public void EndSwipe(Vector2 delta, bool shouldSwitch)
    {
        if (!isDragging)
            return;

        isDragging = false;

        bool canSwitch = shouldSwitch && dragNewItem != null && dragTargetIndex >= 0;

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        animationCoroutine = StartCoroutine(AnimateDragRelease(canSwitch));
    }
    // Начало перетаскивания.
    public void BeginSwipe(Vector2 pointerPosition)
    {
        if (!IsOpened || isTransitioning || isDragging)
            return;
        if (currentIndex < 0 || currentIndex >= items.Count)
            return;

        dragOldItem = items[currentIndex];

        if (dragOldItem == null)
            return;

        isDragging = true;
        dragStartX = pointerPosition.x;
        dragCurrentX = 0f;
        dragWidth = previewArea.rect.width;
        dragTargetIndex = -1;
        dragNewItem = null;
    }
    // Движение карточки вслед за пальцем.
    public void UpdateSwipe(Vector2 pointerPosition)
    {
        if (!isDragging || dragOldItem == null)
            return;

        float deltaX = pointerPosition.x - dragStartX;

        if (Mathf.Abs(deltaX) < 1f)
        {
            RemoveDragPreview();
            dragOldItem.anchoredPosition = Vector2.zero;
            return;
        }

        dragCurrentX = deltaX;

        // Определяем направление и индекс следующей модели.
        int targetIndex = deltaX < 0 ? currentIndex + 1 : currentIndex - 1;

        // Проверяем наличие модели в выбранном направлении.
        if (targetIndex < 0 || targetIndex >= items.Count)
        {
            RemoveDragPreview();
            // Эффект сопротивления на границе галереи.
            dragOldItem.anchoredPosition = new Vector2(deltaX * swipeResistance, 0f);

            return;
        }
        // Если направление изменилось, меняем следующую модель.
        if (dragTargetIndex != targetIndex)
        {
            RemoveDragPreview();

            dragTargetIndex = targetIndex;
            dragNewItem = items[targetIndex];

            if (dragNewItem == null)
                return;

            PrepareDragPreview(dragNewItem);
        }
        if (dragNewItem == null)
            return;

        float direction = Mathf.Sign(deltaX);

        // Текущая карточка движется вслед за пальцем.
        dragOldItem.anchoredPosition = new Vector2(deltaX, 0f);
        // Следующая карточка движется с противоположной стороны.
        dragNewItem.anchoredPosition = new Vector2(deltaX - direction * dragWidth, 0f);
    }
    // Регистрация карточки.
    public int RegisterItem(RectTransform item)
    {
        if (item == null || items.Contains(item))
            return -1;

        int index = items.Count;

        items.Add(item);
        originalIndexes.Add(item, index);

        return index;
    }
    // Очистка списка карточек.
    public void ClearItems()
    {
        Close();

        items.Clear();
        originalIndexes.Clear();

        currentIndex = -1;
    }
    // Открытие карточки.
    public void Open(int index)
    {
        if (isDragging || isTransitioning)
            return;
        if (index < 0 || index >= items.Count)
            return;

        if (IsOpened)
        {
            if (currentIndex == index || isTransitioning)
                return;

            StartSwitch(index);
            return;
        }

        IsOpened = true;

        if (scrollRect != null)
            scrollRect.enabled = false;

        currentIndex = index;

        ShowCurrent();
    }
    // Следующая модель.
    public void ShowNext()
    {
        if (!IsOpened || isTransitioning)
            return;
        if (currentIndex >= items.Count - 1)
            return;

        StartSwitch(currentIndex + 1);
    }
    // Предыдущая модель.
    public void ShowPrevious()
    {
        if (!IsOpened || isTransitioning)
            return;
        if (currentIndex <= 0)
            return;

        StartSwitch(currentIndex - 1);
    }

    // Первоначальное отображение модели.
    private void ShowCurrent()
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null)
                items[i].gameObject.SetActive(i == currentIndex);
        }

        RectTransform currentItem = items[currentIndex];

        if (currentItem == null)
            return;
        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        animationCoroutine = StartCoroutine(AnimateToPreview(currentItem));
    }
    // Плавное увеличение карточки.
    private IEnumerator AnimateToPreview(RectTransform item)
    {
        if (item == null || previewArea == null)
            yield break;

        Vector3[] corners = new Vector3[4];

        item.GetWorldCorners(corners);
        item.SetParent(previewArea, true);

        Vector3 bottomLeft = previewArea.InverseTransformPoint(corners[0]);
        Vector3 topRight = previewArea.InverseTransformPoint(corners[2]);
        Vector2 initialPosition = (bottomLeft + topRight) * 0.5f;
        Vector2 initialSize = new Vector2(topRight.x - bottomLeft.x, topRight.y - bottomLeft.y);

        item.anchorMin = new Vector2(0.5f, 0.5f);
        item.anchorMax = new Vector2(0.5f, 0.5f);
        item.pivot = new Vector2(0.5f, 0.5f);
        item.anchoredPosition = initialPosition;
        item.sizeDelta = initialSize;

        Vector2 targetSize = GetPreviewSize();

        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / animationDuration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            item.anchoredPosition = Vector2.Lerp(initialPosition, Vector2.zero, smoothProgress);
            item.sizeDelta = Vector2.Lerp(initialSize, targetSize, smoothProgress);

            yield return null;
        }

        item.anchoredPosition = Vector2.zero;
        item.sizeDelta = targetSize;

        animationCoroutine = null;
    }
    // Запуск переключения модели.
    private void StartSwitch(int nextIndex)
    {
        if (nextIndex < 0 || nextIndex >= items.Count)
            return;
        if (nextIndex == currentIndex || isTransitioning)
            return;

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        animationCoroutine = StartCoroutine(AnimateSwitch(nextIndex));
    }
    // Анимация переключения двух моделей.
    private IEnumerator AnimateSwitch(int nextIndex)
    {
        RectTransform oldItem = items[currentIndex];
        RectTransform newItem = items[nextIndex];

        if (oldItem == null || newItem == null)
            yield break;

        isTransitioning = true;

        // Определяем направление движения.
        float direction = nextIndex > currentIndex ? -1f : 1f;
        Vector2 previewSize = GetPreviewSize();
        float width = previewArea.rect.width;
        // Подготавливаем текущую модель.
        oldItem.anchoredPosition = Vector2.zero;
        oldItem.sizeDelta = previewSize;
        // Подготавливаем следующую модель.
        newItem.gameObject.SetActive(true);

        newItem.SetParent(previewArea, false);
        newItem.anchorMin = new Vector2(0.5f, 0.5f);
        newItem.anchorMax = new Vector2(0.5f, 0.5f);
        newItem.pivot = new Vector2(0.5f, 0.5f);
        newItem.sizeDelta = previewSize;

        // Новая модель появляется с противоположной стороны.
        Vector2 incomingStart = new Vector2(-direction * width, 0f);
        // Старая модель уходит за противоположный край.
        Vector2 outgoingEnd = new Vector2(direction * width, 0f);

        newItem.anchoredPosition = incomingStart;

        float elapsed = 0f;

        // Одновременная анимация обеих моделей.
        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / animationDuration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            oldItem.anchoredPosition = Vector2.Lerp(Vector2.zero, outgoingEnd, smoothProgress);
            newItem.anchoredPosition = Vector2.Lerp(incomingStart, Vector2.zero, smoothProgress);

            yield return null;
        }

        // Фиксируем конечное положение.
        oldItem.anchoredPosition = outgoingEnd;
        newItem.anchoredPosition = Vector2.zero;

        // Возвращаем старую карточку в сетку.
        RestoreItem(oldItem);

        oldItem.gameObject.SetActive(false);

        // Обновляем текущий индекс.
        currentIndex = nextIndex;

        isTransitioning = false;
        animationCoroutine = null;
    }
    // Получение размера области предпросмотра.
    private Vector2 GetPreviewSize()
    {
        Rect area = previewArea.rect;

        return new Vector2(Mathf.Max(0f, area.width - previewPadding * 2f), Mathf.Max(0f, area.height - previewPadding * 2f));
    }
    // Подготовка следующей карточки.
    private void PrepareDragPreview(RectTransform item)
    {
        if (item == null)
            return;

        item.gameObject.SetActive(true);
        item.SetParent(previewArea, false);
        item.anchorMin = new Vector2(0.5f, 0.5f);
        item.anchorMax = new Vector2(0.5f, 0.5f);
        item.pivot = new Vector2(0.5f, 0.5f);
        item.sizeDelta = GetPreviewSize();

        float direction = Mathf.Sign(dragCurrentX);

        item.anchoredPosition = new Vector2(-direction * dragWidth, 0f);
        item.SetAsLastSibling();
    }
    // Удаление временной карточки при смене направления.
    private void RemoveDragPreview()
    {
        if (dragNewItem != null)
        {
            RestoreItem(dragNewItem);
            dragNewItem.gameObject.SetActive(false);
        }

        dragNewItem = null;
        dragTargetIndex = -1;
    }
    // Плавное завершение свайпа или возврат карточки.
    private IEnumerator AnimateDragRelease(bool commit)
    {
        if (dragOldItem == null)
            yield break;

        isTransitioning = true;

        float direction = Mathf.Sign(dragCurrentX);

        Vector2 oldStart = dragOldItem.anchoredPosition;
        Vector2 oldTarget = commit ? new Vector2(direction * dragWidth, 0f) : Vector2.zero;
        Vector2 newStart = dragNewItem != null ? dragNewItem.anchoredPosition : Vector2.zero;
        Vector2 newTarget = commit ? Vector2.zero : new Vector2(-direction * dragWidth, 0f);

        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / animationDuration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            dragOldItem.anchoredPosition = Vector2.Lerp(oldStart, oldTarget, smoothProgress);

            if (dragNewItem != null)            
                dragNewItem.anchoredPosition = Vector2.Lerp(newStart, newTarget, smoothProgress);            

            yield return null;
        }

        dragOldItem.anchoredPosition = oldTarget;

        if (commit && dragNewItem != null)
        {
            dragNewItem.anchoredPosition = Vector2.zero;

            RestoreItem(dragOldItem);
            dragOldItem.gameObject.SetActive(false);

            currentIndex = dragTargetIndex;
        }
        else
        {
            RestoreItem(dragNewItem);

            if (dragNewItem != null)
                dragNewItem.gameObject.SetActive(false);

            dragOldItem.anchoredPosition = Vector2.zero;
        }

        dragOldItem = null;
        dragNewItem = null;
        dragTargetIndex = -1;
        isTransitioning = false;
        animationCoroutine = null;
    }
    // Возвращение карточки в исходную сетку.
    private void RestoreItem(RectTransform item)
    {
        if (item == null)
            return;

        item.SetParent(galleryContent, false);

        if (originalIndexes.TryGetValue(item, out int index))        
            item.SetSiblingIndex(Mathf.Clamp(index, 0, galleryContent.childCount - 1));        
    }
    // Возвращение текущей модели в сетку.
    private void RestoreCurrentItem()
    {
        if (currentIndex < 0 || currentIndex >= items.Count)
            return;

        RectTransform item = items[currentIndex];

        if (item == null)
            return;

        RestoreItem(item);
        item.gameObject.SetActive(true);
    }
}
