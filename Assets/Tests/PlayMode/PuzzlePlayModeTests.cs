using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WaterPuzzle.Board;
using WaterPuzzle.Box;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Tests.PlayMode
{
    /// <summary>
    /// Bộ Play Mode Tests kiểm chứng toàn bộ hệ thống Phase 1–5 chạy trên các frame thật trong Unity.
    /// </summary>
    public class PuzzlePlayModeTests
    {
        private BoardManager _board;
        private BoxMovementManager _movementManager;
        private BoxAdjacencyDetector _adjacencyDetector;
        private EventSystem _eventSystem;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            while (!loadOp.isDone)
            {
                yield return null;
            }

            // Đợi 1 frame để toàn bộ Awake() và Start() của Scene thực thi xong.
            yield return null;

            _board = Object.FindFirstObjectByType<BoardManager>();
            _movementManager = Object.FindFirstObjectByType<BoxMovementManager>();
            _adjacencyDetector = Object.FindFirstObjectByType<BoxAdjacencyDetector>();
            _eventSystem = Object.FindFirstObjectByType<EventSystem>();

            Assert.IsNotNull(_board, "BoardManager phải tồn tại trong SampleScene.");
            Assert.IsNotNull(_movementManager, "BoxMovementManager phải tồn tại trong SampleScene.");
            Assert.IsNotNull(_adjacencyDetector, "BoxAdjacencyDetector phải tồn tại trong SampleScene.");
            Assert.IsNotNull(_eventSystem, "EventSystem phải tồn tại trong SampleScene.");
        }

        [UnityTest]
        public IEnumerator BoardGrid_Supports4x4_5x5_6x6_And_CenteredFixedSize()
        {
            RectTransform boardRect = _board.BoardRectTransform;
            Assert.AreEqual(new Vector2(800f, 800f), boardRect.sizeDelta);
            Assert.AreEqual(Vector2.zero, boardRect.anchoredPosition);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), boardRect.anchorMin);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), boardRect.anchorMax);

            BoardConfig config4 = AssetDatabase.LoadAssetAtPath<BoardConfig>("Assets/Configs/Board/BoardConfig_4x4.asset");
            BoardConfig config5 = AssetDatabase.LoadAssetAtPath<BoardConfig>("Assets/Configs/Board/BoardConfig_5x5.asset");
            BoardConfig config6 = AssetDatabase.LoadAssetAtPath<BoardConfig>("Assets/Configs/Board/BoardConfig_6x6.asset");

            _board.BuildBoard(config4);
            yield return null;
            Vector2 size4 = _board.GetCell(0, 0).RectTransform.sizeDelta;
            Assert.AreEqual(4, _board.Columns);
            Assert.AreEqual(4, _board.Rows);

            _board.BuildBoard(config5);
            yield return null;
            Vector2 size5 = _board.GetCell(4, 4).RectTransform.sizeDelta;
            Assert.AreEqual(5, _board.Columns);
            Assert.IsTrue(size5.x < size4.x);

            _board.BuildBoard(config6);
            yield return null;
            Vector2 size6 = _board.GetCell(5, 5).RectTransform.sizeDelta;
            Assert.AreEqual(6, _board.Columns);
            Assert.IsTrue(size6.x < size5.x);

            Assert.IsTrue(_board.IsInsideBoard(5, 5));
            Assert.IsFalse(_board.IsInsideBoard(6, 0));
            Assert.IsTrue(_board.IsCellAvailable(2, 2));
            _board.SetCellOccupied(2, 2, true);
            Assert.IsFalse(_board.IsCellAvailable(2, 2));
            _board.SetCellOccupied(2, 2, false);
            Assert.IsTrue(_board.IsCellAvailable(2, 2));
        }

        [UnityTest]
        public IEnumerator ShapeSystem_Rotations_And_ShapeFactory_WorkInPlayMode()
        {
            ShapeData shapeL = AssetDatabase.LoadAssetAtPath<ShapeData>("Assets/Configs/Shape/Shape_L.asset");
            ShapeFactory factory = Object.FindFirstObjectByType<ShapeFactory>();
            Assert.IsNotNull(factory);

            BoxController box = factory.CreateShape(shapeL, _board.BoxesContainer, ShapeRotation.Deg90);
            yield return null;

            Assert.AreEqual(ShapeRotation.Deg90, box.CurrentRotation);
            Assert.AreEqual(new Vector2Int(3, 2), box.GridBounds);

            box.RotateClockwise90();
            yield return null;
            Assert.AreEqual(ShapeRotation.Deg180, box.CurrentRotation);
            Assert.AreEqual(new Vector2Int(2, 3), box.GridBounds);

            Object.Destroy(box.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BoxMovement_DragDrop_Snapping_Validation_Events_InPlayMode()
        {
            Assert.AreEqual(3, _movementManager.RegisteredBoxes.Count);

            WaterBox green2x1 = GameObject.Find("WaterBox_Green_2x1").GetComponent<WaterBox>();
            Assert.AreEqual(new Vector2Int(0, 3), green2x1.Model.BoardPosition);

            int started = 0;
            int moved = 0;
            int cancelled = 0;
            Vector2Int movedTo = default;

            _movementManager.OnBoxMoveStarted += _ => started++;
            _movementManager.OnBoxMoved += (_, _, to) => { moved++; movedTo = to; };
            _movementManager.OnBoxMoveCancelled += _ => cancelled++;

            // Kéo thả hợp lệ bằng PointerEventData từ (0,3) sang (2,3)
            BoxDragHandler drag = green2x1.GetComponent<BoxDragHandler>();
            Vector2 startScreen = RectTransformUtility.WorldToScreenPoint(null, green2x1.ShapeController.RectTransform.position);
            Vector3 targetWorld = _board.GetShapeWorldPosition(new Vector2Int(2, 3), green2x1.ShapeController.GridBounds);
            Vector2 targetScreen = RectTransformUtility.WorldToScreenPoint(null, targetWorld);

            PointerEventData pointer = new PointerEventData(_eventSystem) { pointerId = 0, position = startScreen };
            drag.OnPointerDown(pointer);
            drag.OnBeginDrag(pointer);
            yield return null;
            Assert.AreEqual(1, started);

            pointer.position = targetScreen;
            drag.OnDrag(pointer);
            yield return null;
            drag.OnEndDrag(pointer);
            yield return null;

            Assert.AreEqual(1, moved);
            Assert.AreEqual(new Vector2Int(2, 3), movedTo);
            Assert.AreEqual(new Vector2Int(2, 3), green2x1.Model.BoardPosition);
            Assert.IsTrue(_board.IsCellAvailable(0, 3));
            Assert.IsFalse(_board.IsCellAvailable(2, 3));

            // Self-overlap: dịch từ (2,3) sang (1,3)
            Assert.IsTrue(_movementManager.TryMoveBoxTo(green2x1, new Vector2Int(1, 3)));
            yield return null;
            Assert.AreEqual(new Vector2Int(1, 3), green2x1.Model.BoardPosition);

            // Va chạm với EmptyBox_Red_L tại (2,2) -> từ chối và giữ nguyên (1,3)
            Assert.IsFalse(_movementManager.TryMoveBoxTo(green2x1, new Vector2Int(2, 2)));
            yield return null;
            Assert.AreEqual(new Vector2Int(1, 3), green2x1.Model.BoardPosition);
            Assert.GreaterOrEqual(cancelled, 1);

            // Vượt biên -> từ chối
            Assert.IsFalse(_movementManager.TryMoveBoxTo(green2x1, new Vector2Int(-1, 3)));
            Assert.IsFalse(_movementManager.TryMoveBoxTo(green2x1, new Vector2Int(3, 3)));

            // Khóa input khi game đang xử lý thao tác khác
            _movementManager.SetProcessingOperation(true);
            Assert.IsFalse(_movementManager.TryMoveBoxTo(green2x1, new Vector2Int(0, 3)));
            _movementManager.SetProcessingOperation(false);

            Assert.AreEqual(3, _board.BoxesContainer.childCount, "Không được spawn thêm Box khi di chuyển.");
        }

        [UnityTest]
        public IEnumerator AdjacencyDetector_And_BoxDestruction_WorkInPlayMode()
        {
            BoardConfig config6 = AssetDatabase.LoadAssetAtPath<BoardConfig>("Assets/Configs/Board/BoardConfig_6x6.asset");
            ShapeData shape2x1 = AssetDatabase.LoadAssetAtPath<ShapeData>("Assets/Configs/Shape/Shape_2x1.asset");
            ShapeData shapeL = AssetDatabase.LoadAssetAtPath<ShapeData>("Assets/Configs/Shape/Shape_L.asset");
            ShapeData shapeT = AssetDatabase.LoadAssetAtPath<ShapeData>("Assets/Configs/Shape/Shape_T.asset");
            WaterBox waterPrefab = AssetDatabase.LoadAssetAtPath<WaterBox>("Assets/Prefabs/Box/WaterBoxPrefab.prefab");
            EmptyBox emptyPrefab = AssetDatabase.LoadAssetAtPath<EmptyBox>("Assets/Prefabs/Box/EmptyBoxPrefab.prefab");

            // Dọn Scene tạm sang 6x6 để kiểm thử xoay và phá hủy
            foreach (BoxView existing in _board.BoxesContainer.GetComponentsInChildren<BoxView>())
            {
                Object.Destroy(existing.gameObject);
            }
            yield return null;

            _board.BuildBoard(config6);
            _adjacencyDetector.ResetTracking();
            yield return null;

            int becameCount = 0;
            int separatedCount = 0;
            _adjacencyDetector.OnBoxesBecameAdjacent += _ => becameCount++;
            _adjacencyDetector.OnBoxesSeparated += _ => separatedCount++;

            WaterBox waterBox = Object.Instantiate(waterPrefab, _board.BoxesContainer);
            EmptyBox emptyBox = Object.Instantiate(emptyPrefab, _board.BoxesContainer);

            waterBox.Initialize(new WaterBoxModel(BoxColorType.Purple, shapeL, 4, 4, ShapeRotation.Deg90, new Vector2Int(0, 0)));
            emptyBox.Initialize(new EmptyBoxModel(BoxColorType.Purple, shapeT, 4, ShapeRotation.Deg270, new Vector2Int(4, 0)));

            _movementManager.RegisterBox(waterBox);
            _movementManager.RegisterBox(emptyBox);
            yield return null;

            // Đang cách nhau -> chưa tiếp giáp
            Assert.AreEqual(0, becameCount);

            // Di chuyển T@270 sang (3,0) để tiếp giáp cạnh với L@90 tại (2,1)-(3,1)
            Assert.IsTrue(_movementManager.TryMoveBoxTo(emptyBox, new Vector2Int(3, 0)));
            yield return null;
            Assert.AreEqual(1, becameCount);
            Assert.AreEqual(1, _adjacencyDetector.ActiveAdjacentPairs.Count);

            // Chống phát lặp khi gọi lại
            _adjacencyDetector.EvaluateAdjacency();
            Assert.AreEqual(1, becameCount);

            // Khi WaterBox hết nước -> Empty -> Destroy -> OnBoxesSeparated
            waterBox.ConsumeWater(4);
            yield return null;
            Assert.AreEqual(BoxState.Empty, waterBox.Model.State);
            Assert.IsTrue(waterBox.Model.CanBeDestroyed);
            Assert.AreEqual(1, separatedCount);

            Assert.IsTrue(waterBox.TryDestroyIfEmpty());
            yield return null;
            Assert.IsTrue(_board.IsCellAvailable(0, 0));

            // Đổ đầy EmptyBox -> Full -> Destroy
            emptyBox.AddWater(4);
            yield return null;
            Assert.AreEqual(BoxState.Full, emptyBox.Model.State);
            Assert.IsTrue(emptyBox.Model.CanBeDestroyed);
            Assert.IsTrue(emptyBox.TryDestroyIfFull());
            yield return null;
            Assert.IsTrue(_board.IsCellAvailable(3, 1));

            // Kiểm tra chỉ chạm góc (không tính tiếp giáp)
            WaterBox wCorner = Object.Instantiate(waterPrefab, _board.BoxesContainer);
            EmptyBox eCorner = Object.Instantiate(emptyPrefab, _board.BoxesContainer);
            wCorner.Initialize(new WaterBoxModel(BoxColorType.Green, shape2x1, 2, 2, ShapeRotation.Deg0, new Vector2Int(0, 0)));
            eCorner.Initialize(new EmptyBoxModel(BoxColorType.Green, shape2x1, 2, ShapeRotation.Deg0, new Vector2Int(2, 1)));
            _movementManager.RegisterBox(wCorner);
            _movementManager.RegisterBox(eCorner);
            yield return null;

            Assert.IsFalse(BoxAdjacencyDetector.AreBoxesEdgeAdjacent(wCorner.Model, eCorner.Model));
            Assert.AreEqual(1, becameCount, "Chạm góc không được phát OnBoxesBecameAdjacent.");
        }
    }
}
