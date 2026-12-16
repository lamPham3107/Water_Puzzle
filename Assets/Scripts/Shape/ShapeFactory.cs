using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WaterPuzzle.Shape
{
    /// <summary>
    /// Factory chịu trách nhiệm khởi tạo BoxController từ ShapeData.
    /// Không chứa logic riêng cho từng hình dạng cụ thể.
    /// </summary>
    public class ShapeFactory : MonoBehaviour
    {
        [Header("Prefabs (Tùy chọn)")]
        [Tooltip("Prefab có gắn BoxController. Nếu để trống sẽ tự tạo GameObject UI mặc định.")]
        [SerializeField] private BoxController boxPrefab;

        [Tooltip("Prefab UI Image đại diện cho từng cell bên trong Shape (tùy chọn).")]
        [SerializeField] private Image cellVisualPrefab;

        [Header("Kích thước Cell mặc định")]
        [Tooltip("Kích thước mỗi cell của Shape trên UI.")]
        [SerializeField] private Vector2 defaultCellSize = new Vector2(120f, 120f);

        [Tooltip("Khoảng cách giữa các cell trong cùng một Shape.")]
        [SerializeField] private Vector2 defaultCellSpacing = new Vector2(8f, 8f);

        /// <summary>
        /// Tạo một BoxController từ ShapeData với kích thước cell mặc định của Factory.
        /// </summary>
        public BoxController CreateShape(
            ShapeData shapeData,
            Transform parent,
            ShapeRotation rotation = ShapeRotation.Deg0)
        {
            return CreateShape(shapeData, parent, defaultCellSize, defaultCellSpacing, rotation);
        }

        /// <summary>
        /// Overload tạo Shape với góc xoay dạng độ (0, 90, 180, 270).
        /// </summary>
        public BoxController CreateShape(
            ShapeData shapeData,
            Transform parent,
            int rotationDegrees)
        {
            return CreateShape(
                shapeData,
                parent,
                defaultCellSize,
                defaultCellSpacing,
                ShapeData.NormalizeRotationDegrees(rotationDegrees));
        }

        /// <summary>
        /// Tạo một BoxController từ ShapeData với kích thước và khoảng cách cell truyền vào
        /// (hữu ích khi muốn đồng bộ kích thước cell với Board).
        /// </summary>
        public BoxController CreateShape(
            ShapeData shapeData,
            Transform parent,
            Vector2 cellSize,
            Vector2 cellSpacing,
            ShapeRotation rotation = ShapeRotation.Deg0)
        {
            if (shapeData == null)
            {
                Debug.LogWarning("[ShapeFactory] Không thể tạo Shape vì ShapeData bị null.", this);
                return null;
            }

            BoxController box = CreateBoxInstance(parent);
            box.Initialize(shapeData, rotation, cellSize, cellSpacing, cellVisualPrefab);
            return box;
        }

        /// <summary>
        /// Tạo ngẫu nhiên một Shape từ danh sách ShapeData cho trước.
        /// </summary>
        public BoxController CreateRandomShape(
            IReadOnlyList<ShapeData> shapePool,
            Transform parent,
            bool randomRotation = false)
        {
            if (shapePool == null || shapePool.Count == 0)
            {
                Debug.LogWarning("[ShapeFactory] Danh sách ShapeData rỗng.", this);
                return null;
            }

            ShapeData selected = shapePool[Random.Range(0, shapePool.Count)];
            ShapeRotation rotation = ShapeRotation.Deg0;

            if (randomRotation && selected != null && selected.CanRotate)
            {
                int randomSteps = Random.Range(0, 4);
                rotation = (ShapeRotation)(randomSteps * 90);
            }

            return CreateShape(selected, parent, rotation);
        }

        private BoxController CreateBoxInstance(Transform parent)
        {
            if (boxPrefab != null)
            {
                return Instantiate(boxPrefab, parent);
            }

            GameObject go = new GameObject("Box", typeof(RectTransform), typeof(BoxController));
            if (parent != null)
            {
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            return go.GetComponent<BoxController>();
        }
    }
}
