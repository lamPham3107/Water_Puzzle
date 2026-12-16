using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WaterPuzzle.Box;

namespace WaterPuzzle.Board
{
    /// <summary>
    /// Quản lý khởi tạo, bố cục căn giữa màn hình và truy vấn các Cell trên Board Grid.
    /// Quy ước tọa độ: (0, 0) nằm ở góc dưới bên trái; X tăng từ trái sang phải, Y tăng từ dưới lên trên.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class BoardManager : MonoBehaviour
    {
        private static readonly Vector2 DefaultBoardSize = new Vector2(800f, 800f);
        private static readonly Vector2 DefaultPadding = new Vector2(24f, 24f);
        private static readonly Vector2 DefaultSpacing = new Vector2(12f, 12f);
        private static readonly Color DefaultEmptyColor = new Color(0.86f, 0.89f, 0.94f, 1f);
        private static readonly Color DefaultOccupiedColor = new Color(0.32f, 0.64f, 0.96f, 1f);

        [Header("Cấu hình Board (Configuration)")]
        [Tooltip("Asset BoardConfig quy định kích thước Board cố định và số hàng/cột.")]
        [SerializeField] private BoardConfig boardConfig;

        [Tooltip("Prefab chứa component Cell và UI Image. Nếu để trống, hệ thống sẽ tự tạo GameObject UI mặc định.")]
        [SerializeField] private Cell cellPrefab;

        [Tooltip("RectTransform chứa các Cell con (tùy chọn). Nếu để trống sẽ dùng chính RectTransform của BoardManager.")]
        [SerializeField] private RectTransform cellsContainer;

        [Tooltip("RectTransform chứa các Box nằm trên Board (tùy chọn). Nếu để trống sẽ dùng chính RectTransform của BoardManager.")]
        [SerializeField] private RectTransform boxesContainer;

        [Header("Khởi tạo tự động (Lifecycle)")]
        [Tooltip("Tự động tạo Board theo BoardConfig khi Start().")]
        [SerializeField] private bool buildOnStart = true;

        private RectTransform _boardRectTransform;
        private Cell[,] _grid;
        private int _occupancyBatchDepth;
        private bool _hasPendingOccupancyNotification;

        /// <summary>
        /// Sự kiện phát ra mỗi khi trạng thái chiếm chỗ (occupancy) trên Board thay đổi.
        /// </summary>
        public event Action OnBoardOccupancyChanged;

        /// <summary>
        /// Số cột hiện tại của Board.
        /// </summary>
        public int Columns { get; private set; }

        /// <summary>
        /// Số hàng hiện tại của Board.
        /// </summary>
        public int Rows { get; private set; }

        /// <summary>
        /// Kích thước của mỗi Cell sau khi tự động tính toán.
        /// </summary>
        public Vector2 CurrentCellSize { get; private set; }

        /// <summary>
        /// Khoảng cách giữa các Cell hiện tại.
        /// </summary>
        public Vector2 CurrentCellSpacing { get; private set; }

        /// <summary>
        /// Tọa độ cục bộ của tâm ô (0, 0) trong hệ tọa độ Board.
        /// </summary>
        public Vector2 GridStartLocalPosition { get; private set; }

        /// <summary>
        /// Cho biết lưới Board đã được khởi tạo hay chưa.
        /// </summary>
        public bool IsInitialized => _grid != null && Columns > 0 && Rows > 0;

        /// <summary>
        /// Config đang được gán cho BoardManager.
        /// </summary>
        public BoardConfig CurrentConfig => boardConfig;

        /// <summary>
        /// RectTransform gốc của Board trên UI.
        /// </summary>
        public RectTransform BoardRectTransform
        {
            get
            {
                if (_boardRectTransform == null)
                {
                    _boardRectTransform = GetComponent<RectTransform>();
                }
                return _boardRectTransform;
            }
        }

        /// <summary>
        /// Container chứa các Box đặt trên Board.
        /// </summary>
        public RectTransform BoxesContainer => boxesContainer != null ? boxesContainer : BoardRectTransform;

        private RectTransform TargetContainer => cellsContainer != null ? cellsContainer : BoardRectTransform;

        private void Awake()
        {
            _boardRectTransform = GetComponent<RectTransform>();
        }

        private void Start()
        {
            if (buildOnStart && !IsInitialized && boardConfig != null)
            {
                BuildBoard(boardConfig);
            }
        }

        /// <summary>
        /// Đảm bảo Board đã được khởi tạo (hữu ích khi script khác cần dùng Board trong Start).
        /// </summary>
        public void EnsureBoardBuilt()
        {
            if (!IsInitialized && boardConfig != null)
            {
                BuildBoard(boardConfig);
            }
        }

        /// <summary>
        /// Tạo lại Board dựa trên BoardConfig hiện tại trong Inspector.
        /// </summary>
        public void BuildBoard()
        {
            if (boardConfig == null)
            {
                Debug.LogWarning("[BoardManager] Chưa gán BoardConfig trong Inspector.", this);
                return;
            }

            BuildBoard(boardConfig);
        }

        /// <summary>
        /// Tạo lại Board theo một BoardConfig cụ thể (hữu ích khi chuyển level 4x4, 5x5, 6x6).
        /// </summary>
        public void BuildBoard(BoardConfig config)
        {
            if (config == null)
            {
                Debug.LogWarning("[BoardManager] BoardConfig truyền vào bị null.", this);
                return;
            }

            boardConfig = config;
            BuildGridInternal(config.Columns, config.Rows);
        }

        /// <summary>
        /// Tạo lại Board với số cột và số hàng tùy ý (ví dụ: 4x4, 5x5, 6x6)
        /// nhưng vẫn giữ kích thước Board cố định và style từ BoardConfig hiện tại.
        /// </summary>
        public void BuildBoard(int columns, int rows)
        {
            if (columns <= 0 || rows <= 0)
            {
                Debug.LogWarning($"[BoardManager] Kích thước lưới không hợp lệ: {columns}x{rows}.", this);
                return;
            }

            BuildGridInternal(columns, rows);
        }

        /// <summary>
        /// Xóa toàn bộ các Cell hiện có trên Board.
        /// </summary>
        public void ClearBoard()
        {
            if (_grid != null)
            {
                for (int x = 0; x < _grid.GetLength(0); x++)
                {
                    for (int y = 0; y < _grid.GetLength(1); y++)
                    {
                        if (_grid[x, y] != null)
                        {
                            DestroyCellObject(_grid[x, y].gameObject);
                        }
                    }
                }
            }

            // Dọn các child còn sót lại trong container (nếu có) để tránh trùng lặp khi rebuild.
            RectTransform container = TargetContainer;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                if (child.GetComponent<Cell>() != null)
                {
                    DestroyCellObject(child.gameObject);
                }
            }

            _grid = null;
            Columns = 0;
            Rows = 0;
        }

        /// <summary>
        /// Trả về Cell tại tọa độ (x, y). Trả về null nếu tọa độ nằm ngoài Board.
        /// </summary>
        public Cell GetCell(int x, int y)
        {
            if (!IsInsideBoard(x, y))
            {
                return null;
            }

            return _grid[x, y];
        }

        /// <summary>
        /// Overload của GetCell nhận Vector2Int.
        /// </summary>
        public Cell GetCell(Vector2Int gridPosition) => GetCell(gridPosition.x, gridPosition.y);

        /// <summary>
        /// Kiểm tra tọa độ (x, y) có nằm trong phạm vi hợp lệ của Board hay không.
        /// </summary>
        public bool IsInsideBoard(int x, int y)
        {
            return _grid != null && x >= 0 && x < Columns && y >= 0 && y < Rows;
        }

        /// <summary>
        /// Overload của IsInsideBoard nhận Vector2Int.
        /// </summary>
        public bool IsInsideBoard(Vector2Int gridPosition) => IsInsideBoard(gridPosition.x, gridPosition.y);

        /// <summary>
        /// Kiểm tra ô tại (x, y) có tồn tại trong Board và đang trống (IsOccupied == false) hay không.
        /// </summary>
        public bool IsCellAvailable(int x, int y)
        {
            Cell cell = GetCell(x, y);
            return cell != null && !cell.IsOccupied;
        }

        /// <summary>
        /// Overload của IsCellAvailable nhận Vector2Int.
        /// </summary>
        public bool IsCellAvailable(Vector2Int gridPosition) => IsCellAvailable(gridPosition.x, gridPosition.y);

        /// <summary>
        /// Gán trạng thái IsOccupied cho Cell tại (x, y).
        /// </summary>
        public void SetCellOccupied(int x, int y, bool value)
        {
            Cell cell = GetCell(x, y);
            if (cell == null)
            {
                Debug.LogWarning($"[BoardManager] Không thể cập nhật IsOccupied: tọa độ ({x}, {y}) nằm ngoài Board.", this);
                return;
            }

            if (cell.IsOccupied == value && cell.Occupant == null)
            {
                return;
            }

            cell.SetOccupied(value);
            NotifyOccupancyChanged();
        }

        /// <summary>
        /// Overload của SetCellOccupied nhận Vector2Int.
        /// </summary>
        public void SetCellOccupied(Vector2Int gridPosition, bool value) =>
            SetCellOccupied(gridPosition.x, gridPosition.y, value);

        /// <summary>
        /// Đặt lại trạng thái trống (IsOccupied = false) cho toàn bộ Cell trên Board.
        /// </summary>
        public void ClearAllCellsOccupancy()
        {
            if (_grid == null)
            {
                return;
            }

            bool anyChanged = false;
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    if (_grid[x, y] != null && (_grid[x, y].IsOccupied || _grid[x, y].Occupant != null))
                    {
                        _grid[x, y].ResetState();
                        anyChanged = true;
                    }
                }
            }

            if (anyChanged)
            {
                NotifyOccupancyChanged();
            }
        }

        #region Coordinate Conversion & Box Placement Validation

        /// <summary>
        /// Quy đổi tọa độ lưới (x, y) sang vị trí cục bộ trong không gian RectTransform của Board.
        /// </summary>
        public Vector2 GridToLocalPosition(int x, int y)
        {
            float posX = GridStartLocalPosition.x + (x * (CurrentCellSize.x + CurrentCellSpacing.x));
            float posY = GridStartLocalPosition.y + (y * (CurrentCellSize.y + CurrentCellSpacing.y));
            return new Vector2(posX, posY);
        }

        /// <summary>
        /// Quy đổi tọa độ lưới (x, y) sang tọa độ thế giới (World Position) của tâm ô.
        /// </summary>
        public Vector3 GridToWorldPosition(int x, int y)
        {
            Vector2 localPos = GridToLocalPosition(x, y);
            return TargetContainer.TransformPoint(new Vector3(localPos.x, localPos.y, 0f));
        }

        /// <summary>
        /// Quy đổi World Position thành tọa độ lưới (x, y) gần nhất (có thể nằm ngoài Board).
        /// </summary>
        public Vector2Int WorldToGridPosition(Vector3 worldPosition)
        {
            Vector3 localPos = TargetContainer.InverseTransformPoint(worldPosition);
            float stepX = CurrentCellSize.x + CurrentCellSpacing.x;
            float stepY = CurrentCellSize.y + CurrentCellSpacing.y;

            int x = stepX > 0f ? Mathf.RoundToInt((localPos.x - GridStartLocalPosition.x) / stepX) : 0;
            int y = stepY > 0f ? Mathf.RoundToInt((localPos.y - GridStartLocalPosition.y) / stepY) : 0;
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// Tính vị trí tâm cục bộ cho cả một Shape có bounding box shapeBounds đặt tại gốc originGridPos.
        /// </summary>
        public Vector2 GetShapeLocalPosition(Vector2Int originGridPos, Vector2Int shapeBounds)
        {
            Vector2 bottomLeftCenter = GridToLocalPosition(originGridPos.x, originGridPos.y);
            Vector2 topRightCenter = GridToLocalPosition(
                originGridPos.x + Mathf.Max(1, shapeBounds.x) - 1,
                originGridPos.y + Mathf.Max(1, shapeBounds.y) - 1);
            return (bottomLeftCenter + topRightCenter) * 0.5f;
        }

        /// <summary>
        /// Tính World Position cho tâm của một Shape đặt tại gốc originGridPos.
        /// </summary>
        public Vector3 GetShapeWorldPosition(Vector2Int originGridPos, Vector2Int shapeBounds)
        {
            Vector2 localPos = GetShapeLocalPosition(originGridPos, shapeBounds);
            return TargetContainer.TransformPoint(new Vector3(localPos.x, localPos.y, 0f));
        }

        /// <summary>
        /// Quy đổi World Position hiện tại của tâm Box sang tọa độ lưới gốc (bottom-left bounding box) gần nhất.
        /// </summary>
        public Vector2Int BoxWorldPositionToOriginGrid(Vector3 boxWorldPosition, Vector2Int shapeBounds)
        {
            Vector3 localCenter = TargetContainer.InverseTransformPoint(boxWorldPosition);
            float stepX = CurrentCellSize.x + CurrentCellSpacing.x;
            float stepY = CurrentCellSize.y + CurrentCellSpacing.y;

            float halfSpanX = (Mathf.Max(1, shapeBounds.x) - 1) * stepX * 0.5f;
            float halfSpanY = (Mathf.Max(1, shapeBounds.y) - 1) * stepY * 0.5f;

            Vector2 bottomLeftLocal = new Vector2(localCenter.x - halfSpanX, localCenter.y - halfSpanY);
            int originX = stepX > 0f ? Mathf.RoundToInt((bottomLeftLocal.x - GridStartLocalPosition.x) / stepX) : 0;
            int originY = stepY > 0f ? Mathf.RoundToInt((bottomLeftLocal.y - GridStartLocalPosition.y) / stepY) : 0;
            return new Vector2Int(originX, originY);
        }

        /// <summary>
        /// Kẹp tọa độ gốc của Shape sao cho toàn bộ bounding box của Shape nằm hoàn toàn trong Board.
        /// </summary>
        public Vector2Int ClampShapeOriginToBoard(Vector2Int rawOrigin, Vector2Int shapeBounds)
        {
            if (!IsInitialized)
            {
                return rawOrigin;
            }

            int maxOriginX = Mathf.Max(0, Columns - Mathf.Max(1, shapeBounds.x));
            int maxOriginY = Mathf.Max(0, Rows - Mathf.Max(1, shapeBounds.y));
            return new Vector2Int(
                Mathf.Clamp(rawOrigin.x, 0, maxOriginX),
                Mathf.Clamp(rawOrigin.y, 0, maxOriginY));
        }

        /// <summary>
        /// Kiểm tra một BoxModel có thể đặt hợp lệ tại originGridPos hay không.
        /// Tự động kiểm tra biên Board, tất cả các cell của Shape và bỏ qua chính ignoredBox.
        /// </summary>
        public bool CanPlaceBox(BoxModel box, Vector2Int originGridPos, BoxModel ignoredBox = null)
        {
            if (!IsInitialized || box == null || box.Shape == null)
            {
                return false;
            }

            List<Vector2Int> relativeCells = box.GetRotatedRelativeCells();
            if (relativeCells.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < relativeCells.Count; i++)
            {
                Vector2Int targetCoord = originGridPos + relativeCells[i];
                if (!IsInsideBoard(targetCoord))
                {
                    return false;
                }

                Cell cell = GetCell(targetCoord);
                if (cell == null)
                {
                    return false;
                }

                if (cell.IsOccupied && (ignoredBox == null || cell.Occupant != ignoredBox))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Đánh dấu chiếm chỗ trên Board cho toàn bộ các ô của BoxModel tại BoardPosition hiện tại.
        /// </summary>
        public void OccupyBox(BoxModel box)
        {
            if (!IsInitialized || box == null || !box.IsPlacedOnBoard)
            {
                return;
            }

            bool changed = false;
            List<Vector2Int> occupiedCells = box.GetOccupiedBoardCells();
            for (int i = 0; i < occupiedCells.Count; i++)
            {
                Cell cell = GetCell(occupiedCells[i]);
                if (cell != null && (!cell.IsOccupied || cell.Occupant != box))
                {
                    cell.SetOccupied(true, box);
                    changed = true;
                }
            }

            if (changed)
            {
                NotifyOccupancyChanged();
            }
        }

        /// <summary>
        /// Giải phóng các ô trên Board đang bị chiếm bởi BoxModel này.
        /// </summary>
        public void VacateBox(BoxModel box)
        {
            if (!IsInitialized || box == null)
            {
                return;
            }

            bool changed = false;
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    Cell cell = _grid[x, y];
                    if (cell != null && cell.IsOccupied && cell.Occupant == box)
                    {
                        cell.SetOccupied(false, null);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                NotifyOccupancyChanged();
            }
        }

        /// <summary>
        /// Gỡ đăng ký một Box khỏi Board (thường gọi khi Box bị phá hủy) và giải phóng các ô nó chiếm giữ.
        /// </summary>
        public void UnregisterBox(BoxView boxView)
        {
            if (boxView == null || boxView.BaseModel == null)
            {
                return;
            }

            BoxModel model = boxView.BaseModel;
            BeginOccupancyBatch();
            VacateBox(model);
            model.ClearBoardPosition();
            EndOccupancyBatch();
        }

        /// <summary>
        /// Lấy danh sách tất cả BoxModel duy nhất hiện đang chiếm ô trên Board.
        /// </summary>
        public void GetOccupiedBoxes(List<BoxModel> results)
        {
            if (results == null)
            {
                return;
            }

            results.Clear();
            if (!IsInitialized)
            {
                return;
            }

            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    Cell cell = _grid[x, y];
                    if (cell != null && cell.IsOccupied && cell.Occupant != null && !results.Contains(cell.Occupant))
                    {
                        results.Add(cell.Occupant);
                    }
                }
            }
        }

        /// <summary>
        /// Đăng ký một BoxView đã tồn tại sẵn trên Board khi bắt đầu level:
        /// căn kích thước cell theo Board, snap đúng vị trí và đánh dấu chiếm chỗ.
        /// </summary>
        public bool RegisterBox(BoxView boxView)
        {
            EnsureBoardBuilt();

            if (boxView == null || boxView.BaseModel == null)
            {
                return false;
            }

            BoxModel model = boxView.BaseModel;
            if (!model.IsPlacedOnBoard)
            {
                model.SetBoardPosition(Vector2Int.zero);
            }

            if (!CanPlaceBox(model, model.BoardPosition, model))
            {
                Debug.LogWarning($"[BoardManager] Không thể đăng ký Box '{boxView.name}' tại {model.BoardPosition} vì vượt biên hoặc trùng ô.", boxView);
                return false;
            }

            OccupyBox(model);
            SnapBoxToBoard(boxView);
            return true;
        }

        /// <summary>
        /// Kiểm tra hợp lệ và di chuyển Box sang tọa độ lưới mới (bỏ qua va chạm với chính nó).
        /// </summary>
        public bool TryMoveBox(BoxView boxView, Vector2Int targetOriginGridPos)
        {
            if (boxView == null || boxView.BaseModel == null)
            {
                return false;
            }

            BoxModel model = boxView.BaseModel;
            if (!CanPlaceBox(model, targetOriginGridPos, model))
            {
                return false;
            }

            BeginOccupancyBatch();
            VacateBox(model);
            model.SetBoardPosition(targetOriginGridPos);
            OccupyBox(model);
            SnapBoxToBoard(boxView);
            EndOccupancyBatch();
            return true;
        }

        private void BeginOccupancyBatch()
        {
            _occupancyBatchDepth++;
        }

        private void EndOccupancyBatch()
        {
            if (_occupancyBatchDepth > 0)
            {
                _occupancyBatchDepth--;
            }

            if (_occupancyBatchDepth == 0 && _hasPendingOccupancyNotification)
            {
                _hasPendingOccupancyNotification = false;
                OnBoardOccupancyChanged?.Invoke();
            }
        }

        private void NotifyOccupancyChanged()
        {
            if (_occupancyBatchDepth > 0)
            {
                _hasPendingOccupancyNotification = true;
                return;
            }

            OnBoardOccupancyChanged?.Invoke();
        }

        /// <summary>
        /// Đồng bộ kích thước Cell của BoxView theo Board và đặt RectTransform đúng tọa độ lưới hiện tại.
        /// </summary>
        public void SnapBoxToBoard(BoxView boxView)
        {
            if (!IsInitialized || boxView == null || boxView.BaseModel == null)
            {
                return;
            }

            if (boxView.transform.parent != BoxesContainer)
            {
                boxView.transform.SetParent(BoxesContainer, false);
            }

            boxView.ConfigureCellLayout(CurrentCellSize, CurrentCellSpacing);

            RectTransform boxRect = boxView.ShapeController.RectTransform;
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.localScale = Vector3.one;
            boxRect.position = GetShapeWorldPosition(boxView.BaseModel.BoardPosition, boxView.ShapeController.GridBounds);
        }

        #endregion

        private void BuildGridInternal(int columns, int rows)
        {
            ClearBoard();

            Vector2 fixedBoardSize = boardConfig != null ? boardConfig.BoardSize : DefaultBoardSize;
            Vector2 padding = boardConfig != null ? boardConfig.Padding : DefaultPadding;
            Vector2 spacing = boardConfig != null ? boardConfig.CellSpacing : DefaultSpacing;
            bool keepSquare = boardConfig == null || boardConfig.KeepSquareCells;
            Sprite cellSprite = boardConfig != null ? boardConfig.CellSprite : null;
            Color emptyColor = boardConfig != null ? boardConfig.EmptyCellColor : DefaultEmptyColor;
            Color occupiedColor = boardConfig != null ? boardConfig.OccupiedCellColor : DefaultOccupiedColor;

            ConfigureCenteredBoardLayout(fixedBoardSize);

            Columns = columns;
            Rows = rows;
            _grid = new Cell[Columns, Rows];

            Vector2 cellSize = BoardConfig.CalculateCellSize(
                Columns,
                Rows,
                fixedBoardSize,
                padding,
                spacing,
                keepSquare);

            CurrentCellSize = cellSize;
            CurrentCellSpacing = spacing;

            // Tính tâm của ô (0, 0) sao cho toàn bộ lưới được căn giữa tuyệt đối bên trong Board.
            float totalGridWidth = (Columns * cellSize.x) + ((Columns - 1) * spacing.x);
            float totalGridHeight = (Rows * cellSize.y) + ((Rows - 1) * spacing.y);

            if (BoardRectTransform != null)
            {
                Vector2 pad = boardConfig != null ? boardConfig.Padding : new Vector2(16f, 16f);
                BoardRectTransform.sizeDelta = new Vector2(totalGridWidth + pad.x * 2f, totalGridHeight + pad.y * 2f);
            }

            float startX = (-totalGridWidth * 0.5f) + (cellSize.x * 0.5f);
            float startY = (-totalGridHeight * 0.5f) + (cellSize.y * 0.5f);
            GridStartLocalPosition = new Vector2(startX, startY);

            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    float posX = startX + (x * (cellSize.x + spacing.x));
                    float posY = startY + (y * (cellSize.y + spacing.y));

                    Cell cell = CreateCellInstance();
                    cell.Initialize(
                        new Vector2Int(x, y),
                        cellSize,
                        new Vector2(posX, posY),
                        emptyColor,
                        occupiedColor,
                        cellSprite);

                    _grid[x, y] = cell;
                }
            }
        }

        /// <summary>
        /// Ép RectTransform của Board có kích thước cố định và luôn căn giữa màn hình (trong Canvas).
        /// </summary>
        private void ConfigureCenteredBoardLayout(Vector2 fixedSize)
        {
            RectTransform boardRect = BoardRectTransform;
            boardRect.anchorMin = new Vector2(0.5f, 0.5f);
            boardRect.anchorMax = new Vector2(0.5f, 0.5f);
            boardRect.pivot = new Vector2(0.5f, 0.5f);
            boardRect.anchoredPosition = Vector2.zero;
            boardRect.sizeDelta = fixedSize;
            boardRect.localScale = Vector3.one;

            if (cellsContainer != null && cellsContainer != boardRect)
            {
                cellsContainer.anchorMin = new Vector2(0.5f, 0.5f);
                cellsContainer.anchorMax = new Vector2(0.5f, 0.5f);
                cellsContainer.pivot = new Vector2(0.5f, 0.5f);
                cellsContainer.anchoredPosition = Vector2.zero;
                cellsContainer.sizeDelta = fixedSize;
                cellsContainer.localScale = Vector3.one;
            }

            if (boxesContainer != null && boxesContainer != boardRect)
            {
                boxesContainer.anchorMin = new Vector2(0.5f, 0.5f);
                boxesContainer.anchorMax = new Vector2(0.5f, 0.5f);
                boxesContainer.pivot = new Vector2(0.5f, 0.5f);
                boxesContainer.anchoredPosition = Vector2.zero;
                boxesContainer.sizeDelta = fixedSize;
                boxesContainer.localScale = Vector3.one;
            }
        }

        private Cell CreateCellInstance()
        {
            RectTransform container = TargetContainer;

            if (cellPrefab != null)
            {
                return Instantiate(cellPrefab, container);
            }

            GameObject cellObject = new GameObject("Cell", typeof(RectTransform), typeof(Image), typeof(Cell));
            cellObject.transform.SetParent(container, false);
            return cellObject.GetComponent<Cell>();
        }

        private static void DestroyCellObject(GameObject target)
        {
            if (Application.isPlaying)
            {
                target.SetActive(false);
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
