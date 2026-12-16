using System;
using System.Collections.Generic;
using UnityEngine;

namespace WaterPuzzle.Box
{
    public enum WaterTransferFailReason
    {
        None = 0,
        InvalidBox = 1,
        ColorMismatch = 2,
        SourceEmpty = 3,
        NotAdjacent = 4,
        InsufficientCapacity = 5,
        TransferInProgress = 6
    }

    /// <summary>
    /// Điều phối hệ thống tự động chuyển nước (All-or-Nothing) khi các cặp WaterBox và EmptyBox
    /// cùng màu tiếp giáp cạnh trên Board.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaterTransferManager : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [SerializeField] private BoxAdjacencyDetector adjacencyDetector;

        [Header("Cấu hình")]
        [SerializeField] private bool requireAdjacencyCheck = true;
        public bool AutoTransferOnAdjacency { get; set; } = true;

        private readonly HashSet<BoxModel> _transferringBoxes = new HashSet<BoxModel>();
        private readonly List<EmptyBoxModel> _candidateTargetsBuffer = new List<EmptyBoxModel>();
        private IWaterTransferTargetSelector _targetSelector = new BestFitTargetSelector();
        private bool _isSubscribed;

        public event Action<WaterBoxModel, EmptyBoxModel, int> OnWaterTransferStarted;
        public event Action<WaterBoxModel, EmptyBoxModel, int> OnWaterTransferCompleted;
        public event Action<WaterBoxModel, EmptyBoxModel, WaterTransferFailReason> OnWaterTransferFailed;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        public void Initialize(BoxAdjacencyDetector targetAdjacencyDetector, IWaterTransferTargetSelector selector = null)
        {
            UnsubscribeEvents();
            adjacencyDetector = targetAdjacencyDetector;
            if (selector != null)
            {
                _targetSelector = selector;
            }

            if (isActiveAndEnabled)
            {
                SubscribeEvents();
            }
        }

        public void SetTargetSelector(IWaterTransferTargetSelector selector)
        {
            _targetSelector = selector ?? new BestFitTargetSelector();
        }

        public bool IsTransferring(BoxModel box)
        {
            return box != null && _transferringBoxes.Contains(box);
        }

        /// <summary>
        /// Thử chuyển toàn bộ nước từ source sang target theo quy tắc All-or-Nothing.
        /// </summary>
        public bool TryTransferWater(WaterBoxModel source, EmptyBoxModel target)
        {
            WaterTransferFailReason failReason = ValidateTransfer(source, target);
            if (failReason != WaterTransferFailReason.None)
            {
                OnWaterTransferFailed?.Invoke(source, target, failReason);
                return false;
            }

            int remainingCapacity = target.Capacity - target.CurrentWater;
            int amount = Mathf.Min(source.CurrentWater, remainingCapacity);
            _transferringBoxes.Add(source);
            _transferringBoxes.Add(target);

            try
            {
                OnWaterTransferStarted?.Invoke(source, target, amount);

                // Re-validate ngay trước khi ghi đè CurrentWater để đảm bảo an toàn giao dịch.
                WaterTransferFailReason revalidateReason = ValidateTransferInternal(source, target, ignoreLock: true);
                if (revalidateReason != WaterTransferFailReason.None || source.CurrentWater < amount)
                {
                    OnWaterTransferFailed?.Invoke(
                        source,
                        target,
                        revalidateReason != WaterTransferFailReason.None ? revalidateReason : WaterTransferFailReason.TransferInProgress);
                    return false;
                }

                int consumed = source.ConsumeWater(amount);
                int added = target.AddWater(consumed);
                if (consumed != amount || added != amount)
                {
                    // Rollback nếu có bất thường ngoài dự kiến để bảo toàn tổng lượng nước.
                    source.SetWater(source.CurrentWater + (consumed - added));
                    OnWaterTransferFailed?.Invoke(source, target, WaterTransferFailReason.InsufficientCapacity);
                    return false;
                }

                OnWaterTransferCompleted?.Invoke(source, target, amount);
                return true;
            }
            finally
            {
                _transferringBoxes.Remove(source);
                _transferringBoxes.Remove(target);
            }
        }

        private void HandleBoxesBecameAdjacent(AdjacentBoxPair pair)
        {
            if (!AutoTransferOnAdjacency || pair.WaterBox == null || pair.EmptyBox == null)
            {
                return;
            }

            if (IsTransferring(pair.WaterBox))
            {
                OnWaterTransferFailed?.Invoke(pair.WaterBox, pair.EmptyBox, WaterTransferFailReason.TransferInProgress);
                return;
            }

            CollectAdjacentTargetsForSource(pair.WaterBox, _candidateTargetsBuffer);
            EmptyBoxModel selectedTarget = _targetSelector.SelectTarget(pair.WaterBox, _candidateTargetsBuffer);

            if (selectedTarget != null)
            {
                TryTransferWater(pair.WaterBox, selectedTarget);
            }
            else
            {
                TryTransferWater(pair.WaterBox, pair.EmptyBox);
            }
        }

        private void CollectAdjacentTargetsForSource(WaterBoxModel source, List<EmptyBoxModel> results)
        {
            results.Clear();
            if (source == null || adjacencyDetector == null)
            {
                return;
            }

            foreach (AdjacentBoxPair activePair in adjacencyDetector.ActiveAdjacentPairs)
            {
                if (ReferenceEquals(activePair.WaterBox, source) && activePair.EmptyBox != null)
                {
                    results.Add(activePair.EmptyBox);
                }
            }
        }

        private WaterTransferFailReason ValidateTransfer(WaterBoxModel source, EmptyBoxModel target)
        {
            return ValidateTransferInternal(source, target, ignoreLock: false);
        }

        private WaterTransferFailReason ValidateTransferInternal(WaterBoxModel source, EmptyBoxModel target, bool ignoreLock)
        {
            if (source == null || target == null)
            {
                return WaterTransferFailReason.InvalidBox;
            }

            if (!ignoreLock && (IsTransferring(source) || IsTransferring(target)))
            {
                return WaterTransferFailReason.TransferInProgress;
            }

            if (source.CurrentWater <= 0)
            {
                return WaterTransferFailReason.SourceEmpty;
            }

            if (source.ColorType != target.ColorType)
            {
                return WaterTransferFailReason.ColorMismatch;
            }

            if (requireAdjacencyCheck && !BoxAdjacencyDetector.AreBoxesEdgeAdjacent(source, target))
            {
                return WaterTransferFailReason.NotAdjacent;
            }

            int remainingCapacity = target.Capacity - target.CurrentWater;
            if (remainingCapacity <= 0)
            {
                return WaterTransferFailReason.InsufficientCapacity;
            }

            return WaterTransferFailReason.None;
        }

        private void ResolveReferences()
        {
            if (adjacencyDetector == null)
            {
                adjacencyDetector = FindFirstObjectByType<BoxAdjacencyDetector>();
            }
        }

        private void SubscribeEvents()
        {
            if (_isSubscribed || adjacencyDetector == null)
            {
                return;
            }

            adjacencyDetector.OnBoxesBecameAdjacent += HandleBoxesBecameAdjacent;
            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            if (adjacencyDetector != null)
            {
                adjacencyDetector.OnBoxesBecameAdjacent -= HandleBoxesBecameAdjacent;
            }

            _isSubscribed = false;
        }
    }
}
