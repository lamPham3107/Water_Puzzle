using System.Collections.Generic;
using UnityEngine;

namespace WaterPuzzle.Shape
{
    /// <summary>
    /// Các hình dạng mẫu có sẵn để tạo nhanh trong Unity Inspector.
    /// Chọn Custom nếu muốn tự nhập danh sách tọa độ tương đối bất kỳ.
    /// </summary>
    public enum ShapePreset
    {
        Custom = 0,
        Shape2x1 = 1,
        Shape1x2 = 2,
        Shape2x2 = 3,
        ShapeL = 4,
        ShapeT = 5
    }

    /// <summary>
    /// Các góc xoay hợp lệ theo chiều kim đồng hồ (độ).
    /// </summary>
    public enum ShapeRotation
    {
        Deg0 = 0,
        Deg90 = 90,
        Deg180 = 180,
        Deg270 = 270
    }

    /// <summary>
    /// ScriptableObject định nghĩa dữ liệu của một Shape dựa trên danh sách tọa độ cell tương đối.
    /// Tạo asset qua menu: Create -> Puzzle -> Shape -> Shape Data.
    /// </summary>
    [CreateAssetMenu(fileName = "ShapeData", menuName = "Puzzle/Shape/Shape Data")]
    public class ShapeData : ScriptableObject
    {
        [Header("Thông tin chung (General)")]
        [Tooltip("Tên hiển thị để phân biệt Shape.")]
        [SerializeField] private string shapeName = "New Shape";

        [Tooltip("Chọn hình mẫu (2x1, 1x2, 2x2, L, T) hoặc Custom để tự nhập tọa độ.")]
        [SerializeField] private ShapePreset preset = ShapePreset.Shape2x1;

        [Tooltip("Cho phép xoay Shape (90, 180, 270 độ).")]
        [SerializeField] private bool canRotate = true;

        [Header("Dữ liệu lưới tương đối (Relative Cells)")]
        [Tooltip("Danh sách tọa độ tương đối (x, y) của các cell tạo nên Shape. (0, 0) là góc dưới-trái.")]
        [SerializeField] private List<Vector2Int> relativeCells = new List<Vector2Int>
        {
            new Vector2Int(0, 0),
            new Vector2Int(1, 0)
        };

        [Header("Hiển thị (Visuals)")]
        [Tooltip("Sprite của mỗi cell trong Shape (tùy chọn).")]
        [SerializeField] private Sprite cellSprite;

        [Tooltip("Màu sắc của các cell thuộc Shape này.")]
        [SerializeField] private Color shapeColor = new Color(0.28f, 0.72f, 0.96f, 1f);

        public string ShapeName => string.IsNullOrEmpty(shapeName) ? name : shapeName;
        public ShapePreset Preset => preset;
        public bool CanRotate => canRotate;
        public IReadOnlyList<Vector2Int> RelativeCells => relativeCells;
        public Sprite CellSprite => cellSprite;
        public Color ShapeColor => shapeColor;

        /// <summary>
        /// Trả về danh sách tọa độ tương đối của các cell sau khi xoay 0, 90, 180 hoặc 270 độ.
        /// Kết quả được chuẩn hóa về gốc (0, 0) ở góc dưới-trái của bounding box.
        /// </summary>
        public List<Vector2Int> GetRotatedCells(ShapeRotation rotation, bool normalizeToOrigin = true)
        {
            var result = new List<Vector2Int>(relativeCells.Count);

            if (relativeCells == null || relativeCells.Count == 0)
            {
                return result;
            }

            for (int i = 0; i < relativeCells.Count; i++)
            {
                result.Add(RotateCellClockwise(relativeCells[i], rotation));
            }

            if (normalizeToOrigin)
            {
                NormalizeToOrigin(result);
            }

            return result;
        }

        /// <summary>
        /// Overload nhận góc xoay dạng số nguyên (ví dụ: 0, 90, 180, 270 hoặc -90, 360).
        /// </summary>
        public List<Vector2Int> GetRotatedCells(int rotationDegrees, bool normalizeToOrigin = true)
        {
            return GetRotatedCells(NormalizeRotationDegrees(rotationDegrees), normalizeToOrigin);
        }

        /// <summary>
        /// Tính kích thước (số cột, số hàng) của bounding box sau khi xoay.
        /// </summary>
        public Vector2Int GetBoundsSize(ShapeRotation rotation)
        {
            List<Vector2Int> cells = GetRotatedCells(rotation, true);
            return CalculateBoundsSize(cells);
        }

        /// <summary>
        /// Tính kích thước (số cột, số hàng) từ một danh sách cell đã chuẩn hóa về gốc (0, 0).
        /// </summary>
        public static Vector2Int CalculateBoundsSize(IReadOnlyList<Vector2Int> normalizedCells)
        {
            if (normalizedCells == null || normalizedCells.Count == 0)
            {
                return Vector2Int.zero;
            }

            int maxX = int.MinValue;
            int maxY = int.MinValue;

            for (int i = 0; i < normalizedCells.Count; i++)
            {
                Vector2Int cell = normalizedCells[i];
                if (cell.x > maxX) maxX = cell.x;
                if (cell.y > maxY) maxY = cell.y;
            }

            return new Vector2Int(maxX + 1, maxY + 1);
        }

        /// <summary>
        /// Chuyển đổi góc xoay bất kỳ (bội số của 90) sang enum ShapeRotation chuẩn.
        /// </summary>
        public static ShapeRotation NormalizeRotationDegrees(int degrees)
        {
            int normalized = ((degrees % 360) + 360) % 360;
            int snapped = Mathf.RoundToInt(normalized / 90f) * 90 % 360;

            switch (snapped)
            {
                case 90: return ShapeRotation.Deg90;
                case 180: return ShapeRotation.Deg180;
                case 270: return ShapeRotation.Deg270;
                default: return ShapeRotation.Deg0;
            }
        }

        private static Vector2Int RotateCellClockwise(Vector2Int point, ShapeRotation rotation)
        {
            switch (rotation)
            {
                case ShapeRotation.Deg90:
                    return new Vector2Int(point.y, -point.x);
                case ShapeRotation.Deg180:
                    return new Vector2Int(-point.x, -point.y);
                case ShapeRotation.Deg270:
                    return new Vector2Int(-point.y, point.x);
                default:
                    return point;
            }
        }

        private static void NormalizeToOrigin(List<Vector2Int> cells)
        {
            int minX = int.MaxValue;
            int minY = int.MaxValue;

            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i].x < minX) minX = cells[i].x;
                if (cells[i].y < minY) minY = cells[i].y;
            }

            Vector2Int offset = new Vector2Int(minX, minY);
            for (int i = 0; i < cells.Count; i++)
            {
                cells[i] -= offset;
            }
        }

        private void OnValidate()
        {
            if (relativeCells == null)
            {
                relativeCells = new List<Vector2Int>();
            }

            if (preset != ShapePreset.Custom)
            {
                ApplyPreset(preset);
                return;
            }

            // Loại bỏ tọa độ trùng lặp khi người dùng nhập Custom trong Inspector.
            var unique = new HashSet<Vector2Int>();
            for (int i = relativeCells.Count - 1; i >= 0; i--)
            {
                if (!unique.Add(relativeCells[i]))
                {
                    relativeCells.RemoveAt(i);
                }
            }
        }

        private void ApplyPreset(ShapePreset targetPreset)
        {
            relativeCells.Clear();

            switch (targetPreset)
            {
                case ShapePreset.Shape2x1:
                    relativeCells.Add(new Vector2Int(0, 0));
                    relativeCells.Add(new Vector2Int(1, 0));
                    break;

                case ShapePreset.Shape1x2:
                    relativeCells.Add(new Vector2Int(0, 0));
                    relativeCells.Add(new Vector2Int(0, 1));
                    break;

                case ShapePreset.Shape2x2:
                    relativeCells.Add(new Vector2Int(0, 0));
                    relativeCells.Add(new Vector2Int(1, 0));
                    relativeCells.Add(new Vector2Int(0, 1));
                    relativeCells.Add(new Vector2Int(1, 1));
                    break;

                case ShapePreset.ShapeL:
                    relativeCells.Add(new Vector2Int(0, 0));
                    relativeCells.Add(new Vector2Int(0, 1));
                    relativeCells.Add(new Vector2Int(0, 2));
                    relativeCells.Add(new Vector2Int(1, 0));
                    break;

                case ShapePreset.ShapeT:
                    relativeCells.Add(new Vector2Int(0, 0));
                    relativeCells.Add(new Vector2Int(1, 0));
                    relativeCells.Add(new Vector2Int(2, 0));
                    relativeCells.Add(new Vector2Int(1, 1));
                    break;
            }
        }
    }
}
