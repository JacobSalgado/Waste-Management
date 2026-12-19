using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Pause : MonoBehaviour
{
    public static bool GameIsPaused = false;

    public InputAction pauseButton;

    [Header("Menu stuff")]
    [SerializeField] private GameObject pauseMenuUI;
    [SerializeField] private GameObject controlsUI;
    [SerializeField] private GameObject facilityGuideUI;

    private string startMenuScene = "Menu";

    private void Awake()
    {
        pauseButton.Enable();
    }

    private void Update()
    {
        if (pauseButton.triggered)
        {
            Debug.Log("Escape Key being pressed!");
            if (GameIsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void ResumeGame()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        GameIsPaused = false;
    }

    private void PauseGame()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;
    }

    public void LoadControlsMenu()
    {
        Debug.Log("LOADING MENU...");
        controlsUI.SetActive(true);
        pauseMenuUI.SetActive(false);
    }

    public void LoadGuideMenu()
    {
        facilityGuideUI.SetActive(true);
        pauseMenuUI.SetActive(false);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(startMenuScene);
    }

    public void PauseBackButton()
    {
        pauseMenuUI.SetActive(true);
        facilityGuideUI.SetActive(false);
        controlsUI.SetActive(false);
    }
}
