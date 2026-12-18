using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public enum LetterGrade
{
    F,
    D,
    C,
    B,
    A
}
public class GameManager : MonoBehaviour
{
    public static GameManager Instance{get; private set; }

    [Header("Economy")]
    [SerializeField] private int playerMoney = 0;
    [SerializeField] private int currentEarnings = 0;
    public int PlayerMoney => playerMoney;

    [Header("Scoring")]
    [SerializeField] private int correctDeliveryReward = 100;
    [SerializeField] private int incorrectDeliveryPenalty = 50;
    [SerializeField] private int currentScore = 0;
    public int CurrentScore => currentScore;

    [Header("Shift Management")]
    public float shiftDuration = 300f;
    [SerializeField] private float shiftTimeRemaining;
    public float ShiftTimeRemaining => shiftTimeRemaining;

    public float minutes;
    public float seconds;
    private bool isShiftActive = false;
    public bool IsShiftActive => isShiftActive;

    public int currentShift = 0;

    private bool isGameOver = false;

    [Header("UI References")]

    public UIManager uiManager;

    [Header("Statistics")]
    private int totalEarnings = 0;
    private int highestScore = 0;



    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    private void Start()
    {
        //StartShift();
    }

    private void Update()
    {
        if (isShiftActive)
        {
            shiftTimeRemaining = Mathf.Max(0f, shiftTimeRemaining - Time.deltaTime);
            minutes = Mathf.FloorToInt(shiftTimeRemaining / 60);
            seconds = Mathf.FloorToInt(shiftTimeRemaining % 60);

            if (shiftTimeRemaining <= 0)
            {
                EndShift();
            }
        }
    }

    private void AdvanceShift()
    {
        currentShift++;
        shiftTimeRemaining = shiftDuration;
        isShiftActive = true;
        currentScore = 0;
        WasteManager.Instance.CalculateSpawnInterval();

        Debug.Log($"Shift {currentShift} started. Duration: {shiftDuration} seconds.");
    }

    public void StartShift()
    {
        if(isGameOver)
        {
            Debug.Log("Cannot start a new shift. The game is over.");
            return;
        }

        if(!isShiftActive)
        {
            AdvanceShift();
        }
    }

    public void EndShift()
    {
        if(isShiftActive)
        {
            isShiftActive = false;
            Debug.Log($"Shift {currentShift} ended.");
            GetHighScore();
            if(GetLetterGrade() == LetterGrade.F)
            {
                WasteManager.Instance.wasteList.Clear();
                uiManager.OpenGameOver();
                uiManager.gameOverText.text = $"Game Over!\nHighest Shift {currentShift}\n High Score: {highestScore}\nFinal Score: {currentScore}\n Total Money Earned: ${totalEarnings}";
                return;
            }
            else
            {
                WasteManager.Instance.wasteList.Clear();
                uiManager.OpenStats();
                uiManager.performanceText.text = $"Shift {currentShift} Performance:\nScore: {currentScore}\nGrade: {GetLetterGrade()}";
                GeneratePayCheck();
                playerMoney += currentEarnings;
                uiManager.moneyEarnedText.text = $"Money Earned: ${currentEarnings}\nTotal Money: ${playerMoney}";
            }
        }
    }

    public bool TrySpendMoney(int amount)
    {
        if(playerMoney >= amount)
        {
            playerMoney -= amount;
            return true;
        }
        return false;
    }

    public void AddMoney(int amount)
    {
        playerMoney += amount;
    }

    public void ProcessDeliveryResult(bool isCorrect)
    {
        if (isCorrect)
        {
            currentScore += correctDeliveryReward;
            Debug.Log($"Correct delivery! Score increased by {correctDeliveryReward}. Current Score: {CurrentScore}");
        }
        else
        {
            currentScore -= incorrectDeliveryPenalty;
            Debug.Log($"Incorrect delivery! Score decreased by {incorrectDeliveryPenalty}. Current Score: {CurrentScore}");
        }
    }

    public LetterGrade GetLetterGrade()
    {
        if (CurrentScore >= 400)
            return LetterGrade.A;
        else if (CurrentScore >= 300)
            return LetterGrade.B;
        else if (CurrentScore >= 200)
            return LetterGrade.C;
        else if (CurrentScore >= 100)
            return LetterGrade.D;
        else
            return LetterGrade.F;
    }

    public void GeneratePayCheck()
    {
        switch (GetLetterGrade())
        {
            case LetterGrade.A:
                currentEarnings = 10000;
                totalEarnings += currentEarnings;
                break;
            case LetterGrade.B:
                currentEarnings = 8500;
                totalEarnings += currentEarnings;
                break;
            case LetterGrade.C:
                currentEarnings = 5000;
                totalEarnings += currentEarnings;
                break;
            case LetterGrade.D:
                currentEarnings = 2500;
                totalEarnings += currentEarnings;
                break;
            case LetterGrade.F:
                currentEarnings = 0;
                totalEarnings += currentEarnings;
                break;
        }
    }
    public void ResetGame()
    {
        playerMoney = 0;
        currentScore = 0;
        currentShift = 0;
        isGameOver = false;
        uiManager.CloseGameOver();
        AdvanceShift();
    }
    public void GetHighScore()
    {
        if(currentScore > highestScore)
        {
            highestScore = currentScore;
            Debug.Log($"New high score: {highestScore}");
        }
    }

    private void TriggerGameOver()
    {
        isGameOver = true;
        Debug.Log("Game Over");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void DecreaseScore(int amount)
    {
        currentScore -= amount;
        if(currentScore < 0)
        {
            currentScore = 0;
        }
    }

}
