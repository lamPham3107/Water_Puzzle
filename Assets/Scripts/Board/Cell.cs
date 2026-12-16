using UnityEngine;
using UnityEngine.UI;
using WaterPuzzle.Box;

namespace WaterPuzzle.Board
{
    /// <summary>
    /// Đại diện cho một ô (Cell) trên Board Grid, sử dụng Unity UI Image và RectTransform.
    /// Không sử dụng Rigidbody2D hay vật lý 2D.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(Image))]
    public class Cell : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Image _image;
        private Color _emptyColor = Color.white;
        private Color _occupiedColor = Color.gray;

        /// <summary>
        /// Tọa độ của Cell trên lưới (x = cột từ trái sang phải, y = hàng từ dưới lên trên).
        /// </summary>
        public Vector2Int GridPosition { get; private set; }

        /// <summary>
        /// Trạng thái cho biết Cell hiện có đang bị chiếm chỗ hay không.
        /// </summary>
        public bool IsOccupied { get; private set; }

        /// <summary>
        /// BoxModel đang chiếm Cell này (null nếu trống hoặc bị đánh dấu thủ công).
        /// </summary>
        public BoxModel Occupant { get; private set; }

        /// <summary>
        /// RectTransform của Cell trên UI.
        /// </summary>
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

        /// <summary>
        /// Component UI Image hiển thị nền của Cell.
        /// </summary>
        public Image Image
        {
            get
            {
                if (_image == null)
                {
                    _image = GetComponent<Image>();
                }
                return _image;
            }
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _image = GetComponent<Image>();
        }

        /// <summary>
        /// Khởi tạo thông số lưới, kích thước, vị trí UI và màu sắc trạng thái cho Cell.
        /// </summary>
        public void Initialize(
            Vector2Int gridPosition,
            Vector2 size,
            Vector2 anchoredPosition,
            Color emptyColor,
            Color occupiedColor,
            Sprite sprite = null)
        {
            GridPosition = gridPosition;
            _emptyColor = emptyColor;
            _occupiedColor = occupiedColor;

            gameObject.name = $"Cell ({gridPosition.x}, {gridPosition.y})";

            RectTransform rect = RectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;

            if (sprite != null)
            {
                Image.sprite = sprite;
            }

            SetOccupied(false);
        }

        /// <summary>
        /// Cập nhật trạng thái chiếm chỗ của Cell và đồng bộ màu hiển thị.
        /// </summary>
        public void SetOccupied(bool value)
        {
            SetOccupied(value, null);
        }

        /// <summary>
        /// Cập nhật trạng thái chiếm chỗ của Cell kèm tham chiếu BoxModel đang chiếm.
        /// </summary>
        public void SetOccupied(bool value, BoxModel occupant)
        {
            IsOccupied = value;
            Occupant = value ? occupant : null;
            RefreshVisual();
        }

        /// <summary>
        /// Đưa Cell về trạng thái trống ban đầu.
        /// </summary>
        public void ResetState()
        {
            SetOccupied(false);
        }

        private void RefreshVisual()
        {
            if (Image != null)
            {
                Image.color = IsOccupied ? _occupiedColor : _emptyColor;
            }
        }
    }
}
