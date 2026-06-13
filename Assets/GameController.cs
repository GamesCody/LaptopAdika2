using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameController : MonoBehaviour
{
    [Header("Legacy UI")]
    public GameObject gameOverCanvas;
    public TMP_Text timerText;

    [Header("Powrot Po Smierci")]
    [SerializeField] private float returnDelaySeconds = 1.5f;

    private GameObject rewardPopupRoot;
    private Image rewardCoinImage;
    private TextMeshProUGUI rewardValueText;

    private void Awake()
    {
        CrabMiniGamePlayerController.OnPlayerDied += HandlePlayerDied;

        if (gameOverCanvas != null)
            gameOverCanvas.SetActive(false);
    }

    private void OnDestroy()
    {
        CrabMiniGamePlayerController.OnPlayerDied -= HandlePlayerDied;
    }

    private void HandlePlayerDied()
    {
        StartCoroutine(HandleDeathSequenceCoroutine());
    }

    private IEnumerator HandleDeathSequenceCoroutine()
    {
        if (gameOverCanvas != null)
            gameOverCanvas.SetActive(false);

        float survivedSeconds = Time.timeSinceLevelLoad;
        int rewardAmount = Mathf.Max(0, Mathf.FloorToInt(survivedSeconds / 5f));

        if (rewardAmount > 0)
            CoffeAutomat.AddMoney(rewardAmount);

        ShowRewardPopup(rewardAmount);
        yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, returnDelaySeconds));

        if (rewardPopupRoot != null)
            rewardPopupRoot.SetActive(false);

        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            DoorMinigameSceneSystem.CompleteMinigameAndReturn();
            yield break;
        }

        SceneManager.LoadScene("Game");
    }

    private void ShowRewardPopup(int rewardAmount)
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

        rewardPopupRoot = new GameObject("CrabDeathRewardPopup", typeof(RectTransform), typeof(Image));
        rewardPopupRoot.transform.SetParent(canvas.transform, false);

        Image background = rewardPopupRoot.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.58f);

        RectTransform rootRect = rewardPopupRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(300f, 96f);
        rootRect.anchoredPosition = Vector2.zero;

        GameObject coinObject = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        coinObject.transform.SetParent(rewardPopupRoot.transform, false);
        rewardCoinImage = coinObject.GetComponent<Image>();
        rewardCoinImage.preserveAspect = true;

        RectTransform coinRect = coinObject.GetComponent<RectTransform>();
        coinRect.anchorMin = new Vector2(0f, 0.5f);
        coinRect.anchorMax = new Vector2(0f, 0.5f);
        coinRect.pivot = new Vector2(0f, 0.5f);
        coinRect.sizeDelta = new Vector2(44f, 44f);
        coinRect.anchoredPosition = new Vector2(34f, 0f);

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
        textRect.sizeDelta = new Vector2(-96f, 50f);
        textRect.anchoredPosition = new Vector2(88f, 0f);

        rewardPopupRoot.SetActive(false);
    }

    public void RetryClicked()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ExitClicked()
    {
        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            DoorMinigameSceneSystem.CompleteMinigameAndReturn();
            return;
        }

        Application.Quit();
    }
}
