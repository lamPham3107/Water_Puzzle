using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    public enum LevelVerificationStatus
    {
        Unverified = 0,
        VerifiedSolvable = 1,
        Unsolvable = 2
    }

    [Serializable]
    public struct BoxSpawnConfig
    {
        public BoxType boxType;
        public BoxColorType colorType;
        public Vector2Int originGridPos;
        public ShapeRotation rotation;
        public int capacity;
        public int initialWater;
        public ShapeData shapeData;
        public Vector2Int fallbackBoxSize;
        public BoxMoveAxis moveAxis;
    }

    /// <summary>
    /// Config dữ liệu cho từng Level: kích thước Board và danh sách các Box cần spawn.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "WaterPuzzle/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [SerializeField] private int levelIndex = 1;
        [SerializeField] private int boardColumns = 5;
        [SerializeField] private int boardRows = 5;
        [SerializeField] private LevelVerificationStatus verificationStatus = LevelVerificationStatus.Unverified;
        [SerializeField] private List<BoxSpawnConfig> boxes = new List<BoxSpawnConfig>();

        public int LevelIndex => levelIndex;
        public int BoardColumns => Mathf.Max(1, boardColumns);
        public int BoardRows => Mathf.Max(1, boardRows);
        public LevelVerificationStatus VerificationStatus => verificationStatus;
        public IReadOnlyList<BoxSpawnConfig> Boxes => boxes;

        public void Configure(
            int targetLevelIndex,
            int columns,
            int rows,
            List<BoxSpawnConfig> targetBoxes,
            LevelVerificationStatus status = LevelVerificationStatus.Unverified)
        {
            levelIndex = targetLevelIndex;
            boardColumns = Mathf.Max(1, columns);
            boardRows = Mathf.Max(1, rows);
            boxes = targetBoxes ?? new List<BoxSpawnConfig>();
            verificationStatus = status;
        }

        public void SetVerificationStatus(LevelVerificationStatus status)
        {
            verificationStatus = status;
        }

        /// <summary>
        /// Tạo config mặc định cho Level 1: Board 5x5, 1 EmptyBox xanh lá 2x2 và 1 WaterBox xanh lá 2x2.
        /// </summary>
        public static LevelConfig CreateDefaultLevel1()
        {
            return CreateExactLevel(1);
        }

        public static LevelConfig CreateExactLevel(int levelIndex)
        {
            var config = CreateInstance<LevelConfig>();
            switch (levelIndex)
            {
                case 1:
                    config.Configure(1, 4, 5, new List<BoxSpawnConfig>
                    {
                        Box(BoxType.EmptyBox, BoxColorType.Blue, 2, 3, 4, 0, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 0, 0, 2, 2, 1, 2),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 3, 0, 2, 2, 1, 2)
                    });
                    break;
                case 2:
                    config.Configure(2, 4, 5, new List<BoxSpawnConfig>
                    {
                        Box(BoxType.EmptyBox, BoxColorType.Blue, 0, 3, 4, 0, 2, 2),
                        Box(BoxType.EmptyBox, BoxColorType.Purple, 2, 3, 4, 0, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 0, 0, 2, 2, 1, 2),
                        Box(BoxType.WaterBox, BoxColorType.Purple, 1, 0, 2, 2, 1, 2),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 2, 0, 2, 2, 1, 2),
                        Box(BoxType.WaterBox, BoxColorType.Purple, 3, 0, 2, 2, 1, 2)
                    });
                    break;
                case 3:
                    config.Configure(3, 6, 6, new List<BoxSpawnConfig>
                    {
                        Box(BoxType.WaterBox, BoxColorType.Yellow, 0, 4, 4, 2, 2, 2),
                        Box(BoxType.EmptyBox, BoxColorType.Blue, 2, 4, 4, 0, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 0, 2, 4, 2, 2, 2),
                        Box(BoxType.EmptyBox, BoxColorType.Yellow, 2, 2, 4, 0, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Green, 4, 2, 4, 4, 2, 2),
                        Box(BoxType.EmptyBox, BoxColorType.Green, 0, 0, 4, 0, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 2, 0, 4, 2, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Yellow, 4, 0, 4, 2, 2, 2)
                    });
                    break;
                case 4:
                    ShapeData lShape = CreateLShape();
                    config.Configure(4, 6, 8, new List<BoxSpawnConfig>
                    {
                        Box(BoxType.EmptyBox, BoxColorType.Red, 0, 5, 6, 0, 2, 3),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 2, 5, 6, 5, 2, 3),
                        Box(BoxType.WaterBox, BoxColorType.Blue, 0, 3, 4, 1, 2, 2),
                        Box(BoxType.EmptyBox, BoxColorType.Purple, 2, 3, 4, 0, 2, 2),
                        Box(BoxType.WaterBox, BoxColorType.Red, 4, 3, 4, 2, 2, 2),
                        BoxL(BoxType.WaterBox, BoxColorType.Purple, 0, 0, 4, 4, lShape),
                        BoxL(BoxType.WaterBox, BoxColorType.Red, 2, 0, 4, 4, lShape),
                        Box(BoxType.EmptyBox, BoxColorType.Blue, 4, 0, 6, 0, 2, 3)
                    });
                    break;
                case 5:
                default:
                    config.Configure(5, 6, 8, new List<BoxSpawnConfig>
                    {
                        Box(BoxType.EmptyBox, BoxColorType.Green, 0, 6, 4, 0, 2, 2, BoxMoveAxis.VerticalOnly),
                        Box(BoxType.WaterBox, BoxColorType.Yellow, 2, 6, 2, 1, 1, 2, BoxMoveAxis.VerticalOnly),
                        Box(BoxType.WaterBox, BoxColorType.Yellow, 3, 6, 2, 1, 1, 2, BoxMoveAxis.VerticalOnly),
                        Box(BoxType.WaterBox, BoxColorType.Red, 0, 4, 4, 2, 2, 2, BoxMoveAxis.Any),
                        Box(BoxType.WaterBox, BoxColorType.Green, 2, 4, 2, 1, 1, 2, BoxMoveAxis.HorizontalOnly),
                        Box(BoxType.WaterBox, BoxColorType.Green, 3, 4, 2, 1, 1, 2, BoxMoveAxis.HorizontalOnly),
                        Box(BoxType.EmptyBox, BoxColorType.Yellow, 4, 4, 4, 0, 2, 2, BoxMoveAxis.HorizontalOnly),
                        Box(BoxType.WaterBox, BoxColorType.Green, 0, 2, 4, 2, 2, 2, BoxMoveAxis.Any),
                        Box(BoxType.WaterBox, BoxColorType.Red, 4, 2, 4, 2, 2, 2, BoxMoveAxis.Any),
                        Box(BoxType.EmptyBox, BoxColorType.Red, 0, 0, 4, 0, 2, 2, BoxMoveAxis.Any),
                        Box(BoxType.WaterBox, BoxColorType.Yellow, 4, 0, 4, 2, 2, 2, BoxMoveAxis.VerticalOnly)
                    });
                    break;
            }
            return config;
        }

        private static BoxSpawnConfig BoxL(BoxType type, BoxColorType color, int x, int y, int cap, int water, ShapeData lShape)
        {
            return new BoxSpawnConfig
            {
                boxType = type,
                colorType = color,
                originGridPos = new Vector2Int(x, y),
                rotation = ShapeRotation.Deg0,
                capacity = cap,
                initialWater = water,
                shapeData = lShape,
                fallbackBoxSize = new Vector2Int(2, 3)
            };
        }

        private static ShapeData CreateLShape()
        {
            var shape = CreateInstance<ShapeData>();
            var presetField = typeof(ShapeData).GetField("preset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (presetField != null)
            {
                presetField.SetValue(shape, ShapePreset.Custom);
            }
            var field = typeof(ShapeData).GetField("relativeCells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(shape, new List<Vector2Int>
                {
                    new Vector2Int(0, 0),
                    new Vector2Int(1, 0),
                    new Vector2Int(0, 1),
                    new Vector2Int(0, 2)
                });
            }
            return shape;
        }

        private static BoxSpawnConfig Box(BoxType type, BoxColorType color, int x, int y, int cap, int water, int w, int h, BoxMoveAxis axis = BoxMoveAxis.Any)
        {
            return new BoxSpawnConfig
            {
                boxType = type,
                colorType = color,
                originGridPos = new Vector2Int(x, y),
                rotation = ShapeRotation.Deg0,
                capacity = cap,
                initialWater = water,
                fallbackBoxSize = new Vector2Int(w, h),
                moveAxis = axis
            };
        }
    }
}
