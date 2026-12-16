using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Board;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    [Serializable]
    public struct BoxSnapshotEntry
    {
        public int uniqueId;
        public BoxType boxType;
        public BoxColorType colorType;
        public Vector2Int gridPosition;
        public ShapeData shapeData;
        public ShapeRotation rotation;
        public int currentWater;
        public int capacity;
        public bool isDestroyed;
    }

    public class BoardSnapshot
    {
        public List<BoxSnapshotEntry> Entries { get; }

        public BoardSnapshot(List<BoxSnapshotEntry> entries)
        {
            Entries = entries ?? new List<BoxSnapshotEntry>();
        }
    }

    /// <summary>
    /// Quản lý Undo nguyên tử theo Snapshot (hoàn tác trọn vẹn nước đi + chuỗi chuyển nước/phá hủy)
    /// và Restart Level về trạng thái ban đầu.
    /// </summary>
    [DisallowMultipleComponent]
    public class UndoManager : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoxMovementManager movementManager;
        [SerializeField] private BoardChainController chainController;
        [SerializeField] private BoxAdjacencyDetector adjacencyDetector;
        [SerializeField] private LevelLoader levelLoader;

        [Header("Prefab (tùy chọn)")]
        [SerializeField] private WaterBox waterBoxPrefab;
        [SerializeField] private EmptyBox emptyBoxPrefab;

        private readonly Stack<BoardSnapshot> _undoStack = new Stack<BoardSnapshot>();
        private BoardSnapshot _pendingPreMoveSnapshot;
        private BoardSnapshot _initialSnapshot;
        private bool _isSubscribed;

        public int UndoCount => _undoStack.Count;

        public event Action OnUndoExecuted;
        public event Action OnLevelRestarted;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        public void Initialize(
            BoardManager targetBoard,
            BoxMovementManager targetMovement,
            BoardChainController targetChain,
            BoxAdjacencyDetector targetAdjacency = null,
            LevelLoader targetLoader = null)
        {
            UnsubscribeEvents();
            boardManager = targetBoard;
            movementManager = targetMovement;
            chainController = targetChain;
            adjacencyDetector = targetAdjacency;
            levelLoader = targetLoader;

            if (isActiveAndEnabled)
            {
                SubscribeEvents();
            }
        }

        public void CaptureInitialSnapshot()
        {
            _undoStack.Clear();
            _pendingPreMoveSnapshot = null;
            _initialSnapshot = CaptureSnapshot();
        }

        public bool CanUndo()
        {
            if (_undoStack.Count == 0 || boardManager == null || movementManager == null)
            {
                return false;
            }

            if (chainController != null)
            {
                GameFlowState state = chainController.CurrentState;
                if (state != GameFlowState.Idle && state != GameFlowState.Win && state != GameFlowState.Lose)
                {
                    return false;
                }
            }

            return true;
        }

        public bool Undo()
        {
            if (!CanUndo())
            {
                return false;
            }

            BoardSnapshot snapshot = _undoStack.Pop();
            RestoreSnapshot(snapshot);

            if (chainController != null)
            {
                chainController.ForceIdleState();
            }

            OnUndoExecuted?.Invoke();
            return true;
        }

        public void RestartLevel()
        {
            _undoStack.Clear();
            _pendingPreMoveSnapshot = null;

            if (levelLoader != null)
            {
                levelLoader.RestartLevel();
            }
            else if (_initialSnapshot != null)
            {
                RestoreSnapshot(_initialSnapshot);
            }

            if (chainController != null)
            {
                chainController.ForceIdleState();
            }

            OnLevelRestarted?.Invoke();
        }

        public BoardSnapshot CaptureSnapshot()
        {
            var entries = new List<BoxSnapshotEntry>();
            if (movementManager == null)
            {
                return new BoardSnapshot(entries);
            }

            IReadOnlyList<BoxView> boxes = movementManager.RegisteredBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                BoxView view = boxes[i];
                if (view == null || view.BaseModel == null)
                {
                    continue;
                }

                BoxModel m = view.BaseModel;
                entries.Add(new BoxSnapshotEntry
                {
                    uniqueId = m.UniqueId,
                    boxType = m.Type,
                    colorType = m.ColorType,
                    gridPosition = m.BoardPosition,
                    shapeData = m.Shape,
                    rotation = m.Rotation,
                    currentWater = m.CurrentWater,
                    capacity = m.Capacity,
                    isDestroyed = m.IsDestroyed
                });
            }

            return new BoardSnapshot(entries);
        }

        private void RestoreSnapshot(BoardSnapshot snapshot)
        {
            if (snapshot == null || boardManager == null || movementManager == null)
            {
                return;
            }

            // 1. Xóa toàn bộ Box hiện tại & làm sạch Board Occupancy
            BoxView[] existing = FindObjectsByType<BoxView>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null)
                {
                    boardManager.UnregisterBox(existing[i]);
                    DestroyImmediate(existing[i].gameObject);
                }
            }

            boardManager.ClearAllCellsOccupancy();

            // 2. Tái tạo từng Box từ Snapshot
            for (int i = 0; i < snapshot.Entries.Count; i++)
            {
                BoxSnapshotEntry entry = snapshot.Entries[i];
                if (entry.isDestroyed)
                {
                    continue;
                }

                BoxView view;
                if (entry.boxType == BoxType.EmptyBox)
                {
                    var model = new EmptyBoxModel(entry.colorType, entry.shapeData, entry.capacity, entry.rotation, entry.gridPosition);
                    model.SetWater(entry.currentWater);
                    EmptyBox emptyView = emptyBoxPrefab != null
                        ? Instantiate(emptyBoxPrefab, boardManager.transform)
                        : CreateRuntimeBox<EmptyBox>($"EmptyBox_{entry.colorType}_{entry.gridPosition}");
                    emptyView.ConfigureCellLayout(boardManager.CurrentCellSize, boardManager.CurrentCellSpacing);
                    emptyView.Initialize(model);
                    view = emptyView;
                }
                else
                {
                    var model = new WaterBoxModel(entry.colorType, entry.shapeData, entry.capacity, entry.currentWater, entry.rotation, entry.gridPosition);
                    WaterBox waterView = waterBoxPrefab != null
                        ? Instantiate(waterBoxPrefab, boardManager.transform)
                        : CreateRuntimeBox<WaterBox>($"WaterBox_{entry.colorType}_{entry.gridPosition}");
                    waterView.ConfigureCellLayout(boardManager.CurrentCellSize, boardManager.CurrentCellSpacing);
                    waterView.Initialize(model);
                    view = waterView;
                }

                boardManager.RegisterBox(view);
                movementManager.RegisterBox(view);

                BoxDragHandler dragHandler = view.GetComponent<BoxDragHandler>();
                if (dragHandler == null)
                {
                    dragHandler = view.gameObject.AddComponent<BoxDragHandler>();
                }
                dragHandler.SetMovementManager(movementManager);
            }

            if (adjacencyDetector != null)
            {
                adjacencyDetector.EvaluateAdjacency();
            }
        }

        private void HandleBoxMoveStarted(BoxView boxView)
        {
            _pendingPreMoveSnapshot = CaptureSnapshot();
        }

        private void HandleBoxMoveCancelled(BoxView boxView)
        {
            _pendingPreMoveSnapshot = null;
        }

        private void HandleBoxMoved(BoxView boxView, Vector2Int oldOrigin, Vector2Int newOrigin)
        {
            if (_pendingPreMoveSnapshot != null)
            {
                _undoStack.Push(_pendingPreMoveSnapshot);
                _pendingPreMoveSnapshot = null;
            }
        }

        private T CreateRuntimeBox<T>(string objectName) where T : BoxView
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(boardManager.transform, false);
            return go.AddComponent<T>();
        }

        private void ResolveReferences()
        {
            if (boardManager == null) boardManager = FindFirstObjectByType<BoardManager>();
            if (movementManager == null) movementManager = FindFirstObjectByType<BoxMovementManager>();
            if (chainController == null) chainController = FindFirstObjectByType<BoardChainController>();
            if (adjacencyDetector == null) adjacencyDetector = FindFirstObjectByType<BoxAdjacencyDetector>();
            if (levelLoader == null) levelLoader = FindFirstObjectByType<LevelLoader>();
        }

        private void SubscribeEvents()
        {
            if (_isSubscribed || movementManager == null)
            {
                return;
            }

            movementManager.OnBoxMoveStarted += HandleBoxMoveStarted;
            movementManager.OnBoxMoveCancelled += HandleBoxMoveCancelled;
            movementManager.OnBoxMoved += HandleBoxMoved;
            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            if (movementManager != null)
            {
                movementManager.OnBoxMoveStarted -= HandleBoxMoveStarted;
                movementManager.OnBoxMoveCancelled -= HandleBoxMoveCancelled;
                movementManager.OnBoxMoved -= HandleBoxMoved;
            }

            _isSubscribed = false;
        }
    }
}
