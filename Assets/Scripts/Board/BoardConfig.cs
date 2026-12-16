using UnityEngine;

namespace WaterPuzzle.Board
{
    /// <summary>
    /// Các kích thước lưới tiêu chuẩn theo level.
    /// </summary>
    public enum BoardPresetSize
    {
        Custom = 0,
        Grid4x4 = 4,
        Grid5x5 = 5,
        Grid6x6 = 6
    }

    /// <summary>
    /// ScriptableObject chứa cấu hình kích thước, khoảng cách và màu sắc cho Board Grid.
    /// Tạo asset qua menu: Create -> Puzzle -> Board -> Board Config.
    /// </summary>
    [CreateAssetMenu(fileName = "BoardConfig", menuName = "Puzzle/Board/Board Config")]
    public class BoardConfig : ScriptableObject
    {
        [Header("Kích thước lưới (Grid Dimensions)")]
        [Tooltip("Chọn preset 4x4, 5x5, 6x6 hoặc Custom để tự nhập số hàng/cột.")]
        [SerializeField] private BoardPresetSize presetSize = BoardPresetSize.Grid4x4;

        [Tooltip("Số cột (trục X) của Board.")]
        [Min(1)]
        [SerializeField] private int columns = 4;

        [Tooltip("Số hàng (trục Y) của Board.")]
        [Min(1)]
        [SerializeField] private int rows = 4;

        [Header("Bố cục cố định trên màn hình (Layout)")]
        [Tooltip("Kích thước cố định của Board trên Canvas (đơn vị UI/pixel theo Canvas Scaler).")]
        [SerializeField] private Vector2 boardSize = new Vector2(800f, 800f);

        [Tooltip("Khoảng đệm (trái/phải = x, trên/dưới = y) bên trong khung Board.")]
        [SerializeField] private Vector2 padding = new Vector2(24f, 24f);

        [Tooltip("Khoảng cách giữa các Cell theo trục X và Y.")]
        [SerializeField] private Vector2 cellSpacing = new Vector2(12f, 12f);

        [Tooltip("Bật để giữ Cell luôn là hình vuông dựa theo cạnh nhỏ hơn.")]
        [SerializeField] private bool keepSquareCells = true;

        [Header("Hiển thị Cell (Visuals)")]
        [Tooltip("Sprite mặc định cho Image của Cell (có thể để trống nếu Prefab đã gán sẵn).")]
        [SerializeField] private Sprite cellSprite;

        [Tooltip("Màu của Cell khi ở trạng thái trống (IsOccupied = false).")]
        [SerializeField] private Color emptyCellColor = new Color(0.86f, 0.89f, 0.94f, 1f);

        [Tooltip("Màu của Cell khi đã có đối tượng chiếm chỗ (IsOccupied = true).")]
        [SerializeField] private Color occupiedCellColor = new Color(0.32f, 0.64f, 0.96f, 1f);

        public BoardPresetSize PresetSize => presetSize;
        public int Columns => columns;
        public int Rows => rows;
        public Vector2 BoardSize => boardSize;
        public Vector2 Padding => padding;
        public Vector2 CellSpacing => cellSpacing;
        public bool KeepSquareCells => keepSquareCells;
        public Sprite CellSprite => cellSprite;
        public Color EmptyCellColor => emptyCellColor;
        public Color OccupiedCellColor => occupiedCellColor;

        /// <summary>
        /// Tính toán kích thước tự động của mỗi Cell dựa trên kích thước Board cố định,
        /// padding, spacing và số hàng/cột.
        /// </summary>
        public Vector2 CalculateCellSize(int targetColumns, int targetRows)
        {
            return CalculateCellSize(targetColumns, targetRows, boardSize, padding, cellSpacing, keepSquareCells);
        }

        /// <summary>
        /// Hàm tính kích thước Cell dùng chung cho cả cấu hình từ ScriptableObject và runtime override.
        /// </summary>
        public static Vector2 CalculateCellSize(
            int targetColumns,
            int targetRows,
            Vector2 targetBoardSize,
            Vector2 targetPadding,
            Vector2 targetSpacing,
            bool squareCells)
        {
            int safeColumns = Mathf.Max(1, targetColumns);
            int safeRows = Mathf.Max(1, targetRows);

            float availableWidth = targetBoardSize.x - (targetPadding.x * 2f) - (targetSpacing.x * (safeColumns - 1));
            float availableHeight = targetBoardSize.y - (targetPadding.y * 2f) - (targetSpacing.y * (safeRows - 1));

            float cellWidth = Mathf.Max(1f, availableWidth / safeColumns);
            float cellHeight = Mathf.Max(1f, availableHeight / safeRows);

            if (squareCells)
            {
                float side = Mathf.Min(cellWidth, cellHeight);
                return new Vector2(side, side);
            }

            return new Vector2(cellWidth, cellHeight);
        }

        private void OnValidate()
        {
            if (presetSize != BoardPresetSize.Custom)
            {
                columns = (int)presetSize;
                rows = (int)presetSize;
            }

            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);

            boardSize.x = Mathf.Max(100f, boardSize.x);
            boardSize.y = Mathf.Max(100f, boardSize.y);

            padding.x = Mathf.Max(0f, padding.x);
            padding.y = Mathf.Max(0f, padding.y);

            cellSpacing.x = Mathf.Max(0f, cellSpacing.x);
            cellSpacing.y = Mathf.Max(0f, cellSpacing.y);
        }
    }
}
