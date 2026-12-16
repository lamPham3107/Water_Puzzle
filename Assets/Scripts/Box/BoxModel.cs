using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Phân loại Box trong gameplay.
    /// </summary>
    public enum BoxType
    {
        WaterBox = 0,
        EmptyBox = 1
    }

    /// <summary>
    /// Trạng thái gameplay của Box.
    /// </summary>
    public enum BoxState
    {
        Active = 0,
        Empty = 1,
        Full = 2
    }

    public enum BoxMoveAxis
    {
        Any = 0,
        VerticalOnly = 1,
        HorizontalOnly = 2
    }

    /// <summary>
    /// Lớp dữ liệu gameplay thuần C# cho Box (tách biệt hoàn toàn khỏi phần hiển thị UI).
    /// Quản lý màu sắc, ShapeData, góc xoay, lượng nước, dung tích, vị trí trên Board và trạng thái.
    /// </summary>
    public abstract class BoxModel
    {
        private static int _nextUniqueId;

        public int UniqueId { get; }
        public abstract BoxType Type { get; }

        public BoxColorType ColorType { get; private set; }
        public ShapeData Shape { get; private set; }
        public ShapeRotation Rotation { get; private set; }
        public int CurrentWater { get; private set; }
        public int Capacity { get; private set; }
        public Vector2Int BoardPosition { get; private set; }
        public bool IsPlacedOnBoard { get; private set; }
        public bool IsDestroyed { get; private set; }
        public BoxState State { get; private set; }
        public BoxMoveAxis MoveAxis { get; private set; } = BoxMoveAxis.Any;

        public void SetMoveAxis(BoxMoveAxis axis)
        {
            MoveAxis = axis;
        }

        /// <summary>
        /// Cho biết Box đã đạt điều kiện phá hủy hay chưa (WaterBox = Empty, EmptyBox = Full).
        /// </summary>
        public abstract bool CanBeDestroyed { get; }

        /// <summary>
        /// Tỷ lệ nước hiện tại trong khoảng [0, 1].
        /// </summary>
        public float FillRatio => Capacity > 0 ? Mathf.Clamp01((float)CurrentWater / Capacity) : 0f;

        public event Action<int, int> OnWaterChanged;
        public event Action<BoxState> OnStateChanged;
        public event Action<BoxModel> OnReadyToDestroy;
        public event Action<BoxModel> OnDataChanged;

        protected BoxModel(
            BoxColorType colorType,
            ShapeData shape,
            int capacity,
            int initialWater,
            ShapeRotation rotation = ShapeRotation.Deg0,
            Vector2Int? boardPosition = null)
        {
            UniqueId = System.Threading.Interlocked.Increment(ref _nextUniqueId);
            ColorType = colorType;
            Shape = shape;
            Capacity = Mathf.Max(1, capacity);
            Rotation = (shape != null && !shape.CanRotate) ? ShapeRotation.Deg0 : rotation;

            if (boardPosition.HasValue)
            {
                BoardPosition = boardPosition.Value;
                IsPlacedOnBoard = true;
            }

            CurrentWater = Mathf.Clamp(initialWater, 0, Capacity);
            State = EvaluateState();
        }

        /// <summary>
        /// Cập nhật vị trí neo (góc dưới-trái của bounding box) trên Board.
        /// </summary>
        public void SetBoardPosition(Vector2Int position)
        {
            BoardPosition = position;
            IsPlacedOnBoard = true;
            NotifyDataChanged();
        }

        /// <summary>
        /// Xóa liên kết vị trí trên Board (ví dụ khi Box chưa đặt xuống Board).
        /// </summary>
        public void ClearBoardPosition()
        {
            IsPlacedOnBoard = false;
            NotifyDataChanged();
        }

        /// <summary>
        /// Đánh dấu Box đã bị phá hủy để chặn mọi tương tác hoặc truy vấn sau đó.
        /// </summary>
        public void MarkDestroyed()
        {
            IsDestroyed = true;
            IsPlacedOnBoard = false;
        }

        /// <summary>
        /// Cập nhật góc xoay của Shape (90, 180, 270 độ).
        /// </summary>
        public void SetRotation(ShapeRotation rotation)
        {
            if (Shape != null && !Shape.CanRotate && rotation != ShapeRotation.Deg0)
            {
                return;
            }

            if (Rotation == rotation)
            {
                return;
            }

            Rotation = rotation;
            NotifyDataChanged();
        }

        /// <summary>
        /// Trả về danh sách tọa độ tương đối của Shape sau khi áp dụng góc xoay hiện tại.
        /// </summary>
        public List<Vector2Int> GetRotatedRelativeCells()
        {
            return Shape != null ? Shape.GetRotatedCells(Rotation) : new List<Vector2Int>();
        }

        /// <summary>
        /// Trả về danh sách tọa độ tuyệt đối trên Board mà Box đang chiếm dựa vào BoardPosition và Rotation.
        /// </summary>
        public List<Vector2Int> GetOccupiedBoardCells()
        {
            List<Vector2Int> relative = GetRotatedRelativeCells();
            for (int i = 0; i < relative.Count; i++)
            {
                relative[i] += BoardPosition;
            }
            return relative;
        }

        /// <summary>
        /// Tính toán trạng thái BoxState dựa trên CurrentWater và Capacity.
        /// </summary>
        protected abstract BoxState EvaluateState();

        /// <summary>
        /// Cập nhật CurrentWater nội bộ, tự động đánh giá chuyển trạng thái và phát sự kiện.
        /// </summary>
        protected void SetCurrentWaterInternal(int targetWater)
        {
            int clamped = Mathf.Clamp(targetWater, 0, Capacity);
            if (clamped == CurrentWater)
            {
                return;
            }

            CurrentWater = clamped;
            OnWaterChanged?.Invoke(CurrentWater, Capacity);

            BoxState nextState = EvaluateState();
            if (nextState != State)
            {
                State = nextState;
                OnStateChanged?.Invoke(State);

                if (CanBeDestroyed)
                {
                    OnReadyToDestroy?.Invoke(this);
                }
            }

            NotifyDataChanged();
        }

        protected void NotifyDataChanged()
        {
            OnDataChanged?.Invoke(this);
        }
    }
}
