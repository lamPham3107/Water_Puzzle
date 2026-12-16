using UnityEngine;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Dữ liệu gameplay của WaterBox: chứa sẵn nước, đặt trên Board và chuyển sang Empty khi CurrentWater = 0.
    /// </summary>
    public class WaterBoxModel : BoxModel
    {
        public override BoxType Type => BoxType.WaterBox;

        /// <summary>
        /// WaterBox có thể bị phá hủy khi đã chuyển sang trạng thái Empty (CurrentWater == 0).
        /// </summary>
        public override bool CanBeDestroyed => State == BoxState.Empty;

        public WaterBoxModel(
            BoxColorType colorType,
            ShapeData shape,
            int capacity,
            int initialWater = -1,
            ShapeRotation rotation = ShapeRotation.Deg0,
            Vector2Int? boardPosition = null)
            : base(
                colorType,
                shape,
                capacity,
                initialWater < 0 ? capacity : initialWater,
                rotation,
                boardPosition)
        {
        }

        /// <summary>
        /// Rút một lượng nước khỏi WaterBox. Trả về lượng nước thực tế đã rút.
        /// Khi CurrentWater về 0, trạng thái tự động chuyển sang Empty.
        /// </summary>
        public int ConsumeWater(int amount)
        {
            if (amount <= 0 || CurrentWater <= 0)
            {
                return 0;
            }

            int consumed = Mathf.Min(CurrentWater, amount);
            SetCurrentWaterInternal(CurrentWater - consumed);
            return consumed;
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
            return CurrentWater <= 0 ? BoxState.Empty : BoxState.Active;
        }
    }
}
