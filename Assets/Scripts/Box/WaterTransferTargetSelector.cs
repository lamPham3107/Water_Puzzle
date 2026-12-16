using System.Collections.Generic;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Chiến lược chọn EmptyBox nhận nước khi một WaterBox tiếp giáp nhiều EmptyBox cùng lúc.
    /// </summary>
    public interface IWaterTransferTargetSelector
    {
        EmptyBoxModel SelectTarget(WaterBoxModel source, IReadOnlyList<EmptyBoxModel> candidates);
    }

    /// <summary>
    /// Chọn EmptyBox có remainingCapacity nhỏ nhất nhưng vẫn >= source.CurrentWater (Best-Fit).
    /// Nếu remainingCapacity bằng nhau, tie-break theo UniqueId tăng dần để đảm bảo kết quả ổn định.
    /// </summary>
    public class BestFitTargetSelector : IWaterTransferTargetSelector
    {
        public EmptyBoxModel SelectTarget(WaterBoxModel source, IReadOnlyList<EmptyBoxModel> candidates)
        {
            if (source == null || source.CurrentWater <= 0 || candidates == null || candidates.Count == 0)
            {
                return null;
            }

            EmptyBoxModel bestTarget = null;
            int bestRemainingCapacity = int.MaxValue;
            int requiredWater = source.CurrentWater;

            for (int i = 0; i < candidates.Count; i++)
            {
                EmptyBoxModel candidate = candidates[i];
                if (candidate == null || candidate.ColorType != source.ColorType)
                {
                    continue;
                }

                int remainingCapacity = candidate.Capacity - candidate.CurrentWater;
                if (remainingCapacity <= 0)
                {
                    continue;
                }

                if (bestTarget == null ||
                    remainingCapacity < bestRemainingCapacity ||
                    (remainingCapacity == bestRemainingCapacity && candidate.UniqueId < bestTarget.UniqueId))
                {
                    bestTarget = candidate;
                    bestRemainingCapacity = remainingCapacity;
                }
            }

            return bestTarget;
        }
    }
}
