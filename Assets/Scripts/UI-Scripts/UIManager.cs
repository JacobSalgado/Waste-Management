using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using RangeAttribute = UnityEngine.RangeAttribute;

public class UIManager : MonoBehaviour
{
    [Header("Welcome Screen")]
    [SerializeField] private GameObject welcomePanel;
    [SerializeField] private GameObject directionsPanel;

    [Header("")]
    [SerializeField] private Button nextButtonToDirections;

    [Header("Gameplay UI")]
    [SerializeField] private Camera mapCamera;
    [SerializeField] private GameObject gameUI;
    [SerializeField] private RectTransform leftPanel;
    [SerializeField] private RectTransform topBar;
    [SerializeField] private GameObject statsPanel;
    public TextMeshProUGUI moneyEarnedText;
    public TextMeshProUGUI performanceText;
    [SerializeField] private GameObject gameOverPanel;
    public TextMeshProUGUI gameOverText;


    [Header("Share of the screen used by the UI")]
    [SerializeField, Range(0f, 0.5f)] private float leftWidth = 0.25f;
    [SerializeField, Range(0f, 0.5f)] private float topHeight = 0.1f;

    private void Awake()
    {
        welcomePanel.SetActive(true);
        gameUI.SetActive(false);

        Time.timeScale = 0f;
    }

    public void ContinueToDirections()
    {
        welcomePanel.SetActive(false);
        directionsPanel.SetActive(true);
    }

    /// <summary>
    /// Entering the game screen with all the proper UI and gameplay
    /// </summary>
    public void ContinueToGame()
    {
        ApplyLayout();
        directionsPanel.SetActive(false);
        gameUI.SetActive(true);
        Time.timeScale = 1f;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //nextButtonToDirections.onClick.AddListener(ContinueToDirections);
    }


    void StartGame()
    {
        
    }

    [ContextMenu("Apply Layout")]
    private void ApplyLayout()
    {
        // map gets whatever the UI doesn't use.
        mapCamera.rect = new Rect(leftWidth, 0f, 1f - leftWidth, 1f - topHeight);

        Stretch(leftPanel, new Vector2(0f, 0f), new Vector2(leftWidth, 1f));
        Stretch(topBar, new Vector2(leftWidth, 1f - topHeight), new Vector2(1f, 1f));
    }

    private static void Stretch(RectTransform target, Vector2 min, Vector2 max)
    {
        target.anchorMin = min;
        target.anchorMax = max;
        target.offsetMin = Vector2.zero;
        target.offsetMax = Vector2.zero;
    }
    public void OpenStats()
    {
        statsPanel.SetActive(true);
    }

    public void CloseStats()
    {
        statsPanel.SetActive(false);
    }
    public void OpenGameOver()
    {
        gameOverPanel.SetActive(true);
    }
    public void CloseGameOver()
    {
        gameOverPanel.SetActive(false);
    }
}
