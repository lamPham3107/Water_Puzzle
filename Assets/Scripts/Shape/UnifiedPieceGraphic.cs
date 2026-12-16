using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WaterPuzzle.Shape
{
    /// <summary>
    /// Render toàn bộ một Piece (1x1, 2x2, L, T, Z...) thành MỘT hình khối liền mạch duy nhất:
    /// - Lấp kín khe hở giữa các ô cùng Piece (không có đường chia ô bên trong).
    /// - Chỉ vẽ viền ngoài (outer boundary) tại các cạnh tiếp xúc bên ngoài.
    /// - Vẽ lớp bóng/đáy 3D lệch xuống dưới.
    /// - Hit-test chính xác theo từng ô của Piece (không dùng bounding box).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UnifiedPieceGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        [Header("Cấu hình hình học")]
        [SerializeField] private float outlineWidth = 6f;
        [SerializeField] private float shadowOffsetY = 10f;

        private readonly List<Vector2Int> _cells = new List<Vector2Int>();
        private readonly HashSet<Vector2Int> _cellSet = new HashSet<Vector2Int>();
        private Vector2 _cellSize = new Vector2(100f, 100f);
        private Vector2 _cellSpacing = new Vector2(8f, 8f);
        private Vector2Int _gridBounds = Vector2Int.one;

        private Color _fillColor = new Color(0.2f, 0.55f, 0.95f, 1f);
        private Color _outlineColor = new Color(0.55f, 0.8f, 1f, 1f);
        private Color _shadowColor = new Color(0.1f, 0.25f, 0.55f, 1f);
        private Color _waterColor = new Color(0.2f, 0.65f, 1f, 1f);
        private float _waterFillRatio;
        private int _moveAxis; // 0 = Any, 1 = VerticalOnly, 2 = HorizontalOnly

        public void SetMoveAxis(int moveAxis)
        {
            _moveAxis = moveAxis;
            SetVerticesDirty();
        }

        public void SetShape(
            IReadOnlyList<Vector2Int> cells,
            Vector2 cellSize,
            Vector2 cellSpacing,
            Vector2Int gridBounds)
        {
            _cells.Clear();
            _cellSet.Clear();
            if (cells != null)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    _cells.Add(cells[i]);
                    _cellSet.Add(cells[i]);
                }
            }

            _cellSize = cellSize;
            _cellSpacing = cellSpacing;
            _gridBounds = new Vector2Int(Mathf.Max(1, gridBounds.x), Mathf.Max(1, gridBounds.y));
            SetVerticesDirty();
        }

        public void SetStyle(Color fillColor, Color outlineColor, Color shadowColor, float outline = 6f, float shadowY = 10f)
        {
            _fillColor = fillColor;
            _outlineColor = outlineColor;
            _shadowColor = shadowColor;
            outlineWidth = outline;
            shadowOffsetY = shadowY;
            SetVerticesDirty();
        }

        public void SetWater(float fillRatio, Color waterColor)
        {
            _waterFillRatio = Mathf.Clamp01(fillRatio);
            _waterColor = waterColor;
            SetVerticesDirty();
        }

        public void SetWaterRatio(float fillRatio)
        {
            _waterFillRatio = Mathf.Clamp01(fillRatio);
            SetVerticesDirty();
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (_cells.Count == 0)
            {
                return false;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 localPos))
            {
                return false;
            }

            for (int i = 0; i < _cells.Count; i++)
            {
                Rect cellRect = GetCellLocalRect(_cells[i]);
                if (cellRect.Contains(localPos))
                {
                    return true;
                }
            }

            return false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_cells.Count == 0)
            {
                return;
            }

            // 1. Lớp bóng/đáy 3D lệch xuống dưới
            if (shadowOffsetY > 0.01f && _shadowColor.a > 0.01f)
            {
                Vector2 shadowOffset = new Vector2(0f, -shadowOffsetY);
                DrawUnifiedFill(vh, _shadowColor, shadowOffset);
            }

            // 2. Fill nền đồng nhất (lấp kín khe giữa các ô cùng Piece)
            DrawUnifiedFill(vh, _fillColor, Vector2.zero);

            // 3. Khối nước liền mạch duy nhất cắt theo mực nước nằm ngang
            if (_waterFillRatio > 0.001f)
            {
                DrawUnifiedWater(vh, _waterFillRatio, _waterColor);
            }

            // 4. Viền ngoài (chỉ vẽ cạnh nào ô bên cạnh không thuộc cùng Piece)
            if (outlineWidth > 0.01f && _outlineColor.a > 0.01f)
            {
                DrawOuterOutline(vh, _outlineColor, outlineWidth);
            }

            // 5. Mũi tên chỉ hướng di chuyển (dọc / ngang)
            if (_moveAxis == 1 || _moveAxis == 2)
            {
                DrawMoveAxisArrow(vh, _moveAxis == 1);
            }
        }

        private void DrawMoveAxisArrow(VertexHelper vh, bool vertical)
        {
            float totalW = _gridBounds.x * _cellSize.x + (_gridBounds.x - 1) * _cellSpacing.x;
            float totalH = _gridBounds.y * _cellSize.y + (_gridBounds.y - 1) * _cellSpacing.y;
            float shaftHalf = (vertical ? totalH : totalW) * 0.34f;
            float shaftThick = 6f;
            float headSize = 16f;
            Color arrowCol = Color.white;

            if (vertical)
            {
                AddQuad(vh, -shaftThick, -shaftHalf, shaftThick, shaftHalf, arrowCol);
                AddTriangle(vh, new Vector2(0f, shaftHalf + headSize), new Vector2(-headSize, shaftHalf - 2f), new Vector2(headSize, shaftHalf - 2f), arrowCol);
                AddTriangle(vh, new Vector2(0f, -shaftHalf - headSize), new Vector2(headSize, -shaftHalf + 2f), new Vector2(-headSize, -shaftHalf + 2f), arrowCol);
            }
            else
            {
                AddQuad(vh, -shaftHalf, -shaftThick, shaftHalf, shaftThick, arrowCol);
                AddTriangle(vh, new Vector2(shaftHalf + headSize, 0f), new Vector2(shaftHalf - 2f, headSize), new Vector2(shaftHalf - 2f, -headSize), arrowCol);
                AddTriangle(vh, new Vector2(-shaftHalf - headSize, 0f), new Vector2(-shaftHalf + 2f, -headSize), new Vector2(-shaftHalf + 2f, headSize), arrowCol);
            }
        }

        private static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.zero);
            vh.AddVert(c, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
        }

        private void DrawUnifiedWater(VertexHelper vh, float fillRatio, Color waterCol)
        {
            float totalH = _gridBounds.y * _cellSize.y + (_gridBounds.y - 1) * _cellSpacing.y;
            float globalMinY = -totalH * 0.5f;
            float globalMaxY = totalH * 0.5f;
            float waterTopY = Mathf.Lerp(globalMinY, globalMaxY, Mathf.Clamp01(fillRatio));

            float halfGapX = _cellSpacing.x * 0.5f;
            float halfGapY = _cellSpacing.y * 0.5f;

            Color bottomCol = Color.Lerp(waterCol, Color.black, 0.25f);
            Color topCol = Color.Lerp(waterCol, Color.white, 0.15f);
            Color surfaceCol = Color.Lerp(waterCol, Color.white, 0.55f);

            for (int i = 0; i < _cells.Count; i++)
            {
                Vector2Int c = _cells[i];
                Rect r = GetCellLocalRect(c);

                float xMin = r.xMin - (_cellSet.Contains(c + Vector2Int.left) ? halfGapX : 0f);
                float xMax = r.xMax + (_cellSet.Contains(c + Vector2Int.right) ? halfGapX : 0f);
                float yMin = r.yMin - (_cellSet.Contains(c + Vector2Int.down) ? halfGapY : 0f);
                float yMax = r.yMax + (_cellSet.Contains(c + Vector2Int.up) ? halfGapY : 0f);

                if (yMin >= waterTopY)
                {
                    continue;
                }

                float clippedTop = Mathf.Min(yMax, waterTopY);
                float t0 = Mathf.InverseLerp(globalMinY, waterTopY, yMin);
                float t1 = Mathf.InverseLerp(globalMinY, waterTopY, clippedTop);
                Color c0 = Color.Lerp(bottomCol, topCol, t0);
                Color c1 = Color.Lerp(bottomCol, topCol, t1);

                AddGradientQuad(vh, xMin, yMin, xMax, clippedTop, c0, c1);

                // Vạch sáng mỏng trên mặt nước nằm ngang
                if (yMax >= waterTopY && yMin < waterTopY)
                {
                    float lineBottom = Mathf.Max(yMin, waterTopY - 3f);
                    AddQuad(vh, xMin, lineBottom, xMax, waterTopY, surfaceCol);
                }
            }
        }

        private static void AddGradientQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, Color bottomCol, Color topCol)
        {
            int startIndex = vh.currentVertCount;
            vh.AddVert(new Vector3(xMin, yMin, 0f), bottomCol, Vector2.zero);
            vh.AddVert(new Vector3(xMin, yMax, 0f), topCol, Vector2.up);
            vh.AddVert(new Vector3(xMax, yMax, 0f), topCol, Vector2.one);
            vh.AddVert(new Vector3(xMax, yMin, 0f), bottomCol, Vector2.right);

            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex, startIndex + 2, startIndex + 3);
        }

        private void DrawUnifiedFill(VertexHelper vh, Color col, Vector2 offset)
        {
            float halfGapX = _cellSpacing.x * 0.5f;
            float halfGapY = _cellSpacing.y * 0.5f;

            for (int i = 0; i < _cells.Count; i++)
            {
                Vector2Int c = _cells[i];
                Rect r = GetCellLocalRect(c);

                // Mở rộng qua khe hở nếu ô bên cạnh thuộc cùng Piece để lấp kín khe
                float xMin = r.xMin - (_cellSet.Contains(c + Vector2Int.left) ? halfGapX : 0f);
                float xMax = r.xMax + (_cellSet.Contains(c + Vector2Int.right) ? halfGapX : 0f);
                float yMin = r.yMin - (_cellSet.Contains(c + Vector2Int.down) ? halfGapY : 0f);
                float yMax = r.yMax + (_cellSet.Contains(c + Vector2Int.up) ? halfGapY : 0f);

                AddQuad(vh, xMin + offset.x, yMin + offset.y, xMax + offset.x, yMax + offset.y, col);
            }
        }

        private void DrawOuterOutline(VertexHelper vh, Color col, float t)
        {
            float halfGapX = _cellSpacing.x * 0.5f;
            float halfGapY = _cellSpacing.y * 0.5f;

            for (int i = 0; i < _cells.Count; i++)
            {
                Vector2Int c = _cells[i];
                Rect r = GetCellLocalRect(c);

                bool hasLeft = _cellSet.Contains(c + Vector2Int.left);
                bool hasRight = _cellSet.Contains(c + Vector2Int.right);
                bool hasDown = _cellSet.Contains(c + Vector2Int.down);
                bool hasUp = _cellSet.Contains(c + Vector2Int.up);

                float xMin = r.xMin - (hasLeft ? halfGapX : 0f);
                float xMax = r.xMax + (hasRight ? halfGapX : 0f);
                float yMin = r.yMin - (hasDown ? halfGapY : 0f);
                float yMax = r.yMax + (hasUp ? halfGapY : 0f);

                if (!hasUp) AddQuad(vh, xMin, yMax - t, xMax, yMax, col);
                if (!hasDown) AddQuad(vh, xMin, yMin, xMax, yMin + t, col);
                if (!hasLeft) AddQuad(vh, xMin, yMin, xMin + t, yMax, col);
                if (!hasRight) AddQuad(vh, xMax - t, yMin, xMax, yMax, col);
            }
        }

        private Rect GetCellLocalRect(Vector2Int cell)
        {
            float stepX = _cellSize.x + _cellSpacing.x;
            float stepY = _cellSize.y + _cellSpacing.y;
            float totalW = _gridBounds.x * _cellSize.x + (_gridBounds.x - 1) * _cellSpacing.x;
            float totalH = _gridBounds.y * _cellSize.y + (_gridBounds.y - 1) * _cellSpacing.y;

            float centerX = -totalW * 0.5f + _cellSize.x * 0.5f + cell.x * stepX;
            float centerY = -totalH * 0.5f + _cellSize.y * 0.5f + cell.y * stepY;

            return new Rect(centerX - _cellSize.x * 0.5f, centerY - _cellSize.y * 0.5f, _cellSize.x, _cellSize.y);
        }

        private static void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, Color col)
        {
            int startIndex = vh.currentVertCount;
            vh.AddVert(new Vector3(xMin, yMin, 0f), col, Vector2.zero);
            vh.AddVert(new Vector3(xMin, yMax, 0f), col, Vector2.up);
            vh.AddVert(new Vector3(xMax, yMax, 0f), col, Vector2.one);
            vh.AddVert(new Vector3(xMax, yMin, 0f), col, Vector2.right);

            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex, startIndex + 2, startIndex + 3);
        }
    }
}
