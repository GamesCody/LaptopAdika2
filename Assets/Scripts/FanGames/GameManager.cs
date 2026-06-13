using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Ustawienia Czasu")]
    public bool useTimeLimit = false;
    public float levelTime = 30f;
    public TextMeshProUGUI timerText;

    [Header("Ustawienia Punktow")]
    public TextMeshProUGUI scoreText;
    private int score;

    [Header("Panele")]
    public GameObject gameOverUI;
    public GameObject levelCompleteUI;

    [Header("Nagroda Za Smierc")]
    [SerializeField] private float deathReturnDelaySeconds = 1.5f;

    private bool isGameActive = true;
    private GameObject rewardPopupRoot;
    private Image rewardCoinImage;
    private TextMeshProUGUI rewardValueText;

    private void Start()
    {
        Time.timeScale = 1f;

        if (gameOverUI != null)
            gameOverUI.SetActive(false);

        if (levelCompleteUI != null)
            levelCompleteUI.SetActive(false);

        score = 0;
        UpdateScoreText();
        isGameActive = true;

        if (timerText != null && !useTimeLimit)
            timerText.text = "Time: --";
    }

    private void Update()
    {
        if (!isGameActive)
            return;

        if (!useTimeLimit)
            return;

        levelTime -= Time.deltaTime;

        if (timerText != null)
            timerText.text = "Time: " + Mathf.Round(levelTime).ToString();

        if (levelTime > 0f)
            return;

        levelTime = 0f;
        LevelComplete();
    }

    public void AddScore()
    {
        if (!isGameActive)
            return;

        score++;
        UpdateScoreText();
    }

    public void LevelComplete()
    {
        isGameActive = false;

        if (levelCompleteUI != null)
            levelCompleteUI.SetActive(true);

        Time.timeScale = 0f;
    }

    public void GameOver()
    {
        isGameActive = false;

        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            StartCoroutine(HandleDeathReturnCoroutine());
            return;
        }

        if (gameOverUI != null)
            gameOverUI.SetActive(true);

        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            DoorMinigameSceneSystem.RestartCurrentMinigame();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;

        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            DoorMinigameSceneSystem.CompleteMinigameAndReturn();
            return;
        }

        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            Time.timeScale = 1f;
            DoorMinigameSceneSystem.CompleteMinigameAndReturn();
            return;
        }

        Debug.Log("Zamykanie gry...");
        Application.Quit();
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + score;
    }

    private System.Collections.IEnumerator HandleDeathReturnCoroutine()
    {
        Time.timeScale = 1f;

        int rewardAmount = Mathf.Max(0, score / 10);
        if (rewardAmount > 0)
            CoffeAutomat.AddMoney(rewardAmount);

        ShowDeathRewardPopup(rewardAmount);
        yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, deathReturnDelaySeconds));

        if (rewardPopupRoot != null)
            rewardPopupRoot.SetActive(false);

        DoorMinigameSceneSystem.CompleteMinigameAndReturn();
    }

    private void ShowDeathRewardPopup(int rewardAmount)
    {
        EnsureRewardPopupExists();
        if (rewardPopupRoot == null || rewardValueText == null)
            return;

        Sprite coinSprite = CoffeAutomat.GetCoinSprite();
        if (rewardCoinImage != null)
        {
            rewardCoinImage.sprite = coinSprite;
            rewardCoinImage.enabled = coinSprite != null;
        }

        rewardValueText.text = $"+ {rewardAmount}";
        rewardPopupRoot.SetActive(true);
    }

    private void EnsureRewardPopupExists()
    {
        if (rewardPopupRoot != null)
            return;

        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
            return;

        rewardPopupRoot = new GameObject("DeathRewardPopup", typeof(RectTransform), typeof(Image));
        rewardPopupRoot.transform.SetParent(canvas.transform, false);

        Image background = rewardPopupRoot.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.55f);

        RectTransform rootRect = rewardPopupRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(280f, 90f);
        rootRect.anchoredPosition = Vector2.zero;

        GameObject coinObject = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        coinObject.transform.SetParent(rewardPopupRoot.transform, false);
        rewardCoinImage = coinObject.GetComponent<Image>();
        rewardCoinImage.preserveAspect = true;

        RectTransform coinRect = coinObject.GetComponent<RectTransform>();
        coinRect.anchorMin = new Vector2(0f, 0.5f);
        coinRect.anchorMax = new Vector2(0f, 0.5f);
        coinRect.pivot = new Vector2(0f, 0.5f);
        coinRect.sizeDelta = new Vector2(42f, 42f);
        coinRect.anchoredPosition = new Vector2(36f, 0f);

        GameObject textObject = new GameObject("RewardText", typeof(RectTransform));
        textObject.transform.SetParent(rewardPopupRoot.transform, false);
        rewardValueText = textObject.AddComponent<TextMeshProUGUI>();
        rewardValueText.fontSize = 34f;
        rewardValueText.fontStyle = FontStyles.Bold;
        rewardValueText.alignment = TextAlignmentOptions.MidlineLeft;
        rewardValueText.color = Color.white;

        RectTransform textRect = rewardValueText.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0.5f);
        textRect.anchorMax = new Vector2(1f, 0.5f);
        textRect.pivot = new Vector2(0f, 0.5f);
        textRect.sizeDelta = new Vector2(-100f, 50f);
        textRect.anchoredPosition = new Vector2(88f, 0f);

        rewardPopupRoot.SetActive(false);
    }
}
