using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WaterPuzzle.Board;
using WaterPuzzle.Box;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Tests.PlayMode
{
    public class BoardChainPlayModeTests
    {
        private GameObject _rootGo;
        private BoardManager _boardManager;
        private BoxMovementManager _movementManager;
        private BoxAdjacencyDetector _adjacencyDetector;
        private WaterTransferManager _transferManager;
        private BoardChainController _chainController;
        private ShapeData _unitShape;
        private ShapeData _shape2x2;

        [SetUp]
        public void SetUp()
        {
            _rootGo = new GameObject("Phase7_TestRoot", typeof(RectTransform));
            _boardManager = _rootGo.AddComponent<BoardManager>();
            _movementManager = _rootGo.AddComponent<BoxMovementManager>();
            _adjacencyDetector = _rootGo.AddComponent<BoxAdjacencyDetector>();
            _transferManager = _rootGo.AddComponent<WaterTransferManager>();
            _chainController = _rootGo.AddComponent<BoardChainController>();

            _boardManager.BuildBoard(5, 5);
            _adjacencyDetector.Initialize(_boardManager, _movementManager);
            _transferManager.Initialize(_adjacencyDetector);
            _chainController.Initialize(_boardManager, _movementManager, _adjacencyDetector, _transferManager);

            _unitShape = ScriptableObject.CreateInstance<ShapeData>();
            _shape2x2 = Create2x2Shape();
        }

        [TearDown]
        public void TearDown()
        {
            if (_rootGo != null) Object.DestroyImmediate(_rootGo);
            if (_unitShape != null) Object.DestroyImmediate(_unitShape);
            if (_shape2x2 != null) Object.DestroyImmediate(_shape2x2);
        }

        [Test]
        public void Case1_WaterBoxDestroyed_WhenCurrentWaterReachesZero()
        {
            var water = SpawnWaterBox(BoxColorType.Blue, _unitShape, 4, 4, new Vector2Int(0, 0));
            var empty = SpawnEmptyBox(BoxColorType.Blue, _unitShape, 4, new Vector2Int(1, 0));

            _chainController.RunChainReaction();

            Assert.IsTrue(water.BaseModel.IsDestroyed);
            Assert.AreEqual(0, water.BaseModel.CurrentWater);
        }

        [Test]
        public void Case2_EmptyBoxDestroyed_WhenCurrentWaterEqualsCapacity()
        {
            var water = SpawnWaterBox(BoxColorType.Red, _unitShape, 3, 3, new Vector2Int(0, 0));
            var empty = SpawnEmptyBox(BoxColorType.Red, _unitShape, 3, new Vector2Int(1, 0));

            _chainController.RunChainReaction();

            Assert.IsTrue(empty.BaseModel.IsDestroyed);
            Assert.AreEqual(3, empty.BaseModel.CurrentWater);
        }

        [Test]
        public void Case3_EmptyBoxNotFull_RemainsOnBoard()
        {
            var water = SpawnWaterBox(BoxColorType.Green, _unitShape, 5, 2, new Vector2Int(0, 0));
            var empty = SpawnEmptyBox(BoxColorType.Green, _unitShape, 5, new Vector2Int(1, 0));

            _chainController.RunChainReaction();

            Assert.IsTrue(water.BaseModel.IsDestroyed);
            Assert.IsFalse(empty.BaseModel.IsDestroyed);
            Assert.AreEqual(2, empty.BaseModel.CurrentWater);
            Assert.IsFalse(_boardManager.IsCellAvailable(1, 0));
        }

        [Test]
        public void Case4_MultiCellBoxDestroyed_FreesAllGridCellsAndClearsReferences()
        {
            var water = SpawnWaterBox(BoxColorType.Green, _shape2x2, 4, 4, new Vector2Int(0, 0));
            var empty = SpawnEmptyBox(BoxColorType.Green, _shape2x2, 4, new Vector2Int(2, 0));

            _chainController.RunChainReaction();

            Assert.IsTrue(_boardManager.IsCellAvailable(0, 0));
            Assert.IsTrue(_boardManager.IsCellAvailable(1, 0));
            Assert.IsTrue(_boardManager.IsCellAvailable(0, 1));
            Assert.IsTrue(_boardManager.IsCellAvailable(1, 1));
            Assert.IsNull(_boardManager.GetCell(0, 0).Occupant);
            Assert.IsNull(_boardManager.GetCell(2, 0).Occupant);
        }

        [Test]
        public void Case5_MultiStepChainReaction_ProcessesAllValidPairsAndReturnsToIdle()
        {
            var w1 = SpawnWaterBox(BoxColorType.Blue, _unitShape, 3, 3, new Vector2Int(0, 0));
            var e1 = SpawnEmptyBox(BoxColorType.Blue, _unitShape, 3, new Vector2Int(1, 0));
            var w2 = SpawnWaterBox(BoxColorType.Red, _unitShape, 2, 2, new Vector2Int(3, 3));
            var e2 = SpawnEmptyBox(BoxColorType.Red, _unitShape, 2, new Vector2Int(4, 3));

            _chainController.RunChainReaction();

            Assert.IsTrue(w1.BaseModel.IsDestroyed);
            Assert.IsTrue(e1.BaseModel.IsDestroyed);
            Assert.IsTrue(w2.BaseModel.IsDestroyed);
            Assert.IsTrue(e2.BaseModel.IsDestroyed);
            Assert.AreEqual(GameFlowState.Idle, _chainController.CurrentState);
        }

        [Test]
        public void Case6_InfiniteLoopProtection_StopsAndReturnsIdleWhenInsufficientCapacity()
        {
            var w1 = SpawnWaterBox(BoxColorType.Yellow, _unitShape, 5, 5, new Vector2Int(0, 0));
            var e1 = SpawnEmptyBox(BoxColorType.Yellow, _unitShape, 2, new Vector2Int(1, 0));

            _chainController.RunChainReaction();

            Assert.IsFalse(w1.BaseModel.IsDestroyed);
            Assert.IsFalse(e1.BaseModel.IsDestroyed);
            Assert.AreEqual(GameFlowState.Idle, _chainController.CurrentState);
            Assert.IsFalse(_chainController.IsChainRunning);
        }

        [Test]
        public void Case7_InputLockedDuringNonIdleStates_AndUnlockedOnIdle()
        {
            bool lockedDuringTransfer = false;
            _chainController.OnStateChanged += (prev, next) =>
            {
                if (next == GameFlowState.Transferring)
                {
                    lockedDuringTransfer = _movementManager.IsInputLocked;
                }
            };

            SpawnWaterBox(BoxColorType.Purple, _unitShape, 2, 2, new Vector2Int(0, 0));
            SpawnEmptyBox(BoxColorType.Purple, _unitShape, 2, new Vector2Int(1, 0));

            _chainController.RunChainReaction();

            Assert.IsTrue(lockedDuringTransfer);
            Assert.AreEqual(GameFlowState.Idle, _chainController.CurrentState);
            Assert.IsFalse(_movementManager.IsInputLocked);
        }

        private WaterBox SpawnWaterBox(BoxColorType color, ShapeData shape, int capacity, int water, Vector2Int origin)
        {
            var go = new GameObject($"Water_{color}_{origin}", typeof(RectTransform));
            go.transform.SetParent(_rootGo.transform, false);
            var view = go.AddComponent<WaterBox>();
            view.Initialize(new WaterBoxModel(color, shape, capacity, water, ShapeRotation.Deg0, origin));
            _boardManager.RegisterBox(view);
            _movementManager.RegisterBox(view);
            return view;
        }

        private EmptyBox SpawnEmptyBox(BoxColorType color, ShapeData shape, int capacity, Vector2Int origin)
        {
            var go = new GameObject($"Empty_{color}_{origin}", typeof(RectTransform));
            go.transform.SetParent(_rootGo.transform, false);
            var view = go.AddComponent<EmptyBox>();
            view.Initialize(new EmptyBoxModel(color, shape, capacity, ShapeRotation.Deg0, origin));
            _boardManager.RegisterBox(view);
            _movementManager.RegisterBox(view);
            return view;
        }

        private static ShapeData Create2x2Shape()
        {
            var shape = ScriptableObject.CreateInstance<ShapeData>();
            var field = typeof(ShapeData).GetField("relativeCells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(shape, new List<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0),
                    new Vector2Int(0, 1),
                    new Vector2Int(1, 1)
                });
            }
            return shape;
        }
    }
}
