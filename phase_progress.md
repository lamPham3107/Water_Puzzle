# Water Puzzle — Phase Progress & Architecture Reference

> **Tài liệu chuẩn cho các Phase tiếp theo.** Luôn đọc file này trước khi bắt đầu code.

---

## 1. Tóm tắt kiến trúc & Trách nhiệm từng Phase

- **Assembly chính:** `WaterPuzzle` (`Assets/Scripts/WaterPuzzle.asmdef`)
- **Phase 1 — Board Grid (`WaterPuzzle.Board`):** Quản lý lưới `Cell` 2D, kích thước board/cell (`BoardConfig`), chuyển đổi tọa độ Grid ↔ Local/World, kiểm tra biên & ô trống, đăng ký/di chuyển/snap `BoxView` trên lưới.
- **Phase 2 — Shape System (`WaterPuzzle.Shape`):** Định nghĩa hình dạng khối (`ShapeData` với `ShapePreset`, `ShapeRotation`), tạo hình động (`ShapeFactory`), quản lý visual các ô của khối và xoay khối (`BoxController`).
- **Phase 3 — WaterBox & EmptyBox (`WaterPuzzle.Box`):** Tách biệt Model-View (`BoxModel` → `WaterBoxModel`, `EmptyBoxModel`; `BoxView` → `WaterBox`, `EmptyBox`), quản lý màu sắc (`BoxColorPalette`), lượng nước, trạng thái (`BoxState`) và hủy khối khi đạt điều kiện (`CanBeDestroyed`).
- **Phase 4 — Drag & Drop (`WaterPuzzle.Box`):** Nhận input kéo/thả trên UI (`BoxDragHandler`), điều phối trạng thái khóa input, kéo mượt, kiểm tra vị trí hợp lệ qua `BoardManager`, hoàn tất hoặc hủy di chuyển (`BoxMovementManager`).
- **Phase 5 — Box Adjacency Detection (`WaterPuzzle.Box`):** Theo dõi cặp `WaterBox` + `EmptyBox` cùng màu tiếp xúc cạnh trên lưới (`BoxAdjacencyDetector`), phát hiện cặp mới kề nhau hoặc tách rời để kích hoạt logic rót nước ở Phase tiếp theo.
- **Phase 6 — Water Transfer System (`WaterPuzzle.Box`):** Tự động chuyển nước All-or-Nothing (`WaterTransferManager`) khi `BoxAdjacencyDetector` báo cặp mới tiếp giáp, chọn đích theo `IWaterTransferTargetSelector` (`BestFitTargetSelector`), khóa giao dịch chống trùng lặp và bảo toàn tổng lượng nước.
- **Phase 7 — Box Destruction, Board Occupancy & Chain Reaction (`WaterPuzzle.Box`):** Quản lý State Machine 6 trạng thái (`BoardChainController`: `Idle`, `Moving`, `Detecting`, `Transferring`, `Destroying`, `ChainProcessing`), khóa input khi khác `Idle`, phá hủy Box đạt điều kiện (`IsDestroyed = true`, giải phóng toàn bộ Cell trên `BoardManager`) và chạy vòng lặp phản ứng dây chuyền an toàn (`maxIterations`).
- **Phase 9 — Procedural Level Generation (`WaterPuzzle.Box`):** Sinh `LevelConfig` tất định theo `System.Random(seed)` (`LevelGenerator`, `LevelGenerationConfig`, `LevelValidator`), hỗ trợ 4 mức độ khó (`Easy`, `Medium`, `Hard`, `Custom`), chuỗi 5 level tăng dần độ khó, và tách biệt `ILevelSolvabilityChecker` (`Unverified` mặc định).
- **Phase 11 — Win, Lose, Undo & Restart (`WaterPuzzle.Box`):** Mở rộng `GameFlowState` (`Win`, `Lose`), đánh giá thắng/thua sau chuỗi (`OnLevelWon`, `OnLevelLost`), và quản lý `UndoManager` theo `BoardSnapshot` nguyên tử (`Undo()`, `RestartLevel()`, `OnUndoExecuted`, `OnLevelRestarted`).

---

## 2. Danh sách Script trọng tâm, Public API & Events

### Phase 1: Board Grid
- **`Assets/Scripts/Board/BoardConfig.cs`** (`BoardConfig : ScriptableObject`, `BoardPresetSize`)
  - API: `Columns`, `Rows`, `BoardSize`, `Padding`, `CellSpacing`, `KeepSquareCells`, `CalculateCellSize(...)`
- **`Assets/Scripts/Board/Cell.cs`** (`Cell : MonoBehaviour`)
  - API: `GridPosition`, `IsOccupied`, `Occupant`, `Initialize(...)`, `SetOccupied(bool, BoxModel)`, `ResetState()`
- **`Assets/Scripts/Board/BoardManager.cs`** (`BoardManager : MonoBehaviour`)
  - Event: `event Action OnBoardOccupancyChanged`
  - API: `Columns`, `Rows`, `CurrentCellSize`, `CurrentCellSpacing`, `GridStartLocalPosition`, `IsInitialized`, `EnsureBoardBuilt()`, `BuildBoard(...)`, `ClearBoard()`, `GetCell(...)`, `IsInsideBoard(...)`, `IsCellAvailable(...)`, `SetCellOccupied(...)`, `GridToLocalPosition(...)`, `GridToWorldPosition(...)`, `WorldToGridPosition(...)`, `GetShapeLocalPosition(...)`, `GetShapeWorldPosition(...)`, `BoxWorldPositionToOriginGrid(...)`, `ClampShapeOriginToBoard(...)`, `CanPlaceBox(BoxModel, Vector2Int, BoxModel ignoredBox = null)`, `OccupyBox(BoxModel)`, `VacateBox(BoxModel)`, `RegisterBox(BoxView)`, `UnregisterBox(BoxView)`, `GetOccupiedBoxes(List<BoxModel>)`, `TryMoveBox(BoxView, Vector2Int)`, `SnapBoxToBoard(BoxView)`

### Phase 2: Shape System
- **`Assets/Scripts/Shape/ShapeData.cs`** (`ShapeData : ScriptableObject`, `ShapePreset`, `ShapeRotation`)
  - API: `ShapeName`, `Preset`, `CanRotate`, `RelativeCells`, `GetRotatedCells(...)`, `GetBoundsSize(ShapeRotation)`, `CalculateBoundsSize(...)`, `NormalizeRotationDegrees(int)`
- **`Assets/Scripts/Shape/BoxController.cs`** (`BoxController : MonoBehaviour`)
  - Event: `event Action OnVisualsRebuilt`
  - API: `Data`, `CurrentRotation`, `GridBounds`, `CurrentCells`, `CellVisuals`, `Initialize(...)`, `GetRotatedCells(...)`, `SetRotation(...)`, `RotateClockwise90()`, `RotateCounterClockwise90()`
- **`Assets/Scripts/Shape/ShapeFactory.cs`** (`ShapeFactory : MonoBehaviour`)
  - API: `CreateShape(...)`, `CreateRandomShape(...)`

### Phase 3: WaterBox & EmptyBox
- **`Assets/Scripts/Box/BoxColorPalette.cs`** (`BoxColorPalette : ScriptableObject`, `BoxColorType`, `BoxColorEntry`)
  - API: `GetColors(BoxColorType, out Color, out Color)`, `GetDefaultColors(...)`
- **`Assets/Scripts/Box/BoxModel.cs`** (`abstract class BoxModel`, `BoxType`, `BoxState`)
  - Events: `event Action<int, int> OnWaterChanged`, `event Action<BoxState> OnStateChanged`, `event Action<BoxModel> OnReadyToDestroy`, `event Action<BoxModel> OnDataChanged`
  - API: `Type`, `CanBeDestroyed`, `SetBoardPosition(Vector2Int)`, `ClearBoardPosition()`, `SetRotation(ShapeRotation)`, `GetRotatedRelativeCells()`, `GetOccupiedBoardCells()`
- **`Assets/Scripts/Box/WaterBoxModel.cs`** (`WaterBoxModel : BoxModel`)
  - API: `ConsumeWater(int amount)`, `SetWater(int value)`
- **`Assets/Scripts/Box/EmptyBoxModel.cs`** (`EmptyBoxModel : BoxModel`)
  - API: `AddWater(int amount)`, `SetWater(int value)`
- **`Assets/Scripts/Box/BoxView.cs`** (`abstract class BoxView : MonoBehaviour`)
  - Event: `event Action<BoxView> OnDestroyed`
  - API: `ShapeController`, `BaseModel`, `EnsureInitialized()`, `ConfigureCellLayout(Vector2, Vector2)`, `RotateClockwise90()`, `TryDestroyIfReady()`, `DestroyBoxVisual()`
- **`Assets/Scripts/Box/WaterBox.cs`** (`WaterBox : BoxView`)
  - API: `Initialize(WaterBoxModel)`, `ConsumeWater(int)`, `TryDestroyIfEmpty()`
- **`Assets/Scripts/Box/EmptyBox.cs`** (`EmptyBox : BoxView`)
  - API: `Initialize(EmptyBoxModel)`, `AddWater(int)`, `TryDestroyIfFull()`

### Phase 4: Drag & Drop
- **`Assets/Scripts/Box/BoxDragHandler.cs`** (`BoxDragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler`)
  - API: `SetMovementManager(BoxMovementManager)`
- **`Assets/Scripts/Box/BoxMovementManager.cs`** (`BoxMovementManager : MonoBehaviour`)
  - Events:
    - `event Action<BoxView> OnBoxMoveStarted`
    - `event Action<BoxView, Vector2Int, Vector2Int> OnBoxMoved`
    - `event Action<BoxView> OnBoxMoveCancelled`
    - `event Action<BoxView> OnBoxDestroyed`
  - API: `IsInputLocked`, `IsProcessingOperation`, `CanAcceptInput`, `ActiveDraggedBox`, `RegisteredBoxes`, `SetInputLocked(bool)`, `SetProcessingOperation(bool)`, `RegisterExistingBoxes()`, `RegisterBox(BoxView)`, `CanStartDrag(BoxView)`, `BeginDrag(...)`, `UpdateDrag(...)`, `EndDrag(...)`, `CompleteActiveMove(Vector2Int)`, `CancelActiveDrag()`, `TryMoveBoxTo(BoxView, Vector2Int)`

### Phase 5: Box Adjacency Detection
- **`Assets/Scripts/Box/BoxAdjacencyDetector.cs`** (`BoxAdjacencyDetector : MonoBehaviour`, `struct AdjacentBoxPair`)
  - Events:
    - `event Action<AdjacentBoxPair> OnBoxesBecameAdjacent`
    - `event Action<AdjacentBoxPair> OnBoxesSeparated`
  - API: `ActiveAdjacentPairs`, `Initialize(BoardManager, BoxMovementManager)`, `ResetTracking()`, `EvaluateAdjacency()`, `AreBoxesEdgeAdjacent(BoxModel, BoxModel)`, `IsValidTransferCandidate(...)`

### Phase 6: Water Transfer System
- **`Assets/Scripts/Box/WaterTransferTargetSelector.cs`** (`IWaterTransferTargetSelector`, `BestFitTargetSelector`)
  - API: `SelectTarget(WaterBoxModel source, IReadOnlyList<EmptyBoxModel> candidates)` (chọn `remainingCapacity` nhỏ nhất `>= source.CurrentWater`, tie-break theo `UniqueId` tăng dần).
- **`Assets/Scripts/Box/WaterTransferManager.cs`** (`WaterTransferManager : MonoBehaviour`, `WaterTransferFailReason`)
  - Events:
    - `event Action<WaterBoxModel, EmptyBoxModel, int> OnWaterTransferStarted`
    - `event Action<WaterBoxModel, EmptyBoxModel, int> OnWaterTransferCompleted`
    - `event Action<WaterBoxModel, EmptyBoxModel, WaterTransferFailReason> OnWaterTransferFailed`
  - API: `Initialize(BoxAdjacencyDetector, IWaterTransferTargetSelector = null)`, `SetTargetSelector(IWaterTransferTargetSelector)`, `IsTransferring(BoxModel)`, `TryTransferWater(WaterBoxModel, EmptyBoxModel)`

### Phase 7: Box Destruction, Board Occupancy & Chain Reaction
- **`Assets/Scripts/Box/BoardChainController.cs`** (`BoardChainController : MonoBehaviour`, `GameFlowState`)
  - Events: `event Action<GameFlowState, GameFlowState> OnStateChanged`, `event Action<BoxModel> OnBoxDestroyedByChain`
  - API: `CurrentState`, `IsChainRunning`, `Initialize(BoardManager, BoxMovementManager, BoxAdjacencyDetector, WaterTransferManager)`, `RunChainReaction()`

### Phase 11: Win, Lose, Undo & Restart
- **`Assets/Scripts/Box/BoardChainController.cs`**: Bổ sung `GameFlowState.Win`, `GameFlowState.Lose`, `OnLevelWon`, `OnLevelLost`, `SetSolvabilityChecker(ILevelSolvabilityChecker)`, `ForceIdleState()`.
- **`Assets/Scripts/Box/UndoManager.cs`** (`UndoManager : MonoBehaviour`, `BoardSnapshot`, `BoxSnapshotEntry`)
  - Events: `event Action OnUndoExecuted`, `event Action OnLevelRestarted`
  - API: `UndoCount`, `CaptureInitialSnapshot()`, `CanUndo()`, `Undo()`, `RestartLevel()`, `CaptureSnapshot()`
- **`Assets/Scripts/Box/LevelConfig.cs`** (`LevelConfig : ScriptableObject`, `LevelVerificationStatus`)
- **`Assets/Scripts/Box/LevelGenerationConfig.cs`** (`LevelGenerationConfig`, `DifficultyPreset`, `ILevelSolvabilityChecker`)
  - API: `CreateForPreset(DifficultyPreset, int seed, int levelIndex = 1)`, `CreateProgressionConfig(int levelIndex, int baseSeed = 1000)`
- **`Assets/Scripts/Box/LevelValidator.cs`** (`LevelValidator`)
  - API: `Validate(LevelConfig, out string error)`
- **`Assets/Scripts/Box/LevelGenerator.cs`** (`LevelGenerator : MonoBehaviour`)
  - API: `GenerateLevel(LevelGenerationConfig, ILevelSolvabilityChecker = null)`, `GenerateProgressionLevels(int levelCount = 10, int baseSeed = 1000, ILevelSolvabilityChecker = null)`

---

## 3. Quy tắc bắt buộc cho các Phase tiếp theo

1. **Đọc `phase_progress.md` trước khi code** để nắm rõ kiến trúc, API và Event hiện có.
2. **Chỉ mở đúng file liên quan trực tiếp** tới nhiệm vụ hiện tại; không quét lại toàn bộ `Assets/` nếu không cần thiết.
3. **Không tạo class/enum/struct trùng lặp** với các thành phần đã có trong `WaterPuzzle.Board`, `WaterPuzzle.Shape`, `WaterPuzzle.Box`.
4. **Không sửa ngược API hoặc signature Event cũ** nếu không thực sự cần thiết; ưu tiên mở rộng bằng cách lắng nghe Event hoặc thêm lớp điều phối mới.
5. **Cập nhật `phase_progress.md`** sau khi hoàn thành mỗi Phase mới.
