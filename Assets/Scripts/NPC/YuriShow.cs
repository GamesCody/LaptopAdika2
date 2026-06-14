using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class YuriShow : MonoBehaviour
{
    [Serializable]
    public class QuizQuestion
    {
        [TextArea(2, 4)] public string question = "Pytanie Yuri";
        public string[] answers = new string[4] { "A", "B", "C", "D" };
        [Range(0, 3)] public int correctAnswerIndex;
    }

    [Header("Wyglad")]
    [SerializeField] private Sprite yuriPortrait;
    [SerializeField] private Canvas existingCanvas;
    [SerializeField] private bool disablePlayerMovementWhileOpen = true;
    [SerializeField] private float autoCloseDelay = 1f;

    [Header("Kara")]
    [SerializeField] private int wrongAnswerPenalty = 5;

    [Header("Pytania")]
    [SerializeField] private QuizQuestion[] questions =
    {
        new QuizQuestion
        {
            question = "Co oznacza skrot UJD?",
            answers = new[] { "Uniwersytet Jana Dlugosza", "Uniwersytet Jagiellonski Dydaktyczny", "Uczelnia Jednosci Dziekanow", "Uniwersytet Jezykow Dolnoslaskich" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "W jakim miescie znajduje sie UJD?",
            answers = new[] { "Katowice", "Lodz", "Czestochowa", "Opole" },
            correctAnswerIndex = 2
        },
        new QuizQuestion
        {
            question = "Patronem uczelni jest Jan...?",
            answers = new[] { "Matejko", "Dlugosz", "Kochanowski", "Kasprowicz" },
            correctAnswerIndex = 1
        },
        new QuizQuestion
        {
            question = "Kim byl Jan Dlugosz?",
            answers = new[] { "Astronomem", "Historykiem i kronikarzem", "Malarzem", "Kompozytorem" },
            correctAnswerIndex = 1
        },
        new QuizQuestion
        {
            question = "Na jakim poziomie ksztalcenia dziala uczelnia taka jak UJD?",
            answers = new[] { "Szkoly wyzszej", "Szkoly podstawowej", "Przedszkola", "Technikum wieczorowego" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Ktory dokument najczesciej potwierdza status studenta?",
            answers = new[] { "Legitymacja studencka", "Dowod rejestracyjny", "Karta rowerowa", "Paszport techniczny" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Jak nazywa sie proces przyjmowania kandydatow na studia?",
            answers = new[] { "Rekrutacja", "Migracja", "Delegacja", "Separacja" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Ktore okreslenie najlepiej pasuje do koncowego sprawdzania wiedzy na studiach?",
            answers = new[] { "Sesja egzaminacyjna", "Apel poranny", "Przerwa swiateczna", "Zebranie rodzicow" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Ktora odpowiedz najlepiej pasuje do struktury uczelni takiej jak UJD?",
            answers = new[] { "Wydzialy i kierunki", "Perony i lokomotywy", "Baseny i trybuny", "Silniki i skrzynie biegow" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Ktory system wedlug profesora zbrze4znehop jest najlepszy?",
            answers = new[] { "Windows", "Linux", "DOS", "Symbian" },
            correctAnswerIndex = 1
        },
        new QuizQuestion
        {
            question = "Jakie miejsce najmocniej kojarzy sie z Czestochowa?",
            answers = new[] { "Jasna Gora", "Molo", "Krupowki", "Stare Miasto w Gdansku" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Co student UJD najpewniej sprawdza przed trudnym dniem zajec?",
            answers = new[] { "Plan zajec", "Rozklad lotow", "Cennik paliw", "Prognoze dla Alp" },
            correctAnswerIndex = 0
        },
        new QuizQuestion
        {
            question = "Ktora ciekawostka najlepiej pasuje do studenckiego zycia?",
            answers = new[] { "Kawa bywa wazniejsza niz sen", "Sesja trwa 5 minut", "Kazdy wyklad jest na plazy", "Oceny rozdaje automat" },
            correctAnswerIndex = 0
        }
    };

    private Canvas runtimeCanvas;
    private GameObject panelRoot;
    private Image portraitImage;
    private TextMeshProUGUI questionText;
    private TextMeshProUGUI feedbackText;
    private Button[] answerButtons = new Button[4];
    private TextMeshProUGUI[] answerLabels = new TextMeshProUGUI[4];
    private PlayerMovement cachedPlayerMovement;
    private bool previousPlayerMovementState;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockState;
    private Action<bool> onQuizFinished;
    private bool isOpen;
    private bool answerChosen;
    private bool uiLockActive;

    public bool IsOpen => isOpen;

    public void ShowQuiz(Action<bool> finishedCallback)
    {
        if (isOpen)
            return;

        EnsureUIExists();
        if (!IsUiReady())
        {
            Debug.LogWarning("[YuriShow] Nie udalo sie przygotowac UI quizu.");
            finishedCallback?.Invoke(false);
            return;
        }

        QuizQuestion question = GetRandomQuestion();
        if (question == null)
            return;

        onQuizFinished = finishedCallback;
        answerChosen = false;
        ApplyQuestion(question);
        ShowPanel();
    }

    private void EnsureUIExists()
    {
        EnsureEventSystemExists();

        if (existingCanvas != null && panelRoot != null && portraitImage != null && questionText != null && feedbackText != null)
        {
            WireButtons();
            return;
        }

        Transform canvasParent;
        if (existingCanvas == null)
        {
            GameObject canvasObject = new GameObject("YuriShowCanvas");
            runtimeCanvas = canvasObject.AddComponent<Canvas>();
            runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            runtimeCanvas.sortingOrder = 260;
            canvasObject.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            existingCanvas = runtimeCanvas;
            canvasParent = canvasObject.transform;
        }
        else
        {
            if (existingCanvas.GetComponent<GraphicRaycaster>() == null)
                existingCanvas.gameObject.AddComponent<GraphicRaycaster>();

            canvasParent = existingCanvas.transform;
        }

        if (panelRoot != null)
            Destroy(panelRoot);

        panelRoot = CreateUIObject("Panel", canvasParent);
        Image panelImage = panelRoot.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.86f);
        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1120f, 620f);
        panelRect.anchoredPosition = new Vector2(250f, -180f);

        GameObject portraitObject = CreateUIObject("Portrait", canvasParent);
        portraitImage = portraitObject.AddComponent<Image>();
        portraitImage.preserveAspect = true;
        RectTransform portraitRect = portraitImage.rectTransform;
        portraitRect.anchorMin = new Vector2(0.5f, 0f);
        portraitRect.anchorMax = new Vector2(0.5f, 0f);
        portraitRect.pivot = new Vector2(0.5f, 0f);
        portraitRect.sizeDelta = new Vector2(1080f, 1410f);
        portraitRect.anchoredPosition = new Vector2(-430f, -40f);
        portraitRect.SetAsLastSibling();

        questionText = CreateText("Pytanie", panelRoot.transform, 34, TextAlignmentOptions.TopLeft);
        RectTransform questionRect = questionText.rectTransform;
        questionRect.anchorMin = new Vector2(0f, 1f);
        questionRect.anchorMax = new Vector2(1f, 1f);
        questionRect.pivot = new Vector2(0f, 1f);
        questionRect.sizeDelta = new Vector2(-520f, 140f);
        questionRect.anchoredPosition = new Vector2(520f, -44f);
        questionText.enableWordWrapping = true;
        questionText.fontStyle = FontStyles.Bold;
        questionText.color = Color.white;

        feedbackText = CreateText("", panelRoot.transform, 24, TextAlignmentOptions.Center);
        RectTransform feedbackRect = feedbackText.rectTransform;
        feedbackRect.anchorMin = new Vector2(0.5f, 0f);
        feedbackRect.anchorMax = new Vector2(0.5f, 0f);
        feedbackRect.pivot = new Vector2(0.5f, 0f);
        feedbackRect.sizeDelta = new Vector2(940f, 40f);
        feedbackRect.anchoredPosition = new Vector2(0f, 24f);
        feedbackText.fontStyle = FontStyles.Bold;
        feedbackText.color = new Color(1f, 0.8f, 0.8f, 1f);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            GameObject buttonObject = CreateUIObject($"Answer_{i}", panelRoot.transform);
            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.22f, 0.48f, 0.22f, 0.95f);

            Button button = buttonObject.AddComponent<Button>();
            answerButtons[i] = button;

            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(0f, 1f);
            buttonRect.pivot = new Vector2(0f, 1f);
            buttonRect.sizeDelta = new Vector2(640f, 74f);
            buttonRect.anchoredPosition = new Vector2(400f, -170f - (i * 96f));

            TextMeshProUGUI label = CreateText("Odpowiedz", buttonObject.transform, 28, TextAlignmentOptions.Center);
            StretchToParent(label.rectTransform);
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
            answerLabels[i] = label;
        }

        HidePanel();
        WireButtons();
    }

    private bool IsUiReady()
    {
        if (existingCanvas == null || panelRoot == null || portraitImage == null || questionText == null || feedbackText == null)
            return false;

        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] == null || answerLabels[i] == null)
                return false;
        }

        return true;
    }

    private void WireButtons()
    {
        for (int i = 0; i < answerButtons.Length; i++)
        {
            if (answerButtons[i] == null)
                continue;

            int capturedIndex = i;
            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() => ChooseAnswer(capturedIndex));
        }
    }

    private void ApplyQuestion(QuizQuestion question)
    {
        if (question == null)
        {
            Debug.LogWarning("[YuriShow] Brak pytania do wyswietlenia.");
            return;
        }

        if (!IsUiReady())
        {
            EnsureUIExists();
            if (!IsUiReady())
            {
                Debug.LogWarning("[YuriShow] UI quizu nie zostalo poprawnie zbudowane.");
                return;
            }
        }

        portraitImage.sprite = yuriPortrait;
        portraitImage.enabled = yuriPortrait != null;
        questionText.text = string.IsNullOrWhiteSpace(question.question) ? "Yuri patrzy bez slowa..." : question.question;
        feedbackText.text = "";

        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];
            TextMeshProUGUI label = answerLabels[i];
            if (button == null || label == null)
                continue;

            bool hasAnswer = question.answers != null && i < question.answers.Length;
            button.gameObject.SetActive(hasAnswer);
            button.interactable = hasAnswer;
            if (hasAnswer)
            {
                if (button.image != null)
                    button.image.color = new Color(0.22f, 0.48f, 0.22f, 0.95f);

                label.text = string.IsNullOrWhiteSpace(question.answers[i]) ? "..." : question.answers[i];
            }
        }

        currentQuestion = question;
    }

    private QuizQuestion currentQuestion;

    private void ChooseAnswer(int answerIndex)
    {
        if (answerChosen || currentQuestion == null)
            return;

        answerChosen = true;
        bool correct = answerIndex == currentQuestion.correctAnswerIndex;

        for (int i = 0; i < answerButtons.Length; i++)
            answerButtons[i].interactable = false;

        if (correct)
        {
            feedbackText.color = new Color(0.75f, 1f, 0.75f, 1f);
            feedbackText.text = "Dobrze. Yuri na chwile odpuszcza.";
        }
        else
        {
            CoffeAutomat.TrySpendMoney(wrongAnswerPenalty);
            feedbackText.color = new Color(1f, 0.6f, 0.6f, 1f);
            feedbackText.text = $"Zle. Yuri zabiera {wrongAnswerPenalty} monet.";
        }

        StartCoroutine(CloseAfterDelay(correct));
    }

    private System.Collections.IEnumerator CloseAfterDelay(bool correct)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, autoCloseDelay));
        CloseQuiz(correct);
    }

    private void CloseQuiz(bool correct)
    {
        HidePanel();
        UnlockPlayerForUI();
        isOpen = false;

        Action<bool> callback = onQuizFinished;
        onQuizFinished = null;
        callback?.Invoke(correct);
    }

    private QuizQuestion GetRandomQuestion()
    {
        if (questions == null || questions.Length == 0)
            return null;

        return questions[UnityEngine.Random.Range(0, questions.Length)];
    }

    private void ShowPanel()
    {
        if (existingCanvas == null)
            return;

        existingCanvas.gameObject.SetActive(true);
        isOpen = true;
        LockPlayerForUI();
    }

    private void HidePanel()
    {
        if (existingCanvas != null)
            existingCanvas.gameObject.SetActive(false);
    }

    private void LockPlayerForUI()
    {
        if (uiLockActive)
            return;

        previousCursorVisible = Cursor.visible;
        previousCursorLockState = Cursor.lockState;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
            cachedPlayerMovement = player.GetComponent<PlayerMovement>();

        if (disablePlayerMovementWhileOpen && cachedPlayerMovement != null)
        {
            previousPlayerMovementState = cachedPlayerMovement.enabled;
            cachedPlayerMovement.enabled = false;
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        uiLockActive = true;
    }

    private void UnlockPlayerForUI()
    {
        if (!uiLockActive)
            return;

        if (disablePlayerMovementWhileOpen && cachedPlayerMovement != null)
            cachedPlayerMovement.enabled = previousPlayerMovementState;

        if (previousCursorLockState == CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousCursorLockState;
        }

        cachedPlayerMovement = null;
        uiLockActive = false;
    }

    private void OnDisable()
    {
        if (uiLockActive)
            UnlockPlayerForUI();

        isOpen = false;
    }

    private void EnsureEventSystemExists()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static TextMeshProUGUI CreateText(string content, Transform parent, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = CreateUIObject("Text", parent);
        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        return tmp;
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
