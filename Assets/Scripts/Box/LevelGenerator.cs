using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Sinh LevelConfig ngẫu nhiên theo Seed tất định (System.Random),
    /// hỗ trợ 4 mức độ khó, kiểm tra hợp lệ qua LevelValidator và tích hợp ILevelSolvabilityChecker.
    /// </summary>
    public class LevelGenerator : MonoBehaviour
    {
        private static readonly BoxColorType[] AvailableColors =
        {
            BoxColorType.Green,
            BoxColorType.Blue,
            BoxColorType.Red,
            BoxColorType.Yellow,
            BoxColorType.Purple
        };

        public LevelConfig GenerateLevel(LevelGenerationConfig config, ILevelSolvabilityChecker solvabilityChecker = null)
        {
            if (config == null)
            {
                return LevelConfig.CreateDefaultLevel1();
            }

            int maxSolvabilityTries = solvabilityChecker != null ? Mathf.Max(1, config.maxSolvabilityRetries) : 1;
            LevelConfig lastValidLevel = null;

            for (int retry = 0; retry < maxSolvabilityTries; retry++)
            {
                int currentSeed = config.seed + retry * 7919;
                LevelConfig candidate = TryGenerateSingle(config, currentSeed);
                if (candidate == null)
                {
                    continue;
                }

                lastValidLevel = candidate;

                if (solvabilityChecker == null)
                {
                    candidate.SetVerificationStatus(LevelVerificationStatus.Unverified);
                    return candidate;
                }

                if (solvabilityChecker.IsSolvable(candidate, out _))
                {
                    candidate.SetVerificationStatus(LevelVerificationStatus.VerifiedSolvable);
                    return candidate;
                }

                candidate.SetVerificationStatus(LevelVerificationStatus.Unsolvable);
            }

            return lastValidLevel;
        }

        public List<LevelConfig> GenerateProgressionLevels(
            int levelCount = 5,
            int baseSeed = 1000,
            ILevelSolvabilityChecker solvabilityChecker = null)
        {
            var result = new List<LevelConfig>(levelCount);
            for (int i = 1; i <= levelCount; i++)
            {
                LevelGenerationConfig cfg = LevelGenerationConfig.CreateProgressionConfig(i, baseSeed);
                LevelConfig generated = GenerateLevel(cfg, solvabilityChecker);
                if (generated != null)
                {
                    result.Add(generated);
                }
            }

            return result;
        }

        private LevelConfig TryGenerateSingle(LevelGenerationConfig config, int seed)
        {
            var rng = new System.Random(seed);
            int width = Mathf.Max(3, config.width);
            int height = Mathf.Max(3, config.height);
            int pairCount = Mathf.Max(1, Mathf.Min(config.waterBoxCount, config.emptyBoxCount));
            int colorCount = Mathf.Clamp(config.colorCount, 1, AvailableColors.Length);

            var boxes = new List<BoxSpawnConfig>(pairCount * 2);
            var occupied = new HashSet<Vector2Int>();
            var placedCells = new List<List<Vector2Int>>(pairCount * 2);

            for (int p = 0; p < pairCount; p++)
            {
                BoxColorType color = AvailableColors[p % colorCount];
                int waterAmount = rng.Next(Mathf.Max(1, config.minWater), Mathf.Max(config.minWater, config.maxWater) + 1);
                Vector2Int size = PickBoxSize(config, rng);
                ShapeData shape = PickShapeData(config, rng);

                if (!TryPlaceBox(width, height, size, shape, rng, occupied, null, out Vector2Int waterOrigin, out List<Vector2Int> waterCells))
                {
                    return null;
                }

                // Đặt EmptyBox cùng màu sao cho KHÔNG tiếp giáp cạnh với WaterBox vừa đặt
                if (!TryPlaceBox(width, height, size, shape, rng, occupied, waterCells, out Vector2Int emptyOrigin, out List<Vector2Int> emptyCells))
                {
                    return null;
                }

                boxes.Add(new BoxSpawnConfig
                {
                    boxType = BoxType.WaterBox,
                    colorType = color,
                    originGridPos = waterOrigin,
                    rotation = ShapeRotation.Deg0,
                    capacity = waterAmount,
                    initialWater = waterAmount,
                    shapeData = shape,
                    fallbackBoxSize = size
                });
                placedCells.Add(waterCells);

                boxes.Add(new BoxSpawnConfig
                {
                    boxType = BoxType.EmptyBox,
                    colorType = color,
                    originGridPos = emptyOrigin,
                    rotation = ShapeRotation.Deg0,
                    capacity = waterAmount,
                    initialWater = 0,
                    shapeData = shape,
                    fallbackBoxSize = size
                });
                placedCells.Add(emptyCells);
            }

            LevelConfig level = ScriptableObject.CreateInstance<LevelConfig>();
            level.Configure(config.levelIndex, width, height, boxes, LevelVerificationStatus.Unverified);

            return LevelValidator.Validate(level, out _) ? level : null;
        }

        private static Vector2Int PickBoxSize(LevelGenerationConfig config, System.Random rng)
        {
            if (config.difficultyPreset == DifficultyPreset.Easy)
            {
                return rng.NextDouble() < 0.5 ? new Vector2Int(1, 1) : new Vector2Int(2, 1);
            }

            if (config.difficultyPreset == DifficultyPreset.Medium)
            {
                int roll = rng.Next(0, 3);
                return roll == 0 ? new Vector2Int(1, 1) : (roll == 1 ? new Vector2Int(2, 1) : new Vector2Int(2, 2));
            }

            return rng.NextDouble() < 0.6 ? new Vector2Int(2, 1) : new Vector2Int(2, 2);
        }

        private static ShapeData PickShapeData(LevelGenerationConfig config, System.Random rng)
        {
            if (config.allowedShapes == null || config.allowedShapes.Count == 0)
            {
                return null;
            }

            return config.allowedShapes[rng.Next(0, config.allowedShapes.Count)];
        }

        private static bool TryPlaceBox(
            int width,
            int height,
            Vector2Int fallbackSize,
            ShapeData shape,
            System.Random rng,
            HashSet<Vector2Int> occupied,
            List<Vector2Int> forbiddenAdjacentTo,
            out Vector2Int origin,
            out List<Vector2Int> cells)
        {
            var candidates = new List<Vector2Int>();
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    candidates.Add(new Vector2Int(x, y));
                }
            }

            // Shuffle deterministic bằng System.Random
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                origin = candidates[i];
                cells = ComputeCells(origin, fallbackSize, shape);
                if (!CanPlaceCells(cells, width, height, occupied))
                {
                    continue;
                }

                if (forbiddenAdjacentTo != null && IsAdjacent(cells, forbiddenAdjacentTo))
                {
                    continue;
                }

                for (int c = 0; c < cells.Count; c++)
                {
                    occupied.Add(cells[c]);
                }

                return true;
            }

            origin = Vector2Int.zero;
            cells = null;
            return false;
        }

        private static List<Vector2Int> ComputeCells(Vector2Int origin, Vector2Int fallbackSize, ShapeData shape)
        {
            var cells = new List<Vector2Int>();
            if (shape != null)
            {
                List<Vector2Int> rel = shape.GetRotatedCells(ShapeRotation.Deg0, true);
                for (int i = 0; i < rel.Count; i++)
                {
                    cells.Add(origin + rel[i]);
                }
            }
            else
            {
                for (int x = 0; x < fallbackSize.x; x++)
                {
                    for (int y = 0; y < fallbackSize.y; y++)
                    {
                        cells.Add(origin + new Vector2Int(x, y));
                    }
                }
            }

            return cells;
        }

        private static bool CanPlaceCells(List<Vector2Int> cells, int width, int height, HashSet<Vector2Int> occupied)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int c = cells[i];
                if (c.x < 0 || c.x >= width || c.y < 0 || c.y >= height || occupied.Contains(c))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsAdjacent(List<Vector2Int> aCells, List<Vector2Int> bCells)
        {
            for (int i = 0; i < aCells.Count; i++)
            {
                for (int j = 0; j < bCells.Count; j++)
                {
                    if (Mathf.Abs(aCells[i].x - bCells[j].x) + Mathf.Abs(aCells[i].y - bCells[j].y) == 1)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
