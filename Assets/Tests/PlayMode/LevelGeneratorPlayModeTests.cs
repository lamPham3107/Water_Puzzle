using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WaterPuzzle.Box;

namespace WaterPuzzle.Tests.PlayMode
{
    public class LevelGeneratorPlayModeTests
    {
        private GameObject _go;
        private LevelGenerator _generator;

        private class MockSolvabilityChecker : ILevelSolvabilityChecker
        {
            private readonly bool _result;
            public int CallCount { get; private set; }

            public MockSolvabilityChecker(bool result)
            {
                _result = result;
            }

            public bool IsSolvable(LevelConfig level, out int minSteps)
            {
                CallCount++;
                minSteps = _result ? 1 : 0;
                return _result;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("LevelGenerator_Test");
            _generator = _go.AddComponent<LevelGenerator>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        [Test]
        public void Case1_GeneratesValidLevelsForAll4Presets()
        {
            DifficultyPreset[] presets = { DifficultyPreset.Easy, DifficultyPreset.Medium, DifficultyPreset.Hard, DifficultyPreset.Custom };
            foreach (DifficultyPreset preset in presets)
            {
                LevelGenerationConfig cfg = LevelGenerationConfig.CreateForPreset(preset, seed: 4242);
                LevelConfig level = _generator.GenerateLevel(cfg);

                Assert.IsNotNull(level, $"Failed to generate {preset}");
                Assert.IsTrue(LevelValidator.Validate(level, out string err), $"{preset} invalid: {err}");
            }
        }

        [Test]
        public void Case2_Generates5ProgressionLevels_AllPassValidator()
        {
            List<LevelConfig> levels = _generator.GenerateProgressionLevels(5, baseSeed: 1000);
            Assert.AreEqual(5, levels.Count);

            for (int i = 0; i < levels.Count; i++)
            {
                Assert.IsTrue(LevelValidator.Validate(levels[i], out string err), $"Level {i + 1} invalid: {err}");
                Assert.AreEqual(i + 1, levels[i].LevelIndex);
            }
        }

        [Test]
        public void Case3_DeterministicSeed_ProducesIdenticalLevelsForSameSeed()
        {
            LevelGenerationConfig cfgA = LevelGenerationConfig.CreateForPreset(DifficultyPreset.Medium, seed: 7777);
            LevelGenerationConfig cfgB = LevelGenerationConfig.CreateForPreset(DifficultyPreset.Medium, seed: 7777);
            LevelGenerationConfig cfgC = LevelGenerationConfig.CreateForPreset(DifficultyPreset.Medium, seed: 8888);

            LevelConfig levelA = _generator.GenerateLevel(cfgA);
            LevelConfig levelB = _generator.GenerateLevel(cfgB);
            LevelConfig levelC = _generator.GenerateLevel(cfgC);

            Assert.AreEqual(levelA.Boxes.Count, levelB.Boxes.Count);
            for (int i = 0; i < levelA.Boxes.Count; i++)
            {
                Assert.AreEqual(levelA.Boxes[i].originGridPos, levelB.Boxes[i].originGridPos);
                Assert.AreEqual(levelA.Boxes[i].colorType, levelB.Boxes[i].colorType);
                Assert.AreEqual(levelA.Boxes[i].initialWater, levelB.Boxes[i].initialWater);
            }

            bool anyDiff = false;
            for (int i = 0; i < Mathf.Min(levelA.Boxes.Count, levelC.Boxes.Count); i++)
            {
                if (levelA.Boxes[i].originGridPos != levelC.Boxes[i].originGridPos)
                {
                    anyDiff = true;
                    break;
                }
            }
            Assert.IsTrue(anyDiff);
        }

        [Test]
        public void Case4_VerificationStatus_UnverifiedByDefault_AndRetriesOnMockUnsolvable()
        {
            LevelGenerationConfig cfg = LevelGenerationConfig.CreateForPreset(DifficultyPreset.Easy, seed: 1234);
            cfg.maxSolvabilityRetries = 3;

            LevelConfig unverified = _generator.GenerateLevel(cfg, solvabilityChecker: null);
            Assert.AreEqual(LevelVerificationStatus.Unverified, unverified.VerificationStatus);

            var mockFail = new MockSolvabilityChecker(false);
            LevelConfig unsolvable = _generator.GenerateLevel(cfg, mockFail);
            Assert.AreEqual(3, mockFail.CallCount);
            Assert.AreEqual(LevelVerificationStatus.Unsolvable, unsolvable.VerificationStatus);
        }
    }
}
