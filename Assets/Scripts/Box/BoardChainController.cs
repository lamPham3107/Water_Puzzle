using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Board;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    public enum GameFlowState
    {
        Idle = 0,
        Moving = 1,
        Detecting = 2,
        Transferring = 3,
        Destroying = 4,
        ChainProcessing = 5,
        Win = 6,
        Lose = 7
    }

    /// <summary>
    /// Quản lý State Machine 6 trạng thái, khóa input khi khác Idle,
    /// phá hủy Box đạt điều kiện (WaterBox = 0, EmptyBox = Capacity), cập nhật Board Occupancy
    /// và chạy vòng lặp phản ứng dây chuyền an toàn (có giới hạn maxIterations).
    /// </summary>
    [DisallowMultipleComponent]
    public class BoardChainController : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoxMovementManager movementManager;
        [SerializeField] private BoxAdjacencyDetector adjacencyDetector;
        [SerializeField] private WaterTransferManager transferManager;

        [Header("Hiệu ứng chuyển nước & biến mất")]
        [SerializeField] private bool animateTransfer = true;
        [SerializeField] private float transferDuration = 1.2f;
        [SerializeField] private float destroyDelay = 0.2f;
        [SerializeField] private float fadeOutDuration = 0.2f;

        private readonly HashSet<AdjacentBoxPair> _failedPairsInChain = new HashSet<AdjacentBoxPair>();
        private ILevelSolvabilityChecker _solvabilityChecker;
        private bool _isChainRunning;
        private bool _isSubscribed;

        public GameFlowState CurrentState { get; private set; } = GameFlowState.Idle;
        public bool IsChainRunning => _isChainRunning;

        public event Action<GameFlowState, GameFlowState> OnStateChanged;
        public event Action<BoxModel> OnBoxDestroyedByChain;
        public event Action OnLevelWon;
        public event Action OnLevelLost;

        public void SetSolvabilityChecker(ILevelSolvabilityChecker checker)
        {
            _solvabilityChecker = checker;
        }

        public void ForceIdleState()
        {
            _isChainRunning = false;
            SetState(GameFlowState.Idle);
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            SubscribeEvents();
            if (transferManager != null)
            {
                transferManager.AutoTransferOnAdjacency = false;
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        public void Initialize(
            BoardManager targetBoard,
            BoxMovementManager targetMovement,
            BoxAdjacencyDetector targetAdjacency,
            WaterTransferManager targetTransfer)
        {
            UnsubscribeEvents();
            boardManager = targetBoard;
            movementManager = targetMovement;
            adjacencyDetector = targetAdjacency;
            transferManager = targetTransfer;

            if (isActiveAndEnabled)
            {
                SubscribeEvents();
            }
        }

        public void RunChainReaction()
        {
            if (_isChainRunning || boardManager == null || adjacencyDetector == null || transferManager == null)
            {
                return;
            }

            _isChainRunning = true;
            _failedPairsInChain.Clear();

            try
            {
                int maxIterations = Mathf.Max(10, boardManager.Columns * boardManager.Rows * 2);
                for (int iteration = 0; iteration < maxIterations; iteration++)
                {
                    SetState(GameFlowState.Detecting);
                    adjacencyDetector.EvaluateAdjacency();

                    if (!TryFindNextTransferablePair(out WaterBoxModel source, out EmptyBoxModel target))
                    {
                        break;
                    }

                    SetState(GameFlowState.Transferring);
                    bool transferred = transferManager.TryTransferWater(source, target);
                    if (!transferred)
                    {
                        _failedPairsInChain.Add(new AdjacentBoxPair(source, target));
                        continue;
                    }

                    SetState(GameFlowState.Destroying);
                    DestroyIfEligible(source);
                    DestroyIfEligible(target);

                    SetState(GameFlowState.ChainProcessing);
                }
            }
            finally
            {
                DestroyAllEligibleBoxes();
                _isChainRunning = false;
                EvaluateWinLoseAfterChain();
            }
        }

        private void DestroyAllEligibleBoxes()
        {
            if (movementManager == null)
            {
                return;
            }

            IReadOnlyList<BoxView> boxes = movementManager.RegisteredBoxes;
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                BoxView view = boxes[i];
                if (view != null && view.BaseModel != null && !view.BaseModel.IsDestroyed && view.BaseModel.CanBeDestroyed)
                {
                    DestroyIfEligible(view.BaseModel);
                }
            }
        }

        private void EvaluateWinLoseAfterChain()
        {
            if (movementManager == null)
            {
                SetState(GameFlowState.Idle);
                return;
            }

            bool hasActiveBoxes = false;
            IReadOnlyList<BoxView> boxes = movementManager.RegisteredBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i] != null && boxes[i].BaseModel != null && !boxes[i].BaseModel.IsDestroyed)
                {
                    hasActiveBoxes = true;
                    break;
                }
            }

            if (!hasActiveBoxes)
            {
                SetState(GameFlowState.Win);
                OnLevelWon?.Invoke();
                return;
            }

            if (_solvabilityChecker != null)
            {
                LevelConfig currentSnapshotConfig = BuildCurrentBoardLevelConfig();
                if (!_solvabilityChecker.IsSolvable(currentSnapshotConfig, out _))
                {
                    SetState(GameFlowState.Lose);
                    OnLevelLost?.Invoke();
                    return;
                }
            }

            SetState(GameFlowState.Idle);
        }

        private LevelConfig BuildCurrentBoardLevelConfig()
        {
            var boxConfigs = new List<BoxSpawnConfig>();
            IReadOnlyList<BoxView> boxes = movementManager.RegisteredBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                BoxView v = boxes[i];
                if (v == null || v.BaseModel == null || v.BaseModel.IsDestroyed)
                {
                    continue;
                }

                BoxModel m = v.BaseModel;
                boxConfigs.Add(new BoxSpawnConfig
                {
                    boxType = m.Type,
                    colorType = m.ColorType,
                    originGridPos = m.BoardPosition,
                    rotation = m.Rotation,
                    capacity = m.Capacity,
                    initialWater = m.CurrentWater,
                    shapeData = m.Shape
                });
            }

            var cfg = ScriptableObject.CreateInstance<LevelConfig>();
            cfg.Configure(0, boardManager.Columns, boardManager.Rows, boxConfigs);
            return cfg;
        }

        private bool TryFindNextTransferablePair(out WaterBoxModel source, out EmptyBoxModel target)
        {
            source = null;
            target = null;

            foreach (AdjacentBoxPair pair in adjacencyDetector.ActiveAdjacentPairs)
            {
                if (pair.WaterBox == null || pair.EmptyBox == null)
                {
                    continue;
                }

                if (pair.WaterBox.IsDestroyed || pair.EmptyBox.IsDestroyed)
                {
                    continue;
                }

                if (_failedPairsInChain.Contains(pair))
                {
                    continue;
                }

                int remainingCapacity = pair.EmptyBox.Capacity - pair.EmptyBox.CurrentWater;
                if (pair.WaterBox.CurrentWater > 0 && remainingCapacity >= pair.WaterBox.CurrentWater)
                {
                    source = pair.WaterBox;
                    target = pair.EmptyBox;
                    return true;
                }
            }

            return false;
        }

        private void DestroyIfEligible(BoxModel model)
        {
            if (model == null || model.IsDestroyed || !model.CanBeDestroyed)
            {
                return;
            }

            model.MarkDestroyed();
            boardManager.VacateBox(model);

            BoxView view = FindBoxView(model);
            if (view != null)
            {
                boardManager.UnregisterBox(view);
                view.DestroyBoxVisual();
            }

            OnBoxDestroyedByChain?.Invoke(model);
        }

        private BoxView FindBoxView(BoxModel model)
        {
            if (movementManager == null || model == null)
            {
                return null;
            }

            IReadOnlyList<BoxView> boxes = movementManager.RegisteredBoxes;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i] != null && ReferenceEquals(boxes[i].BaseModel, model))
                {
                    return boxes[i];
                }
            }

            return null;
        }

        private void HandleBoxMoveStarted(BoxView boxView)
        {
            if (!_isChainRunning)
            {
                SetState(GameFlowState.Moving);
            }
        }

        private void HandleBoxMoveCancelled(BoxView boxView)
        {
            if (!_isChainRunning)
            {
                SetState(GameFlowState.Idle);
            }
        }

        private void HandleBoxMoved(BoxView boxView, Vector2Int oldOrigin, Vector2Int newOrigin)
        {
            if (animateTransfer && Application.isPlaying && transferDuration > 0f)
            {
                if (!_isChainRunning)
                {
                    StartCoroutine(RunChainReactionAnimated());
                }
            }
            else
            {
                RunChainReaction();
            }
        }

        private static CanvasGroup GetOrAddCanvasGroup(GameObject go)
        {
            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            return cg != null ? cg : go.AddComponent<CanvasGroup>();
        }

        private static void ApplyWaterVisualRatio(BoxView view, float ratio)
        {
            if (view == null || view.ShapeController == null)
            {
                return;
            }

            UnifiedPieceGraphic unified = view.ShapeController.GetComponent<UnifiedPieceGraphic>();
            if (unified != null)
            {
                unified.SetWaterRatio(ratio);
            }
        }

        private System.Collections.IEnumerator RunChainReactionAnimated()
        {
            if (_isChainRunning || boardManager == null || adjacencyDetector == null || transferManager == null)
            {
                yield break;
            }

            _isChainRunning = true;
            _failedPairsInChain.Clear();

            try
            {
                int maxIterations = Mathf.Max(10, boardManager.Columns * boardManager.Rows * 2);
                for (int iteration = 0; iteration < maxIterations; iteration++)
                {
                    SetState(GameFlowState.Detecting);
                    adjacencyDetector.EvaluateAdjacency();

                    if (!TryFindNextTransferablePair(out WaterBoxModel source, out EmptyBoxModel target))
                    {
                        break;
                    }

                    SetState(GameFlowState.Transferring);
                    float sourceStartRatio = source.FillRatio;
                    float targetStartRatio = target.FillRatio;

                    bool transferred = transferManager.TryTransferWater(source, target);
                    if (!transferred)
                    {
                        _failedPairsInChain.Add(new AdjacentBoxPair(source, target));
                        continue;
                    }

                    float sourceEndRatio = source.FillRatio;
                    float targetEndRatio = target.FillRatio;

                    BoxView sourceView = FindBoxView(source);
                    BoxView targetView = FindBoxView(target);

                    ApplyWaterVisualRatio(sourceView, sourceStartRatio);
                    ApplyWaterVisualRatio(targetView, targetStartRatio);

                    float elapsed = 0f;
                    while (elapsed < transferDuration)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / transferDuration);
                        if (sourceView != null)
                        {
                            ApplyWaterVisualRatio(sourceView, Mathf.Lerp(sourceStartRatio, sourceEndRatio, t));
                        }

                        if (targetView != null)
                        {
                            ApplyWaterVisualRatio(targetView, Mathf.Lerp(targetStartRatio, targetEndRatio, t));
                        }

                        yield return null;
                    }

                    SetState(GameFlowState.Destroying);
                    bool destroySource = source.CanBeDestroyed && sourceView != null;
                    bool destroyTarget = target.CanBeDestroyed && targetView != null;

                    if (destroySource || destroyTarget)
                    {
                        if (destroyDelay > 0f)
                        {
                            yield return new WaitForSeconds(destroyDelay);
                        }

                        if (fadeOutDuration > 0f)
                        {
                            CanvasGroup srcCg = destroySource ? GetOrAddCanvasGroup(sourceView.gameObject) : null;
                            CanvasGroup dstCg = destroyTarget ? GetOrAddCanvasGroup(targetView.gameObject) : null;
                            float fadeElapsed = 0f;
                            while (fadeElapsed < fadeOutDuration)
                            {
                                fadeElapsed += Time.deltaTime;
                                float alpha = 1f - Mathf.Clamp01(fadeElapsed / fadeOutDuration);
                                if (srcCg != null) srcCg.alpha = alpha;
                                if (dstCg != null) dstCg.alpha = alpha;
                                yield return null;
                            }
                        }
                    }

                    DestroyIfEligible(source);
                    DestroyIfEligible(target);

                    SetState(GameFlowState.ChainProcessing);
                }
            }
            finally
            {
                DestroyAllEligibleBoxes();
                _isChainRunning = false;
                EvaluateWinLoseAfterChain();
            }
        }

        private void SetState(GameFlowState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            GameFlowState previousState = CurrentState;
            CurrentState = nextState;

            if (movementManager != null)
            {
                bool shouldLockInput = nextState != GameFlowState.Idle && nextState != GameFlowState.Moving;
                movementManager.SetInputLocked(shouldLockInput);
            }

            OnStateChanged?.Invoke(previousState, nextState);
        }

        private void ResolveReferences()
        {
            if (boardManager == null) boardManager = FindFirstObjectByType<BoardManager>();
            if (movementManager == null) movementManager = FindFirstObjectByType<BoxMovementManager>();
            if (adjacencyDetector == null) adjacencyDetector = FindFirstObjectByType<BoxAdjacencyDetector>();
            if (transferManager == null) transferManager = FindFirstObjectByType<WaterTransferManager>();
        }

        private void SubscribeEvents()
        {
            if (_isSubscribed || movementManager == null)
            {
                return;
            }

            movementManager.OnBoxMoveStarted += HandleBoxMoveStarted;
            movementManager.OnBoxMoveCancelled += HandleBoxMoveCancelled;
            movementManager.OnBoxMoved += HandleBoxMoved;
            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            if (movementManager != null)
            {
                movementManager.OnBoxMoveStarted -= HandleBoxMoveStarted;
                movementManager.OnBoxMoveCancelled -= HandleBoxMoveCancelled;
                movementManager.OnBoxMoved -= HandleBoxMoved;
            }

            _isSubscribed = false;
        }
    }
}
