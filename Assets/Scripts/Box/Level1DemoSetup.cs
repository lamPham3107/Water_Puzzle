using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Board;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Khởi tạo nhanh Level 1: Board 5x5 với 1 EmptyBox xanh lá (2x2) và 1 WaterBox xanh lá (2x2).
    /// Khi kéo WaterBox đến cạnh EmptyBox, nước tự động chuyển sang và cả 2 Box biến mất.
    /// </summary>
    public class Level1DemoSetup : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoxMovementManager movementManager;
        [SerializeField] private BoxAdjacencyDetector adjacencyDetector;
        [SerializeField] private WaterTransferManager transferManager;

        [Header("Prefab (tùy chọn - để trống sẽ tự tạo)")]
        [SerializeField] private WaterBox waterBoxPrefab;
        [SerializeField] private EmptyBox emptyBoxPrefab;

        [Header("Cấu hình Level 1")]
        [SerializeField] private int boardColumns = 5;
        [SerializeField] private int boardRows = 5;
        [SerializeField] private Vector2Int emptyBoxOrigin = new Vector2Int(0, 0);
        [SerializeField] private Vector2Int waterBoxOrigin = new Vector2Int(3, 3);
        [SerializeField] private int boxCapacity = 4;

        private ShapeData _shape2x2;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            if (transferManager != null)
            {
                transferManager.OnWaterTransferCompleted += HandleWaterTransferCompleted;
            }
        }

        private void OnDisable()
        {
            if (transferManager != null)
            {
                transferManager.OnWaterTransferCompleted -= HandleWaterTransferCompleted;
            }
        }

        private void Start()
        {
            SetupLevel1();
        }

        public void SetupLevel1()
        {
            ResolveReferences();
            if (boardManager == null)
            {
                Debug.LogError("[Level1DemoSetup] Không tìm thấy BoardManager trong Scene.");
                return;
            }

            // Xóa toàn bộ Box và Board cũ trước khi dựng Level 1
            BoxView[] existingBoxes = FindObjectsByType<BoxView>(FindObjectsSortMode.None);
            for (int i = 0; i < existingBoxes.Length; i++)
            {
                if (existingBoxes[i] != null)
                {
                    boardManager.UnregisterBox(existingBoxes[i]);
                    Destroy(existingBoxes[i].gameObject);
                }
            }

            boardManager.ClearBoard();
            boardManager.BuildBoard(boardColumns, boardRows);
            _shape2x2 = Create2x2Shape();

            var emptyModel = new EmptyBoxModel(BoxColorType.Green, _shape2x2, boxCapacity, ShapeRotation.Deg0, emptyBoxOrigin);
            var waterModel = new WaterBoxModel(BoxColorType.Green, _shape2x2, boxCapacity, boxCapacity, ShapeRotation.Deg0, waterBoxOrigin);

            EmptyBox emptyView = SpawnEmptyBox(emptyModel);
            WaterBox waterView = SpawnWaterBox(waterModel);

            boardManager.RegisterBox(emptyView);
            boardManager.RegisterBox(waterView);

            if (movementManager != null)
            {
                movementManager.RegisterBox(emptyView);
                movementManager.RegisterBox(waterView);
            }

            if (adjacencyDetector != null)
            {
                adjacencyDetector.Initialize(boardManager, movementManager);
                adjacencyDetector.EvaluateAdjacency();
            }

            if (transferManager != null)
            {
                transferManager.Initialize(adjacencyDetector);
            }
        }

        private void HandleWaterTransferCompleted(WaterBoxModel source, EmptyBoxModel target, int amount)
        {
            if (movementManager == null)
            {
                return;
            }

            IReadOnlyList<BoxView> boxes = movementManager.RegisteredBoxes;
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                BoxView view = boxes[i];
                if (view == null)
                {
                    continue;
                }

                if (ReferenceEquals(view.BaseModel, source) || ReferenceEquals(view.BaseModel, target))
                {
                    view.TryDestroyIfReady();
                }
            }
        }

        private EmptyBox SpawnEmptyBox(EmptyBoxModel model)
        {
            EmptyBox view = emptyBoxPrefab != null
                ? Instantiate(emptyBoxPrefab, boardManager.transform)
                : CreateRuntimeBox<EmptyBox>("EmptyBox_Green_2x2");

            view.ConfigureCellLayout(boardManager.CurrentCellSize, boardManager.CurrentCellSpacing);
            view.Initialize(model);
            return view;
        }

        private WaterBox SpawnWaterBox(WaterBoxModel model)
        {
            WaterBox view = waterBoxPrefab != null
                ? Instantiate(waterBoxPrefab, boardManager.transform)
                : CreateRuntimeBox<WaterBox>("WaterBox_Green_2x2");

            view.ConfigureCellLayout(boardManager.CurrentCellSize, boardManager.CurrentCellSpacing);
            view.Initialize(model);
            return view;
        }

        private T CreateRuntimeBox<T>(string objectName) where T : BoxView
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(boardManager.transform, false);
            return go.AddComponent<T>();
        }

        private static ShapeData Create2x2Shape()
        {
            var shape = ScriptableObject.CreateInstance<ShapeData>();
            // Dùng reflection nhẹ nếu relativeCells là private SerializeField, hoặc fallback nếu cần.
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

        private void ResolveReferences()
        {
            if (boardManager == null) boardManager = FindFirstObjectByType<BoardManager>();
            if (movementManager == null) movementManager = FindFirstObjectByType<BoxMovementManager>();
            if (adjacencyDetector == null) adjacencyDetector = FindFirstObjectByType<BoxAdjacencyDetector>();
            if (transferManager == null) transferManager = FindFirstObjectByType<WaterTransferManager>();
        }
    }
}
