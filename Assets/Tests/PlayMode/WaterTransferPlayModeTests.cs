using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WaterPuzzle.Box;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Tests.PlayMode
{
    public class WaterTransferPlayModeTests
    {
        private GameObject _managerGo;
        private WaterTransferManager _transferManager;
        private ShapeData _unitShape;

        [SetUp]
        public void SetUp()
        {
            _unitShape = ScriptableObject.CreateInstance<ShapeData>();
            _managerGo = new GameObject("WaterTransferManager_Test");
            _transferManager = _managerGo.AddComponent<WaterTransferManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_managerGo != null)
            {
                Object.DestroyImmediate(_managerGo);
            }

            if (_unitShape != null)
            {
                Object.DestroyImmediate(_unitShape);
            }
        }

        [Test]
        public void Case1_TransferSuccess_ConservesTotalWaterAndFiresEvents()
        {
            var source = new WaterBoxModel(BoxColorType.Blue, _unitShape, capacity: 5, initialWater: 3, boardPosition: new Vector2Int(0, 0));
            var target = new EmptyBoxModel(BoxColorType.Blue, _unitShape, capacity: 4, boardPosition: new Vector2Int(1, 0));

            int startedCount = 0;
            int completedCount = 0;
            int failedCount = 0;

            _transferManager.OnWaterTransferStarted += (s, t, amt) => startedCount++;
            _transferManager.OnWaterTransferCompleted += (s, t, amt) => completedCount++;
            _transferManager.OnWaterTransferFailed += (s, t, reason) => failedCount++;

            int totalBefore = source.CurrentWater + target.CurrentWater;
            bool result = _transferManager.TryTransferWater(source, target);
            int totalAfter = source.CurrentWater + target.CurrentWater;

            Assert.IsTrue(result);
            Assert.AreEqual(0, source.CurrentWater);
            Assert.AreEqual(3, target.CurrentWater);
            Assert.AreEqual(totalBefore, totalAfter);
            Assert.AreEqual(1, startedCount);
            Assert.AreEqual(1, completedCount);
            Assert.AreEqual(0, failedCount);
        }

        [Test]
        public void Case2_InsufficientCapacity_DoesNotPartialTransferAndFiresFailed()
        {
            var source = new WaterBoxModel(BoxColorType.Red, _unitShape, capacity: 5, initialWater: 4, boardPosition: new Vector2Int(0, 0));
            var target = new EmptyBoxModel(BoxColorType.Red, _unitShape, capacity: 3, boardPosition: new Vector2Int(1, 0));

            WaterTransferFailReason capturedReason = WaterTransferFailReason.None;
            _transferManager.OnWaterTransferFailed += (s, t, reason) => capturedReason = reason;

            bool result = _transferManager.TryTransferWater(source, target);

            Assert.IsFalse(result);
            Assert.AreEqual(4, source.CurrentWater);
            Assert.AreEqual(0, target.CurrentWater);
            Assert.AreEqual(WaterTransferFailReason.InsufficientCapacity, capturedReason);
        }

        [Test]
        public void Case3_ColorMismatch_DoesNotTransferAndFiresFailed()
        {
            var source = new WaterBoxModel(BoxColorType.Blue, _unitShape, capacity: 4, initialWater: 2, boardPosition: new Vector2Int(0, 0));
            var target = new EmptyBoxModel(BoxColorType.Green, _unitShape, capacity: 4, boardPosition: new Vector2Int(1, 0));

            WaterTransferFailReason capturedReason = WaterTransferFailReason.None;
            _transferManager.OnWaterTransferFailed += (s, t, reason) => capturedReason = reason;

            bool result = _transferManager.TryTransferWater(source, target);

            Assert.IsFalse(result);
            Assert.AreEqual(2, source.CurrentWater);
            Assert.AreEqual(0, target.CurrentWater);
            Assert.AreEqual(WaterTransferFailReason.ColorMismatch, capturedReason);
        }

        [Test]
        public void Case4_EmptySourceWaterBox_DoesNotTransferAndFiresFailed()
        {
            var source = new WaterBoxModel(BoxColorType.Yellow, _unitShape, capacity: 4, initialWater: 0, boardPosition: new Vector2Int(0, 0));
            var target = new EmptyBoxModel(BoxColorType.Yellow, _unitShape, capacity: 4, boardPosition: new Vector2Int(1, 0));

            WaterTransferFailReason capturedReason = WaterTransferFailReason.None;
            _transferManager.OnWaterTransferFailed += (s, t, reason) => capturedReason = reason;

            bool result = _transferManager.TryTransferWater(source, target);

            Assert.IsFalse(result);
            Assert.AreEqual(0, source.CurrentWater);
            Assert.AreEqual(0, target.CurrentWater);
            Assert.AreEqual(WaterTransferFailReason.SourceEmpty, capturedReason);
        }

        [Test]
        public void Case5_MultipleAdjacentEmptyBoxes_SelectsBestFitAndTieBreaksByUniqueId()
        {
            var selector = new BestFitTargetSelector();
            var source = new WaterBoxModel(BoxColorType.Purple, _unitShape, capacity: 5, initialWater: 3, boardPosition: new Vector2Int(1, 1));

            var tooSmall = new EmptyBoxModel(BoxColorType.Purple, _unitShape, capacity: 2, boardPosition: new Vector2Int(0, 1));
            var largerFit = new EmptyBoxModel(BoxColorType.Purple, _unitShape, capacity: 6, boardPosition: new Vector2Int(2, 1));
            var bestFitFirst = new EmptyBoxModel(BoxColorType.Purple, _unitShape, capacity: 4, boardPosition: new Vector2Int(1, 0));
            var bestFitSecond = new EmptyBoxModel(BoxColorType.Purple, _unitShape, capacity: 4, boardPosition: new Vector2Int(1, 2));

            var candidates = new List<EmptyBoxModel> { tooSmall, largerFit, bestFitSecond, bestFitFirst };
            EmptyBoxModel selected = selector.SelectTarget(source, candidates);

            Assert.AreSame(bestFitFirst, selected);
        }

        [Test]
        public void Case6_ConcurrentTransferOnSameWaterBox_IsBlockedWithTransferInProgress()
        {
            var source = new WaterBoxModel(BoxColorType.Blue, _unitShape, capacity: 5, initialWater: 3, boardPosition: new Vector2Int(1, 1));
            var target1 = new EmptyBoxModel(BoxColorType.Blue, _unitShape, capacity: 4, boardPosition: new Vector2Int(0, 1));
            var target2 = new EmptyBoxModel(BoxColorType.Blue, _unitShape, capacity: 4, boardPosition: new Vector2Int(2, 1));

            bool nestedResult = true;
            WaterTransferFailReason nestedReason = WaterTransferFailReason.None;

            _transferManager.OnWaterTransferFailed += (s, t, reason) => nestedReason = reason;
            _transferManager.OnWaterTransferStarted += (s, t, amt) =>
            {
                if (ReferenceEquals(t, target1))
                {
                    nestedResult = _transferManager.TryTransferWater(source, target2);
                }
            };

            bool mainResult = _transferManager.TryTransferWater(source, target1);

            Assert.IsTrue(mainResult);
            Assert.IsFalse(nestedResult);
            Assert.AreEqual(WaterTransferFailReason.TransferInProgress, nestedReason);
            Assert.AreEqual(0, source.CurrentWater);
            Assert.AreEqual(3, target1.CurrentWater);
            Assert.AreEqual(0, target2.CurrentWater);
        }

        [Test]
        public void Case7_SystemTotalWater_AlwaysConservedAcrossAllTransactions()
        {
            var boxes = new List<BoxModel>
            {
                new WaterBoxModel(BoxColorType.Blue, _unitShape, capacity: 5, initialWater: 3, boardPosition: new Vector2Int(0, 0)),
                new EmptyBoxModel(BoxColorType.Blue, _unitShape, capacity: 4, boardPosition: new Vector2Int(1, 0)),
                new WaterBoxModel(BoxColorType.Red, _unitShape, capacity: 5, initialWater: 4, boardPosition: new Vector2Int(0, 1)),
                new EmptyBoxModel(BoxColorType.Red, _unitShape, capacity: 2, boardPosition: new Vector2Int(1, 1))
            };

            int SumWater()
            {
                int sum = 0;
                for (int i = 0; i < boxes.Count; i++)
                {
                    sum += boxes[i].CurrentWater;
                }
                return sum;
            }

            int initialTotal = SumWater();

            _transferManager.TryTransferWater((WaterBoxModel)boxes[0], (EmptyBoxModel)boxes[1]);
            Assert.AreEqual(initialTotal, SumWater());

            _transferManager.TryTransferWater((WaterBoxModel)boxes[2], (EmptyBoxModel)boxes[3]);
            Assert.AreEqual(initialTotal, SumWater());
        }
    }
}
