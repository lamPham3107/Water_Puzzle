using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Board;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Đọc LevelConfig theo levelIndex để dựng Board và spawn các Box tương ứng.
    /// Nếu chưa gán config cho Level 1 sẽ tự động dùng LevelConfig.CreateDefaultLevel1().
    /// </summary>
    public class LevelLoader : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private BoxMovementManager movementManager;
        [SerializeField] private BoxAdjacencyDetector adjacencyDetector;
        [SerializeField] private WaterTransferManager transferManager;
        [SerializeField] private BoardChainController chainController;

        [Header("Prefab (tùy chọn - để trống sẽ tự tạo)")]
        [SerializeField] private WaterBox waterBoxPrefab;
        [SerializeField] private EmptyBox emptyBoxPrefab;

        [Header("Danh sách Level Config")]
        [SerializeField] private List<LevelConfig> levelConfigs = new List<LevelConfig>();
        [SerializeField] private int startLevelIndex = 1;
        [SerializeField] private bool autoAdvanceOnClear = true;
        [SerializeField] private LevelGenerator levelGenerator;

        private const string SavedLevelKey = "WaterPuzzle_SavedLevel";
        private float _lastWinTime = -10f;
        public int CurrentLevelIndex { get; private set; } = 1;
        public event System.Action<int> OnLevelLoaded;

        private void Awake()
        {
            ResolveReferences();
            if (FindFirstObjectByType<GameHUDController>() == null)
            {
                gameObject.AddComponent<GameHUDController>();
            }
        }

        private void OnEnable()
        {
            if (chainController != null)
            {
                chainController.OnLevelWon += HandleLevelWon;
            }
        }

        private void OnDisable()
        {
            if (chainController != null)
            {
                chainController.OnLevelWon -= HandleLevelWon;
            }
        }

        private void Start()
        {
            int savedLevel = PlayerPrefs.GetInt(SavedLevelKey, startLevelIndex);
            LoadLevel(Mathf.Max(1, savedLevel));
        }

        public void ResetProgressToLevel1()
        {
            if (chainController != null)
            {
                chainController.StopAllCoroutines();
                chainController.ForceIdleState();
            }

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            LoadLevel(1);
        }

        public void LoadLevel(int levelIndex)
        {
            CurrentLevelIndex = levelIndex > 5 ? 1 : Mathf.Max(1, levelIndex);
            PlayerPrefs.SetInt(SavedLevelKey, CurrentLevelIndex);
            PlayerPrefs.Save();
            OnLevelLoaded?.Invoke(CurrentLevelIndex);
            LevelConfig config = FindLevelConfig(CurrentLevelIndex);
            if (config == null && CurrentLevelIndex >= 1 && CurrentLevelIndex <= 5)
            {
                config = LevelConfig.CreateExactLevel(CurrentLevelIndex);
            }
            else if (config == null)
            {
                if (levelGenerator == null)
                {
                    levelGenerator = FindFirstObjectByType<LevelGenerator>();
                    if (levelGenerator == null)
                    {
                        levelGenerator = gameObject.AddComponent<LevelGenerator>();
                    }
                }

                LevelGenerationConfig genCfg = LevelGenerationConfig.CreateProgressionConfig(CurrentLevelIndex);
                config = levelGenerator.GenerateLevel(genCfg);
            }

            if (config == null)
            {
                Debug.LogError($"[LevelLoader] Không tìm thấy LevelConfig cho level {CurrentLevelIndex}.");
                return;
            }

            LoadLevel(config);
        }

        public void NextLevel()
        {
            LoadLevel(CurrentLevelIndex + 1);
        }

        public void RestartLevel()
        {
            LoadLevel(CurrentLevelIndex);
        }

        public void LoadLevel(LevelConfig config)
        {
            ResolveReferences();
            if (boardManager == null || config == null)
            {
                return;
            }

            ClearCurrentLevel();
            boardManager.BuildBoard(config.BoardColumns, config.BoardRows);

            IReadOnlyList<BoxSpawnConfig> spawnConfigs = config.Boxes;
            for (int i = 0; i < spawnConfigs.Count; i++)
            {
                SpawnBoxFromConfig(spawnConfigs[i]);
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

            if (chainController != null)
            {
                chainController.ForceIdleState();
            }
            else if (movementManager != null)
            {
                movementManager.SetInputLocked(false);
            }
        }

        private void ClearCurrentLevel()
        {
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
        }

        private void SpawnBoxFromConfig(BoxSpawnConfig spawn)
        {
            ShapeData shape = spawn.shapeData != null
                ? spawn.shapeData
                : CreateRectShape(spawn.fallbackBoxSize);

            BoxView view;
            if (spawn.boxType == BoxType.EmptyBox)
            {
                var model = new EmptyBoxModel(spawn.colorType, shape, spawn.capacity, spawn.rotation, spawn.originGridPos);
                model.SetMoveAxis(spawn.moveAxis);
                EmptyBox emptyView = emptyBoxPrefab != null
                    ? Instantiate(emptyBoxPrefab, boardManager.transform)
                    : CreateRuntimeBox<EmptyBox>($"EmptyBox_{spawn.colorType}_{spawn.originGridPos}");
                emptyView.ConfigureCellLayout(boardManager.CurrentCellSize, boardManager.CurrentCellSpacing);
                emptyView.Initialize(model);
                ApplyColorToVisuals(emptyView, spawn.colorType, isWaterBox: false);
                view = emptyView;
            }
            else
            {
                var model = new WaterBoxModel(spawn.colorType, shape, spawn.capacity, spawn.initialWater, spawn.rotation, spawn.originGridPos);
                model.SetMoveAxis(spawn.moveAxis);
                WaterBox waterView = waterBoxPrefab != null
                    ? Instantiate(waterBoxPrefab, boardManager.transform)
                    : CreateRuntimeBox<WaterBox>($"WaterBox_{spawn.colorType}_{spawn.originGridPos}");
                waterView.ConfigureCellLayout(boardManager.CurrentCellSize, boardManager.CurrentCellSpacing);
                waterView.Initialize(model);
                ApplyColorToVisuals(waterView, spawn.colorType, isWaterBox: true);
                view = waterView;
            }

            boardManager.RegisterBox(view);
            if (movementManager != null)
            {
                movementManager.RegisterBox(view);
                BoxDragHandler dragHandler = view.GetComponent<BoxDragHandler>();
                if (dragHandler == null)
                {
                    dragHandler = view.gameObject.AddComponent<BoxDragHandler>();
                }
                dragHandler.SetMovementManager(movementManager);
            }
        }

        private void HandleLevelWon()
        {
            if (Time.unscaledTime - _lastWinTime < 0.5f)
            {
                return;
            }
            _lastWinTime = Time.unscaledTime;

            if (autoAdvanceOnClear)
            {
                NextLevel();
            }
        }

        private LevelConfig FindLevelConfig(int levelIndex)
        {
            for (int i = 0; i < levelConfigs.Count; i++)
            {
                if (levelConfigs[i] != null && levelConfigs[i].LevelIndex == levelIndex)
                {
                    return levelConfigs[i];
                }
            }

            return null;
        }

        private static void ApplyColorToVisuals(BoxView view, BoxColorType colorType, bool isWaterBox)
        {
            if (view == null || view.ShapeController == null || view.ShapeController.CellVisuals == null)
            {
                return;
            }

            BoxColorPalette.GetDefaultColors(colorType, out Color frameColor, out Color waterColor);
            var visuals = view.ShapeController.CellVisuals;
            for (int i = 0; i < visuals.Count; i++)
            {
                if (visuals[i] == null)
                {
                    continue;
                }

                if (isWaterBox)
                {
                    visuals[i].color = waterColor;
                }
                else
                {
                    visuals[i].color = Color.white;
                    UnityEngine.UI.Outline outline = visuals[i].GetComponent<UnityEngine.UI.Outline>();
                    if (outline == null)
                    {
                        outline = visuals[i].gameObject.AddComponent<UnityEngine.UI.Outline>();
                    }
                    outline.effectColor = frameColor;
                    outline.effectDistance = new Vector2(4f, -4f);
                }
            }
        }

        private T CreateRuntimeBox<T>(string objectName) where T : BoxView
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(boardManager.transform, false);
            return go.AddComponent<T>();
        }

        private static ShapeData CreateRectShape(Vector2Int size)
        {
            int width = Mathf.Max(1, size.x);
            int height = Mathf.Max(1, size.y);
            var cells = new List<Vector2Int>(width * height);
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            var shape = ScriptableObject.CreateInstance<ShapeData>();
            var field = typeof(ShapeData).GetField("relativeCells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(shape, cells);
            }

            return shape;
        }

        private void ResolveReferences()
        {
            if (boardManager == null) boardManager = FindFirstObjectByType<BoardManager>();
            if (movementManager == null) movementManager = FindFirstObjectByType<BoxMovementManager>();
            if (adjacencyDetector == null) adjacencyDetector = FindFirstObjectByType<BoxAdjacencyDetector>();
            if (transferManager == null) transferManager = FindFirstObjectByType<WaterTransferManager>();
            if (chainController == null) chainController = FindFirstObjectByType<BoardChainController>();
        }
    }
}
