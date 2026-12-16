using UnityEngine;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Dữ liệu gameplay của EmptyBox: có CurrentWater ban đầu bằng 0 và chuyển sang Full khi CurrentWater = Capacity.
    /// </summary>
    public class EmptyBoxModel : BoxModel
    {
        public override BoxType Type => BoxType.EmptyBox;

        /// <summary>
        /// EmptyBox có thể bị phá hủy khi đã chuyển sang trạng thái Full (CurrentWater == Capacity).
        /// </summary>
        public override bool CanBeDestroyed => State == BoxState.Full;

        public EmptyBoxModel(
            BoxColorType colorType,
            ShapeData shape,
            int capacity,
            ShapeRotation rotation = ShapeRotation.Deg0,
            Vector2Int? boardPosition = null)
            : base(
                colorType,
                shape,
                capacity,
                0,
                rotation,
                boardPosition)
        {
        }

        /// <summary>
        /// Đổ thêm một lượng nước vào EmptyBox. Trả về lượng nước thực tế đã tiếp nhận.
        /// Khi CurrentWater == Capacity, trạng thái tự động chuyển sang Full.
        /// </summary>
        public int AddWater(int amount)
        {
            if (amount <= 0 || CurrentWater >= Capacity)
            {
                return 0;
            }

            int remainingSpace = Capacity - CurrentWater;
            int added = Mathf.Min(remainingSpace, amount);
            SetCurrentWaterInternal(CurrentWater + added);
            return added;
        }

        /// <summary>
        /// Đặt trực tiếp lượng nước hiện tại (tự kẹp trong [0, Capacity]).
        /// </summary>
        public void SetWater(int value)
        {
            SetCurrentWaterInternal(value);
        }

        protected override BoxState EvaluateState()
        {
            return CurrentWater >= Capacity ? BoxState.Full : BoxState.Active;
        }
    }
}
