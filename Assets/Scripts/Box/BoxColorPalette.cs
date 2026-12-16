using System;
using System.Collections.Generic;
using UnityEngine;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Các màu sắc hỗ trợ cho Box và nước trong game.
    /// </summary>
    public enum BoxColorType
    {
        Blue = 0,
        Red = 1,
        Green = 2,
        Yellow = 3,
        Purple = 4,
        Orange = 5,
        Cyan = 6,
        Pink = 7
    }

    /// <summary>
    /// Cấu hình cặp màu khung Box và màu nước tương ứng với một BoxColorType.
    /// </summary>
    [Serializable]
    public struct BoxColorEntry
    {
        public BoxColorType colorType;
        public Color frameColor;
        public Color waterColor;
    }

    /// <summary>
    /// ScriptableObject lưu bảng màu cho toàn bộ các loại Box.
    /// Tạo qua menu: Create -> Puzzle -> Box -> Color Palette.
    /// </summary>
    [CreateAssetMenu(fileName = "BoxColorPalette", menuName = "Puzzle/Box/Color Palette")]
    public class BoxColorPalette : ScriptableObject
    {
        [SerializeField] private List<BoxColorEntry> entries = new List<BoxColorEntry>
        {
            new BoxColorEntry
            {
                colorType = BoxColorType.Blue,
                frameColor = new Color(0.18f, 0.36f, 0.62f, 1f),
                waterColor = new Color(0.24f, 0.64f, 0.98f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Red,
                frameColor = new Color(0.62f, 0.20f, 0.22f, 1f),
                waterColor = new Color(0.95f, 0.33f, 0.36f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Green,
                frameColor = new Color(0.18f, 0.52f, 0.32f, 1f),
                waterColor = new Color(0.28f, 0.84f, 0.52f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Yellow,
                frameColor = new Color(0.64f, 0.50f, 0.14f, 1f),
                waterColor = new Color(0.98f, 0.82f, 0.24f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Purple,
                frameColor = new Color(0.42f, 0.22f, 0.58f, 1f),
                waterColor = new Color(0.68f, 0.42f, 0.96f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Orange,
                frameColor = new Color(0.64f, 0.34f, 0.14f, 1f),
                waterColor = new Color(0.98f, 0.56f, 0.22f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Cyan,
                frameColor = new Color(0.14f, 0.50f, 0.56f, 1f),
                waterColor = new Color(0.22f, 0.86f, 0.92f, 1f)
            },
            new BoxColorEntry
            {
                colorType = BoxColorType.Pink,
                frameColor = new Color(0.60f, 0.24f, 0.44f, 1f),
                waterColor = new Color(0.96f, 0.44f, 0.72f, 1f)
            }
        };

        /// <summary>
        /// Lấy màu khung và màu nước theo BoxColorType; fallback về màu mặc định nếu chưa cấu hình.
        /// </summary>
        public void GetColors(BoxColorType colorType, out Color frameColor, out Color waterColor)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].colorType == colorType)
                {
                    frameColor = entries[i].frameColor;
                    waterColor = entries[i].waterColor;
                    return;
                }
            }

            GetDefaultColors(colorType, out frameColor, out waterColor);
        }

        /// <summary>
        /// Trả về bảng màu mặc định khi chưa gán BoxColorPalette asset.
        /// </summary>
        public static void GetDefaultColors(BoxColorType colorType, out Color frameColor, out Color waterColor)
        {
            switch (colorType)
            {
                case BoxColorType.Red:
                    frameColor = new Color(0.62f, 0.20f, 0.22f, 1f);
                    waterColor = new Color(0.95f, 0.33f, 0.36f, 1f);
                    break;
                case BoxColorType.Green:
                    frameColor = new Color(0.18f, 0.52f, 0.32f, 1f);
                    waterColor = new Color(0.28f, 0.84f, 0.52f, 1f);
                    break;
                case BoxColorType.Yellow:
                    frameColor = new Color(0.64f, 0.50f, 0.14f, 1f);
                    waterColor = new Color(0.98f, 0.82f, 0.24f, 1f);
                    break;
                case BoxColorType.Purple:
                    frameColor = new Color(0.42f, 0.22f, 0.58f, 1f);
                    waterColor = new Color(0.68f, 0.42f, 0.96f, 1f);
                    break;
                case BoxColorType.Orange:
                    frameColor = new Color(0.64f, 0.34f, 0.14f, 1f);
                    waterColor = new Color(0.98f, 0.56f, 0.22f, 1f);
                    break;
                case BoxColorType.Cyan:
                    frameColor = new Color(0.14f, 0.50f, 0.56f, 1f);
                    waterColor = new Color(0.22f, 0.86f, 0.92f, 1f);
                    break;
                case BoxColorType.Pink:
                    frameColor = new Color(0.60f, 0.24f, 0.44f, 1f);
                    waterColor = new Color(0.96f, 0.44f, 0.72f, 1f);
                    break;
                default:
                    frameColor = new Color(0.18f, 0.36f, 0.62f, 1f);
                    waterColor = new Color(0.24f, 0.64f, 0.98f, 1f);
                    break;
            }
        }
    }
}
