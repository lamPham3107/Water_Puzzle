using UnityEngine;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Component hiển thị cho WaterBox, gắn kết với dữ liệu WaterBoxModel.
    /// WaterBox bắt đầu với nước (CurrentWater), nằm trên Board và chuyển thành Empty khi CurrentWater = 0.
    /// </summary>
    public class WaterBox : BoxView
    {
        [Header("Thông số WaterBox")]
        [Tooltip("Dung tích tối đa của WaterBox.")]
        [Min(1)]
        [SerializeField] private int capacity = 4;

        [Tooltip("Lượng nước ban đầu của WaterBox (nằm trong [0, Capacity]).")]
        [Min(0)]
        [SerializeField] private int initialWater = 4;

        [Tooltip("Đặt sẵn vị trí trên Board khi khởi tạo từ Inspector.")]
        [SerializeField] private bool startPlacedOnBoard = true;

        [Tooltip("Tọa độ neo (góc dưới-trái của Shape) trên Board.")]
        [SerializeField] private Vector2Int initialBoardPosition = Vector2Int.zero;

        /// <summary>
        /// Dữ liệu gameplay thuần C# của WaterBox.
        /// </summary>
        public WaterBoxModel Model { get; private set; }

        /// <summary>
        /// Khởi tạo WaterBox bằng một WaterBoxModel đã tạo sẵn từ hệ thống gameplay.
        /// </summary>
        public void Initialize(WaterBoxModel model)
        {
            Model = model;
            BindModel(model);
        }

        /// <summary>
        /// Rút nước khỏi WaterBox thông qua Model. Trả về lượng nước thực tế rút được.
        /// </summary>
        public int ConsumeWater(int amount)
        {
            return Model != null ? Model.ConsumeWater(amount) : 0;
        }

        /// <summary>
        /// Kiểm tra và phá hủy WaterBox nếu đã chuyển sang trạng thái Empty.
        /// </summary>
        public bool TryDestroyIfEmpty()
        {
            return TryDestroyIfReady();
        }

        protected override BoxModel CreateDefaultModel()
        {
            Vector2Int? pos = startPlacedOnBoard ? initialBoardPosition : (Vector2Int?)null;
            Model = new WaterBoxModel(
                colorType,
                shapeData,
                capacity,
                Mathf.Clamp(initialWater, 0, capacity),
                initialRotation,
                pos);
            return Model;
        }

        protected override Color GetFrameDisplayColor(Color baseFrameColor, BoxModel model)
        {
            if (model.State == BoxState.Empty)
            {
                return new Color(baseFrameColor.r, baseFrameColor.g, baseFrameColor.b, 0.35f);
            }

            return baseFrameColor;
        }

        private void OnValidate()
        {
            capacity = Mathf.Max(1, capacity);
            initialWater = Mathf.Clamp(initialWater, 0, capacity);
        }
    }
}
