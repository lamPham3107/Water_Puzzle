using System.Collections.Generic;
using UnityEngine;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Kiểm tra nghiêm ngặt tính hợp lệ của LevelConfig:
    /// biên Board, không chồng lấn cell, cân bằng nước theo từng màu, và không tự chuyển nước ngay lúc spawn.
    /// </summary>
    public static class LevelValidator
    {
        public static bool Validate(LevelConfig level, out string error)
        {
            if (level == null)
            {
                error = "LevelConfig is null.";
                return false;
            }

            int width = level.BoardColumns;
            int height = level.BoardRows;
            IReadOnlyList<BoxSpawnConfig> boxes = level.Boxes;
            if (boxes == null || boxes.Count == 0)
            {
                error = "Level has no boxes.";
                return false;
            }

            var occupiedCells = new HashSet<Vector2Int>();
            var boxCellsList = new List<List<Vector2Int>>(boxes.Count);
            var waterSumByColor = new Dictionary<BoxColorType, int>();
            var capacitySumByColor = new Dictionary<BoxColorType, int>();

            for (int i = 0; i < boxes.Count; i++)
            {
                BoxSpawnConfig box = boxes[i];
                if (box.capacity <= 0)
                {
                    error = $"Box {i} has invalid capacity ({box.capacity}).";
                    return false;
                }

                if (box.boxType == BoxType.WaterBox && (box.initialWater <= 0 || box.initialWater > box.capacity))
                {
                    error = $"WaterBox {i} has invalid initialWater ({box.initialWater}/{box.capacity}).";
                    return false;
                }

                if (box.boxType == BoxType.EmptyBox && box.initialWater != 0)
                {
                    error = $"EmptyBox {i} must have initialWater == 0.";
                    return false;
                }

                List<Vector2Int> cells = GetBoxBoardCells(box);
                if (cells.Count == 0)
                {
                    error = $"Box {i} has no cells.";
                    return false;
                }

                for (int c = 0; c < cells.Count; c++)
                {
                    Vector2Int cell = cells[c];
                    if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height)
                    {
                        error = $"Box {i} cell {cell} is out of board bounds ({width}x{height}).";
                        return false;
                    }

                    if (!occupiedCells.Add(cell))
                    {
                        error = $"Box {i} overlaps another box at {cell}.";
                        return false;
                    }
                }

                boxCellsList.Add(cells);

                if (box.boxType == BoxType.WaterBox)
                {
                    waterSumByColor.TryGetValue(box.colorType, out int cur);
                    waterSumByColor[box.colorType] = cur + box.initialWater;
                }
                else
                {
                    capacitySumByColor.TryGetValue(box.colorType, out int cur);
                    capacitySumByColor[box.colorType] = cur + box.capacity;
                }
            }

            // Kiểm tra bảo toàn nước theo từng màu
            foreach (var kvp in waterSumByColor)
            {
                capacitySumByColor.TryGetValue(kvp.Key, out int capSum);
                if (kvp.Value != capSum)
                {
                    error = $"Color {kvp.Key} water ({kvp.Value}) != empty capacity ({capSum}).";
                    return false;
                }
            }

            // Kiểm tra mỗi WaterBox có ít nhất 1 EmptyBox cùng màu đủ sức chứa & không tiếp giáp ngay lúc spawn
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].boxType != BoxType.WaterBox)
                {
                    continue;
                }

                bool hasFitTarget = false;
                for (int j = 0; j < boxes.Count; j++)
                {
                    if (boxes[j].boxType != BoxType.EmptyBox || boxes[j].colorType != boxes[i].colorType)
                    {
                        continue;
                    }

                    if (boxes[j].capacity >= boxes[i].initialWater)
                    {
                        hasFitTarget = true;
                        if (AreCellListsEdgeAdjacent(boxCellsList[i], boxCellsList[j]))
                        {
                            error = $"WaterBox {i} and EmptyBox {j} of color {boxes[i].colorType} are adjacent at spawn.";
                            return false;
                        }
                    }
                }

                if (!hasFitTarget)
                {
                    error = $"WaterBox {i} has no same-color EmptyBox with capacity >= {boxes[i].initialWater}.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        private static List<Vector2Int> GetBoxBoardCells(BoxSpawnConfig box)
        {
            var result = new List<Vector2Int>();
            if (box.shapeData != null)
            {
                List<Vector2Int> rel = box.shapeData.GetRotatedCells(box.rotation, true);
                for (int i = 0; i < rel.Count; i++)
                {
                    result.Add(box.originGridPos + rel[i]);
                }
            }
            else
            {
                int w = Mathf.Max(1, box.fallbackBoxSize.x);
                int h = Mathf.Max(1, box.fallbackBoxSize.y);
                for (int x = 0; x < w; x++)
                {
                    for (int y = 0; y < h; y++)
                    {
                        result.Add(box.originGridPos + new Vector2Int(x, y));
                    }
                }
            }

            return result;
        }

        private static bool AreCellListsEdgeAdjacent(List<Vector2Int> cellsA, List<Vector2Int> cellsB)
        {
            for (int i = 0; i < cellsA.Count; i++)
            {
                Vector2Int a = cellsA[i];
                for (int j = 0; j < cellsB.Count; j++)
                {
                    Vector2Int b = cellsB[j];
                    int manhattan = Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
                    if (manhattan == 1)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
