using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WaterPuzzle.Shape
{
    /// <summary>
    /// Điều khiển hiển thị và trạng thái xoay của một Shape/Box instance trên UI.
    /// Không hardcode riêng từng hình dạng: mọi hình đều được dựng động từ ShapeData.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class BoxController : MonoBehaviour
    {
        private readonly List<Vector2Int> _currentCells = new List<Vector2Int>();
        private readonly List<Image> _spawnedCellVisuals = new List<Image>();

        private RectTransform _rectTransform;
        private Image _cellVisualPrefab;
        private Vector2 _cellSize = new Vector2(120f, 120f);
        private Vector2 _cellSpacing = new Vector2(8f, 8f);

        /// <summary>
        /// ScriptableObject ShapeData gốc của Box này.
        /// </summary>
        public ShapeData Data { get; private set; }

        /// <summary>
        /// Góc xoay hiện tại (0, 90, 180, 270 độ theo chiều kim đồng hồ).
        /// </summary>
        public ShapeRotation CurrentRotation { get; private set; } = ShapeRotation.Deg0;

        /// <summary>
        /// Kích thước (cột x hàng) của Shape sau khi xoay.
        /// </summary>
        public Vector2Int GridBounds { get; private set; }

        /// <summary>
        /// Danh sách tọa độ cell tương đối hiện tại (đã áp dụng góc xoay).
        /// </summary>
        public IReadOnlyList<Vector2Int> CurrentCells => _currentCells;

        /// <summary>
        /// Danh sách UI Image của từng cell đang được hiển thị (dùng cho các lớp View mở rộng).
        /// </summary>
        public IReadOnlyList<Image> CellVisuals => _spawnedCellVisuals;

        /// <summary>
        /// Sự kiện phát ra mỗi khi danh sách cell hiển thị vừa được dựng lại.
        /// </summary>
        public event Action OnVisualsRebuilt;

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = GetComponent<RectTransform>();
                }
                return _rectTransform;
            }
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        /// <summary>
        /// Khởi tạo Box từ ShapeData, góc xoay và kích thước cell trên UI.
        /// </summary>
        public void Initialize(
            ShapeData shapeData,
            ShapeRotation initialRotation,
            Vector2 cellSize,
            Vector2 cellSpacing,
            Image cellVisualPrefab = null)
        {
            if (shapeData == null)
            {
                Debug.LogWarning("[BoxController] ShapeData truyền vào bị null.", this);
                return;
            }

            Data = shapeData;
            CurrentRotation = shapeData.CanRotate ? initialRotation : ShapeRotation.Deg0;
            _cellSize = new Vector2(Mathf.Max(1f, cellSize.x), Mathf.Max(1f, cellSize.y));
            _cellSpacing = new Vector2(Mathf.Max(0f, cellSpacing.x), Mathf.Max(0f, cellSpacing.y));
            _cellVisualPrefab = cellVisualPrefab;

            if (gameObject.name == "Box" || gameObject.name == "New Game Object")
            {
                gameObject.name = $"Box_{shapeData.ShapeName}";
            }
            RebuildVisuals();
        }

        /// <summary>
        /// Trả về bản sao danh sách tọa độ cell tương đối theo góc xoay hiện tại.
        /// </summary>
        public List<Vector2Int> GetRotatedCells()
        {
            if (Data == null)
            {
                return new List<Vector2Int>();
            }

            return Data.GetRotatedCells(CurrentRotation);
        }

        /// <summary>
        /// Trả về danh sách tọa độ cell tương đối ứng với một góc xoay chỉ định.
        /// </summary>
        public List<Vector2Int> GetRotatedCells(ShapeRotation rotation)
        {
            if (Data == null)
            {
                return new List<Vector2Int>();
            }

            return Data.GetRotatedCells(rotation);
        }

        /// <summary>
        /// Đặt góc xoay mới (0, 90, 180, 270) và cập nhật lại bố cục các cell của Shape.
        /// </summary>
        public void SetRotation(ShapeRotation rotation)
        {
            if (Data == null)
            {
                return;
            }

            if (!Data.CanRotate && rotation != ShapeRotation.Deg0)
            {
                return;
            }

            CurrentRotation = rotation;
            RebuildVisuals();
        }

        /// <summary>
        /// Đặt góc xoay theo độ (0, 90, 180, 270).
        /// </summary>
        public void SetRotation(int rotationDegrees)
        {
            SetRotation(ShapeData.NormalizeRotationDegrees(rotationDegrees));
        }

        /// <summary>
        /// Xoay Shape thêm 90 độ theo chiều kim đồng hồ.
        /// </summary>
        public void RotateClockwise90()
        {
            int nextDegrees = ((int)CurrentRotation + 90) % 360;
            SetRotation(nextDegrees);
        }

        /// <summary>
        /// Xoay Shape 90 độ ngược chiều kim đồng hồ (tương đương +270 độ).
        /// </summary>
        public void RotateCounterClockwise90()
        {
            int nextDegrees = ((int)CurrentRotation + 270) % 360;
            SetRotation(nextDegrees);
        }

        /// <summary>
        /// Dựng lại toàn bộ UI Image cho từng tọa độ tương đối trong ShapeData.
        /// </summary>
        private void RebuildVisuals()
        {
            ClearVisuals();
            _currentCells.Clear();

            if (Data == null)
            {
                return;
            }

            List<Vector2Int> rotatedCells = Data.GetRotatedCells(CurrentRotation);
            _currentCells.AddRange(rotatedCells);

            if (_currentCells.Count == 0)
            {
                GridBounds = Vector2Int.zero;
                RectTransform.sizeDelta = Vector2.zero;
                return;
            }

            GridBounds = ShapeData.CalculateBoundsSize(_currentCells);

            float totalWidth = (GridBounds.x * _cellSize.x) + ((GridBounds.x - 1) * _cellSpacing.x);
            float totalHeight = (GridBounds.y * _cellSize.y) + ((GridBounds.y - 1) * _cellSpacing.y);

            RectTransform.pivot = new Vector2(0.5f, 0.5f);
            RectTransform.sizeDelta = new Vector2(totalWidth, totalHeight);

            float startX = (-totalWidth * 0.5f) + (_cellSize.x * 0.5f);
            float startY = (-totalHeight * 0.5f) + (_cellSize.y * 0.5f);

            for (int i = 0; i < _currentCells.Count; i++)
            {
                Vector2Int cellCoord = _currentCells[i];
                float posX = startX + (cellCoord.x * (_cellSize.x + _cellSpacing.x));
                float posY = startY + (cellCoord.y * (_cellSize.y + _cellSpacing.y));

                Image cellImage = CreateCellVisual(cellCoord, new Vector2(posX, posY));
                _spawnedCellVisuals.Add(cellImage);
            }

            OnVisualsRebuilt?.Invoke();
        }

        private Image CreateCellVisual(Vector2Int coord, Vector2 anchoredPosition)
        {
            Image image;

            if (_cellVisualPrefab != null)
            {
                image = Instantiate(_cellVisualPrefab, RectTransform);
            }
            else
            {
                GameObject go = new GameObject($"ShapeCell ({coord.x}, {coord.y})", typeof(RectTransform), typeof(Image));
                go.layer = gameObject.layer;
                go.transform.SetParent(RectTransform, false);
                image = go.GetComponent<Image>();
            }

            image.gameObject.name = $"ShapeCell ({coord.x}, {coord.y})";

            RectTransform cellRect = image.rectTransform;
            cellRect.anchorMin = new Vector2(0.5f, 0.5f);
            cellRect.anchorMax = new Vector2(0.5f, 0.5f);
            cellRect.pivot = new Vector2(0.5f, 0.5f);
            cellRect.sizeDelta = _cellSize;
            cellRect.anchoredPosition = anchoredPosition;
            cellRect.localScale = Vector3.one;
            cellRect.localRotation = Quaternion.identity;

            if (Data.CellSprite != null)
            {
                image.sprite = Data.CellSprite;
            }

            image.color = Data.ShapeColor;
            return image;
        }

        private void ClearVisuals()
        {
            for (int i = _spawnedCellVisuals.Count - 1; i >= 0; i--)
            {
                if (_spawnedCellVisuals[i] != null)
                {
                    DestroyVisualObject(_spawnedCellVisuals[i].gameObject);
                }
            }

            _spawnedCellVisuals.Clear();

            for (int i = RectTransform.childCount - 1; i >= 0; i--)
            {
                DestroyVisualObject(RectTransform.GetChild(i).gameObject);
            }
        }

        private static void DestroyVisualObject(GameObject target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
