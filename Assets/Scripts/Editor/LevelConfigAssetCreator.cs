#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using WaterPuzzle.Box;
using WaterPuzzle.Shape;

namespace WaterPuzzle.EditorTools
{
    public static class LevelConfigAssetCreator
    {
        [MenuItem("WaterPuzzle/Create HUD In Scene")]
        public static void CreateHUDInScene()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[WaterPuzzle] Không tìm thấy Canvas trong Scene.");
                return;
            }

            var hudGo = new GameObject("GameHUD", typeof(RectTransform));
            hudGo.transform.SetParent(canvas.transform, false);
            var hudRect = hudGo.GetComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0f, 1f);
            hudRect.anchorMax = new Vector2(1f, 1f);
            hudRect.pivot = new Vector2(0.5f, 1f);
            hudRect.anchoredPosition = new Vector2(0f, -20f);
            hudRect.sizeDelta = new Vector2(0f, 80f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var txtGo = new GameObject("LevelText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            txtGo.transform.SetParent(hudGo.transform, false);
            var txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.anchorMin = new Vector2(0.5f, 0.5f);
            txtRect.anchorMax = new Vector2(0.5f, 0.5f);
            txtRect.sizeDelta = new Vector2(220f, 60f);
            var levelText = txtGo.GetComponent<TMPro.TextMeshProUGUI>();
            levelText.fontSize = 32;
            levelText.fontStyle = TMPro.FontStyles.Bold;
            levelText.alignment = TMPro.TextAlignmentOptions.Center;
            levelText.color = Color.white;
            levelText.text = "Level 1";

            var btnGo = new GameObject("ReplayButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            btnGo.transform.SetParent(hudGo.transform, false);
            var btnRect = btnGo.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(1f, 0.5f);
            btnRect.anchorMax = new Vector2(1f, 0.5f);
            btnRect.anchoredPosition = new Vector2(-90f, 0f);
            btnRect.sizeDelta = new Vector2(140f, 54f);
            btnGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.15f, 0.22f, 0.36f, 0.9f);

            var btnTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            var btnTxtRect = btnTxtGo.GetComponent<RectTransform>();
            btnTxtRect.anchorMin = Vector2.zero;
            btnTxtRect.anchorMax = Vector2.one;
            btnTxtRect.offsetMin = Vector2.zero;
            btnTxtRect.offsetMax = Vector2.zero;
            var btnTxt = btnTxtGo.GetComponent<TMPro.TextMeshProUGUI>();
            btnTxt.fontSize = 24;
            btnTxt.alignment = TMPro.TextAlignmentOptions.Center;
            btnTxt.color = Color.white;
            btnTxt.text = "Replay";

            var hudController = Object.FindFirstObjectByType<GameHUDController>();
            if (hudController == null)
            {
                var loader = Object.FindFirstObjectByType<LevelLoader>();
                hudController = (loader != null ? loader.gameObject : canvas.gameObject).AddComponent<GameHUDController>();
            }

            var so = new SerializedObject(hudController);
            so.FindProperty("levelText").objectReferenceValue = levelText;
            so.FindProperty("resetLevelButton").objectReferenceValue = btnGo.GetComponent<UnityEngine.UI.Button>();
            so.ApplyModifiedProperties();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Debug.Log("[WaterPuzzle] Đã tạo GameHUD (LevelText + ReplayButton) trong Scene và gán vào GameHUDController.");
        }

        [MenuItem("WaterPuzzle/Clear PlayerPrefs")]
        public static void ClearAllPlayerPrefs()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[WaterPuzzle] Đã xóa toàn bộ PlayerPrefs.");
        }

        [MenuItem("WaterPuzzle/Create 5 Level Configs")]
        public static void Create5LevelConfigs()
        {
            const string folderPath = "Assets/LevelConfigs";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            var tempGo = new GameObject("TempLevelGenerator");
            try
            {
                var generator = tempGo.AddComponent<LevelGenerator>();

                for (int i = 1; i <= 5; i++)
                {
                    LevelConfig level = LevelConfig.CreateExactLevel(i);
                    if (level != null)
                    {
                        SaveAsset(level, $"{folderPath}/Level_{i}.asset");
                    }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[LevelConfigAssetCreator] Đã tạo xong 5 LevelConfig tại Assets/LevelConfigs/ (Level_1..Level_5).");
            }
            finally
            {
                Object.DestroyImmediate(tempGo);
            }
        }

        private static void SaveAsset(LevelConfig asset, string path)
        {
            LevelConfig existing = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                EditorUtility.SetDirty(existing);
                AttachSubShapes(existing, path);
                Object.DestroyImmediate(asset);
            }
            else
            {
                AssetDatabase.CreateAsset(asset, path);
                AttachSubShapes(asset, path);
            }
        }

        private static void AttachSubShapes(LevelConfig level, string path)
        {
            if (level == null || level.Boxes == null) return;
            var added = new System.Collections.Generic.HashSet<ShapeData>();
            for (int i = 0; i < level.Boxes.Count; i++)
            {
                ShapeData shape = level.Boxes[i].shapeData;
                if (shape != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(shape)) && added.Add(shape))
                {
                    shape.name = $"Shape_{i}";
                    AssetDatabase.AddObjectToAsset(shape, path);
                }
            }
        }
    }
}
#endif
