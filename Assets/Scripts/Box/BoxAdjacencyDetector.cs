using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Board;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Đại diện cho một cặp (WaterBox, EmptyBox) tiếp giáp cạnh hợp lệ để có thể truyền nước.
    /// </summary>
    public readonly struct AdjacentBoxPair : IEquatable<AdjacentBoxPair>
    {
        public WaterBoxModel WaterBox { get; }
        public EmptyBoxModel EmptyBox { get; }

        public AdjacentBoxPair(WaterBoxModel waterBox, EmptyBoxModel emptyBox)
        {
            WaterBox = waterBox;
            EmptyBox = emptyBox;
        }

        public bool Equals(AdjacentBoxPair other)
        {
            return ReferenceEquals(WaterBox, other.WaterBox) && ReferenceEquals(EmptyBox, other.EmptyBox);
        }

        public override bool Equals(object obj)
        {
            return obj is AdjacentBoxPair other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = WaterBox != null ? WaterBox.GetHashCode() : 0;
                hashCode = (hashCode * 397) ^ (EmptyBox != null ? EmptyBox.GetHashCode() : 0);
                return hashCode;
            }
        }

        public override string ToString()
        {
            return $"AdjacentPair(Water:{WaterBox?.ColorType}@{WaterBox?.BoardPosition}, Empty:{EmptyBox?.ColorType}@{EmptyBox?.BoardPosition})";
        }
    }

    /// <summary>
    /// Phát hiện các cặp WaterBox và EmptyBox tiếp giáp cạnh hợp lệ trên Board.
    /// Chống phát hiện trùng lặp bằng cách so sánh tập cặp hợp lệ trước và sau mỗi lần kiểm tra.
    /// Phase này chỉ phát hiện và phát sự kiện, chưa thực hiện truyền nước.
    /// </summary>
    [DisallowMultipleComponent]
    public class BoxAdjacencyDetector : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [Tooltip("BoardManager cung cấp trạng thái chiếm chỗ các ô trên lưới.")]
        [SerializeField] private BoardManager boardManager;

        [Tooltip("BoxMovementManager phát sự kiện khi Box di chuyển thành công hoặc bị phá hủy.")]
        [SerializeField] private BoxMovementManager movementManager;

        [Header("Khởi tạo")]
        [Tooltip("Tự động kiểm tra tiếp giáp lần đầu khi Start().")]
        [SerializeField] private bool evaluateOnStart = true;

        private readonly HashSet<AdjacentBoxPair> _activePairs = new HashSet<AdjacentBoxPair>();
        private readonly HashSet<AdjacentBoxPair> _newPairsBuffer = new HashSet<AdjacentBoxPair>();
        private readonly List<AdjacentBoxPair> _separatedBuffer = new List<AdjacentBoxPair>();
        private readonly List<AdjacentBoxPair> _becameAdjacentBuffer = new List<AdjacentBoxPair>();

        private readonly List<BoxModel> _occupiedBoxesBuffer = new List<BoxModel>();
        private readonly List<WaterBoxModel> _waterBoxesBuffer = new List<WaterBoxModel>();
        private readonly List<EmptyBoxModel> _emptyBoxesBuffer = new List<EmptyBoxModel>();
        private readonly HashSet<WaterBoxModel> _trackedWaterModels = new HashSet<WaterBoxModel>();

        private bool _isSubscribed;

        /// <summary>
        /// Danh sách các cặp tiếp giáp hợp lệ hiện tại.
        /// </summary>
        public IReadOnlyCollection<AdjacentBoxPair> ActiveAdjacentPairs => _activePairs;

        /// <summary>
        /// Phát ra khi một cặp (WaterBox, EmptyBox) mới trở nên tiếp giáp hợp lệ.
        /// </summary>
        public event Action<AdjacentBoxPair> OnBoxesBecameAdjacent;

        /// <summary>
        /// Phát ra khi một cặp đang tiếp giáp hợp lệ không còn tiếp giáp hoặc không còn hợp lệ.
        /// </summary>
        public event Action<AdjacentBoxPair> OnBoxesSeparated;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            SubscribeEvents();
        }

        private void Start()
        {
            if (evaluateOnStart)
            {
                if (boardManager != null)
                {
                    boardManager.EnsureBoardBuilt();
                }

                EvaluateAdjacency();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        /// <summary>
        /// Gán tham chiếu hệ thống bằng code (hữu ích cho test hoặc khởi tạo động).
        /// </summary>
        public void Initialize(BoardManager targetBoard, BoxMovementManager targetMovementManager)
        {
            UnsubscribeEvents();
            boardManager = targetBoard;
            movementManager = targetMovementManager;

            if (isActiveAndEnabled)
            {
                SubscribeEvents();
            }
        }

        /// <summary>
        /// Xóa toàn bộ trạng thái cặp đã ghi nhớ (dùng khi reset hoặc đổi level).
        /// </summary>
        public void ResetTracking()
        {
            _activePairs.Clear();
            ClearWaterModelSubscriptions();
        }

        /// <summary>
        /// Quét toàn bộ Box đang chiếm chỗ trên Board và cập nhật trạng thái các cặp tiếp giáp hợp lệ.
        /// Chỉ phát sự kiện khi trạng thái của cặp thay đổi.
        /// </summary>
        public void EvaluateAdjacency()
        {
            ResolveReferences();
            if (boardManager == null || !boardManager.IsInitialized)
            {
                return;
            }

            boardManager.GetOccupiedBoxes(_occupiedBoxesBuffer);
            CategorizeOccupiedBoxes();
            SyncWaterSubscriptions();

            _newPairsBuffer.Clear();

            for (int w = 0; w < _waterBoxesBuffer.Count; w++)
            {
                WaterBoxModel waterBox = _waterBoxesBuffer[w];
                for (int e = 0; e < _emptyBoxesBuffer.Count; e++)
                {
                    EmptyBoxModel emptyBox = _emptyBoxesBuffer[e];
                    if (IsValidTransferCandidate(waterBox, emptyBox))
                    {
                        _newPairsBuffer.Add(new AdjacentBoxPair(waterBox, emptyBox));
                    }
                }
            }

            // Tìm các cặp không còn hợp lệ/tiếp giáp để phát OnBoxesSeparated.
            _separatedBuffer.Clear();
            foreach (AdjacentBoxPair existing in _activePairs)
            {
                if (!_newPairsBuffer.Contains(existing))
                {
                    _separatedBuffer.Add(existing);
                }
            }

            for (int i = 0; i < _separatedBuffer.Count; i++)
            {
                AdjacentBoxPair removed = _separatedBuffer[i];
                _activePairs.Remove(removed);
                OnBoxesSeparated?.Invoke(removed);
            }

            // Tìm các cặp mới trở nên tiếp giáp hợp lệ để phát OnBoxesBecameAdjacent.
            _becameAdjacentBuffer.Clear();
            foreach (AdjacentBoxPair candidate in _newPairsBuffer)
            {
                if (_activePairs.Add(candidate))
                {
                    _becameAdjacentBuffer.Add(candidate);
                }
            }

            for (int i = 0; i < _becameAdjacentBuffer.Count; i++)
            {
                OnBoxesBecameAdjacent?.Invoke(_becameAdjacentBuffer[i]);
            }
        }

        /// <summary>
        /// Kiểm tra hai Box có tiếp giáp nhau bằng ít nhất một cặp ô chia sẻ chung cạnh ngang hoặc cạnh dọc hay không.
        /// Không tính chạm góc/chéo và kiểm tra toàn bộ các ô mà hai Box chiếm dụng.
        /// </summary>
        public static bool AreBoxesEdgeAdjacent(BoxModel boxA, BoxModel boxB)
        {
            if (boxA == null || boxB == null || ReferenceEquals(boxA, boxB))
            {
                return false;
            }

            if (!boxA.IsPlacedOnBoard || !boxB.IsPlacedOnBoard)
            {
                return false;
            }

            List<Vector2Int> cellsA = boxA.GetOccupiedBoardCells();
            List<Vector2Int> cellsB = boxB.GetOccupiedBoardCells();

            if (cellsA.Count == 0 || cellsB.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < cellsA.Count; i++)
            {
                Vector2Int a = cellsA[i];
                for (int j = 0; j < cellsB.Count; j++)
                {
                    Vector2Int b = cellsB[j];
                    int manhattanDistance = Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
                    if (manhattanDistance == 1)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Kiểm tra một cặp Box bất kỳ có thỏa mãn đầy đủ điều kiện truyền nước hay không
        /// (1 WaterBox, 1 EmptyBox, cùng màu, tiếp giáp cạnh, và WaterBox.CurrentWater > 0).
        /// </summary>
        public static bool IsValidTransferCandidate(
            BoxModel boxA,
            BoxModel boxB,
            out WaterBoxModel waterBox,
            out EmptyBoxModel emptyBox)
        {
            waterBox = boxA as WaterBoxModel ?? boxB as WaterBoxModel;
            emptyBox = boxA as EmptyBoxModel ?? boxB as EmptyBoxModel;

            if (waterBox == null || emptyBox == null)
            {
                return false;
            }

            return IsValidTransferCandidate(waterBox, emptyBox);
        }

        /// <summary>
        /// Kiểm tra cặp (WaterBoxModel, EmptyBoxModel) có thỏa mãn điều kiện tiếp giáp hợp lệ hay không.
        /// </summary>
        public static bool IsValidTransferCandidate(WaterBoxModel waterBox, EmptyBoxModel emptyBox)
        {
            if (waterBox == null || emptyBox == null)
            {
                return false;
            }

            if (waterBox.ColorType != emptyBox.ColorType)
            {
                return false;
            }

            if (waterBox.CurrentWater <= 0)
            {
                return false;
            }

            return AreBoxesEdgeAdjacent(waterBox, emptyBox);
        }

        private void CategorizeOccupiedBoxes()
        {
            _waterBoxesBuffer.Clear();
            _emptyBoxesBuffer.Clear();

            for (int i = 0; i < _occupiedBoxesBuffer.Count; i++)
            {
                BoxModel model = _occupiedBoxesBuffer[i];
                if (model is WaterBoxModel waterModel)
                {
                    _waterBoxesBuffer.Add(waterModel);
                }
                else if (model is EmptyBoxModel emptyModel)
                {
                    _emptyBoxesBuffer.Add(emptyModel);
                }
            }
        }

        private void SyncWaterSubscriptions()
        {
            foreach (WaterBoxModel tracked in _trackedWaterModels)
            {
                if (tracked != null)
                {
                    tracked.OnWaterChanged -= HandleWaterBoxWaterChanged;
                }
            }

            _trackedWaterModels.Clear();

            for (int i = 0; i < _waterBoxesBuffer.Count; i++)
            {
                WaterBoxModel waterModel = _waterBoxesBuffer[i];
                waterModel.OnWaterChanged += HandleWaterBoxWaterChanged;
                _trackedWaterModels.Add(waterModel);
            }
        }

        private void ClearWaterModelSubscriptions()
        {
            foreach (WaterBoxModel tracked in _trackedWaterModels)
            {
                if (tracked != null)
                {
                    tracked.OnWaterChanged -= HandleWaterBoxWaterChanged;
                }
            }

            _trackedWaterModels.Clear();
        }

        private void ResolveReferences()
        {
            if (boardManager == null)
            {
                boardManager = FindFirstObjectByType<BoardManager>();
            }

            if (movementManager == null)
            {
                movementManager = FindFirstObjectByType<BoxMovementManager>();
            }
        }

        private void SubscribeEvents()
        {
            if (_isSubscribed)
            {
                return;
            }

            if (boardManager != null)
            {
                boardManager.OnBoardOccupancyChanged += HandleBoardOccupancyChanged;
            }

            if (movementManager != null)
            {
                movementManager.OnBoxMoved += HandleBoxMoved;
                movementManager.OnBoxDestroyed += HandleBoxDestroyed;
            }

            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            if (boardManager != null)
            {
                boardManager.OnBoardOccupancyChanged -= HandleBoardOccupancyChanged;
            }

            if (movementManager != null)
            {
                movementManager.OnBoxMoved -= HandleBoxMoved;
                movementManager.OnBoxDestroyed -= HandleBoxDestroyed;
            }

            ClearWaterModelSubscriptions();
            _isSubscribed = false;
        }

        private void HandleBoardOccupancyChanged()
        {
            EvaluateAdjacency();
        }

        private void HandleBoxMoved(BoxView box, Vector2Int fromOrigin, Vector2Int toOrigin)
        {
            EvaluateAdjacency();
        }

        private void HandleBoxDestroyed(BoxView destroyedBox)
        {
            EvaluateAdjacency();
        }

        private void HandleWaterBoxWaterChanged(int currentWater, int capacity)
        {
            EvaluateAdjacency();
        }
    }
}
