using UnityEngine;
using UnityEngine.EventSystems;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Nhận sự kiện con trỏ (chuột và cảm ứng) từ Unity EventSystem trên một BoxView
    /// và chuyển tiếp cho BoxMovementManager xử lý kéo thả theo lưới.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxView))]
    public class BoxDragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const int NoPointer = int.MinValue;

        [SerializeField] private BoxMovementManager movementManager;

        private BoxView _boxView;
        private int _activePointerId = NoPointer;

        private BoxView TargetBoxView
        {
            get
            {
                if (_boxView == null)
                {
                    _boxView = GetComponent<BoxView>();
                }
                return _boxView;
            }
        }

        private void Awake()
        {
            _boxView = GetComponent<BoxView>();
            ResolveMovementManager();
        }

        private void OnDisable()
        {
            if (_activePointerId != NoPointer && movementManager != null && movementManager.ActiveDraggedBox == TargetBoxView)
            {
                movementManager.CancelActiveDrag();
            }

            _activePointerId = NoPointer;
        }

        /// <summary>
        /// Gán tham chiếu BoxMovementManager từ hệ thống quản lý.
        /// </summary>
        public void SetMovementManager(BoxMovementManager manager)
        {
            movementManager = manager;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Cần implement IPointerDownHandler để EventSystem nhận diện đầy đủ cả chuột và touch.
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            ResolveMovementManager();
            if (movementManager == null || _activePointerId != NoPointer)
            {
                return;
            }

            if (movementManager.BeginDrag(TargetBoxView, eventData.position, eventData.pressEventCamera))
            {
                _activePointerId = eventData.pointerId;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (movementManager == null || eventData.pointerId != _activePointerId)
            {
                return;
            }

            movementManager.UpdateDrag(TargetBoxView, eventData.position, eventData.pressEventCamera);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (movementManager == null || eventData.pointerId != _activePointerId)
            {
                return;
            }

            _activePointerId = NoPointer;
            movementManager.EndDrag(TargetBoxView, eventData.position, eventData.pressEventCamera);
        }

        private void ResolveMovementManager()
        {
            if (movementManager == null)
            {
                movementManager = FindFirstObjectByType<BoxMovementManager>();
            }
        }
    }
}
