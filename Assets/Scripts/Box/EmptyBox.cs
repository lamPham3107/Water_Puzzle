using UnityEngine;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Component hiển thị cho EmptyBox, gắn kết với dữ liệu EmptyBoxModel.
    /// EmptyBox luôn bắt đầu với CurrentWater = 0 và chuyển thành Full khi CurrentWater = Capacity.
    /// </summary>
    public class EmptyBox : BoxView
    {
        [Header("Thông số EmptyBox")]
        [Tooltip("Dung tích cần đổ đầy của EmptyBox (CurrentWater luôn bắt đầu từ 0).")]
        [Min(1)]
        [SerializeField] private int capacity = 4;

        [Tooltip("Đặt sẵn vị trí trên Board khi khởi tạo từ Inspector.")]
        [SerializeField] private bool startPlacedOnBoard = true;

        [Tooltip("Tọa độ neo (góc dưới-trái của Shape) trên Board.")]
        [SerializeField] private Vector2Int initialBoardPosition = Vector2Int.zero;

        /// <summary>
        /// Dữ liệu gameplay thuần C# của EmptyBox.
        /// </summary>
        public EmptyBoxModel Model { get; private set; }

        /// <summary>
        /// Khởi tạo EmptyBox bằng một EmptyBoxModel đã tạo sẵn từ hệ thống gameplay.
        /// </summary>
        public void Initialize(EmptyBoxModel model)
        {
            Model = model;
            BindModel(model);
        }

        /// <summary>
        /// Đổ nước vào EmptyBox thông qua Model. Trả về lượng nước thực tế nhận được.
        /// </summary>
        public int AddWater(int amount)
        {
            return Model != null ? Model.AddWater(amount) : 0;
        }

        /// <summary>
        /// Kiểm tra và phá hủy EmptyBox nếu đã chuyển sang trạng thái Full.
        /// </summary>
        public bool TryDestroyIfFull()
        {
            return TryDestroyIfReady();
        }

        protected override BoxModel CreateDefaultModel()
        {
            Vector2Int? pos = startPlacedOnBoard ? initialBoardPosition : (Vector2Int?)null;
            Model = new EmptyBoxModel(
                colorType,
                shapeData,
                capacity,
                initialRotation,
                pos);
            return Model;
        }

        private readonly System.Collections.Generic.List<UnityEngine.UI.Image> _outerBorders = new System.Collections.Generic.List<UnityEngine.UI.Image>();
        private Color _lastBorderColor = Color.white;
        private bool _hasBorderColor;

        private void LateUpdate()
        {
            if (_hasBorderColor && _outerBorders.Count == 0)
            {
                EnsureOuterBorder(_lastBorderColor);
            }
        }

        protected override Color GetFrameDisplayColor(Color baseFrameColor, BoxModel model)
        {
            _lastBorderColor = baseFrameColor;
            _hasBorderColor = true;
            EnsureOuterBorder(baseFrameColor);
            return new Color(baseFrameColor.r * 0.25f, baseFrameColor.g * 0.25f, baseFrameColor.b * 0.25f, 0.55f);
        }

        private void EnsureOuterBorder(Color borderColor)
        {
            if (ShapeController == null || ShapeController.RectTransform == null || ShapeController.CellVisuals == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            var visuals = ShapeController.CellVisuals;
            if (visuals.Count == 0)
            {
                return;
            }

            RectTransform boxRect = ShapeController.RectTransform;
            float w = Mathf.Max(boxRect.rect.width, boxRect.sizeDelta.x);
            float h = Mathf.Max(boxRect.rect.height, boxRect.sizeDelta.y);
            if (w <= 1f || h <= 1f)
            {
                return;
            }

            if (_outerBorders.Count == 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    _outerBorders.Add(CreateBorderEdge($"Border_{i}"));
                }
            }

            const float t = 8f;
            SetEdge(_outerBorders[0], new Vector2(0f, h * 0.5f - t * 0.5f), new Vector2(w, t));
            SetEdge(_outerBorders[1], new Vector2(0f, -h * 0.5f + t * 0.5f), new Vector2(w, t));
            SetEdge(_outerBorders[2], new Vector2(-w * 0.5f + t * 0.5f, 0f), new Vector2(t, h));
            SetEdge(_outerBorders[3], new Vector2(w * 0.5f - t * 0.5f, 0f), new Vector2(t, h));

            Color solidColor = new Color(borderColor.r, borderColor.g, borderColor.b, 1f);
            for (int i = 0; i < _outerBorders.Count; i++)
            {
                if (_outerBorders[i] != null)
                {
                    _outerBorders[i].color = solidColor;
                    _outerBorders[i].transform.SetAsLastSibling();
                }
            }
        }

        private static void SetEdge(UnityEngine.UI.Image img, Vector2 localPos, Vector2 size)
        {
            if (img == null) return;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localPosition = localPos;
            rt.sizeDelta = size;
        }

        private UnityEngine.UI.Image CreateBorderEdge(string edgeName)
        {
            var go = new GameObject(edgeName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(ShapeController.RectTransform, false);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;
            return img;
        }

        private void OnValidate()
        {
            capacity = Mathf.Max(1, capacity);
        }
    }
}
