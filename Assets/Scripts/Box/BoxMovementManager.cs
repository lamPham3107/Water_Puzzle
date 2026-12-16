using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Board;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Điều phối di chuyển (drag & drop), kiểm tra hợp lệ vị trí trên Board và phát sự kiện di chuyển Box.
    /// Chỉ thao tác trên các Box đã tồn tại sẵn trong level, không tạo thêm Box mới khi di chuyển.
    /// </summary>
    [DisallowMultipleComponent]
    public class BoxMovementManager : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [Tooltip("BoardManager quản lý lưới và trạng thái chiếm chỗ các ô.")]
        [SerializeField] private BoardManager boardManager;

        [Tooltip("Tự động đăng ký các Box có sẵn trong BoxesContainer khi Start().")]
        [SerializeField] private bool registerExistingBoxesOnStart = true;

        private readonly List<BoxView> _registeredBoxes = new List<BoxView>();

        private BoxView _activeDraggedBox;
        private Vector2Int _originBeforeDrag;
        private Vector2Int _currentCandidateOrigin;
        private Vector3 _dragWorldOffset;

        /// <summary>
        /// Khóa input người chơi từ bên ngoài (ví dụ khi pause hoặc chuyển màn).
        /// </summary>
        public bool IsInputLocked { get; private set; }

        /// <summary>
        /// Cờ cho biết game đang xử lý một thao tác khác (ví dụ animation hoặc xử lý lượt).
        /// </summary>
        public bool IsProcessingOperation { get; private set; }

        /// <summary>
        /// Chỉ cho phép nhận thao tác kéo thả khi không bị khóa input và không đang xử lý thao tác khác.
        /// </summary>
        public bool CanAcceptInput => !IsInputLocked && !IsProcessingOperation;

        /// <summary>
        /// Box đang được kéo hiện tại (null nếu không có).
        /// </summary>
        public BoxView ActiveDraggedBox => _activeDraggedBox;

        /// <summary>
        /// Danh sách các Box đã đăng ký trên Board.
        /// </summary>
        public IReadOnlyList<BoxView> RegisteredBoxes => _registeredBoxes;

        /// <summary>
        /// Phát ra khi người chơi bắt đầu kéo một Box.
        /// </summary>
        public event Action<BoxView> OnBoxMoveStarted;

        /// <summary>
        /// Phát ra khi Box được đặt thành công sang tọa độ mới: (box, fromOrigin, toOrigin).
        /// </summary>
        public event Action<BoxView, Vector2Int, Vector2Int> OnBoxMoved;

        /// <summary>
        /// Phát ra khi thao tác di chuyển bị hủy hoặc vị trí thả không hợp lệ (Box quay về vị trí cũ).
        /// </summary>
        public event Action<BoxView> OnBoxMoveCancelled;

        /// <summary>
        /// Phát ra khi một Box trên Board bị phá hủy và gỡ khỏi hệ thống.
        /// </summary>
        public event Action<BoxView> OnBoxDestroyed;

        private void Awake()
        {
            if (boardManager == null)
            {
                boardManager = FindFirstObjectByType<BoardManager>();
            }
        }

        private void Start()
        {
            if (registerExistingBoxesOnStart)
            {
                RegisterExistingBoxes();
            }
        }

        /// <summary>
        /// Khóa hoặc mở khóa input kéo thả Box. Nếu khóa khi đang kéo sẽ hủy lượt kéo hiện tại.
        /// </summary>
        public void SetInputLocked(bool locked)
        {
            IsInputLocked = locked;
            if (locked && _activeDraggedBox != null)
            {
                CancelActiveDrag();
            }
        }

        /// <summary>
        /// Đánh dấu game đang xử lý một thao tác khác để chặn input kéo thả.
        /// </summary>
        public void SetProcessingOperation(bool processing)
        {
            IsProcessingOperation = processing;
            if (processing && _activeDraggedBox != null)
            {
                CancelActiveDrag();
            }
        }

        /// <summary>
        /// Tìm và đăng ký toàn bộ các BoxView đã tồn tại sẵn trong BoxesContainer lên BoardManager.
        /// </summary>
        public void RegisterExistingBoxes()
        {
            if (boardManager == null)
            {
                boardManager = FindFirstObjectByType<BoardManager>();
            }

            if (boardManager == null)
            {
                Debug.LogWarning("[BoxMovementManager] Không tìm thấy BoardManager trong Scene.", this);
                return;
            }

            boardManager.EnsureBoardBuilt();
            _registeredBoxes.Clear();

            RectTransform container = boardManager.BoxesContainer;
            BoxView[] existingBoxes = container.GetComponentsInChildren<BoxView>(false);

            for (int i = 0; i < existingBoxes.Length; i++)
            {
                RegisterBox(existingBoxes[i]);
            }
        }

        /// <summary>
        /// Đăng ký một BoxView cụ thể vào hệ thống di chuyển và BoardManager.
        /// </summary>
        public bool RegisterBox(BoxView boxView)
        {
            if (boxView == null || boardManager == null)
            {
                return false;
            }

            boxView.EnsureInitialized();

            if (!boardManager.RegisterBox(boxView))
            {
                return false;
            }

            if (!_registeredBoxes.Contains(boxView))
            {
                _registeredBoxes.Add(boxView);
                boxView.OnDestroyed += HandleBoxDestroyed;
            }

            BoxDragHandler dragHandler = boxView.GetComponent<BoxDragHandler>();
            if (dragHandler != null)
            {
                dragHandler.SetMovementManager(this);
            }

            return true;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _registeredBoxes.Count; i++)
            {
                if (_registeredBoxes[i] != null)
                {
                    _registeredBoxes[i].OnDestroyed -= HandleBoxDestroyed;
                }
            }
        }

        private void HandleBoxDestroyed(BoxView destroyedBox)
        {
            if (destroyedBox == null)
            {
                return;
            }

            destroyedBox.OnDestroyed -= HandleBoxDestroyed;

            if (_activeDraggedBox == destroyedBox)
            {
                ClearActiveDragState();
            }

            _registeredBoxes.Remove(destroyedBox);

            if (boardManager != null)
            {
                boardManager.UnregisterBox(destroyedBox);
            }

            OnBoxDestroyed?.Invoke(destroyedBox);
        }

        /// <summary>
        /// Kiểm tra một BoxView có thể bắt đầu kéo lúc này hay không.
        /// </summary>
        public bool CanStartDrag(BoxView boxView)
        {
            return CanAcceptInput
                && _activeDraggedBox == null
                && boxView != null
                && boxView.BaseModel != null
                && boardManager != null
                && boardManager.IsInitialized;
        }

        /// <summary>
        /// Bắt đầu phiên kéo Box từ tọa độ màn hình (chuột hoặc cảm ứng).
        /// </summary>
        public bool BeginDrag(BoxView boxView, Vector2 screenPosition, Camera eventCamera)
        {
            if (!CanStartDrag(boxView))
            {
                return false;
            }

            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                boardManager.BoardRectTransform,
                screenPosition,
                eventCamera,
                out Vector3 pointerWorldPos))
            {
                return false;
            }

            _activeDraggedBox = boxView;
            _originBeforeDrag = boxView.BaseModel.BoardPosition;
            _currentCandidateOrigin = _originBeforeDrag;
            _dragWorldOffset = boxView.ShapeController.RectTransform.position - pointerWorldPos;

            boxView.transform.SetAsLastSibling();
            OnBoxMoveStarted?.Invoke(boxView);
            return true;
        }

        /// <summary>
        /// Cập nhật vị trí kéo của Box, luôn snap theo lưới và giữ toàn bộ Shape nằm trong Board.
        /// </summary>
        public void UpdateDrag(BoxView boxView, Vector2 screenPosition, Camera eventCamera)
        {
            if (_activeDraggedBox == null || _activeDraggedBox != boxView)
            {
                return;
            }

            if (!CanAcceptInput)
            {
                CancelActiveDrag();
                return;
            }

            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                boardManager.BoardRectTransform,
                screenPosition,
                eventCamera,
                out Vector3 pointerWorldPos))
            {
                return;
            }

            Vector3 desiredBoxWorldPos = pointerWorldPos + _dragWorldOffset;
            Vector2Int shapeBounds = boxView.ShapeController.GridBounds;

            Vector2Int rawOrigin = boardManager.BoxWorldPositionToOriginGrid(desiredBoxWorldPos, shapeBounds);
            Vector2Int clampedOrigin = boardManager.ClampShapeOriginToBoard(rawOrigin, shapeBounds);
            Vector2Int validOrigin = FindFurthestValidOrigin(boxView.BaseModel, _currentCandidateOrigin, clampedOrigin);

            _currentCandidateOrigin = validOrigin;
            Vector3 targetWorldPos = boardManager.GetShapeWorldPosition(validOrigin, shapeBounds);
            boxView.ShapeController.RectTransform.position = Vector3.Lerp(
                boxView.ShapeController.RectTransform.position,
                targetWorldPos,
                Mathf.Clamp01(Time.unscaledDeltaTime * 25f));
        }

        private Vector2Int FindFurthestValidOrigin(BoxModel model, Vector2Int fromOrigin, Vector2Int toOrigin)
        {
            if (model == null || boardManager == null)
            {
                return toOrigin;
            }

            if (model.MoveAxis == BoxMoveAxis.VerticalOnly)
            {
                toOrigin.x = fromOrigin.x;
            }
            else if (model.MoveAxis == BoxMoveAxis.HorizontalOnly)
            {
                toOrigin.y = fromOrigin.y;
            }

            Vector2Int current = fromOrigin;
            int safety = Mathf.Abs(toOrigin.x - fromOrigin.x) + Mathf.Abs(toOrigin.y - fromOrigin.y) + 1;

            while (current != toOrigin && safety-- > 0)
            {
                bool moved = false;

                if (current.x != toOrigin.x)
                {
                    int stepX = toOrigin.x > current.x ? 1 : -1;
                    Vector2Int nextX = new Vector2Int(current.x + stepX, current.y);
                    if (boardManager.CanPlaceBox(model, nextX, model))
                    {
                        current = nextX;
                        moved = true;
                    }
                }

                if (current.y != toOrigin.y)
                {
                    int stepY = toOrigin.y > current.y ? 1 : -1;
                    Vector2Int nextY = new Vector2Int(current.x, current.y + stepY);
                    if (boardManager.CanPlaceBox(model, nextY, model))
                    {
                        current = nextY;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            return current;
        }

        /// <summary>
        /// Kết thúc kéo Box, kiểm tra biên & va chạm và cập nhật Board hoặc hoàn trả về vị trí cũ.
        /// </summary>
        public bool EndDrag(BoxView boxView, Vector2 screenPosition, Camera eventCamera)
        {
            if (_activeDraggedBox == null || _activeDraggedBox != boxView)
            {
                return false;
            }

            UpdateDrag(boxView, screenPosition, eventCamera);
            if (_activeDraggedBox != boxView)
            {
                return false;
            }

            return CompleteActiveMove(_currentCandidateOrigin);
        }

        /// <summary>
        /// Thực hiện kiểm tra đặt Box đang kéo tại targetOrigin; dùng chung cho EndDrag và test tự động.
        /// </summary>
        public bool CompleteActiveMove(Vector2Int targetOrigin)
        {
            if (_activeDraggedBox == null)
            {
                return false;
            }

            BoxView movingBox = _activeDraggedBox;
            movingBox.transform.localScale = Vector3.one;
            Vector2Int previousOrigin = _originBeforeDrag;
            ClearActiveDragState();

            if (targetOrigin == previousOrigin)
            {
                boardManager.SnapBoxToBoard(movingBox);
                OnBoxMoveCancelled?.Invoke(movingBox);
                return false;
            }

            if (boardManager.TryMoveBox(movingBox, targetOrigin))
            {
                OnBoxMoved?.Invoke(movingBox, previousOrigin, targetOrigin);
                return true;
            }

            boardManager.SnapBoxToBoard(movingBox);
            OnBoxMoveCancelled?.Invoke(movingBox);
            return false;
        }

        /// <summary>
        /// Hủy phiên kéo hiện tại và trả Box về vị trí trước khi kéo.
        /// </summary>
        public void CancelActiveDrag()
        {
            if (_activeDraggedBox == null)
            {
                return;
            }

            BoxView cancelledBox = _activeDraggedBox;
            cancelledBox.transform.localScale = Vector3.one;
            ClearActiveDragState();

            if (boardManager != null)
            {
                boardManager.SnapBoxToBoard(cancelledBox);
            }

            OnBoxMoveCancelled?.Invoke(cancelledBox);
        }

        /// <summary>
        /// Di chuyển trực tiếp một Box đến tọa độ mới (chủ yếu dùng cho kiểm thử hoặc logic game).
        /// </summary>
        public bool TryMoveBoxTo(BoxView boxView, Vector2Int targetOrigin)
        {
            if (!CanAcceptInput || boxView == null || boxView.BaseModel == null || boardManager == null)
            {
                return false;
            }

            Vector2Int previousOrigin = boxView.BaseModel.BoardPosition;
            OnBoxMoveStarted?.Invoke(boxView);

            if (targetOrigin == previousOrigin || !boardManager.TryMoveBox(boxView, targetOrigin))
            {
                boardManager.SnapBoxToBoard(boxView);
                OnBoxMoveCancelled?.Invoke(boxView);
                return false;
            }

            OnBoxMoved?.Invoke(boxView, previousOrigin, targetOrigin);
            return true;
        }

        private void ClearActiveDragState()
        {
            _activeDraggedBox = null;
            _dragWorldOffset = Vector3.zero;
        }
    }
}
