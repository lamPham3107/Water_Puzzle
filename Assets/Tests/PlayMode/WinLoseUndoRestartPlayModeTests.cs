using NUnit.Framework;
using UnityEngine;
using WaterPuzzle.Board;
using WaterPuzzle.Box;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Tests.PlayMode
{
    public class WinLoseUndoRestartPlayModeTests
    {
        private GameObject _rootGo;
        private BoardManager _boardManager;
        private BoxMovementManager _movementManager;
        private BoxAdjacencyDetector _adjacencyDetector;
        private WaterTransferManager _transferManager;
        private BoardChainController _chainController;
        private UndoManager _undoManager;
        private ShapeData _unitShape;

        private class MockChecker : ILevelSolvabilityChecker
        {
            private readonly bool _solvable;
            public MockChecker(bool solvable) { _solvable = solvable; }
            public bool IsSolvable(LevelConfig level, out int minSteps)
            {
                minSteps = _solvable ? 1 : 0;
                return _solvable;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _rootGo = new GameObject("Phase11_TestRoot", typeof(RectTransform));
            _boardManager = _rootGo.AddComponent<BoardManager>();
            _movementManager = _rootGo.AddComponent<BoxMovementManager>();
            _adjacencyDetector = _rootGo.AddComponent<BoxAdjacencyDetector>();
            _transferManager = _rootGo.AddComponent<WaterTransferManager>();
            _chainController = _rootGo.AddComponent<BoardChainController>();
            _undoManager = _rootGo.AddComponent<UndoManager>();

            _boardManager.BuildBoard(5, 5);
            _adjacencyDetector.Initialize(_boardManager, _movementManager);
            _transferManager.Initialize(_adjacencyDetector);
            _chainController.Initialize(_boardManager, _movementManager, _adjacencyDetector, _transferManager);
            _undoManager.Initialize(_boardManager, _movementManager, _chainController, _adjacencyDetector);

            _unitShape = ScriptableObject.CreateInstance<ShapeData>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_rootGo != null) Object.DestroyImmediate(_rootGo);
            if (_unitShape != null) Object.DestroyImmediate(_unitShape);
        }

        [Test]
        public void Case1_Win_WhenAllBoxesDestroyedAfterChain()
        {
            bool wonFired = false;
            _chainController.OnLevelWon += () => wonFired = true;

            SpawnWaterBox(BoxColorType.Green, 4, 4, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Green, 4, new Vector2Int(1, 0));

            _chainController.RunChainReaction();

            Assert.IsTrue(wonFired);
            Assert.AreEqual(GameFlowState.Win, _chainController.CurrentState);
        }

        [Test]
        public void Case2_Lose_WhenUnsolvable_AndIdleWhenStillSolvable()
        {
            bool lostFired = false;
            _chainController.OnLevelLost += () => lostFired = true;

            SpawnWaterBox(BoxColorType.Red, 4, 4, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Red, 4, new Vector2Int(4, 4));

            // Còn đường đi -> giữ Idle
            _chainController.SetSolvabilityChecker(new MockChecker(true));
            _chainController.RunChainReaction();
            Assert.IsFalse(lostFired);
            Assert.AreEqual(GameFlowState.Idle, _chainController.CurrentState);

            // Hết đường đi -> Lose
            _chainController.SetSolvabilityChecker(new MockChecker(false));
            _chainController.RunChainReaction();
            Assert.IsTrue(lostFired);
            Assert.AreEqual(GameFlowState.Lose, _chainController.CurrentState);
        }

        [Test]
        public void Case3_UndoAfterChainReaction_RestoresDestroyedBoxesAndOccupancy()
        {
            WaterBox water = SpawnWaterBox(BoxColorType.Blue, 3, 3, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Blue, 3, new Vector2Int(2, 0));
            _undoManager.CaptureInitialSnapshot();

            // Di chuyển water từ (0,0) -> (1,0) để tiếp giáp (2,0) và kích hoạt chain hủy cả 2
            _movementManager.TryMoveBoxTo(water, new Vector2Int(1, 0));
            Assert.AreEqual(GameFlowState.Win, _chainController.CurrentState);

            bool undone = _undoManager.Undo();
            Assert.IsTrue(undone);
            Assert.AreEqual(GameFlowState.Idle, _chainController.CurrentState);
            Assert.IsFalse(_boardManager.IsCellAvailable(0, 0));
            Assert.IsFalse(_boardManager.IsCellAvailable(2, 0));
            Assert.IsTrue(_boardManager.IsCellAvailable(1, 0));
        }

        [Test]
        public void Case4_MultipleConsecutiveUndos_RestoreEachStep()
        {
            WaterBox water = SpawnWaterBox(BoxColorType.Yellow, 3, 3, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Yellow, 3, new Vector2Int(4, 4));
            _undoManager.CaptureInitialSnapshot();

            _movementManager.TryMoveBoxTo(water, new Vector2Int(1, 0));
            _movementManager.TryMoveBoxTo(water, new Vector2Int(2, 0));
            _movementManager.TryMoveBoxTo(water, new Vector2Int(3, 0));
            Assert.AreEqual(3, _undoManager.UndoCount);

            Assert.IsTrue(_undoManager.Undo());
            Assert.IsFalse(_boardManager.IsCellAvailable(2, 0));

            Assert.IsTrue(_undoManager.Undo());
            Assert.IsFalse(_boardManager.IsCellAvailable(1, 0));

            Assert.IsTrue(_undoManager.Undo());
            Assert.IsFalse(_boardManager.IsCellAvailable(0, 0));
            Assert.AreEqual(0, _undoManager.UndoCount);
        }

        [Test]
        public void Case5_UndoBlocked_DuringTransferringOrChainProcessing()
        {
            WaterBox water = SpawnWaterBox(BoxColorType.Purple, 2, 2, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Purple, 2, new Vector2Int(2, 0));
            _undoManager.CaptureInitialSnapshot();

            bool undoDuringTransfer = true;
            _chainController.OnStateChanged += (prev, next) =>
            {
                if (next == GameFlowState.Transferring)
                {
                    undoDuringTransfer = _undoManager.Undo();
                }
            };

            _movementManager.TryMoveBoxTo(water, new Vector2Int(1, 0));
            Assert.IsFalse(undoDuringTransfer);
        }

        [Test]
        public void Case6_Restart_RestoresInitialStateAndClearsUndoStack()
        {
            bool restartedFired = false;
            _undoManager.OnLevelRestarted += () => restartedFired = true;

            WaterBox water = SpawnWaterBox(BoxColorType.Green, 3, 3, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Green, 3, new Vector2Int(2, 0));
            _undoManager.CaptureInitialSnapshot();

            _movementManager.TryMoveBoxTo(water, new Vector2Int(1, 0));
            Assert.AreEqual(GameFlowState.Win, _chainController.CurrentState);
            Assert.AreEqual(1, _undoManager.UndoCount);

            _undoManager.RestartLevel();

            Assert.IsTrue(restartedFired);
            Assert.AreEqual(0, _undoManager.UndoCount);
            Assert.AreEqual(GameFlowState.Idle, _chainController.CurrentState);
            Assert.IsFalse(_boardManager.IsCellAvailable(0, 0));
            Assert.IsFalse(_boardManager.IsCellAvailable(2, 0));
        }

        private WaterBox SpawnWaterBox(BoxColorType color, int capacity, int water, Vector2Int origin)
        {
            var go = new GameObject($"Water_{color}_{origin}", typeof(RectTransform));
            go.transform.SetParent(_rootGo.transform, false);
            var view = go.AddComponent<WaterBox>();
            view.Initialize(new WaterBoxModel(color, _unitShape, capacity, water, ShapeRotation.Deg0, origin));
            _boardManager.RegisterBox(view);
            _movementManager.RegisterBox(view);
            return view;
        }

        private EmptyBox SpawnEmptyBox(BoxColorType color, int capacity, Vector2Int origin)
        {
            var go = new GameObject($"Empty_{color}_{origin}", typeof(RectTransform));
            go.transform.SetParent(_rootGo.transform, false);
            var view = go.AddComponent<EmptyBox>();
            view.Initialize(new EmptyBoxModel(color, _unitShape, capacity, ShapeRotation.Deg0, origin));
            _boardManager.RegisterBox(view);
            _movementManager.RegisterBox(view);
            return view;
        }
    }
}
