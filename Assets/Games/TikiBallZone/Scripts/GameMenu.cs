using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Pengatur menu pause, resume, restart, dan keluar (objek GameMenu di Hierarchy).
    /// </summary>
    public class GameMenu : MonoBehaviour
    {
        public GameManager gameManager;

        void Awake()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                TogglePause();
        }

        public void TogglePause()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null) gameManager.TogglePause();
        }

        public void ResumeGame()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null) gameManager.ResumeGame();
        }

        public void RestartGame()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null) gameManager.RestartGame();
        }

        public void QuitGame()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager != null) gameManager.QuitGame();
        }
    }
}
