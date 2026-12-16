using System;
using System.Collections.Generic;
using UnityEngine;
using WaterPuzzle.Shape;

namespace WaterPuzzle.Box
{
    public enum DifficultyPreset
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Custom = 3
    }

    /// <summary>
    /// Interface tách biệt để cắm PuzzleSolver (Phase 10) vào LevelGenerator mà không cần sửa code Generator.
    /// </summary>
    public interface ILevelSolvabilityChecker
    {
        bool IsSolvable(LevelConfig level, out int minSteps);
    }

    [Serializable]
    public class LevelGenerationConfig
    {
        public int levelIndex = 1;
        public int width = 5;
        public int height = 5;
        public int waterBoxCount = 2;
        public int emptyBoxCount = 2;
        public int colorCount = 2;
        public List<ShapeData> allowedShapes = new List<ShapeData>();
        public int minWater = 2;
        public int maxWater = 4;
        public int minCapacity = 2;
        public int maxCapacity = 4;
        public DifficultyPreset difficultyPreset = DifficultyPreset.Easy;
        public int seed = 1001;
        public int maxPlacementAttempts = 200;
        public int maxSolvabilityRetries = 10;

        public static LevelGenerationConfig CreateForPreset(DifficultyPreset preset, int seed, int levelIndex = 1)
        {
            var cfg = new LevelGenerationConfig
            {
                levelIndex = levelIndex,
                difficultyPreset = preset,
                seed = seed
            };

            switch (preset)
            {
                case DifficultyPreset.Easy:
                    cfg.width = 5;
                    cfg.height = 5;
                    cfg.waterBoxCount = 2;
                    cfg.emptyBoxCount = 2;
                    cfg.colorCount = 2;
                    cfg.minWater = 2;
                    cfg.maxWater = 4;
                    cfg.minCapacity = 2;
                    cfg.maxCapacity = 4;
                    break;

                case DifficultyPreset.Medium:
                    cfg.width = 6;
                    cfg.height = 6;
                    cfg.waterBoxCount = 3;
                    cfg.emptyBoxCount = 3;
                    cfg.colorCount = 3;
                    cfg.minWater = 2;
                    cfg.maxWater = 5;
                    cfg.minCapacity = 2;
                    cfg.maxCapacity = 5;
                    break;

                case DifficultyPreset.Hard:
                    cfg.width = 7;
                    cfg.height = 7;
                    cfg.waterBoxCount = 5;
                    cfg.emptyBoxCount = 5;
                    cfg.colorCount = 4;
                    cfg.minWater = 3;
                    cfg.maxWater = 6;
                    cfg.minCapacity = 3;
                    cfg.maxCapacity = 6;
                    break;

                case DifficultyPreset.Custom:
                default:
                    cfg.width = 6;
                    cfg.height = 6;
                    cfg.waterBoxCount = 3;
                    cfg.emptyBoxCount = 3;
                    cfg.colorCount = 2;
                    cfg.minWater = 2;
                    cfg.maxWater = 4;
                    cfg.minCapacity = 2;
                    cfg.maxCapacity = 4;
                    break;
            }

            return cfg;
        }

        /// <summary>
        /// Tạo cấu hình cho chuỗi 5 level với độ khó tăng trưởng rõ rệt từ Level 1 đến Level 5.
        /// </summary>
        public static LevelGenerationConfig CreateProgressionConfig(int levelIndex, int baseSeed = 1000)
        {
            int clampedLevel = Mathf.Clamp(levelIndex, 1, 5);
            DifficultyPreset preset = clampedLevel <= 2
                ? DifficultyPreset.Easy
                : (clampedLevel <= 4 ? DifficultyPreset.Medium : DifficultyPreset.Hard);

            LevelGenerationConfig cfg = CreateForPreset(preset, baseSeed + clampedLevel * 37, clampedLevel);

            switch (clampedLevel)
            {
                case 1:
                    cfg.width = 5; cfg.height = 5;
                    cfg.waterBoxCount = 1; cfg.emptyBoxCount = 1; cfg.colorCount = 1;
                    break;
                case 2:
                    cfg.width = 5; cfg.height = 5;
                    cfg.waterBoxCount = 2; cfg.emptyBoxCount = 2; cfg.colorCount = 2;
                    break;
                case 3:
                    cfg.width = 6; cfg.height = 6;
                    cfg.waterBoxCount = 3; cfg.emptyBoxCount = 3; cfg.colorCount = 3;
                    break;
                case 4:
                    cfg.width = 6; cfg.height = 6;
                    cfg.waterBoxCount = 4; cfg.emptyBoxCount = 4; cfg.colorCount = 3;
                    break;
                case 5:
                    cfg.width = 7; cfg.height = 7;
                    cfg.waterBoxCount = 5; cfg.emptyBoxCount = 5; cfg.colorCount = 4;
                    break;
            }

            return cfg;
        }
    }
}
