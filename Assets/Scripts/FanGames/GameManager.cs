using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; 

public class GameManager : MonoBehaviour
{
    [Header("Ustawienia Czasu")]
    public float levelTime = 30f; // Zmieniono na 30 sekund
    public TextMeshProUGUI timerText; 

    [Header("Ustawienia Punktów")]
    public TextMeshProUGUI scoreText; // TUTAJ przeciągniesz swój ScoreText w Unity
    private int score = 0;

    [Header("Panele")]
    public GameObject gameOverUI;
    public GameObject levelCompleteUI;

    private bool isGameActive = true;

    // Ta funkcja uruchamia się RAZ, w momencie włączenia gry
    void Start()
    {
        Time.timeScale = 1; // Upewniamy się, że czas płynie
        
        // Zamykamy panele na start, żeby nie zasłaniały gry
        if (gameOverUI != null) 
            gameOverUI.SetActive(false);
            
        if (levelCompleteUI != null) 
            levelCompleteUI.SetActive(false);

        // Resetowanie punktów na start
        score = 0;
        UpdateScoreText();

        isGameActive = true;
    }

    void Update()
    {
        if (isGameActive)
        {
            levelTime -= Time.deltaTime;

            if (timerText != null)
            {
                // DODANO TEKST PRZED LICZNIKIEM
                timerText.text = "Time: " + Mathf.Round(levelTime).ToString();
            }

            if (levelTime <= 0)
            {
                levelTime = 0;
                LevelComplete(); // Wygrana, gdy czas dojdzie do zera
            }
        }
    }

    // TĘ FUNKCJĘ BĘDZIEMY WYWOŁYWAĆ, ŻEBY DODAĆ PUNKT
    public void AddScore()
    {
        if (isGameActive)
        {
            score++;
            UpdateScoreText();
        }
    }

    // Pomocnicza funkcja aktualizująca tekst w edytorze
    void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }
    }

    public void LevelComplete()
    {
        isGameActive = false; 
        if (levelCompleteUI != null)
        {
            levelCompleteUI.SetActive(true); // Włącza ekran VICTORY
            Time.timeScale = 0; 
        }
    }

    public void GameOver()
    {
        isGameActive = false;
        if (gameOverUI != null)
        {
            gameOverUI.SetActive(true); // Włącza ekran GAME OVER
            Time.timeScale = 0;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    public void GoToMenu()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenu"); // Ładuje scenę menu głównego
    }

    public void QuitGame()
    {
        Debug.Log("Zamykanie gry..."); 
        Application.Quit(); 
    }
}