using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Lớp hiển thị UI chung cho Box, gắn kết dữ liệu gameplay (BoxModel) với hình dạng UI (BoxController).
    /// Tách biệt dữ liệu gameplay khỏi UI và tái sử dụng ShapeData từ BoxController.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(BoxController))]
    public abstract class BoxView : MonoBehaviour
    {
        private const string WaterFillChildName = "WaterFill";

        [Header("Cấu hình Shape & Màu sắc")]
        [Tooltip("ShapeData dùng chung để dựng hình dạng Box.")]
        [SerializeField] protected ShapeData shapeData;

        [Tooltip("Góc xoay ban đầu của Shape.")]
        [SerializeField] protected ShapeRotation initialRotation = ShapeRotation.Deg0;

        [Tooltip("Màu đại diện của Box.")]
        [SerializeField] protected BoxColorType colorType = BoxColorType.Blue;

        [Tooltip("Bảng màu BoxColorPalette (nếu để trống sẽ dùng màu mặc định theo BoxColorType).")]
        [SerializeField] protected BoxColorPalette colorPalette;

        [Header("Hiển thị UI")]
        [Tooltip("Prefab Image cho từng cell của Box (tùy chọn).")]
        [SerializeField] protected Image cellVisualPrefab;

        [Tooltip("Sprite dùng cho lớp nước bên trong mỗi cell (tùy chọn).")]
        [SerializeField] protected Sprite waterFillSprite;

        [Tooltip("Kích thước mỗi cell UI của Box.")]
        [SerializeField] protected Vector2 cellSize = new Vector2(120f, 120f);

        [Tooltip("Khoảng cách giữa các cell UI trong Box.")]
        [SerializeField] protected Vector2 cellSpacing = new Vector2(8f, 8f);

        [Header("Tự khởi tạo & Hủy")]
        [Tooltip("Tự động tạo Model từ dữ liệu Inspector khi Start() nếu chưa được Initialize từ code.")]
        [SerializeField] protected bool initializeOnStart = true;

        [Tooltip("Tự động Destroy GameObject khi Box chuyển sang trạng thái có thể bị phá hủy.")]
        [SerializeField] protected bool autoDestroyWhenReady = false;

        private readonly List<Image> _waterFillImages = new List<Image>();
        private BoxController _boxController;
        private BoxModel _boundModel;
        private bool _destroyNotified;

        /// <summary>
        /// Sự kiện phát ra khi BoxView sắp bị phá hủy (dùng để BoardManager giải phóng ô chiếm chỗ).
        /// </summary>
        public event Action<BoxView> OnDestroyed;

        public BoxController ShapeController
        {
            get
            {
                if (_boxController == null)
                {
                    _boxController = GetComponent<BoxController>();
                }
                return _boxController;
            }
        }

        public BoxModel BaseModel => _boundModel;

        protected virtual void Awake()
        {
            _boxController = GetComponent<BoxController>();
        }

        protected virtual void Start()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Đảm bảo BoxModel mặc định đã được tạo và gắn kết nếu BoxView chưa được Initialize từ code.
        /// </summary>
        public void EnsureInitialized()
        {
            if (initializeOnStart && _boundModel == null && shapeData != null)
            {
                BoxModel defaultModel = CreateDefaultModel();
                BindModel(defaultModel);
            }
        }

        protected virtual void OnDestroy()
        {
            NotifyDestroyedOnce();
            UnbindCurrentModel();
        }

        /// <summary>
        /// Liên kết một BoxModel thuần dữ liệu với BoxView để dựng hình và tự đồng bộ hiển thị.
        /// </summary>
        protected void BindModel(BoxModel model)
        {
            if (model == null)
            {
                Debug.LogWarning("[BoxView] BoxModel truyền vào bị null.", this);
                return;
            }

            UnbindCurrentModel();

            _boundModel = model;
            shapeData = model.Shape;
            colorType = model.ColorType;
            initialRotation = model.Rotation;

            _boundModel.OnDataChanged += HandleModelDataChanged;
            _boundModel.OnReadyToDestroy += HandleReadyToDestroy;
            ShapeController.OnVisualsRebuilt += HandleShapeVisualsRebuilt;

            if (model.Shape != null)
            {
                ShapeController.Initialize(
                    model.Shape,
                    model.Rotation,
                    cellSize,
                    cellSpacing,
                    cellVisualPrefab);
            }

            RefreshView();
        }

        /// <summary>
        /// Cho phép cập nhật kích thước cell (ví dụ đồng bộ theo kích thước Board) sau khi khởi tạo.
        /// </summary>
        public void ConfigureCellLayout(Vector2 newCellSize, Vector2 newCellSpacing)
        {
            cellSize = newCellSize;
            cellSpacing = newCellSpacing;

            if (_boundModel != null && _boundModel.Shape != null)
            {
                ShapeController.Initialize(
                    _boundModel.Shape,
                    _boundModel.Rotation,
                    cellSize,
                    cellSpacing,
                    cellVisualPrefab);
                RefreshView();
            }
        }

        /// <summary>
        /// Xoay Box thêm 90 độ theo chiều kim đồng hồ và đồng bộ lại dữ liệu Model.
        /// </summary>
        public void RotateClockwise90()
        {
            if (_boundModel == null)
            {
                return;
            }

            int nextDeg = ((int)_boundModel.Rotation + 90) % 360;
            _boundModel.SetRotation(ShapeData.NormalizeRotationDegrees(nextDeg));
        }

        /// <summary>
        /// Phá hủy Box nếu đã đạt điều kiện (Empty đối với WaterBox, Full đối với EmptyBox).
        /// </summary>
        public bool TryDestroyIfReady()
        {
            if (_boundModel == null || !_boundModel.CanBeDestroyed)
            {
                return false;
            }

            DestroyBoxVisual();
            return true;
        }

        /// <summary>
        /// Phá hủy GameObject hiển thị của Box.
        /// </summary>
        public void DestroyBoxVisual()
        {
            NotifyDestroyedOnce();

            if (Application.isPlaying)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }

        private void NotifyDestroyedOnce()
        {
            if (_destroyNotified)
            {
                return;
            }

            _destroyNotified = true;
            OnDestroyed?.Invoke(this);
        }

        protected abstract BoxModel CreateDefaultModel();

        /// <summary>
        /// Tùy chỉnh màu khung cell theo từng loại Box (WaterBox vs EmptyBox).
        /// </summary>
        protected abstract Color GetFrameDisplayColor(Color baseFrameColor, BoxModel model);

        private void HandleModelDataChanged(BoxModel model)
        {
            if (model.Shape != null && ShapeController.CurrentRotation != model.Rotation)
            {
                ShapeController.SetRotation(model.Rotation);
            }

            RefreshView();
        }

        private void HandleShapeVisualsRebuilt()
        {
            EnsureWaterFillOverlays();
            RefreshView();
        }

        private void HandleReadyToDestroy(BoxModel model)
        {
            if (autoDestroyWhenReady && Application.isPlaying)
            {
                DestroyBoxVisual();
            }
        }

        protected void RefreshView()
        {
            if (_boundModel == null)
            {
                return;
            }

            EnsureWaterFillOverlays();

            Color frameColor;
            Color waterColor;
            ResolveColors(_boundModel.ColorType, out frameColor, out waterColor);

            Color finalFrameColor = GetFrameDisplayColor(frameColor, _boundModel);
            IReadOnlyList<Image> cellVisuals = ShapeController.CellVisuals;

            for (int i = 0; i < cellVisuals.Count; i++)
            {
                if (cellVisuals[i] != null)
                {
                    cellVisuals[i].enabled = false;
                }
            }

            UnifiedPieceGraphic unified = ShapeController.GetComponent<UnifiedPieceGraphic>();
            if (unified == null)
            {
                unified = ShapeController.gameObject.AddComponent<UnifiedPieceGraphic>();
            }

            Vector2 cellSz = cellVisuals.Count > 0 && cellVisuals[0] != null
                ? cellVisuals[0].rectTransform.sizeDelta
                : new Vector2(100f, 100f);
            unified.SetShape(ShapeController.CurrentCells, cellSz, Vector2.one * 8f, ShapeController.GridBounds);

            bool isWater = _boundModel.Type == BoxType.WaterBox;
            Color fillCol = isWater ? new Color(waterColor.r * 0.25f, waterColor.g * 0.25f, waterColor.b * 0.25f, 0.7f) : finalFrameColor;
            Color outlineCol = isWater ? Color.white : new Color(frameColor.r, frameColor.g, frameColor.b, 1f);
            Color shadowCol = Color.Lerp(isWater ? waterColor : frameColor, Color.black, 0.45f);
            unified.SetStyle(fillCol, outlineCol, shadowCol, 6f, 10f);
            unified.SetWater(_boundModel.FillRatio, waterColor);
            unified.SetMoveAxis((int)_boundModel.MoveAxis);

            for (int i = 0; i < _waterFillImages.Count; i++)
            {
                if (_waterFillImages[i] != null)
                {
                    _waterFillImages[i].enabled = false;
                }
            }

            float fillRatio = _boundModel.FillRatio;
            for (int i = 0; i < _waterFillImages.Count; i++)
            {
                Image fillImg = _waterFillImages[i];
                if (fillImg == null)
                {
                    continue;
                }

                fillImg.enabled = false;
                fillImg.color = waterColor;

                RectTransform fillRect = fillImg.rectTransform;
                fillRect.anchorMin = new Vector2(0.08f, 0.08f);
                fillRect.anchorMax = new Vector2(0.92f, Mathf.Lerp(0.08f, 0.92f, fillRatio));
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }
        }

        private void EnsureWaterFillOverlays()
        {
            _waterFillImages.Clear();
            IReadOnlyList<Image> cellVisuals = ShapeController.CellVisuals;

            for (int i = 0; i < cellVisuals.Count; i++)
            {
                Image cellImage = cellVisuals[i];
                if (cellImage == null)
                {
                    continue;
                }

                Transform existing = cellImage.transform.Find(WaterFillChildName);
                Image fillImage;

                if (existing != null)
                {
                    fillImage = existing.GetComponent<Image>();
                }
                else
                {
                    GameObject fillGo = new GameObject(WaterFillChildName, typeof(RectTransform), typeof(Image));
                    fillGo.layer = cellImage.gameObject.layer;
                    fillGo.transform.SetParent(cellImage.transform, false);

                    fillImage = fillGo.GetComponent<Image>();
                    fillImage.raycastTarget = false;
                    Sprite chosenSprite = waterFillSprite != null ? waterFillSprite : cellImage.sprite;
                    fillImage.sprite = chosenSprite;
                    fillImage.type = chosenSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                }

                _waterFillImages.Add(fillImage);
            }
        }

        private void ResolveColors(BoxColorType targetColor, out Color frameColor, out Color waterColor)
        {
            if (colorPalette != null)
            {
                colorPalette.GetColors(targetColor, out frameColor, out waterColor);
            }
            else
            {
                BoxColorPalette.GetDefaultColors(targetColor, out frameColor, out waterColor);
            }
        }

        private void UnbindCurrentModel()
        {
            if (_boundModel != null)
            {
                _boundModel.OnDataChanged -= HandleModelDataChanged;
                _boundModel.OnReadyToDestroy -= HandleReadyToDestroy;
                _boundModel = null;
            }

            if (ShapeController != null)
            {
                ShapeController.OnVisualsRebuilt -= HandleShapeVisualsRebuilt;
            }
        }
    }
}
