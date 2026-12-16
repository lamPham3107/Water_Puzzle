using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace WaterPuzzle.Box
{
    /// <summary>
    /// Hiển thị HUD: Text Level hiện tại, nút Reset màn chơi và nút Chơi lại từ đầu (Level 1).
    /// Tự động tạo UI trên Canvas nếu chưa gắn sẵn trong Inspector.
    /// </summary>
    public class GameHUDController : MonoBehaviour
    {
        [Header("Tham chiếu hệ thống")]
        [SerializeField] private LevelLoader levelLoader;

        [Header("UI (kéo thả từ Scene)")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Button resetLevelButton;

        private void Awake()
        {
            if (levelLoader == null)
            {
                levelLoader = FindFirstObjectByType<LevelLoader>();
            }
        }

        private void OnEnable()
        {
            if (levelLoader != null)
            {
                levelLoader.OnLevelLoaded += UpdateLevelText;
                UpdateLevelText(levelLoader.CurrentLevelIndex);
            }

            if (resetLevelButton != null)
            {
                resetLevelButton.onClick.AddListener(HandleResetLevelClicked);
            }
        }

        private void OnDisable()
        {
            if (levelLoader != null)
            {
                levelLoader.OnLevelLoaded -= UpdateLevelText;
            }

            if (resetLevelButton != null)
            {
                resetLevelButton.onClick.RemoveListener(HandleResetLevelClicked);
            }
        }

        private void UpdateLevelText(int levelIndex)
        {
            if (levelText != null)
            {
                levelText.text = $"Level {levelIndex}";
            }
        }

        private void HandleResetLevelClicked()
        {
            if (levelLoader != null)
            {
                levelLoader.RestartLevel();
            }
        }
    }
}
